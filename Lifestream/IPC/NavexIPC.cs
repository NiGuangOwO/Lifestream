using Dalamud.Plugin.Ipc;
using ECommons.EzIpcManager;
using System.Diagnostics;
using System.Threading;

namespace Lifestream.IPC;
#pragma warning disable CS8632
public class NavexIPC : IDisposable
{
    public enum NavigationMode
    {
        Hybrid = 0,
        Ground = 1,
        Flight = 2,
    }

    public enum PlanState
    {
        Invalid = 0,
        Planning = 1,
        Ready = 2,
        Moving = 3,
        Paused = 4,
        Arrived = 5,
        Canceled = 6,
        UserCanceled = 7,
        PlanFailed = 8,
        StuckAborted = 9,
    }

    private const int PollIntervalMs = 25;
    private const int PathfindTimeoutMs = 30_000;

    private readonly ICallGateSubscriber<bool> isReadySubscriber;
    private readonly CancellationTokenSource disposeCts = new();
    private int activePathfindCount;

    public bool IsAvailable => isReadySubscriber.HasFunction;

    [EzIPC("Nav.IsReady")] private readonly Func<bool> NavIsReady;
    [EzIPC("Nav.IsGroundReady")] public readonly Func<bool> IsGroundReady;
    [EzIPC("Nav.IsFlightReady")] public readonly Func<bool> IsFlightReady;
    [EzIPC("Nav.IsFlightSupported")] public readonly Func<bool> IsFlightSupported;
    [EzIPC("Nav.IsBuilding")] public readonly Func<bool> IsBuilding;
    [EzIPC("Nav.GroundProgress")] public readonly Func<float> GroundProgress;
    [EzIPC("Nav.FlightProgress")] public readonly Func<float> FlightProgress;
    [EzIPC("Nav.Reload")] public readonly Func<bool> Reload;
    [EzIPC("Nav.Rebuild")] public readonly Func<bool> Rebuild;

    [EzIPC("Query.Ground.NearestPoint")] private readonly Func<Vector3, Vector3, Vector3?> NearestGroundPoint;

    [EzIPC("Plan.Create")] private readonly Func<Vector3, Vector3, int, float, ulong> PlanCreate;
    [EzIPC("Plan.Cancel")] private readonly Func<ulong, bool> PlanCancel;
    [EzIPC("Plan.GetInfo")] private readonly Func<ulong, (int State, int PathStatus, int CurrentStep, int TotalSteps, int CurrentAction, Vector3? Destination, List<Vector3> Waypoints)> PlanGetInfo;
    [EzIPC("Plan.Release")] private readonly Action<ulong> PlanRelease;

    [EzIPC("Move.To")] private readonly Func<Vector3, int, float, ulong> MoveTo;
    [EzIPC("Move.CurrentPlanID")] private readonly Func<ulong> MoveCurrentPlanID;
    [EzIPC("Move.Stop")] private readonly Action MoveStop;

    public NavexIPC()
    {
        isReadySubscriber = Svc.PluginInterface.GetIpcSubscriber<bool>("Navex.Nav.IsReady");
        ECommonsMain.ReducedLogging = true;
        EzIPC.Init(this, "Navex", SafeWrapper.AnyException);
        ECommonsMain.ReducedLogging = false;
    }

    public bool? IsReady(bool needFlight = false)
    {
        if(!IsAvailable)
        {
            DuoLog.Error($"未找到 Navex，寻路失败");
            return null;
        }
        return needFlight ? NavIsReady() : IsGroundReady();
    }

    public float BuildProgress()
    {
        if(!IsAvailable) return -1f;
        var groundProgress = GroundProgress();
        if(groundProgress >= 0f) return groundProgress;
        return FlightProgress();
    }

    public bool PathfindInProgress()
    {
        if(!IsAvailable) return false;
        if(Volatile.Read(ref activePathfindCount) > 0) return true;
        var currentPlanId = MoveCurrentPlanID();
        return currentPlanId != 0UL && PlanGetInfo(currentPlanId).State == (int)PlanState.Planning;
    }

    public bool IsRunning()
    {
        if(!IsAvailable) return false;
        var currentPlanId = MoveCurrentPlanID();
        return currentPlanId != 0UL && PlanGetInfo(currentPlanId).State == (int)PlanState.Moving;
    }

    public bool PathfindAndMoveTo(Vector3 dest, bool fly)
    {
        if(!IsAvailable) return false;
        var mode = fly ? (int)NavigationMode.Hybrid : (int)NavigationMode.Ground;
        return MoveTo(dest, mode, 0f) != 0UL;
    }

    public void Stop()
    {
        if(IsAvailable)
        {
            MoveStop();
        }
    }

    public Vector3? NearestPoint(Vector3 p, float halfExtentXZ, float halfExtentY)
    {
        if(!IsAvailable) return null;
        return NearestGroundPoint(p, new Vector3(halfExtentXZ, halfExtentY, halfExtentXZ));
    }

    public Task<List<Vector3>?> Pathfind(Vector3 from, Vector3 to, bool fly)
    {
        if(!IsAvailable)
        {
            DuoLog.Error($"未找到 Navex，寻路失败");
            return Task.FromResult<List<Vector3>?>(null);
        }

        var mode = fly ? (int)NavigationMode.Hybrid : (int)NavigationMode.Ground;
        var planId = PlanCreate(from, to, mode, 0f);
        if(planId == 0UL)
        {
            PluginLog.Warning($"[Navex] 无法创建寻路规划: {from} -> {to}, mode={(NavigationMode)mode}");
            return Task.FromResult<List<Vector3>?>(null);
        }

        return WaitForPlanAsync(planId);
    }

    private async Task<List<Vector3>?> WaitForPlanAsync(ulong planId)
    {
        Interlocked.Increment(ref activePathfindCount);
        var stopwatch = Stopwatch.StartNew();
        try
        {
            var cancelToken = disposeCts.Token;
            while(true)
            {
                if(!IsAvailable)
                {
                    PluginLog.Warning($"[Navex] 等待寻路规划 {planId} 时 IPC 不可用");
                    return null;
                }

                var info = PlanGetInfo(planId);
                var state = (PlanState)info.State;

                if(state == PlanState.Planning)
                {
                    if(stopwatch.ElapsedMilliseconds >= PathfindTimeoutMs)
                    {
                        PluginLog.Warning($"[Navex] 寻路规划 {planId} 超时 ({PathfindTimeoutMs}ms)");
                        PlanCancel(planId);
                        return null;
                    }

                    await Task.Delay(PollIntervalMs, cancelToken).ConfigureAwait(false);
                    continue;
                }

                if(state == PlanState.Ready)
                {
                    return info.Waypoints ?? [];
                }

                PluginLog.Warning($"[Navex] 寻路规划 {planId} 未成功: state={state}, pathStatus={info.PathStatus}");
                return null;
            }
        }
        catch(Exception e) when(e is OperationCanceledException or ObjectDisposedException)
        {
            if(IsAvailable)
            {
                PlanCancel(planId);
            }
            return null;
        }
        finally
        {
            if(IsAvailable)
            {
                PlanRelease(planId);
            }
            Interlocked.Decrement(ref activePathfindCount);
        }
    }

    public void Dispose()
    {
        disposeCts.Cancel();
        disposeCts.Dispose();
    }
}

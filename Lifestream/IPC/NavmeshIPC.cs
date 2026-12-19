namespace Lifestream.IPC;
#pragma warning disable CS8632
public class NavmeshIPC
{
    public bool IsNavexAvailable => S.Ipc.NavexIPC.IsAvailable;
    public bool IsVnavmeshAvailable => S.Ipc.VnavmeshIPC.IsAvailable;
    public bool IsAvailable => IsNavexAvailable || IsVnavmeshAvailable;

    public bool? IsReady(bool needFlight = false)
    {
        if(IsNavexAvailable) return S.Ipc.NavexIPC.IsReady(needFlight);
        if(IsVnavmeshAvailable) return S.Ipc.VnavmeshIPC.IsReady();
        DuoLog.Error($"未找到 vnavmesh 或 Navex，寻路失败");
        return null;
    }

    public float BuildProgress()
    {
        if(IsNavexAvailable) return S.Ipc.NavexIPC.BuildProgress();
        if(IsVnavmeshAvailable) return S.Ipc.VnavmeshIPC.BuildProgress();
        return -1f;
    }

    public bool Reload()
    {
        if(IsNavexAvailable) return S.Ipc.NavexIPC.Reload();
        if(IsVnavmeshAvailable) return S.Ipc.VnavmeshIPC.Reload();
        return false;
    }

    public bool Rebuild()
    {
        if(IsNavexAvailable) return S.Ipc.NavexIPC.Rebuild();
        if(IsVnavmeshAvailable) return S.Ipc.VnavmeshIPC.Rebuild();
        return false;
    }

    public Task<List<Vector3>?> Pathfind(Vector3 from, Vector3 to, bool fly)
    {
        if(IsNavexAvailable) return S.Ipc.NavexIPC.Pathfind(from, to, fly);
        if(IsVnavmeshAvailable) return S.Ipc.VnavmeshIPC.Pathfind(from, to, fly);
        DuoLog.Error($"未找到 vnavmesh 或 Navex，寻路失败");
        return Task.FromResult<List<Vector3>?>(null);
    }

    public bool PathfindAndMoveTo(Vector3 dest, bool fly)
    {
        if(IsNavexAvailable) return S.Ipc.NavexIPC.PathfindAndMoveTo(dest, fly);
        if(IsVnavmeshAvailable) return S.Ipc.VnavmeshIPC.PathfindAndMoveTo(dest, fly);
        return false;
    }

    public bool PathfindInProgress()
    {
        if(IsNavexAvailable) return S.Ipc.NavexIPC.PathfindInProgress();
        if(IsVnavmeshAvailable) return S.Ipc.VnavmeshIPC.PathfindInProgress();
        return false;
    }

    public void Stop()
    {
        if(IsNavexAvailable) S.Ipc.NavexIPC.Stop();
        if(IsVnavmeshAvailable) S.Ipc.VnavmeshIPC.Stop();
    }

    public bool IsRunning() => TryGetRunningProvider(out _);

    public bool TryGetRunningProvider(out string providerName)
    {
        if(IsNavexAvailable && S.Ipc.NavexIPC.IsRunning())
        {
            providerName = "Navex";
            return true;
        }
        if(IsVnavmeshAvailable && S.Ipc.VnavmeshIPC.IsRunning())
        {
            providerName = "vnavmesh";
            return true;
        }
        providerName = "";
        return false;
    }

    public Vector3? NearestPoint(Vector3 p, float halfExtentXZ, float halfExtentY)
    {
        if(IsNavexAvailable) return S.Ipc.NavexIPC.NearestPoint(p, halfExtentXZ, halfExtentY);
        if(IsVnavmeshAvailable) return S.Ipc.VnavmeshIPC.NearestPoint(p, halfExtentXZ, halfExtentY);
        return null;
    }
}

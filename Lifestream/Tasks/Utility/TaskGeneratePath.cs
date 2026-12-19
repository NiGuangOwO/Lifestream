using ECommons.GameHelpers;
using Lifestream.Data;
using Lumina.Excel.Sheets;
using ResidentialAetheryte = Lifestream.Systems.Residential.ResidentialAetheryte;

namespace Lifestream.Tasks.Utility;
public static class TaskGeneratePath
{
    public static void Enqueue(int plotNum, PlotInfo info)
    {
        P.TaskManager.Enqueue(() => !S.Ipc.NavmeshIPC.PathfindInProgress());
        P.TaskManager.Enqueue(() =>
        {
            DuoLog.Information($"开始计算 {plotNum + 1} 号地皮的路线，起点为 {Svc.Data.GetExcelSheet<HousingAethernet>().GetRow(info.AethernetID).PlaceName.Value.Name}");
            var task = S.Ipc.NavmeshIPC.Pathfind(Player.Object.Position, info.Front, false);
            P.TaskManager.InsertMulti(
                new(() => task == null || task.IsCompleted),
                new(() =>
                {
                    if(task == null || !task.IsCompletedSuccessfully || task.Result == null || task.Result.Count == 0)
                    {
                        DuoLog.Error($"路线计算失败");
                        return null;
                    }
                    else
                    {
                        DuoLog.Information($"已计算 {plotNum + 1} 号地皮的路线，距离为 {Utils.CalculatePathDistance([Player.Object.Position, .. task.Result])}");
                        info.Path = [.. task.Result];
                        Utils.SaveGeneratedHousingData();
                        return true;
                    }
                })
                );
        });
    }

    public static void EnqueueValidate(int plotNum, PlotInfo info, ResidentialAetheryte aetheryte)
    {
        P.TaskManager.Enqueue(() => !S.Ipc.NavmeshIPC.PathfindInProgress());
        P.TaskManager.Enqueue(() =>
        {
            var task = S.Ipc.NavmeshIPC.Pathfind(Player.Object.Position, info.Front, false);
            P.TaskManager.InsertMulti(
                new(() => task == null || task.IsCompleted),
                new(() =>
                {
                    if(task == null || !task.IsCompletedSuccessfully || task.Result == null || task.Result.Count == 0)
                    {
                        DuoLog.Error($"路线计算失败");
                        return null;
                    }
                    else
                    {
                        var distanceNew = Utils.CalculatePathDistance([.. task.Result]);
                        var distanceOld = Utils.CalculatePathDistance([.. info.Path]);
                        if(distanceNew < distanceOld)
                        {
                            DuoLog.Warning($"已将 {plotNum + 1} 号地皮的路线替换为从 {Svc.Data.GetExcelSheet<HousingAethernet>().GetRowOrDefault(info.AethernetID)?.PlaceName.ValueNullable?.Name} 出发的新路线，距离从 {distanceOld} 缩短为 {distanceNew}。请复核。");
                            info.Path = [.. task.Result];
                            info.AethernetID = aetheryte.ID;
                            Utils.SaveGeneratedHousingData();
                        }
                        return true;
                    }
                })
                );
        });
    }
}

using ECommons.ExcelServices;
using Lifestream.Tasks.SameWorld;

namespace Lifestream.IPC;

public class WotsitEntry
{
    public string DisplayName { get; init; }
    public string SearchString { get; init; }
    public uint IconId { get; init; }
    public Delegate Callback { get; init; }

    public static WotsitEntry AetheryteAethernetTeleport(string townName, string name, uint aetheryteId, uint aethernetId)
    {
        var searchStr = name + (townName != null ? $" - {townName}" : "");
        return new WotsitEntry
        {
            DisplayName = "传送至" + searchStr,
            SearchString = searchStr,
            IconId = 111,
            Callback = () => TaskAetheryteAethernetTeleport.Enqueue(aetheryteId, aethernetId),
        };
    }

    public static WotsitEntry WorldTravel(string worldName, string dcName, bool isDcTransfer)
    {
        var dcSuffix = !string.IsNullOrEmpty(dcName) ? $"（{dcName}）" : "";
        var keywords = isDcTransfer
            ? "跨服 超域传送 跨大区 dc travel world visit"
            : "跨服 跨界传送 world visit travel";
        var searchStr = string.IsNullOrEmpty(dcName)
            ? $"{worldName} {keywords}"
            : $"{worldName} {dcName} {keywords}";
        return new WotsitEntry
        {
            DisplayName = $"{(isDcTransfer ? "超域传送至：" : "跨界传送至：")}{worldName}{dcSuffix}",
            SearchString = searchStr,
            IconId = 55,
            Callback = () =>
            {
                if(!Player.Available) return;
                if(Utils.IsBusy())
                {
                    Notify.Error("已有任务正在执行");
                    return;
                }
                var targetWorld = ExcelWorldHelper.Get(worldName);
                if(targetWorld == null) return;
                var currentDcId = Player.Object?.CurrentWorld.ValueNullable?.DataCenter.RowId;
                var crossDc = currentDcId.HasValue
                    ? targetWorld.Value.DataCenter.RowId != currentDcId.Value
                    : isDcTransfer;
                P.TPAndChangeWorld(worldName, crossDc);
            },
        };
    }

    public static WotsitEntry ReturnToHomeWorld(string homeWorldName, string homeDcName)
    {
        var dcSuffix = !string.IsNullOrEmpty(homeDcName) ? $"（{homeDcName}）" : "";
        var keywords = "跨服 回家 回服 返回原始服务器 return to home world travel home";
        var searchStr = string.IsNullOrEmpty(homeDcName)
            ? $"{homeWorldName} {keywords}"
            : $"{homeWorldName} {homeDcName} {keywords}";
        return new WotsitEntry
        {
            DisplayName = $"返回原始服务器：{homeWorldName}{dcSuffix}",
            SearchString = searchStr,
            IconId = 55,
            Callback = () =>
            {
                if(!Player.Available) return;
                if(Utils.IsBusy())
                {
                    Notify.Error("已有任务正在执行");
                    return;
                }
                P.TPAndChangeWorld(Player.HomeWorld, !Player.IsInHomeDC);
            },
        };
    }

    // Callback is intentionally not included in equality checks.
    public override int GetHashCode() => HashCode.Combine(DisplayName, SearchString, IconId);
    public override bool Equals(object obj) => obj is WotsitEntry entry && Equals(entry);
    public bool Equals(WotsitEntry other) => DisplayName == other.DisplayName && SearchString == other.SearchString && IconId == other.IconId;

    public override string ToString() => $"{GetType().Name}(\"{DisplayName}\", \"{SearchString}\", {IconId})";
}

using Dalamud.Utility;
using ECommons.ExcelServices;
using Lifestream.Data;
using Lifestream.Enums;
using Lumina.Excel.Sheets;
using System.Text.RegularExpressions;

namespace Lifestream;

internal static class Lang
{
    public const string SymbolWard = "";
    public const string SymbolPlot = "";
    public const string SymbolApartment = "";
    public const string SymbolSubdivision = "";
    public static readonly (string Normal, string GameFont) Digits = ("0123456789", "");

    public static readonly string Help = $"""
    -- 服务器与传送 --

    /li → 返回原始服务器
    /li <服务器> → 前往指定服务器
    /li <大区> → 前往指定大区中的随机服务器
    /li <都市传送网目的地> → 前往指定的都市传送网目的地
    /li <服务器>, tp <地点> → 前往指定服务器的以太之光
    /li <服务器>, tp <都市传送网目的地> → 前往指定服务器的都市传送网目的地

    -- 市场布告板 --

    /li mb → 前往市场布告板，别名：/li mb|market
    /li <服务器> mb → 前往指定服务器的市场布告板

    -- 房屋 --

    /li auto → 按设置的优先级前往个人房屋、共享房屋、部队房屋或公寓
    /li shared → 前往首选的共享房屋
    /li home → 前往个人房屋，别名：/li home|house|private
    /li fc → 前往部队房屋，别名：/li fc|free|company|free company
    /li apt → 前往公寓，别名：/li apt|apartment
    /li ws → 前往部队工房，别名：/li ws|workshop
    /li f <好友名> → 依次尝试前往好友的个人房屋、公寓或部队房屋
    /li fa <好友名> → 前往好友的公寓
    /li fh <好友名> → 前往好友的个人房屋
    /li ff <好友名> → 前往好友的部队房屋
    好友名可只输入一部分，英文字母不区分大小写。

    /li <住宅区> <小区> <地皮> → 前往当前服务器的指定地皮
    /li <服务器> <住宅区> <小区> <地皮> → 前往指定服务器的地皮
    示例：/li 薰衣草苗圃 1 30、/li 高脚孤丘 1 30、/li 海雾村 1 30
    住宅区可简写为海（海雾村）、森（薰衣草苗圃）、沙（高脚孤丘）、白（白银乡）和雪（穹顶皓天）。例如 /li 森 2 10。

    -- 军队 --

    /li gc → 前往所属军队
    /li gc <军队> → 前往指定军队
    /li gcc → 前往所属军队所在城市的部队储物柜
    /li gcc <军队> → 前往指定军队所在城市的部队储物柜
    使用 hc 或 hcc 会先返回原始服务器，再执行对应操作。

    -- 其他 --

    /li cosmic → 前往宇宙探索区域，别名：/li cosmic|moon|ardorum
    /li island → 前往开拓无人岛，别名：/li island|is|sanctuary
    /li firmament → 前往天穹街
    /li occult → 前往蜃景幻界新月岛 北征之章
    /li occult s → 前往蜃景幻界新月岛 南征之章
    /li crucible → 前往斗兽奇弈入口
    /li keyboard → 前往键斗广场
    /li w → 打开服务器选择窗口，别名：/li w|world|open|select|window|travel
    /li w <角色名@服务器> → 为指定角色打开服务器选择窗口
    /lifestream → 打开插件设置
    """;
    internal static string[] AdditionalChambersEntrance =>
    [
        Svc.Data.GetExcelSheet<EObjName>().GetRow(2004353).Singular.GetText(),
        Regex.Replace(Svc.Data.GetExcelSheet<EObjName>().GetRow(2004353).Singular.GetText(), @"\[.*?\]", "")
    ];

    internal static string[] EnterWorkshop => [GameText.Dialogue("custom/001/CmnDefHousingPersonalRoomEntrance_00178", 11)];

    internal static Dictionary<WorldChangeAetheryte, string> WorldChangeAetherytes = new()
    {
        [WorldChangeAetheryte.Gridania] = "格里达尼亚新街",
        [WorldChangeAetheryte.Uldah] = "乌尔达哈现世回廊",
        [WorldChangeAetheryte.Limsa] = "利姆萨·罗敏萨下层甲板（不推荐）"
    };

    internal static readonly Dictionary<HouseEnterMode, string> HouseEnterModes = new()
    {
        [HouseEnterMode.None] = "停在传送落点",
        [HouseEnterMode.Walk_to_door] = "走到房屋门口",
        [HouseEnterMode.Enter_house] = "进入房屋",
        [HouseEnterMode.Enter_workshop] = "进入部队工房",
    };

    internal static string GetDisplayName(this HouseTeleportTarget? target) => target switch
    {
        HouseTeleportTarget.Private_Estate_Hall => "个人房屋",
        HouseTeleportTarget.Free_Company_Estate_Hall => "部队房屋",
        HouseTeleportTarget.Apartment => "公寓",
        _ => "任意房屋",
    };

    internal static string GetDisplayName(this HouseTeleportTarget target) => ((HouseTeleportTarget?)target).GetDisplayName();

    internal static string GetDisplayName(this ExcelWorldHelper.Region region) => region switch
    {
        ExcelWorldHelper.Region.JP => "日本",
        ExcelWorldHelper.Region.NA => "北美",
        ExcelWorldHelper.Region.EU => "欧洲",
        ExcelWorldHelper.Region.OC => "大洋洲",
        ExcelWorldHelper.Region.CN => "中国",
        (ExcelWorldHelper.Region)6 => "韩国",
        (ExcelWorldHelper.Region)7 => "北美云服务器",
        (ExcelWorldHelper.Region)8 => "繁体中文地区",
        _ => region.ToString(),
    };

    internal static class Symbols
    {
        internal const string HomeWorld = "";
        internal const string HighQuality = "";
    }

    internal static GameTextPattern LogInPartialText => new(
        Svc.Data.GetExcelSheet<Lobby>().GetRow(25).Text,
        Svc.Data.GetExcelSheet<Lobby>().GetRow(95).Text,
        Svc.Data.GetExcelSheet<Lobby>().GetRow(96).Text,
        Svc.Data.GetExcelSheet<Lobby>().GetRow(629).Text);

    internal static string[] Aethernet => [GameText.Dialogue("transport/Aetheryte", 1)];
    internal static string[] VisitAnotherWorld => [GameText.Dialogue("transport/Aetheryte", 3)];
    internal static GameTextPattern ConfirmWorldVisit => new(
        Svc.Data.GetExcelSheet<Addon>().GetRow(12519).Text,
        Svc.Data.GetExcelSheet<Addon>().GetRow(12624).Text);

    internal static string AethernetShard => Svc.Data.GetExcelSheet<EObjName>().GetRow(2000151).Singular.ToDalamudString().GetText();
    internal static string[] TravelToFirmament => [GameText.Dialogue("transport/AetheryteIshgard", 0)];
    public static string[] ResidentialDistrict => [GameText.Dialogue("transport/Aetheryte", 2)];
    public static string[] GoToWard => [Svc.Data.GetExcelSheet<Addon>().GetRow(6349).Text.GetText().Trim()];
    public static GameTextPattern TravelTo => new(Svc.Data.GetExcelSheet<Addon>().GetRow(6355).Text);

    public static string[] GoToSpecifiedApartment => [GameText.Dialogue("custom/003/HouFixMansionEntrance_00359", 2)];
    public static GameTextPattern EnterApartmenr => new(
        Svc.Data.GetExcelSheet<Addon>().GetRow(6782).Text,
        Svc.Data.GetExcelSheet<Addon>().GetRow(6784).Text);
    public static string[] GoToMyApartment => [GameText.Dialogue("custom/003/HouFixMansionEntrance_00359", 0)];

    public static string[] TravelToInstancedArea => [GameText.Dialogue("transport/Aetheryte", 16)];
    public static string ToReduceCongestion => Svc.Data.GetExcelSheet<Addon>().GetRow(2090).Text.GetText();
    public static string[] TravelToYourIsland => [GameText.Dialogue("custom/007/CtsMjiEntrance_00798", 4)];
    public static string[] TravelToMyIsland => [GameText.Dialogue("custom/007/CtsMjiEntrance_00798", 7)];
    public static string[] Entrance =>
    [
        Svc.Data.GetExcelSheet<EObjName>().GetRow(2002737).Singular.GetText(),
        Svc.Data.GetExcelSheet<EObjName>().GetRow(2002739).Singular.GetText()
    ];
    public static string[] ConfirmHouseEntrance => [Svc.Data.GetExcelSheet<Warp>().GetRow(131148).Question.GetText()];

    public static GameTextPattern UnableToSelectWorldForDcv => new(Svc.Data.GetExcelSheet<Lobby>().GetRow(1218).Text);

    public static readonly string[] RemainingSubTime = ["sqex.to/Msp"];

    public static readonly string AdjoiningArea = Svc.Data.GetExcelSheet<PlaceName>().GetRow(1252).Name.GetText();
    public static readonly string ToUpperLevel = Svc.Data.GetExcelSheet<PlaceName>().GetRow(1250).Name.GetText();
    public static readonly string ToLowerLevel = Svc.Data.GetExcelSheet<PlaceName>().GetRow(1251).Name.GetText();
    public static readonly string AethernetShardTooltip = Svc.Data.GetExcelSheet<PlaceName>().GetRow(1300).Name.GetText();
}

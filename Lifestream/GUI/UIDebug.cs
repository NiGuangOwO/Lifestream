using Dalamud.Game;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Memory;
using Dalamud.Plugin.Ipc.Exceptions;
using Dalamud.Utility;
using ECommons.Automation;
using ECommons.Automation.UIInput;
using ECommons.Configuration;
using ECommons.ExcelServices;
using ECommons.EzSharedDataManager;
using ECommons.GameFunctions;
using ECommons.GameHelpers;
using ECommons.IPC;
using ECommons.MathHelpers;
using ECommons.Reflection;
using ECommons.Throttlers;
using ECommons.UIHelpers.AddonMasterImplementations;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lifestream.AtkReaders;
using Lifestream.Data;
using Lifestream.Enums;
using Lifestream.Schedulers;
using Lifestream.Systems.Legacy;
using Lifestream.Tasks;
using Lifestream.Tasks.CosmicExploration;
using Lifestream.Tasks.CrossDC;
using Lifestream.Tasks.SameWorld;
using Lifestream.Tasks.Utility;
using Lumina.Excel.Sheets;
using Newtonsoft.Json;
using NightmareUI.ImGuiElements;
using OtterGui;
using Callback = ECommons.Automation.Callback;
using Path = System.IO.Path;

namespace Lifestream.GUI;

internal static unsafe class UIDebug
{
    internal static uint DebugTerritory = 0;
    internal static TinyAetheryte? DebugAetheryte = null;
    internal static int DC = 0;
    internal static int Destination = 0;
    internal static List<Vector3> DebugPath = [];
    internal static void Draw()
    {
        ImGuiEx.EzTabBar("debug",
            InternalLog.ImGuiTab(),
            ("数据编辑器", Editor, null, true),
            ("住宅区数据", Housing, null, true),
            ("游戏界面读取", Reader, null, true),
            ("调试", Debug, null, true),
            ("多地图路线", TabMultipath.Draw, null, true)
            );
    }

    private static int Resize = 60;
    private static int LastPlot = -1;
    private static bool doCurPlot = false;
    private static bool ShowPathes = false;
    private static bool ShowFirstPoint = true;
    private static int u;
    private static int v;
    private static List<Vector3> CurrentPath = null;
    private static bool DoAutotest = false;
    private static int AutotestPlot = 0;
    private static int AutotestWard = 30;
    private static ResidentialAetheryteKind AutotestKind = ResidentialAetheryteKind.Gridania;
    private static List<long> StuckRecords = [];
    private static Vector3? LastPosition = null;

    private static void Housing()
    {
        if(CurrentPath != null)
        {
            if(ImGui.Begin($"Lifestream 路线编辑###Lifestream Edit Path"))
            {
                if(ImGui.Button("完成"))
                {
                    Svc.Framework.RunOnFrameworkThread(() =>
                    {
                        Utils.SaveGeneratedHousingData();
                    });
                    CurrentPath = null;
                }
                if(CurrentPath != null)
                {
                    UIHouseReg.DrawPathEditor(CurrentPath);
                }
            }
            ImGui.End();
        }
        if(ImGui.Button("从配置文件夹加载"))
        {
            var d = EzConfig.LoadConfiguration<HousingData>("GeneratedHousingData.json", true);
            if(d != null) S.Data.ResidentialAethernet.HousingData = d;
        }
        var data = S.Data.ResidentialAethernet.HousingData.Data;
        if(ImGui.CollapsingHeader("自动测试"))
        {
            if(DoAutotest)
            {
                if(Utils.IsBusy())
                {
                    EzThrottler.Throttle("Autotest", 500, true);
                }
                else
                {
                    if(AutotestPlot >= 60)
                    {
                        DuoLog.Information("自动测试完成");
                        DoAutotest = false;
                    }
                    else if(EzThrottler.Throttle("Autotest"))
                    {
                        AutotestPlot++;
                        DuoLog.Information($"正在前往 {AutotestPlot} 号地皮");
                        TaskTpAndGoToWard.Enqueue(Player.CurrentWorld, AutotestKind, AutotestWard, AutotestPlot - 1, false, false);
                    }
                }
            }
            ImGui.Checkbox("启用自动测试", ref DoAutotest);
            Utils.ResidentialAetheryteEnumSelector("测试住宅区", ref AutotestKind);
            ImGui.InputInt("测试小区", ref AutotestWard);
            ImGui.InputInt("当前测试地皮", ref AutotestPlot);
            if(DoAutotest && EzThrottler.Throttle("StuckAutocheck", 1000))
            {
                if(P.FollowPath.Waypoints.Count > 0)
                {
                    if(LastPosition != null && Vector3.DistanceSquared(LastPosition.Value, Player.Position) < 1)
                    {
                        StuckRecords.Add(Environment.TickCount64);
                        StuckRecords.RemoveAll(x => Environment.TickCount64 - x > 10000);
                        if(StuckRecords.Count > 1)
                        {
                            DuoLog.Information($"卡在 {AutotestPlot} 号地皮，住宅区：{TabAddressBook.ResidentialNames[AutotestKind]}");
                            DoAutotest = false;
                            P.FollowPath.Stop();
                            Utils.TryNotify("角色移动卡住");
                        }
                    }
                    LastPosition = Player.Position;
                }
                else
                {
                    LastPosition = null;
                }
            }
        }
        if(data.TryGetValue(P.Territory, out var plots))
        {
            if(ImGui.CollapsingHeader("操作"))
            {
                ImGui.Checkbox($"显示路线", ref ShowPathes);
                ImGui.SameLine();
                ImGui.Checkbox("显示首个路径点", ref ShowFirstPoint);
                if(ShowPathes)
                {
                    var aetheryte = S.Data.ResidentialAethernet.ActiveAetheryte ?? S.Data.ResidentialAethernet.GetFromIGameObject(Svc.Targets.Target);
                    if(aetheryte != null)
                    {
                        foreach(var x in plots)
                        {
                            if(x.AethernetID == aetheryte.Value.ID && x.Path.Count > 0)
                            {
                                S.Ipc.SplatoonManager.RenderPath(ShowFirstPoint ? x.Path : x.Path[1..]);
                            }
                        }
                    }
                }
                var curPlot = HousingManager.Instance()->GetCurrentPlot();
                if(curPlot != -1) LastPlot = curPlot;
                ImGuiEx.Text($"地皮：{curPlot + 1}");
                ImGui.SetNextItemWidth(150f.Scale());
                ImGui.InputInt($"新长度", ref Resize);
                ImGui.SameLine();
                if(ImGui.Button("调整数组长度"))
                {
                    while(plots.Count > Resize) plots.RemoveAt(plots.Count - 1);
                    while(plots.Count < Resize) plots.Add(new());
                }
                if(ImGui.Button("开始计算路线"))
                {
                    Chat.ExecuteCommand("/clearlog");
                    var aetheryte = S.Data.ResidentialAethernet.ActiveAetheryte ?? S.Data.ResidentialAethernet.GetFromIGameObject(Svc.Targets.Target);
                    if(aetheryte != null)
                    {
                        P.TaskManager.Enqueue(() => S.Ipc.NavmeshIPC.Rebuild());
                        P.TaskManager.Enqueue(() => S.Ipc.NavmeshIPC.IsReady(false), TaskSettings.TimeoutInfinite);
                        for(var i = 0; i < plots.Count; i++)
                        {
                            var x = plots[i];
                            if(x.AethernetID == aetheryte.Value.ID)
                            {
                                var index = i;
                                TaskGeneratePath.Enqueue(i, x);
                            }
                        }
                        for(var i = 0; i < plots.Count; i++)
                        {
                            var x = plots[i];
                            if(x.AethernetID != aetheryte.Value.ID && x.Path.Count > 0)
                            {
                                var index = i;
                                TaskGeneratePath.EnqueueValidate(i, x, aetheryte.Value);
                            }
                        }
                        P.TaskManager.Enqueue(() => P.NotificationMasterApi.DisplayTrayNotification("路线计算完成"));
                    }
                }
                if(ImGui.Button($"选择 {LastPlot + 1} 号地皮"))
                {
                    doCurPlot = true;
                }
            }
            List<ImGuiEx.EzTableEntry> entries = [];
            for(var i = 0; i < plots.Count; i++)
            {
                var index = i;
                var plot = plots[i];
                entries.Add(
                    new("编号", () => ImGuiEx.Text($"{index + 1}")),
                    new("入口", () => ImGuiEx.Text($"{plot.Front}")),
                    new("简易以太之光", () => ImGuiEx.Text($"{Svc.Data.GetExcelSheet<HousingAethernet>().GetRowOrDefault(plot.AethernetID)?.PlaceName.ValueNullable?.Name ?? plot.AethernetID.ToString()}")),
                    new("编辑", () =>
                    {
                        if(ImGui.Button($"编辑 {index + 1} 号"))
                        {
                            CurrentPath = plots[index].Path;
                        }
                    }),
                    new("操作", () =>
                    {
                        if(ImGui.Button($"设置 {index + 1} 号") || (doCurPlot && index == LastPlot))
                        {
                            LastPlot = -1;
                            doCurPlot = false;
                            Chat.ExecuteCommand("/clearlog");
                            DuoLog.Information($"地皮：{index + 1}");
                            plot.Front = Player.Object.Position;
                            var candidates = Svc.Objects.Where(x => x.DataId.EqualsAny(Utils.AethernetShards) && Vector3.Distance(plot.Front, x.Position) < 100f && S.Data.ResidentialAethernet.GetFromIGameObject(x) != null);
                            Task.Run(() =>
                            {
                                var currentDistance = float.MaxValue;
                                var currentAetheryte = -1;
                                foreach(var x in candidates)
                                {
                                    DuoLog.Information($"候选点：{S.Data.ResidentialAethernet.GetFromIGameObject(x).Value.Name}");
                                    var path = S.Ipc.NavmeshIPC.Pathfind(plot.Front, x.Position, false);
                                    path.Wait();
                                    if(path.IsCompletedSuccessfully && path.Result != null && path.Result.Count > 0)
                                    {
                                        var distance = Utils.CalculatePathDistance([.. path.Result]);
                                        DuoLog.Information($"距离：{distance}，是否更近：{distance < currentDistance}");
                                        if(distance < currentDistance)
                                        {
                                            currentDistance = distance;
                                            currentAetheryte = (int)S.Data.ResidentialAethernet.GetFromIGameObject(x).Value.ID;
                                        }
                                    }
                                    else
                                    {
                                        DuoLog.Information($"距离计算失败");
                                    }
                                }
                                Svc.Framework.RunOnFrameworkThread(() =>
                                {
                                    plot.AethernetID = (uint)currentAetheryte;
                                    Utils.SaveGeneratedHousingData();
                                });
                            });
                        }
                    }),
                    new("路线", () =>
                    {
                        ImGuiEx.Text($"路径点：{plot.Path.Count}，距离：{Utils.CalculatePathDistance([Player.Object.Position, .. plot.Path])}");
                        if(ImGui.IsItemHovered())
                        {
                            S.Ipc.SplatoonManager.RenderPath(plot.Path);
                        }
                    })
                    );
            }
            if(ImGui.BeginChild("Table"))
            {
                ImGuiEx.EzTable(entries);
            }
            ImGui.EndChild();
        }
        else
        {
            if(ImGui.Button($"为 {ExcelTerritoryHelper.GetName(P.Territory)} 创建数据"))
            {
                data[P.Territory] = [];
            }
        }
    }

    private static void Reader()
    {
        {
            if(TryGetAddonByName<AtkUnitBase>("LobbyDKTWorldList", out var addon) && IsAddonReady(addon))
            {
                var r = new ReaderLobbyDKTWorldList(addon);
                ImGuiEx.Text($"来源：{r.Source}");
                ImGuiEx.Text($"目的地：{r.Destination}");
                foreach(var dc in r.Regions)
                {
                    ImGuiEx.Text($"  {dc.RegionTitle}");
                    foreach(var world in dc.DataCenters)
                    {
                        ImGuiEx.Text($"    {world.Id}/{world.Name}");
                    }
                }
            }
        }
        {
            if(TryGetAddonByName<AtkUnitBase>("TelepotTown", out var addon) && IsAddonReady(addon))
            {
                var reader = new ReaderTelepotTown(addon);
                for(var i = 0; i < reader.DestinationData.Count; i++)
                {
                    var data = reader.DestinationData[i];
                    var name = reader.DestinationName[i];
                    ImGuiEx.Text($"{data.Type}|{data.State}|{data.CallbackData}|{data.IconID}|{name.Name}");
                }
            }
        }
    }

    private static int index = 0;
    private static string str = "";
    private static string str2 = "";
    private static string str3 = "";
    private static string World = "";
    private static ResidentialAetheryteKind ResiA;
    private static int Ward = 1;
    private static Vector2 uv0;
    private static Vector2 uv1;
    private static Vector2 size;
    private static string addr = "";
    private static string CharaName = "";
    private static int WorldSel;

    private static void Debug()
    {
        if(ImGui.CollapsingHeader("宇宙探索"))
        {
            ref var sel = ref Ref<CosmicPlanet>.Get("cosmic");
            ImGuiEx.EnumCombo("探索目的地", ref sel, TaskTravelToPlanet.Names);
            if(ImGui.Button("选择"))
            {
                TaskTravelToPlanet.SelectPlanet(sel);
            }
        }
        if(ImGui.CollapsingHeader("房屋传送"))
        {
            if(TryGetAddonByName<AtkUnitBase>("TeleportHousingFriend", out var addon) && addon->IsReady())
            {
                if(ImGui.Button("部队房屋")) Callback.Fire(addon, true, 0);
                if(ImGui.Button("个人房屋")) Callback.Fire(addon, true, 1);
                if(ImGui.Button("公寓")) Callback.Fire(addon, true, 2);
            }
            if(Svc.Targets.Target is IPlayerCharacter pc)
            {
                if(ImGui.Button("打开房屋传送"))
                {
                    AgentFriendlist.Instance()->OpenFriendEstateTeleportation(pc.Struct()->ContentId);
                }
            }
            foreach(var x in InfoProxyFriendList.Instance()->CharDataSpan)
            {
                if(ImGui.Button($"打开 {x.NameString}@{ExcelWorldHelper.GetName(x.HomeWorld)} 的菜单"))
                {
                    AgentFriendlist.Instance()->OpenFriendEstateTeleportation(x.ContentId);
                }
                ImGui.SameLine();
                if(ImGui.Button($"将 {x.NameString}@{ExcelWorldHelper.GetName(x.HomeWorld)} 的传送加入队列"))
                {
                    TaskThroughFriendTeleport.Enqueue(x.NameString, x.ContentId, true, null);
                }
            }
        }
        if(ImGui.CollapsingHeader("7.5"))
        {
            ImGuiEx.Text($"""
                角色可用：{Player.Available}
                咏唱技能 ID：{Player.Object.CastInfo.ActionId}
                角色正忙：{IsOccupied()}
                可选为目标：{Player.Object.IsTargetable}
                战斗角色咏唱技能 ID：{Player.BattleChara->CastInfo.ActionId}
                状态 ID：{Player.Object.StatusList.Select(x => x.StatusId).Print()}
                状态管理器地址：{(nint)Player.Character->GetStatusManager():X}
                正在咏唱：{Player.Object.IsCasting()}
                正在咏唱（技能 ID 5）：{Player.Object.IsCasting(5, ActionType.Action)}
                咏唱信息地址：{(nint)Player.Character->GetCastInfo()}
                咏唱信息原始数据：{MemoryHelper.ReadRaw((nint)Player.Character->GetCastInfo(), sizeof(CastInfo)).ToHexString()}
                技能 ID：{(nint)Player.Character->GetCastInfo()->ActionId}
                技能类型：{(nint)Player.Character->GetCastInfo()->ActionType}
                """);
        }
        if(ImGui.CollapsingHeader("地址簿 IPC 测试"))
        {
            if(ImGui.CollapsingHeader("地址"))
            {
                ImGuiEx.Text($"{ECommonsIPC.Lifestream.GetAddressBookEntries()?.Print("\n")}");
            }
            if(ImGui.CollapsingHeader("按文件夹查看地址"))
            {
                foreach(var x in ECommonsIPC.Lifestream.GetAddressBookEntriesWithFolders())
                {
                    ImGuiEx.Text($"{x.Key}");
                    ImGui.Indent();
                    foreach(var e in x.Value)
                    {
                        ImGuiEx.Text($"{e}");
                    }
                    ImGui.Unindent();
                }
            }
        }
        if(ImGui.CollapsingHeader("服务器测试"))
        {
            try
            {
                if(Player.Available)
                {
                    ImGuiEx.TextCopy($"大区 ID：{Player.Object.CurrentWorld.Value.DataCenter.RowId}");
                    ImGuiEx.TextCopy($"服务器 ID：{Svc.Data.GetExcelSheet<World>().Where(x => x.DataCenter.RowId == Player.Object.CurrentWorld.Value.DataCenter.RowId).Select(x => x.RowId).Print()}");
                    foreach(var x in Svc.Data.GetExcelSheet<World>())
                    {
                        if(x.DataCenter.RowId == Player.Object.CurrentWorld.Value.DataCenter.RowId)
                        {
                            ImGuiEx.Text($"{x.RowId} : {x.Name}");
                        }
                    }
                }
                ImGuiEx.Text($"公开服务器");
                ImGuiEx.Text(Lumina.Excel.Sheets.World.Values.Where(x => x.IsPublic()).Select(x => $"{x.RowId} {x.Name} {x.Region} {x.UserType}").Print("\n"));
            }
            catch(Exception e)
            {
                ImGuiEx.TextWrapped(e.ToStringFull());
            }
        }
        if(ImGui.CollapsingHeader("图像测试"))
        {
            if(ThreadLoadImageHandler.TryGetTextureWrap("https://github.com/FFXIV-CombatReborn/RotationSolverReborn/blob/main/Images/Logo.png?raw=true", out var tex))
            {
                ImGui.Image(tex.Handle, new(-1));
            }
        }
        if(ImGui.CollapsingHeader("IPC 测试：从角色选择界面发起传送"))
        {
            ref var name = ref Ref<string>.Get("name");
            ref var world = ref Ref<string>.Get("world");
            ref var dest = ref Ref<string>.Get("dest");
            ref var nologin = ref Ref<bool>.Get("nologin");
            ImGui.InputText("角色名", ref name, 100);
            ImGui.InputText("角色所在服务器", ref world, 100);
            ImGui.InputText("目的地", ref dest, 100);
            ImGui.Checkbox("传送后停留在角色选择界面", ref nologin);
            ImGuiEx.Text($"能否从角色列表发起传送：{S.Ipc.IPCProvider.CanInitiateTravelFromCharaSelectList()}");
            ImGuiEx.Text($"能否自动登录：{S.Ipc.IPCProvider.CanAutoLogin()}");
            if(ImGui.Button("连接并打开角色选择界面")) DuoLog.Information($"{S.Ipc.IPCProvider.ConnectAndOpenCharaSelect(name, world)}");
            if(ImGui.Button("从角色选择界面发起传送")) DuoLog.Information($"{S.Ipc.IPCProvider.InitiateTravelFromCharaSelectScreen(name, world, dest, nologin)}");
            if(ImGui.Button("连接并传送")) DuoLog.Information($"{S.Ipc.IPCProvider.ConnectAndTravel(name, world, dest, nologin)}");
            if(ImGui.Button("连接并登录")) DuoLog.Information($"{S.Ipc.IPCProvider.ConnectAndLogin(name, world)}");
            if(ImGui.Button("从角色选择界面登录")) DuoLog.Information($"{S.Ipc.IPCProvider.InitiateLoginFromCharaSelectScreen(name, world)}");
        }
        if(ImGui.CollapsingHeader("接近条件"))
        {
            ImGuiEx.Text($"满足接近条件：{Utils.ApproachConditionIsMet()}");
            ImGuiEx.Text($"是否为以太之光：{P.ActiveAetheryte?.IsAetheryte}");
            ImGuiEx.Text($"可到达的以太之光：{Utils.GetReachableAetheryte(x => x.IsAetheryte())}");
        }
        if(ImGui.CollapsingHeader("以太之光缓存（本地与英文）"))
        {
            foreach(var x in S.Data.DataStore.Aetherytes)
            {
                ImGuiEx.Text($"{x.Key.Name} ({Svc.Data.GetExcelSheet<Aetheryte>(ClientLanguage.English).GetRowOrDefault(x.Key.ID).Value.AethernetName.Value.Name.GetText()})");
                ImGui.Indent();
                ImGuiEx.Text($"{x.Value.Select(s => $"{s.Name} ({Svc.Data.GetExcelSheet<Aetheryte>(ClientLanguage.English).GetRowOrDefault(s.ID).Value.AethernetName.Value.Name.GetText()})").Print("\n")}");
                ImGui.Unindent();
            }
        }
        if(ImGui.CollapsingHeader("地图坐标调试"))
        {
            if(TryGetAddonByName<AddonAreaMap>("AreaMap", out var addon))
            {
                ImGuiEx.Text($"{addon->HoveredCoords}（按 Ctrl 复制）");
                if(ImGuiEx.Ctrl && EzThrottler.Throttle("Copy") && !CSFramework.Instance()->WindowInactive)
                {
                    Copy($", new({addon->HoveredCoords.X}f, {addon->HoveredCoords.Y}f)");
                }
            }
        }
        if(ImGui.CollapsingHeader("传送 IPC 调试"))
        {
            ref var id = ref Ref<int>.Get("aetheryteId");
            ImGui.InputInt("传送点 ID", ref id);
            if(ImGui.Button("按 ID 使用都市传送网")) DuoLog.Information($"{S.Ipc.IPCProvider.AethernetTeleportById((uint)id)}");
            if(ImGui.Button("按 ID 传送到简易以太之光")) DuoLog.Information($"{S.Ipc.IPCProvider.HousingAethernetTeleportById((uint)id)}");
            if(ImGui.Button("按地名 ID 使用都市传送网")) DuoLog.Information($"{S.Ipc.IPCProvider.AethernetTeleportByPlaceNameId((uint)id)}");
            if(ImGui.Button("传送到天穹街")) DuoLog.Information($"{S.Ipc.IPCProvider.AethernetTeleportToFirmament()}");
            if(ImGui.Button("读取当前以太之光")) DuoLog.Information($"{S.Ipc.IPCProvider.GetActiveAetheryte()}");
            if(ImGui.Button("读取当前简易以太之光")) DuoLog.Information($"{S.Ipc.IPCProvider.GetActiveResidentialAetheryte()}");
        }
        ImGuiEx.Text($"当前以太之光：{P.ActiveAetheryte}");
        if(ImGui.CollapsingHeader("聊天"))
        {
            if(ImGui.Button("发送回显消息")) Chat.ExecuteCommand($"/e 测试消息 {Random.Shared.Next()}");
            if(ImGui.Button("发送到当前频道")) Chat.SendMessage($"测试编号：{Random.Shared.Next()}");
            if(ImGui.Button("使用冲刺")) Chat.ExecuteAction(3);
            if(ImGui.Button("跳跃")) Chat.ExecuteGeneralAction(2);
            try
            {
                if(ImGui.Button("测试无效字符串")) Chat.ExecuteCommand("/e \u000012345");
            }
            catch(Exception e)
            {
                e.Log();
            }
        }
        ImGui.Text(Utils.ParseSheetPattern("<Addon:10:Text>", false));
        ImGui.Text(Utils.ParseSheetPattern("<Addon:10:RowId>", false));
        if(ImGui.CollapsingHeader("剧情辅助器"))
        {
            if(TryGetAddonMaster<AddonMaster.DawnStory>(out var m) && m.IsAddonReady)
            {
                ImGuiEx.Text($"条目数：{m.Reader.EntryCount}");
                foreach(var x in m.Entries)
                {
                    ImGuiEx.Text($"{x.Name} / {x.ReaderEntryName.Level} / {x.ReaderEntry.Callback} / {x.Index}");
                    if(ImGuiEx.HoveredAndClicked() && x.Status != 2)
                    {
                        x.Select();
                    }
                }
            }
        }
        if(ImGui.CollapsingHeader("超域传送服务器列表"))
        {
            if(TryGetAddonByName<AtkUnitBase>("LobbyDKTWorldList", out var addon) && IsAddonReady(addon))
            {
                var r = new ReaderLobbyDKTWorldList(addon);
                ImGuiEx.Text($"""
                    来源：{r.Source}
                    目的地：{r.Destination}
                    已选大区：{r.SelectedDataCenter}
                    """);
                ImGuiEx.Text($"区域");
                ImGui.Indent();
                foreach(var region in r.Regions)
                {
                    ImGuiEx.Text($"""
                        {region.RegionTitle}
                        """);
                    ImGuiEx.Text("大区");
                    foreach(var dc in region.DataCenters)
                    {
                        ImGui.Indent();
                        ImGuiEx.Text($"""
                            {dc.Name}
                            """);
                        ImGui.Unindent();
                    }
                }
                ImGui.Separator();
                ImGuiEx.Text($"服务器数：{r.GetNumWorlds()}");
                ImGui.Indent();
                foreach(var x in r.Worlds)
                {
                    ImGuiEx.Text($"{x.WorldName}，可用：{x.IsAvailable}");
                }
                ImGui.Unindent();
                ImGui.Unindent();
            }
        }
        if(ImGui.CollapsingHeader("右键菜单"))
        {
            if(TryGetAddonMaster<AddonMaster.ContextMenu>(out var m))
            {
                foreach(var e in m.Entries)
                {
                    ImGuiEx.Text($"{e.Text} / {e.Enabled}");
                }
            }
        }
        if(ImGui.CollapsingHeader("角色选择"))
        {
            if(TryGetAddonMaster<AddonMaster._CharaSelectListMenu>(out var m))
            {
                foreach(var x in m.Characters)
                {
                    ImGuiEx.Text($"{x.Name}/{x.CurrentWorld}/{x.HomeWorld}/{x.IsSelected}");
                }
            }
        }
        if(ImGui.CollapsingHeader("自定义传送网"))
        {
            if(ImGui.Button("复制当前目标") && Svc.Targets.Target != null)
            {
                var pname = TerritoryInfo.Instance()->AreaPlaceNameId;
                var pname2 = TerritoryInfo.Instance()->SubAreaPlaceNameId;
                var placeNames = PlaceName.Values.Where(x => x.Name.GetText() == PlaceName.GetRef(pname).ValueNullable?.Name.GetText());
                var placeNames2 = PlaceName.Values.Where(x => x.Name.GetText() == PlaceName.GetRef(pname2).ValueNullable?.Name.GetText());
                Copy($"""
                    new(new({Svc.Targets.Target.Position.X:F1}f, {Svc.Targets.Target.Position.Z:F1}f), {P.Territory}, GetPlaceName({pname}), Base), //{Svc.Data.GetExcelSheet<PlaceName>().GetRowOrDefault(pname)?.Name.GetText()} ({placeNames.Select(x => x.RowId).Print()}), {Svc.Data.GetExcelSheet<PlaceName>().GetRowOrDefault(pname2)?.Name.GetText()} ({placeNames2.Select(x => x.RowId).Print()}), 
                    """);
            }
            ImGuiEx.Text($"当前传送点：{S.Data.CustomAethernet.ActiveAetheryte}");
            ImGuiEx.Text($"有效传送点：{Utils.GetValidAetheryte()}");
            if(Utils.GetValidAetheryte() != null) ImGuiEx.Text($"从游戏对象读取传送点：{S.Data.CustomAethernet.GetFromIGameObject(Utils.GetValidAetheryte())}");
        }
        if(ImGui.Button("读取文件列表")) Utils.ReadClipboardFiles();
        if(ImGui.Button("打开自己的招募信息"))
        {
            S.Memory.OpenPartyFinderInfoDetour(AgentModule.Instance()->GetAgentByInternalId(AgentId.LookingForGroup), Player.CID);
        }
        if(ImGui.CollapsingHeader("登录大厅（Lobby2）"))
        {
            if(TryGetAddonMaster<AddonMaster._CharaSelectListMenu>(out var m))
            {
                foreach(var x in m.Characters)
                {
                    ImGuiEx.Text($"{x.Name} 位于 {ExcelWorldHelper.GetName(x.Entry->CurrentWorldId)} / {x.IsVisitingAnotherDC} / {x.Entry->LoginFlags}");
                }
            }
        }
        if(ImGui.CollapsingHeader("沿弧线移动"))
        {
            ImGuiEx.Text($"{MathHelper.IsPointPerpendicularToLineSegment(Player.Position.ToVector2(), new(-135f, -85f), new(-125.000f, -80f))}");
            ImGuiEx.Text($"{MathHelper.FindClosestPointOnLine(Player.Position.ToVector2(), new(-135f, -85f), new(-125.000f, -80f))}");
            ImGuiEx.Text($"{Vector2.Distance(Player.Position.ToVector2(), MathHelper.FindClosestPointOnLine(Player.Position.ToVector2(), new(-135f, -85f), new(-125.000f, -80f)))}");
            ref var target = ref Ref<Vector3>.Get();
            ref var exit = ref Ref<Vector3>.Get("exit");
            ref var list = ref Ref<List<Vector3>>.Get();
            ref var listList = ref Ref<List<List<Vector3>>>.Get();
            ref var prec = ref Ref<float>.Get("precision");
            ref var tol = ref Ref<int>.Get("tlr");
            ref var lim1 = ref Ref<float>.Get("lim1");
            ref var lim2 = ref Ref<float>.Get("lim2");
            ref var auto = ref Ref<bool>.Get("autocalc");
            if(ImGui.Button("导入"))
            {
                try
                {
                    var des = JsonConvert.DeserializeObject<CustomAliasCommand>(Paste());
                    target = des.CenterPoint.ToVector3();
                    exit = des.CircularExitPoint;
                    prec = des.Precision;
                    tol = des.Tolerance;
                    lim1 = des.Clamp?.Min ?? 0;
                    lim2 = des.Clamp?.Max ?? 0;
                }
                catch(Exception e)
                {
                    e.LogDuo();
                }
            }
            if(ImGui.Button("设置目标点")) target = Svc.Targets.Target?.Position ?? default;
            ImGui.SameLine();
            ImGuiEx.Text($"{target}");
            if(ImGui.Button("设置出口点")) exit = Player.Position;
            ImGui.SameLine();
            ImGuiEx.Text($"{exit}");
            ImGui.InputFloat("精度", ref prec);
            ImGui.InputInt("容差", ref tol);
            ImGui.InputFloat("下限", ref lim1);
            ImGui.InputFloat("上限", ref lim2);
            if(ImGui.Button("计算") || (auto && EzThrottler.Throttle("AutoRec", 100)))
            {
                (float, float)? lmt = lim2 > lim1 ? (lim1, lim2) : null;
                list = MathHelper.CalculateCircularMovement(target, Player.Position, exit, out listList, prec, tol, lmt);
            }
            ImGui.SameLine();
            ImGui.Checkbox("自动计算", ref auto);
            if(list != null)
            {
                ImGuiEx.Text($"列表：{list.Print()}");
                S.Ipc.SplatoonManager.RenderPath(list, false, true);
            }
            if(listList != null)
            {
                foreach(var x in listList)
                {
                    ImGuiEx.Text($"候选点：{x.Print()}");
                    if(ImGui.IsItemHovered())
                    {
                        S.Ipc.SplatoonManager.RenderPath(x, false, true);
                    }
                }
            }
        }
        if(ImGui.CollapsingHeader("角色选择菜单"))
        {
            var list = RaptureAtkUnitManager.Instance()->FocusedUnitsList;
            foreach(var x in list.Entries)
            {
                if(x.Value == null) continue;
                ImGuiEx.Text($"{x.Value->NameString}");
            }
            { if(TryGetAddonMaster<AddonMaster._CharaSelectListMenu>(out var m)) ImGuiEx.Text($"已选角色：{m.Characters.FirstOrDefault(x => x.IsSelected)?.Name}"); }
        }
        ImGui.Checkbox("禁用房屋路线数据", ref P.DisableHousePathData);
        if(ImGui.CollapsingHeader("界面标记（HUD）"))
        {
            var hud = AgentHUD.Instance();
            for(var i = 0; i < hud->MapMarkers.Count; i++)
            {
                var marker = hud->MapMarkers[i];
                var pos = new Vector3(marker.Position.X, marker.Position.Y, marker.Position.Z);
                ImGuiEx.Text($"标记 {marker.IconId}，位置：{pos:F1}，距离：{Vector3.Distance(Player.Position, pos):f1}");
                if(ThreadLoadImageHandler.TryGetIconTextureWrap(marker.IconId, false, out var w))
                {
                    ImGui.SameLine();
                    ImGui.Image(w.Handle, new(30f));
                }
            }
        }
        var data = Svc.Data.GetExcelSheet<Addon>().GetRow(195);
        var text = data.Text.GetText();
        if(ImGui.Button("Lumina 文本"))
        {
            /*foreach(var x in data.Text.Payloads)
            {
                PluginLog.Information($"Payload {x.PayloadType}, text: {x.ToString()}");
            }*/
        }
        if(ImGui.Button("Dalamud 文本"))
        {
            foreach(var x in data.Text.ToDalamudString().Payloads)
            {
                PluginLog.Information($"Payload {x.Type}, text: {x.ToString()}");
            }
        }
        if(ImGui.Button("是非确认窗口"))
        {
            if(TryGetAddonByName<AddonSelectYesno>("SelectYesno", out var addon))
            {
                foreach(var x in addon->PromptText->NodeText.Read().Payloads)
                {
                    PluginLog.Information($"Payload {x.Type}, text: {x.ToString()}");
                }
            }
        }
        ImGui.InputText("##copyaddon", ref text, 300);
        if(ImGui.CollapsingHeader("其他"))
        {
            if(ImGui.Button("切换"))
            {
                bool Do()
                {
                    if(TryGetAddonByName<AddonRepair>("Repair", out var addon) && addon->AtkUnitBase.IsVisible)
                    {
                        var fwdBtn = addon->AtkUnitBase.GetNodeById(14)->GetAsAtkComponentButton();
                        fwdBtn->ClickAddonButton((AtkComponentBase*)addon, 2, EventType.CHANGE);

                        return true;

                    }
                    return false;
                }
                for(var i = 0; i < 10000; i++)
                {
                    P.TaskManager.Enqueue(Do);
                }
            }
        }
        if(ImGui.CollapsingHeader("副本区"))
        {
            ImGuiEx.Text($"""
                副本区上限：{*S.Memory.MaxInstances}
                已初始化及上限：{S.InstanceHandler.InstancesInitizliaed(out var maxInstances)} {maxInstances}
                当前副本区：{S.InstanceHandler.GetInstance()}
                显示条件：{S.Gui.Overlay.DrawConditions()}
                """);
            if(ImGui.Button("重置副本区数据")) C.PublicInstances.Clear();
            if(ImGui.Button("重置游戏版本")) C.GameVersion = "";
        }
        ImGuiEx.Text($"角色可操作：{Player.Interactable}");
        ImGuiEx.Text($"正在移动：{AgentMap.Instance()->IsPlayerMoving}");
        ImGuiEx.Text($"角色正忙：{IsOccupied()}");
        ImGuiEx.Text($"正在咏唱：{Player.Object?.IsCasting}");
        if(ImGui.CollapsingHeader("数据测试"))
        {
            foreach(var x in S.Data.DataStore.Aetherytes)
            {
                ImGuiEx.Text($"""
                    主传送点
                        名称：{x.Key.Name}
                        ID：{x.Key.ID}
                        坐标：{x.Key.Position}
                        组别：{x.Key.Group}
                        地图：{ExcelTerritoryHelper.GetName(x.Key.TerritoryType, true)}
                    关联传送点
                        数量：{x.Value.Count}
                    """);
                foreach(var z in x.Value)
                {
                    ImGui.Indent();
                    ImGuiEx.Text($"""
                        名称：{z.Name}
                        ID：{z.ID}
                        坐标：{z.Position}
                        组别：{z.Group}
                        地图：{ExcelTerritoryHelper.GetName(z.TerritoryType, true)}
                        """);
                    ImGui.Unindent();
                }
            }
        }
        if(ImGui.CollapsingHeader("登录大厅测试"))
        {
            ImGui.InputText("角色名", ref CharaName, 100);
            WorldSelector.Instance.Draw(ref WorldSel);
            if(ImGui.Button("选择"))
            {
                DCChange.SelectCharacter(CharaName, (uint)WorldSel);
            }
            if(ImGui.Button("打开右键菜单"))
            {
                DCChange.OpenContextMenuForChara(CharaName, (uint)WorldSel, (uint)WorldSel);
            }
            var agent = AgentLobby.Instance();
            ImGuiEx.Text($"已启用：{agent->IsAgentActive()}");
            for(var i = 0; i < agent->LobbyData.CharaSelectEntries.Count; i++)
            {
                var c = agent->LobbyData.CharaSelectEntries[i].Value;
                ImGuiEx.Text($"已锁定：{agent->TemporaryLocked}");
                ImGuiEx.Text($"{i}: {c->Name.Read()}/{c->HomeWorldName.Read()}");
            }
        }
        if(ImGui.CollapsingHeader("游戏窗口测试"))
        {
            if(TryGetAddonByName<AddonSelectString>("SelectString", out var addon))
            {
                ImGuiEx.Text($"条目数：{addon->PopupMenu.PopupMenu.EntryCount}");
                foreach(var entry in new AddonMaster.SelectString(addon).Entries)
                {
                    ImGuiEx.Text($"{entry.Text}");
                    if(ImGuiEx.HoveredAndClicked())
                    {
                        entry.Select();
                    }
                }
            }
        }
        if(ImGui.Button("刷新颜色"))
        {
            DalamudReflector.GetService("Dalamud.Plugin.Ipc.Internal.DataShare").GetFoP<System.Collections.IDictionary>("caches").Remove("ECommonsPatreonBannerRandomColor");
            ((System.Collections.IDictionary)typeof(EzSharedData).GetFieldPropertyUnion("Cache", ReflectionHelper.AllFlags).GetValue(null)).Remove("ECommonsPatreonBannerRandomColor");
        }
        if(ImGui.CollapsingHeader("渲染"))
        {

            if(ImGui.Button("保存")) Svc.Data.GetFile("ui/uld/Teleport_hr1.tex").SaveFile("d:\\file.tex");
        }
        if(ImGui.CollapsingHeader("房屋管理器"))
        {
            var h = HousingManager.Instance();
            if(h == null)
            {
                ImGuiEx.Text("无数据");
            }
            else
            {
                ImGuiEx.Text($"小区：{h->GetCurrentWard()}");
                ImGuiEx.Text($"地皮：{h->GetCurrentPlot()}");
                ImGuiEx.Text($"分区类型：{h->GetCurrentDivision()}");
            }
        }
        if(ImGui.CollapsingHeader("路线"))
        {
            if(ImGui.Button("添加")) DebugPath.Add(Player.Object.Position);
            //if (ImGui.Button("Go")) P.FollowPath.Waypoints.AddRange(Enumerable.Reverse(DebugPath));
            if(ImGui.Button("复制")) Copy($"new Vector3({Player.Object.Position.X}f, {Player.Object.Position.Y}f, {Player.Object.Position.Z}f);");
            for(var i = 0; i < DebugPath.Count; i++)
            {
                ImGuiEx.Text($"{DebugPath[i]}");
                if(ImGuiEx.HoveredAndClicked())
                {
                    DebugPath.RemoveAt(i);
                    break;
                }
            }
        }
        if(ImGui.CollapsingHeader("传送到指定小区"))
        {
            ImGui.InputText("服务器", ref World, 100);
            Utils.ResidentialAetheryteEnumSelector("住宅区", ref ResiA);
            ImGui.InputInt("小区", ref Ward);
            if(ImGui.Button("前往"))
            {
                TaskTpAndGoToWard.Enqueue(World, ResiA, Ward, 1, false, false);
            }
        }
        if(ImGui.CollapsingHeader("状态"))
        {
            ImGuiEx.Text($"以太之光可用状态：{Utils.CanUseAetheryte()}");
            ImGuiEx.Text($"当前简易以太之光：{S.Data.ResidentialAethernet.ActiveAetheryte}");
            ImGuiEx.Text($"有效以太之光：{Utils.GetValidAetheryte()}");
        }
        if(ImGui.CollapsingHeader("住宅区传送网"))
        {
            foreach(var x in S.Data.ResidentialAethernet.ZoneInfo)
            {
                if(ImGuiEx.TreeNode($"{x}"))
                {
                    foreach(var a in x.Value.Aetherytes)
                    {
                        ImGuiEx.Text($"{a.Name} / {a.Position} / {ExcelTerritoryHelper.GetName(a.TerritoryType)}");
                    }
                    ImGui.TreePop();
                }
            }
        }
        if(ImGui.CollapsingHeader("超域传送"))
        {
            if(ImGui.Button("解锁全部服务器")) UnlockAllWorlds();
            if(ImGui.Button("启用 AtkComponentTreeList_vf31Hook 钩子"))
            {
                S.Memory.AtkComponentTreeList_vf31Hook.Enable();
            }
            {
                if(TryGetAddonByName<AtkUnitBase>("LobbyDKTWorldList", out var addon) && ImGui.Button("测试事件"))
                {
                    //S.Memory.ConstructEvent(addon);
                    ImGuiEx.Text($"指针：{(nint)(addon->UldManager.NodeList[7]->GetAsAtkComponentList() + 456):X16}");
                }
            }
            if(ImGui.Button($"登出")) PluginLog.Information($"{DCChange.Logout()}");
            if(ImGui.Button($"确认登出")) PluginLog.Information($"{DCChange.SelectYesLogout()}");
            if(ImGui.Button($"启用 AddonDKTWorldCheck_ReceiveEventHook 钩子")) S.Memory.AddonDKTWorldList_ReceiveEventHook.Enable();
            if(ImGui.Button($"在标题画面点击开始")) PluginLog.Information($"{DCChange.TitleScreenClickStart()}");
            //if (ImGui.Button($"{nameof(DCChange.OpenContextMenuForChara)}")) PluginLog.Information($"{DCChange.OpenContextMenuForChara(str)}");
            ImGui.SameLine();
            ImGui.InputText($"角色名", ref str, 100);
            if(ImGui.Button($"选择超域传送")) PluginLog.Information($"{DCChange.SelectVisitAnotherDC()}");
            if(ImGui.Button($"选择目标大区")) PluginLog.Information($"{DCChange.SelectTargetDataCenter(str2)}");
            ImGui.SameLine();
            ImGui.InputText($"大区名", ref str2, 100);
            if(ImGui.Button($"选择目标服务器")) PluginLog.Information($"{DCChange.SelectTargetWorld(str3, null)}");
            ImGui.SameLine();
            ImGui.InputText($"服务器名", ref str3, 100);
            if(ImGui.Button($"确认超域传送")) PluginLog.Information($"{DCChange.ConfirmDcVisit()}");
            if(ImGui.Button($"确认超域传送（第二步）")) PluginLog.Information($"{DCChange.ConfirmDcVisit2(default, default, default, default, default)}");
            if(ImGui.Button($"点击确定")) PluginLog.Information($"{DCChange.SelectOk()}");
            if(ImGui.Button($"确认传送意图")) PluginLog.Information($"{DCChange.ConfirmDcVisitIntention()}");
            if(ImGui.Button($"确认登录")) PluginLog.Information($"{DCChange.SelectYesLogin()}");
            ImGui.InputInt("索引", ref index);
            if(ImGui.Button("打开右键菜单"))
            {
                if(TryGetAddonByName<AtkUnitBase>("_CharaSelectListMenu", out var addon) && IsAddonReady(addon))
                {
                    Callback.Fire(addon, false, (int)17, (int)1, (int)index);
                }
            }
            ImGuiEx.TextWrapped($"角色列表：{Utils.GetCharacterNames().Print()}");
        }
        if(ImGui.CollapsingHeader("节流"))
        {
            EzThrottler.ImGuiPrintDebugInfo();
            FrameThrottler.ImGuiPrintDebugInfo();
        }
        if(Svc.Targets.Target != null && Player.Available)
        {
            ImGuiEx.Text($"高度差：{Svc.Targets.Target.Position.Y - Player.Object.Position.Y}");
            ImGuiEx.Text($"三维距离：{Vector3.Distance(Svc.Targets.Target.Position, Player.Object.Position)}");
        }
    }

    private static void UnlockAllWorlds()
    {
        if(TryGetAddonByName<AtkUnitBase>("LobbyDKTWorldList", out var addon) && IsAddonReady(addon))
        {
            var list = addon->UldManager.NodeList[6]->GetAsAtkComponentNode();
            for(var i = 3; i < 3 + 8; i++)
            {
                addon->AtkValues[160 + (i - 3) * 8].Int = 0;
                var t = list->Component->UldManager.NodeList[i]->GetAsAtkComponentNode()->Component->UldManager.NodeList[8]->GetAsAtkTextNode();
                if(t->Alpha_2 != 255)
                {
                    t->Alpha_2 = 255;
                }
            }
        }
    }

    private static void Editor()
    {
        var bsize = ImGuiHelpers.GetButtonSize("A") with { X = 280 };
        if(ImGui.Button("保存"))
        {
            ImGui.SetClipboardText(JsonConvert.SerializeObject(S.Data.DataStore.StaticData));
            S.Data.DataStore.StaticData.SaveConfiguration(Path.Combine(Svc.PluginInterface.AssemblyLocation.DirectoryName, S.Data.DataStore.FileName));
        }
        foreach(var x in S.Data.DataStore.Aetherytes)
        {
            ImGui.Separator();
            if(ImGui.Button($"{x.Key.Name}", bsize))
            {
                DebugAetheryte = x.Key;
            }
            {
                {
                    ImGui.SameLine();
                    if(!S.Data.DataStore.StaticData.SortOrder.ContainsKey(x.Key.ID)) S.Data.DataStore.StaticData.SortOrder[x.Key.ID] = 0;
                    var d = (int)S.Data.DataStore.StaticData.SortOrder[x.Key.ID];
                    ImGui.SetNextItemWidth(100f.Scale());
                    if(ImGui.InputInt($"##{x.Key.Name}{x.Key.ID}sort", ref d))
                    {
                        S.Data.DataStore.StaticData.SortOrder[x.Key.ID] = (uint)d;
                    }
                }
                if(ImGui.GetIO().KeyCtrl)
                {
                    ImGui.SameLine();
                    ImGuiEx.Text($"{x.Key.Position}");
                }
                if(Svc.Targets.Target != null)
                {
                    ImGui.SameLine();
                    if(ImGui.Button("设为目标位置##" + x.Key.ID))
                    {
                        S.Data.DataStore.StaticData.CustomPositions[x.Key.ID] = Svc.Targets.Target.Position;
                        DuoLog.Information($"已将目标位置 {Svc.Targets.Target.Position} 写入 {x.Key.ID}");
                    }
                }
            }
            foreach(var l in x.Value)
            {
                if(ImGui.Button($"    {l.Name}", bsize)) DebugAetheryte = l;
                {
                    {
                        ImGui.SameLine();
                        if(!S.Data.DataStore.StaticData.SortOrder.ContainsKey(l.ID)) S.Data.DataStore.StaticData.SortOrder[l.ID] = 0;
                        var d = (int)S.Data.DataStore.StaticData.SortOrder[l.ID];
                        ImGui.SetNextItemWidth(100f.Scale());
                        if(ImGui.InputInt($"##{l.Name}{l.ID}sort", ref d))
                        {
                            S.Data.DataStore.StaticData.SortOrder[l.ID] = (uint)d;
                        }
                    }
                    if(ImGui.GetIO().KeyCtrl)
                    {
                        ImGui.SameLine();
                        ImGuiEx.Text($"{l.Position}");
                    }
                    if(Svc.Targets.Target != null)
                    {
                        ImGui.SameLine();
                        if(ImGui.Button("设为目标位置##" + l.ID))
                        {
                            S.Data.DataStore.StaticData.CustomPositions[l.ID] = Svc.Targets.Target.Position;
                            DuoLog.Information($"已将目标位置 {Svc.Targets.Target.Position} 写入 {l.ID}");
                        }
                    }
                }
            }
        }
        ImGuiEx.Text(Utils.GetAvailableAethernetDestinations().Join("\n"));
        if(ImGui.Button($"清除选中项")) DebugAetheryte = null;
    }
}

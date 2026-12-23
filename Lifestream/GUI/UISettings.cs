using BadgeOverlay;
using ECommons.Configuration;
using ECommons.ExcelServices;
using ECommons.GameHelpers;
using FFXIVClientStructs.FFXIV.Client.UI;
using Lifestream.Data;
using Lifestream.Enums;
using Lifestream.Tasks.Shortcuts;
using Lumina.Excel.Sheets;
using NightmareUI;
using NightmareUI.Censoring;
using NightmareUI.PrimaryUI;
using System.Globalization;
using System.Threading;
using TerraFX.Interop.Windows;
using static System.Runtime.InteropServices.JavaScript.JSType;
using Action = System.Action;

namespace Lifestream.GUI;

internal static unsafe class UISettings
{
    private static readonly Dictionary<BasePositionHorizontal, string> HorizontalPositions = new()
    {
        [BasePositionHorizontal.Middle] = "居中",
        [BasePositionHorizontal.Left] = "左侧",
        [BasePositionHorizontal.Right] = "右侧",
    };

    private static readonly Dictionary<BasePositionVertical, string> VerticalPositions = new()
    {
        [BasePositionVertical.Middle] = "居中",
        [BasePositionVertical.Top] = "顶部",
        [BasePositionVertical.Bottom] = "底部",
    };

    private static readonly Dictionary<LiCommandBehavior, string> LiCommandNames = new()
    {
        [LiCommandBehavior.Return_to_Home_World] = "返回原始服务器",
        [LiCommandBehavior.Open_World_Change_Menu] = "打开服务器选择窗口",
        [LiCommandBehavior.Open_Configuration] = "打开插件设置",
        [LiCommandBehavior.Do_Nothing] = "不执行操作",
    };

    private static readonly Dictionary<OtherDCShowMode, string> OtherDcModes = new()
    {
        [OtherDCShowMode.Show] = "显示",
        [OtherDCShowMode.Shown_on_Shift] = "按住 Shift 时显示",
        [OtherDCShowMode.Hide] = "隐藏",
    };

    private static readonly Dictionary<TriggerMode, string> TriggerModes = new()
    {
        [TriggerMode.Hover] = "悬停",
        [TriggerMode.Click] = "点击",
    };

    private static readonly Dictionary<BadgeDock, string> DockPositions = new()
    {
        [BadgeDock.Left] = "左侧",
        [BadgeDock.Right] = "右侧",
        [BadgeDock.Top] = "顶部",
        [BadgeDock.Bottom] = "底部",
    };

    private static readonly Dictionary<PopoutAlignment, string> PopoutAlignments = new()
    {
        [PopoutAlignment.Start] = "起点",
        [PopoutAlignment.Center] = "居中",
        [PopoutAlignment.End] = "末端",
    };

    private static readonly Dictionary<BadgeSizing, string> SizingModes = new()
    {
        [BadgeSizing.FitText] = "适应文字",
        [BadgeSizing.Uniform] = "统一长度",
    };

    private static readonly Dictionary<BadgeAnchor, string> AnchorPositions = new()
    {
        [BadgeAnchor.Start] = "起点",
        [BadgeAnchor.Center] = "居中",
        [BadgeAnchor.End] = "末端",
    };

    private static readonly Dictionary<VerticalTextRotation, string> RotationModes = new()
    {
        [VerticalTextRotation.Degrees90] = "顺时针 90°",
        [VerticalTextRotation.Degrees270] = "逆时针 90°",
    };

    private static readonly Dictionary<TaskPropertyShortcut.PropertyType, string> PropertyNames = new()
    {
        [TaskPropertyShortcut.PropertyType.Auto] = "自动选择",
        [TaskPropertyShortcut.PropertyType.Home] = "个人房屋",
        [TaskPropertyShortcut.PropertyType.FC] = "部队房屋",
        [TaskPropertyShortcut.PropertyType.Apartment] = "公寓",
        [TaskPropertyShortcut.PropertyType.Inn] = "旅馆",
        [TaskPropertyShortcut.PropertyType.Shared_Estate] = "共享房屋",
    };

    private static string AddNew = "";
    internal static void Draw()
    {
        NuiTools.ButtonTabs([
            [new("常规", () => Wrapper(DrawGeneral)),
            new("徽标悬浮窗", () => Wrapper(DrawOverlay)),
            new("旧版悬浮窗", () => Wrapper(DrawLegacyOverlay)),
            ], 
            [new("高级", () => Wrapper(DrawExpert)),
            new("服务账号", () => Wrapper(UIServiceAccount.Draw)),
            new("跨界限制", TabTravelBan.Draw)]]);
    }

    private static void Wrapper(Action action)
    {
        ImGui.Dummy(new(5f));
        action();
    }

    private static void DrawLegacyOverlay()
    {
        new NuiBuilder()
        .Section("悬浮窗常规设置")
        .Widget(() =>
        {
            ImGuiEx.TextWrapped(ImGuiColors.DalamudOrange, $"旧版悬浮窗已停止常规维护，后续也不会添加新功能。如果故障严重到需要重写，该悬浮窗将被移除。建议使用徽标悬浮窗。");
            ImGui.Checkbox("启用旧版悬浮窗", ref C.EnableLegacy);
            if(C.EnableLegacy)
            {
                ImGui.Indent();
                ImGui.Checkbox($"显示都市传送网菜单", ref C.ShowAethernet);
                ImGui.Checkbox($"显示跨界传送菜单", ref C.ShowWorldVisit);
                ImGui.Indent();
                ImGui.Checkbox($"仅显示当前虚拟大区的服务器", ref C.ShowWorldVisitCurrentDc);
                ImGui.Unindent();
                ImGui.Checkbox($"显示住宅区小区按钮", ref C.ShowWards);
                ImGui.Checkbox($"显示切换副本区菜单", ref C.ShowInstanceSwitcher);
                ImGui.Indent();
                ImGui.SetNextItemWidth(150f);
                ImGui.SliderInt("按钮额外高度", ref C.InstanceButtonHeight, 0, 50);
                ImGui.Unindent();
                ImGui.Checkbox($"在简易以太之光附近显示悬浮窗", ref C.ShowMiniAetheryteOverlay);

                UtilsUI.NextSection();

                ImGui.Checkbox("固定 Lifestream 悬浮窗位置", ref C.FixedPosition);
                if(C.FixedPosition)
                {
                    ImGui.Indent();
                    ImGui.SetNextItemWidth(200f.Scale());
                    ImGuiEx.EnumCombo("水平基准位置", ref C.PosHorizontal, HorizontalPositions);
                    ImGui.SetNextItemWidth(200f.Scale());
                    ImGuiEx.EnumCombo("垂直基准位置", ref C.PosVertical, VerticalPositions);
                    ImGui.SetNextItemWidth(200f.Scale());
                    ImGui.DragFloat2("偏移", ref C.Offset);

                    ImGui.Unindent();
                }

                UtilsUI.NextSection();

                ImGui.SetNextItemWidth(100f.Scale());
                fixed(int* ptr = &C.ButtonWidthArray[0])
                fixed(byte* sptr = "按钮左右内边距\0"u8)
                {
                    ImGuiNative.InputInt3(sptr, ptr, ImGuiInputTextFlags.None);
                }
                ImGui.SetNextItemWidth(100f.Scale());
                ImGui.InputInt("以太之光按钮上下内边距", ref C.ButtonHeightAetheryte);
                ImGui.SetNextItemWidth(100f.Scale());
                ImGui.InputInt("服务器按钮上下内边距", ref C.ButtonHeightWorld);
                ImGui.Unindent();


                ImGui.Checkbox("按钮文字左对齐", ref C.LeftAlignButtons);
                if(C.LeftAlignButtons)
                {
                    ImGui.SetNextItemWidth(100f);
                    ImGui.DragInt("左侧内边距（空格数）", ref C.LeftAlignPadding, 0.1f, 0, 20);
                }
            }
        })

        .Section("游戏窗口联动")
        .Checkbox($"以下游戏窗口打开时隐藏 Lifestream", () => ref C.HideAddon)
        .If(() => C.HideAddon)
        .Widget(() =>
        {
            if(ImGui.BeginTable("HideAddonTable", 2, ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.BordersOuter | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingFixedFit))
            {
                ImGui.TableSetupColumn("col1", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn("col2");

                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGuiEx.SetNextItemFullWidth();
                ImGui.InputTextWithHint("##addnew", "窗口名称，可用 /xldata ai 查询", ref AddNew, 100);
                ImGui.TableNextColumn();
                if(ImGuiEx.IconButton(FontAwesomeIcon.Plus))
                {
                    C.HideAddonList.Add(AddNew);
                    AddNew = "";
                }

                List<string> focused = [];
                try
                {
                    foreach(var x in RaptureAtkUnitManager.Instance()->FocusedUnitsList.Entries)
                    {
                        if(x.Value == null) continue;
                        focused.Add(x.Value->NameString);
                    }
                }
                catch(Exception e) { e.Log(); }

                if(focused != null)
                {
                    foreach(var name in focused)
                    {
                        if(name == null) continue;
                        if(C.HideAddonList.Contains(name)) continue;
                        ImGui.TableNextRow();
                        ImGui.TableNextColumn();
                        ImGuiEx.TextV(EColor.Green, $"当前焦点：{name}");
                        ImGui.TableNextColumn();
                        ImGui.PushID(name);
                        if(ImGuiEx.IconButton(FontAwesomeIcon.Plus))
                        {
                            C.HideAddonList.Add(name);
                        }
                        ImGui.PopID();
                    }
                }

                ImGui.TableNextRow();
                ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, 0x88888888);
                ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg1, 0x88888888);
                ImGui.TableNextColumn();
                ImGui.Dummy(new Vector2(5f));

                foreach(var s in C.HideAddonList)
                {
                    ImGui.PushID(s);
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    ImGuiEx.TextV(focused.Contains(s) ? EColor.Green : null, s);
                    ImGui.TableNextColumn();
                    if(ImGuiEx.IconButton(FontAwesomeIcon.Trash))
                    {
                        new TickScheduler(() => C.HideAddonList.Remove(s));
                    }
                    ImGui.PopID();
                }

                ImGui.EndTable();
            }
        })
        .EndIf()
        .Draw();
    }

    private static void DrawGeneral()
    {
        new NuiBuilder()
        .Section("传送设置")
        .Widget(() =>
        {
            ImGui.SetNextItemWidth(200f.Scale());
            ImGuiEx.EnumCombo($"跨界传送使用的以太之光", ref C.WorldChangeAetheryte, Lang.WorldChangeAetherytes);
            ImGuiEx.HelpMarker($"选择进行跨界传送前要前往的以太之光");
            ImGui.Checkbox($"跨界传送或超域传送后，传送到指定的都市传送网目的地", ref C.WorldVisitTPToAethernet);
            if(C.WorldVisitTPToAethernet)
            {
                ImGui.Indent();
                ImGui.SetNextItemWidth(250f.Scale());
                ImGui.InputText("都市传送网目的地（与 \"/li\" 命令中的写法相同）", ref C.WorldVisitTPTarget, 50);
                ImGui.Checkbox($"仅通过命令发起时执行后续传送", ref C.WorldVisitTPOnlyCmd);
                ImGui.Unindent();
            }
            ImGui.Checkbox($"在伊修加德基础层的以太之光菜单添加天穹街", ref C.Firmament);
            ImGui.Checkbox($"跨界传送前自动退出非跨服小队", ref C.LeavePartyBeforeWorldChange);
            ImGui.Checkbox($"在聊天栏显示传送目的地", ref C.DisplayChatTeleport);
            ImGui.Checkbox($"在弹出通知中显示传送目的地", ref C.DisplayPopupNotifications);
            ImGui.Checkbox("同大区跨界传送失败时重试", ref C.RetryWorldVisit);
            ImGui.Indent();
            ImGui.SetNextItemWidth(100f.Scale());
            ImGui.InputInt("重试间隔（秒）##2", ref C.RetryWorldVisitInterval.ValidateRange(1, 120));
            ImGui.SameLine();
            ImGuiEx.Text("最多额外等待");
            ImGui.SameLine();
            ImGui.SetNextItemWidth(100f.Scale());
            ImGui.InputInt("秒##2", ref C.RetryWorldVisitIntervalDelta.ValidateRange(0, 120));
            ImGuiEx.HelpMarker("随机延长等待时间，使重试间隔有所变化。");
            ImGui.Unindent();
            //ImGui.Checkbox("Use Return instead of Teleport when possible", ref C.UseReturn);
            //ImGuiEx.HelpMarker("This includes any IPC calls");
            ImGui.Checkbox("旅行完成后发送系统托盘通知", ref C.EnableNotifications);
            ImGuiEx.PluginAvailabilityIndicator([new("NotificationMaster")]);
        })

        .Section("快捷操作")
        .Widget(() =>
        {
            ImGui.SetNextItemWidth(200f.Scale());
            ImGuiEx.EnumCombo("\"/li\" 命令行为", ref C.LiCommandBehavior, LiCommandNames);
            ImGui.Checkbox("传送到自己的公寓后进入房间", ref C.EnterMyApartment);
            ImGui.SetNextItemWidth(150f.Scale());
            ImGuiEx.EnumCombo("传送到个人或部队房屋后执行的操作", ref C.HouseEnterMode, Lang.HouseEnterModes);
            ImGui.SetNextItemWidth(150f.Scale());
            if(ImGui.BeginCombo("首选旅馆", Utils.GetInnNameFromTerritory(C.PreferredInn), ImGuiComboFlags.HeightLarge))
            {
                foreach(var x in (uint[])[0, .. TaskPropertyShortcut.InnData.Keys])
                {
                    if(ImGui.Selectable(Utils.GetInnNameFromTerritory(x), x == C.PreferredInn)) C.PreferredInn = x;
                }
                ImGui.EndCombo();
            }
            if(Player.CID != 0)
            {
                ImGui.SetNextItemWidth(150f.Scale());
                var pref = C.PreferredSharedEstates.SafeSelect(Player.CID);
                var name = pref switch
                {
                    (0, 0, 0) => "首个可用房屋",
                    (-1, 0, 0) => "禁用",
                    _ => $"{ExcelTerritoryHelper.GetName((uint)pref.Territory)}，第 {pref.Ward} 区 {pref.Plot} 号"
                };
                if(ImGui.BeginCombo($"{Player.NameWithWorld} 的首选共享房屋", name))
                {
                    foreach(var x in Svc.AetheryteList.Where(x => x.IsSharedHouse))
                    {
                        if(ImGui.RadioButton("首个可用房屋", pref == default))
                        {
                            C.PreferredSharedEstates.Remove(Player.CID);
                        }
                        if(ImGui.RadioButton("禁用", pref == (-1, 0, 0)))
                        {
                            C.PreferredSharedEstates[Player.CID] = (-1, 0, 0);
                        }
                        if(ImGui.RadioButton($"{ExcelTerritoryHelper.GetName(x.TerritoryId)}，第 {x.Ward} 区 {x.Plot} 号", pref == ((int)x.TerritoryId, x.Ward, x.Plot)))
                        {
                            C.PreferredSharedEstates[Player.CID] = ((int)x.TerritoryId, x.Ward, x.Plot);
                        }
                    }
                    ImGui.EndCombo();
                }
            }
            ImGui.Separator();
            ImGuiEx.Text("\"/li auto\" 命令优先级");
            var prio = C.PropertyPrio;
            var custom = C.PropertyPrioOverrides.TryGetValue(Player.CID, out var value);
            if(custom)
            {
                prio = value;
            }

            if(Player.Available)
            {
                ImGuiEx.Text($"角色：{Censor.Character(Player.NameWithWorld)}");
                ImGui.Indent();
                if(ImGui.RadioButton("使用全局设置", !custom))
                {
                    C.PropertyPrioOverrides.Remove(Player.CID);
                }
                ImGui.SameLine();

                if(ImGui.RadioButton("使用角色设置", custom))
                {
                    if(!custom)
                    {
                        C.PropertyPrioOverrides[Player.CID] = [];
                    }
                }
                ImGui.Unindent();
            }
            else
            {
                ImGuiEx.TextV($"正在编辑全局设置");
            }
            ImGui.SameLine();
            if(ImGuiEx.IconButton($"\uf2ea"))
            {
                prio.Clear();
            }
            ImGuiEx.Tooltip("恢复默认顺序");

            var dragDrop = Ref<ImGuiEx.RealtimeDragDrop<AutoPropertyData>>.Get(() => new("apddd", x => PropertyNames.SafeSelect(x.Type, "未知")));
            prio.AddRange(Enum.GetValues<TaskPropertyShortcut.PropertyType>().Where(x => x != TaskPropertyShortcut.PropertyType.Auto && !prio.Any(s => s.Type == x)).Select(x => new AutoPropertyData(false, x)));
            dragDrop.Begin();
            for(var i = 0; i < prio.Count; i++)
            {
                var d = prio[i];
                ImGui.PushID($"c{i}");
                dragDrop.NextRow();
                dragDrop.DrawButtonDummy(d, prio, i);
                ImGui.SameLine();
                ImGui.Checkbox(PropertyNames.SafeSelect(d.Type, "未知"), ref d.Enabled);
                ImGui.PopID();
            }
            dragDrop.End();

            ImGui.Separator();
        })

        .Section("地图联动")
        .Widget(() =>
        {
            ImGui.Checkbox("点击地图上的城内以太之晶即可传送", ref C.UseMapTeleport);
            ImGui.Checkbox("仅在靠近同一地图内的以太之光时处理点击", ref C.DisableMapClickOtherTerritory);
        })

        .Section("命令自动补全")
        .Widget(() =>
        {
            ImGuiEx.Text($"在聊天栏输入 Lifestream 命令时显示补全建议");
            ImGui.Checkbox("启用", ref C.EnableAutoCompletion);
            ImGui.Checkbox("在固定位置显示弹窗", ref C.AutoCompletionFixedWindow);
            ImGui.Indent();
            ImGui.SetNextItemWidth(200f.Scale());
            ImGui.DragFloat2("位置", ref C.AutoCompletionWindowOffset, 1f);
            ImGuiEx.RadioButtonBool("从底部", "从顶部", ref C.AutoCompletionWindowBottom, sameLine: true, inverted: true);
            ImGuiEx.RadioButtonBool("从右侧", "从左侧", ref C.AutoCompletionWindowRight, sameLine: true, inverted: true);
            ImGui.Unindent();
        })

        .Section("超域传送")
        .Widget(() =>
        {
            if(ImGui.Checkbox($"允许超域传送", ref C.AllowDcTransfer))
            {
                S.Ipc.WotsitManager.MaybeTryInit(false);
            }
            ImGui.Checkbox($"超域传送前退出小队", ref C.LeavePartyBeforeLogout);
            ImGui.Checkbox($"不在休息区时，超域传送前先传送到中转以太之光", ref C.TeleportToGatewayBeforeLogout);
            ImGui.Checkbox($"完成超域传送后传送到中转以太之光", ref C.DCReturnToGateway);
            ImGui.Checkbox($"超域传送时允许选择备用服务器", ref C.DcvUseAlternativeWorld);
            ImGuiEx.HelpMarker("若目标服务器不可用，将尝试前往目标大区内的其他可用服务器，登录后再排入跨界传送任务。");
            ImGui.Checkbox($"目标服务器不可用时重试超域传送", ref C.EnableDvcRetry);
            ImGui.Indent();
            ImGui.SetNextItemWidth(150f.Scale());
            ImGui.InputInt("最大重试次数", ref C.MaxDcvRetries.ValidateRange(1, int.MaxValue));
            ImGui.SetNextItemWidth(150f.Scale());
            ImGui.InputInt("重试间隔（秒）", ref C.DcvRetryInterval.ValidateRange(10, 1000));
            ImGui.Unindent();
        })

        .Section("地址簿")
        .Widget(() =>
        {
            ImGui.Checkbox($"不自动移动到住宅地皮", ref C.AddressNoPathing);
            ImGuiEx.HelpMarker($"将在离目标小区最近的以太之光处停下。");
            ImGui.Checkbox($"不自动进入公寓", ref C.AddressApartmentNoEntry);
            ImGuiEx.HelpMarker($"将在进入确认窗口处停下。");
        })

        .Section("移动")
        .Checkbox("自动移动时使用坐骑", () => ref C.UseMount)
        .Widget(() =>
        {
            Dictionary<int, string> mounts = [new KeyValuePair<int, string>(0, "随机坐骑"), .. Svc.Data.GetExcelSheet<Mount>().Where(x => x.Singular != "").ToDictionary(x => (int)x.RowId, x => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(x.Singular.GetText()))];
            ImGui.SetNextItemWidth(200f);
            ImGuiEx.Combo("首选坐骑", ref C.Mount, mounts.Keys, names: mounts);
        })
        .Checkbox("到达住宅地皮时下坐骑", () => ref C.AutoDismount)
        .Checkbox("自动移动时使用冲刺", () => ref C.UseSprintPeloton)
        .Checkbox("自动移动时使用速行", () => ref C.UsePeloton)

        .Section("角色选择界面")
        .Checkbox("在角色选择界面启用超域传送和跨界传送", () => ref C.AllowDCTravelFromCharaSelect)
        .Checkbox("前往当前访问大区内的服务器时使用跨界传送", () => ref C.UseGuestWorldTravel)

        .Section("Wotsit 联动")
        .Widget(() =>
        {
            var anyChanged = ImGui.Checkbox("启用 Wotsit 联动，搜索并传送到都市传送网目的地", ref C.WotsitIntegrationEnabled);
            ImGuiEx.PluginAvailabilityIndicator([new("Dalamud.FindAnything", "Wotsit")]);

            if(C.WotsitIntegrationEnabled)
            {
                ImGui.Indent();
                if(ImGui.Checkbox("收录服务器选择窗口", ref C.WotsitIntegrationIncludes.WorldSelect))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox("收录快速跨界传送（同大区服务器）", ref C.WotsitIntegrationIncludes.WorldVisit))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox("收录快速超域传送（其他大区服务器）", ref C.WotsitIntegrationIncludes.CrossDCWorldTravel))
                {
                    anyChanged = true;
                }
                if(!C.AllowDcTransfer && C.WotsitIntegrationIncludes.CrossDCWorldTravel)
                {
                    ImGuiEx.HelpMarker("需先启用“允许超域传送”后才会向 Wotsit 注册其他大区服务器。", ImGuiColors.DalamudYellow);
                }
                if(ImGui.Checkbox("收录返回原始服务器", ref C.WotsitIntegrationIncludes.ReturnToHomeWorld))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox("收录自动传送到住宅", ref C.WotsitIntegrationIncludes.PropertyAuto))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox("收录传送到个人房屋", ref C.WotsitIntegrationIncludes.PropertyPrivate))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox("收录传送到部队房屋", ref C.WotsitIntegrationIncludes.PropertyFreeCompany))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox("收录传送到公寓", ref C.WotsitIntegrationIncludes.PropertyApartment))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox("收录传送到旅馆客房", ref C.WotsitIntegrationIncludes.PropertyInn))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox("收录传送到所属军队", ref C.WotsitIntegrationIncludes.GrandCompany))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox("收录传送到市场布告板", ref C.WotsitIntegrationIncludes.MarketBoard))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox("收录传送到开拓无人岛", ref C.WotsitIntegrationIncludes.IslandSanctuary))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox("收录自动传送到都市传送网目的地", ref C.WotsitIntegrationIncludes.AetheryteAethernet))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox("收录地址簿条目", ref C.WotsitIntegrationIncludes.AddressBook))
                {
                    anyChanged = true;
                }
                if(ImGui.Checkbox("收录自定义别名", ref C.WotsitIntegrationIncludes.CustomAlias))
                {
                    anyChanged = true;
                }
                ImGui.Unindent();
            }

            if(anyChanged)
            {
                PluginLog.Debug("Wotsit integration settings changed, re-initializing immediately");
                S.Ipc.WotsitManager.TryClearWotsit();
                S.Ipc.WotsitManager.MaybeTryInit(true);
            }
        })

        .Draw();
    }

    private static void DrawOverlay()
    {
        new NuiBuilder()
        .Section("预设")
        .Widget(() =>
        {
            if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.ExclamationTriangle, "重置全部徽标悬浮窗设置（按住 Ctrl+Shift）", enabled:ImGuiEx.Ctrl && ImGuiEx.Shift))
            {
                C.BadgeBarStyle.Dock = BadgeDock.Left;
                C.BadgeBarStyle.Sizing = BadgeSizing.FitText;
                C.BadgeBarStyle.UniformLength = 0f;
                C.BadgeBarStyle.Anchor = BadgeAnchor.Start;
                C.BadgeBarStyle.KeepOrderWhenAnchoredToEnd = false;
                C.BadgeBarStyle.TextRotation = VerticalTextRotation.Degrees270;
                C.BadgeBarStyle.Spacing = 4f;
                C.BadgeBarStyle.PaddingStart = 8f;
                C.BadgeBarStyle.PaddingEnd = 8f;
                C.BadgeBarStyle.ScreenMargin = 0f;
                C.BadgeBarStyle.InnerPadding = 8f;
                C.BadgeBarStyle.CrossPadding = 4f;
                C.BadgeBarStyle.Thickness = 0f;
                C.BadgeBarStyle.Rounding = 4f;
                C.BadgeBarStyle.BorderThickness = 1f;
                C.BadgeBarStyle.BackgroundColor = OverlayColor.Rgba(32, 34, 40, 230);
                C.BadgeBarStyle.HoveredColor = OverlayColor.Rgba(52, 56, 66, 240);
                C.BadgeBarStyle.ActiveColor = OverlayColor.Rgba(70, 100, 170, 245);
                C.BadgeBarStyle.TextColor = OverlayColor.Rgba(235, 235, 240);
                C.BadgeBarStyle.HeaderTextColor = OverlayColor.Rgba(100, 150, 225);
                C.BadgeBarStyle.BorderColor = OverlayColor.Rgba(90, 94, 104);
                C.BadgeBarStyle.PopoutAlignment = PopoutAlignment.Center;
                C.OverlayOptions.HoverOutDelay = 2f;
                C.OverlayOptions.PopoutGap = 2f;
                C.OverlayOptions.DefaultSelectableTrigger = TriggerMode.Hover;
                C.OverlayOptions.AlwaysOnTop = false;
                C.OverlayOptions.PopoutRounding = 0f;
                C.BadgeFontSize = 2f;
                C.PopoutFontSize = 1.5f;
                C.BadgeTriggerMode = TriggerMode.Hover;
                C.AethernetPinned = false;
                C.InstancePinned = false;
                C.OverlayMinWidth = 300f;
                ApplyBB();
            }
            ImGui.Separator();

            ImGuiEx.TextWrapped("以下预设只调整尺寸。按住 Ctrl 并点击以应用预设。");
            if(ImGuiEx.Button("默认", enabled: ImGuiEx.Ctrl))
            {
                C.BadgeBarStyle.Sizing = BadgeSizing.Uniform;
                C.BadgeBarStyle.ScreenMargin = 0f;
                C.BadgeBarStyle.Spacing = 15f;
                C.BadgeBarStyle.PaddingStart = 40f;
                C.BadgeBarStyle.PaddingEnd = 40f;
                C.BadgeBarStyle.UniformLength = 200f;
                C.BadgeBarStyle.Thickness = 0f;
                C.OverlayOptions.PopoutGap = 2f;
                C.BadgeFontSize = 2f;
                C.PopoutFontSize = 1.5f;
                C.OverlayMinWidth = 300f;
                ApplyBB();
            }
            ImGui.SameLine();
            if(ImGuiEx.Button("大号", enabled: ImGuiEx.Ctrl))
            {
                C.BadgeBarStyle.Sizing = BadgeSizing.Uniform;
                C.BadgeBarStyle.ScreenMargin = 0f;
                C.BadgeBarStyle.Spacing = 15f;
                C.BadgeBarStyle.PaddingStart = 40f;
                C.BadgeBarStyle.PaddingEnd = 40f;
                C.BadgeBarStyle.UniformLength = 200f;
                C.OverlayOptions.PopoutGap = 2f;
                C.BadgeBarStyle.Thickness = 0f;
                C.BadgeFontSize = 3f;
                C.PopoutFontSize = 2f;
                C.OverlayMinWidth = 300f;
                ApplyBB();
            }
            ImGui.SameLine();
            if(ImGuiEx.Button("紧凑", enabled: ImGuiEx.Ctrl))
            {
                C.BadgeBarStyle.Sizing = BadgeSizing.FitText;
                C.BadgeBarStyle.ScreenMargin = 0f;
                C.BadgeBarStyle.Spacing = 5f;
                C.BadgeBarStyle.PaddingStart = 20;
                C.BadgeBarStyle.PaddingEnd = 20f;
                C.BadgeBarStyle.UniformLength = 150f;
                C.OverlayOptions.PopoutGap = 2f;
                C.BadgeBarStyle.Thickness = 0f;
                C.BadgeFontSize = 1.5f;
                C.PopoutFontSize = 1.2f;
                C.OverlayMinWidth = 200f;
                ApplyBB();
            }
            ImGui.SameLine();
            if(ImGuiEx.Button("极小", enabled: ImGuiEx.Ctrl))
            {
                C.BadgeBarStyle.Sizing = BadgeSizing.FitText;
                C.BadgeBarStyle.ScreenMargin = 0f;
                C.BadgeBarStyle.Spacing = 5f;
                C.BadgeBarStyle.PaddingStart = 5f;
                C.BadgeBarStyle.PaddingEnd = 5f;
                C.BadgeBarStyle.UniformLength = 150f;
                C.OverlayOptions.PopoutGap = 2f;
                C.BadgeBarStyle.Thickness = 0f;
                C.BadgeFontSize = 1.2f;
                C.PopoutFontSize = 1f;
                C.OverlayMinWidth = 150f;
                ApplyBB();
            }

            if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.PaintBrush, "重置颜色", enabled: ImGuiEx.Ctrl))
            {
                C.BadgeBarStyle.BackgroundColor = OverlayColor.Rgba(32, 34, 40, 230);
                C.BadgeBarStyle.HoveredColor = OverlayColor.Rgba(52, 56, 66, 240);
                C.BadgeBarStyle.ActiveColor = OverlayColor.Rgba(70, 100, 170, 245);
                C.BadgeBarStyle.TextColor = OverlayColor.Rgba(235, 235, 240);
                C.BadgeBarStyle.HeaderTextColor = OverlayColor.Rgba(100, 150, 225);
                C.BadgeBarStyle.BorderColor = OverlayColor.Rgba(90, 94, 104);
            }
        })
        .Section("徽标悬浮窗设置")
        .Widget(() =>
        {
            ImGui.Checkbox("启用徽标悬浮窗", ref C.Enable);
            if(C.Enable)
            {
                ImGui.Indent();
                ImGui.Checkbox($"显示都市传送网徽标", ref C.ShowAethernetBOM);
                ImGui.Indent();
                ImGui.Checkbox("靠近以太之光时自动打开都市传送网徽标菜单", ref C.AethernetPinned);
                ImGuiEx.HelpMarker("点击当前徽标或将鼠标移到其他徽标上，即可关闭菜单。");
                ImGui.Unindent();

                ImGui.Checkbox($"显示宇宙探索目的地徽标", ref C.ShowCosmicBOM);
                ImGui.Indent();
                ImGui.Checkbox("靠近以太之光时自动打开宇宙探索目的地徽标菜单", ref C.CosmicPinned);
                ImGuiEx.HelpMarker("点击当前徽标或将鼠标移到其他徽标上，即可关闭菜单。");
                ImGui.Unindent();

                ImGui.Checkbox($"显示跨界传送徽标", ref C.ShowWorldVisitBOM);
                ImGui.Indent();
                ImGui.Checkbox("靠近以太之光时自动打开跨界传送徽标菜单", ref C.WorldPinned);
                ImGuiEx.HelpMarker("点击当前徽标或将鼠标移到其他徽标上，即可关闭菜单。");
                ImGuiEx.EnumCombo(150f, "其他大区的服务器", ref C.OtherDCShowMode, names: OtherDcModes);
                ImGui.Unindent();
                ImGui.Checkbox($"显示住宅区小区徽标", ref C.ShowWardsBOM);
                ImGui.Indent();
                ImGui.Checkbox("靠近以太之光时自动打开住宅区小区徽标菜单", ref C.WardPinned);
                ImGuiEx.HelpMarker("点击当前徽标或将鼠标移到其他徽标上，即可关闭菜单。");
                ImGui.Unindent();
                ImGui.Checkbox($"显示副本区徽标", ref C.ShowInstanceSwitcherBOM);
                ImGui.Indent();
                ImGui.Checkbox("靠近以太之光时自动打开副本区徽标菜单", ref C.InstancePinned);
                ImGuiEx.HelpMarker("点击当前徽标或将鼠标移到其他徽标上，即可关闭菜单。");
                ImGui.Unindent();
                ImGui.Unindent();
            }
        })

        .Section("徽标弹出菜单")
        .Widget(() =>
        {
            ImGuiEx.InputFloat(150f, "鼠标移出后的关闭延迟（秒）", ref C.OverlayOptions.HoverOutDelay);
            ImGuiEx.HelpMarker("鼠标移出后，等待多少秒再关闭弹出窗口。");
            ImGuiEx.InputFloat(150f, "弹出窗口间距", ref C.OverlayOptions.PopoutGap);
            ImGuiEx.HelpMarker("徽标与弹出窗口之间，或两个弹出窗口之间的距离。");
            ImGuiEx.EnumCombo(150f, "徽标触发方式", ref C.BadgeTriggerMode, names: TriggerModes);
            ImGuiEx.HelpMarker("点击“应用徽标悬浮窗设置”后生效。", symbolOverride: FontAwesomeIcon.ExclamationTriangle.ToIconString());
            ImGuiEx.HelpMarker("选择将鼠标悬停在徽标上还是点击徽标来打开菜单。");
            ImGuiEx.EnumCombo(150f, "子菜单触发方式", ref C.OverlayOptions.DefaultSelectableTrigger, names: TriggerModes);
            ImGuiEx.HelpMarker("点击“应用徽标悬浮窗设置”后生效。", symbolOverride: FontAwesomeIcon.ExclamationTriangle.ToIconString());
            ImGuiEx.HelpMarker("选择将鼠标悬停在带子菜单的菜单项上还是点击该项来打开子菜单。");
            ImGuiEx.InputFloat(150f, "弹出窗口圆角", ref C.OverlayOptions.PopoutRounding);
            ImGuiEx.Checkbox("始终置顶", ref C.OverlayOptions.AlwaysOnTop);

            ImGuiEx.InputFloat(150f, "弹出窗口最小宽度", ref C.OverlayMinWidth);
            ImGuiEx.HelpMarker("点击“应用徽标悬浮窗设置”后生效。", symbolOverride: FontAwesomeIcon.ExclamationTriangle.ToIconString());
            ImGuiEx.HelpMarker("弹出窗口的最小宽度。");
        })

        .Section("徽标样式")
        .Widget(() =>
        {
            ImGuiEx.EnumCombo(150f, "停靠位置", ref C.BadgeBarStyle.Dock, names: DockPositions);
            ImGuiEx.HelpMarker("设置徽标停靠在屏幕哪一侧。");
            ImGuiEx.EnumCombo(150f, "弹出窗口对齐方式", ref C.BadgeBarStyle.PopoutAlignment, names: PopoutAlignments);
            ImGuiEx.HelpMarker("设置弹出窗口相对于徽标的对齐方式。");
            ImGuiEx.EnumCombo(150f, "尺寸模式", ref C.BadgeBarStyle.Sizing, names: SizingModes);
            ImGuiEx.HelpMarker("设置徽标如何确定长度。");
            ImGuiEx.InputFloat(150f, "统一长度", ref C.BadgeBarStyle.UniformLength);
            ImGuiEx.HelpMarker("仅在尺寸模式为“统一长度”时生效。最小长度取决于最长的徽标文字。");
            ImGuiEx.EnumCombo(150f, "对齐位置", ref C.BadgeBarStyle.Anchor, names: AnchorPositions);
            ImGuiEx.HelpMarker("停靠顶部或底部时控制水平对齐，停靠左侧或右侧时控制垂直对齐。");
            ImGuiEx.EnumCombo(150f, "文字旋转", ref C.BadgeBarStyle.TextRotation, names: RotationModes);
            ImGuiEx.HelpMarker("仅在停靠左侧或右侧时生效。");
            ImGuiEx.InputFloat(150f, "间距", ref C.BadgeBarStyle.Spacing);
            ImGuiEx.HelpMarker("徽标之间的距离。");
            ImGuiEx.InputFloat(150f, "起始留白", ref C.BadgeBarStyle.PaddingStart);
            ImGuiEx.HelpMarker("从对齐区域起点到首个徽标的留白。");
            ImGuiEx.InputFloat(150f, "末端留白", ref C.BadgeBarStyle.PaddingEnd);
            ImGuiEx.HelpMarker("从最后一个徽标到对齐区域终点的留白。");
            ImGuiEx.InputFloat(150f, "屏幕边距", ref C.BadgeBarStyle.ScreenMargin);
            ImGuiEx.HelpMarker("徽标与停靠侧屏幕边缘的距离。");
            ImGuiEx.InputFloat(150f, "主轴内边距", ref C.BadgeBarStyle.InnerPadding);
            ImGuiEx.HelpMarker("文字两端的留白，仅在尺寸模式为“适应文字”时生效。");
            ImGuiEx.InputFloat(150f, "横轴内边距", ref C.BadgeBarStyle.CrossPadding);
            ImGuiEx.HelpMarker("文字两侧的留白，可设为负数。手动设置厚度时无效。");
            ImGuiEx.InputFloat(150f, "厚度", ref C.BadgeBarStyle.Thickness);
            ImGuiEx.HelpMarker("设置徽标厚度，0 表示自动。");
            ImGuiEx.InputFloat(150f, "圆角", ref C.BadgeBarStyle.Rounding);
            ImGuiEx.InputFloat(150f, "边框粗细", ref C.BadgeBarStyle.BorderThickness);
            ImGui.Checkbox("使用自定义颜色", ref C.BadgeBarStyle.UseCustomColors);
            if(C.BadgeBarStyle.UseCustomColors)
            {
                ImGui.Indent();
                ImGuiEx.ColorEdit4("背景颜色", ref C.BadgeBarStyle.BackgroundColor, ImGuiColorEditFlags.NoInputs);
                ImGuiEx.ColorEdit4("悬停颜色", ref C.BadgeBarStyle.HoveredColor, ImGuiColorEditFlags.NoInputs);
                ImGuiEx.ColorEdit4("激活颜色", ref C.BadgeBarStyle.ActiveColor, ImGuiColorEditFlags.NoInputs);
                ImGuiEx.ColorEdit4("文字颜色", ref C.BadgeBarStyle.TextColor, ImGuiColorEditFlags.NoInputs);
                ImGuiEx.ColorEdit4("边框颜色", ref C.BadgeBarStyle.BorderColor, ImGuiColorEditFlags.NoInputs);
                ImGuiEx.ColorEdit4("表头颜色", ref C.BadgeBarStyle.HeaderTextColor, ImGuiColorEditFlags.NoInputs);
                ImGui.Unindent();
            }
        })

        .Section("徽标字体")
        .Widget(() =>
        {
            ImGuiEx.InputFloat(150f, "徽标字体缩放", ref C.BadgeFontSize.ValidateRange(0.1f, 20f));
            ImGuiEx.HelpMarker("点击“应用徽标悬浮窗设置”后生效。", symbolOverride: FontAwesomeIcon.ExclamationTriangle.ToIconString());
            ImGuiEx.HelpMarker("徽标文字相对于默认字体大小的倍率。");
            ImGuiEx.InputFloat(150f, "弹出窗口字体缩放", ref C.PopoutFontSize.ValidateRange(0.1f, 20f));
            ImGuiEx.HelpMarker("点击“应用徽标悬浮窗设置”后生效。", symbolOverride: FontAwesomeIcon.ExclamationTriangle.ToIconString());
            ImGuiEx.HelpMarker("弹出菜单文字相对于默认字体大小的倍率。");
        })

        .Section("应用徽标悬浮窗设置")
        .Widget(() =>
        {
            if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Check, "应用徽标悬浮窗设置"))
            {
                ApplyBB();
            }
        })

        .Section("切换副本区")
        .Checkbox("失败时重试", () => ref C.InstanceSwitcherRepeat)
        .Checkbox("飞行中先落地再切换副本区", () => ref C.EnableFlydownInstance)
        .Widget("在服务器信息栏显示副本区编号", (x) =>
        {
            if(ImGui.Checkbox(x, ref C.EnableDtrBar))
            {
                S.DtrManager.Refresh();
            }
        })
        .Widget("重置副本区数据", (x) =>
        {
            if(ImGuiEx.Button(x, C.PublicInstances.Count > 0))
            {
                C.PublicInstances.Clear();
                EzConfig.Save();
            }
        })

        /*.Section("Game Window Integration")
        .Checkbox($"Hide Lifestream if the following game windows are open", () => ref C.HideAddon)
        .If(() => C.HideAddon)
        .Widget(() =>
        {
            if(ImGui.BeginTable("HideAddonTable", 2, ImGuiTableFlags.BordersInnerH | ImGuiTableFlags.BordersOuter | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingFixedFit))
            {
                ImGui.TableSetupColumn("col1", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn("col2");

                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGuiEx.SetNextItemFullWidth();
                ImGui.InputTextWithHint("##addnew", "Window name... /xldata ai - to find it", ref AddNew, 100);
                ImGui.TableNextColumn();
                if(ImGuiEx.IconButton(FontAwesomeIcon.Plus))
                {
                    C.HideAddonList.Add(AddNew);
                    AddNew = "";
                }

                List<string> focused = [];
                try
                {
                    foreach(var x in RaptureAtkUnitManager.Instance()->FocusedUnitsList.Entries)
                    {
                        if(x.Value == null) continue;
                        focused.Add(x.Value->NameString);
                    }
                }
                catch(Exception e) { e.Log(); }

                if(focused != null)
                {
                    foreach(var name in focused)
                    {
                        if(name == null) continue;
                        if(C.HideAddonList.Contains(name)) continue;
                        ImGui.TableNextRow();
                        ImGui.TableNextColumn();
                        ImGuiEx.TextV(EColor.Green, $"Focused: {name}");
                        ImGui.TableNextColumn();
                        ImGui.PushID(name);
                        if(ImGuiEx.IconButton(FontAwesomeIcon.Plus))
                        {
                            C.HideAddonList.Add(name);
                        }
                        ImGui.PopID();
                    }
                }

                ImGui.TableNextRow();
                ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg0, 0x88888888);
                ImGui.TableSetBgColor(ImGuiTableBgTarget.RowBg1, 0x88888888);
                ImGui.TableNextColumn();
                ImGui.Dummy(new Vector2(5f));

                foreach(var s in C.HideAddonList)
                {
                    ImGui.PushID(s);
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    ImGuiEx.TextV(focused.Contains(s) ? EColor.Green : null, s);
                    ImGui.TableNextColumn();
                    if(ImGuiEx.IconButton(FontAwesomeIcon.Trash))
                    {
                        new TickScheduler(() => C.HideAddonList.Remove(s));
                    }
                    ImGui.PopID();
                }

                ImGui.EndTable();
            }
        })
        .EndIf()*/
        .Draw();

        if(C.Hidden.Count > 0)
        {
            new NuiBuilder()
            .Section("隐藏的以太之光")
            .Widget(() =>
            {
                uint toRem = 0;
                foreach(var x in C.Hidden)
                {
                    ImGuiEx.Text($"{Svc.Data.GetExcelSheet<Aetheryte>().GetRowOrDefault(x)?.AethernetName.ValueNullable?.Name.ToString() ?? x.ToString()}");
                    ImGui.SameLine();
                    if(ImGui.SmallButton($"删除##{x}"))
                    {
                        toRem = x;
                    }
                }
                if(toRem > 0)
                {
                    C.Hidden.Remove(toRem);
                }
            })
            .Draw();
        }
    }

    static void ApplyBB()
    {
        S.Gui.BadgeOverlayManager.Dispose();
        S.Gui.BadgeOverlayManager = new();
    }

    private static void DrawExpert()
    {
        new NuiBuilder()
        .Section("高级设置")
        .Widget(() =>
        {
            ImGui.Checkbox($"放慢都市传送网传送速度", ref C.SlowTeleport);
            ImGuiEx.HelpMarker($"为都市传送网传送添加指定时长的延迟。");
            if(C.SlowTeleport)
            {
                ImGui.Indent();
                ImGui.SetNextItemWidth(200f.Scale());
                ImGui.DragInt("传送延迟（毫秒）", ref C.SlowTeleportThrottle);
                ImGui.Unindent();
            }
            ImGuiEx.CheckboxInverted($"跳过等待游戏画面就绪", ref C.WaitForScreenReady);
            ImGuiEx.HelpMarker($"启用后可加快传送，但可能导致传送卡住。");
            ImGui.Checkbox($"隐藏进度条", ref C.NoProgressBar);
            ImGuiEx.HelpMarker($"隐藏后将无法通过进度条停止 Lifestream 正在执行的任务。");
            ImGuiEx.CheckboxInverted($"从较远位置执行跨界命令时，禁止自动走到附近的以太之光", ref C.WalkToAetheryte);
            ImGui.Checkbox($"将进度悬浮窗显示在屏幕顶部", ref C.ProgressOverlayToTop);
            ImGui.Checkbox("允许自定义别名和房屋别名覆盖内置命令", ref C.AllowCustomOverrides);
            ImGui.Indent();
            ImGuiEx.TextWrapped(EColor.RedBright, "其他插件可能依赖内置命令。启用覆盖前，请确认相关插件不会受影响。");
            ImGui.Unindent();
        })
        .Draw();
    }
}

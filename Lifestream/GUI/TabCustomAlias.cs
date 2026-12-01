using ECommons.Configuration;
using ECommons.ExcelServices;
using ECommons.GameHelpers;
using ECommons.ImGuiMethods.TerritorySelection;
using ECommons.MathHelpers;
using ECommons.SplatoonAPI;
using FFXIVClientStructs;
using Lifestream.Data;
using Lifestream.Tasks.SameWorld;
using Newtonsoft.Json;
using NightmareUI;
using NightmareUI.ImGuiElements;
using Aetheryte = Lumina.Excel.Sheets.Aetheryte;

namespace Lifestream.GUI;
public static class TabCustomAlias
{
    private static readonly Dictionary<CustomAliasKind, string> CommandKindNames = new()
    {
        [CustomAliasKind.Teleport_to_Aetheryte] = "传送到以太之光",
        [CustomAliasKind.Move_to_point] = "移动到坐标",
        [CustomAliasKind.Navmesh_to_point] = "寻路到坐标",
        [CustomAliasKind.Change_world] = "切换服务器",
        [CustomAliasKind.Use_Aethernet] = "使用都市传送网",
        [CustomAliasKind.Circular_movement] = "沿弧线移动",
        [CustomAliasKind.Interact] = "与目标交互",
        [CustomAliasKind.Mount_Up] = "骑乘",
        [CustomAliasKind.Select_Yes] = "选择是",
        [CustomAliasKind.Select_List_Option] = "选择列表选项",
        [CustomAliasKind.Confirm_Contents_Finder] = "确认参加任务",
        [CustomAliasKind.Wait_for_Transition] = "等待画面切换",
        [CustomAliasKind.Return_to_Home_World] = "返回原始服务器",
        [CustomAliasKind.Close_UI] = "关闭窗口",
        [CustomAliasKind.Go_to_House] = "前往房屋",
        [CustomAliasKind.Go_to_Apartment] = "前往公寓",
        [CustomAliasKind.Use_Return] = "使用返回",
        [CustomAliasKind.Wait] = "等待",
        [CustomAliasKind.Use_Plugin_Command] = "执行插件命令",
        [CustomAliasKind.Send_Message] = "发送消息",
    };

    private static ImGuiEx.RealtimeDragDrop<CustomAliasCommand> DragDrop = new("CusACmd", x => x.ID);
    private static readonly Vector4[] ChainColors = [ImGuiColors.DalamudRed, ImGuiColors.ParsedOrange, ImGuiColors.DalamudYellow, ImGuiColors.ParsedGreen, ImGuiColors.TankBlue, ImGuiColors.ParsedPurple];

    public static void Draw()
    {
        var selector = S.CustomAliasFileSystemManager.FileSystem.Selector;
        selector.Draw(150f.Scale());
        ImGui.SameLine();
        if(ImGui.BeginChild("Child"))
        {
            if(selector.Selected != null)
            {
                var item = selector.Selected;
                DrawAlias(item);
            }
            else
            {
                ImGuiEx.TextWrapped($"请选择要编辑的别名，或新建一个别名。");
            }
        }
        ImGui.EndChild();
    }

    private static List<Action> PostTableActions = [];
    private static void DrawAlias(CustomAlias selected)
    {
        AssignAllChainGroups(selected);
        DrawSplatoon(selected);
        if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Plus, "新建"))
        {
            selected.Commands.Add(new() { Territory = Player.Available ? Player.Territory : 0 });
        }
        ImGui.SameLine();
        if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Paste, "粘贴"))
        {
            try
            {
                var result = JsonConvert.DeserializeObject<CustomAliasCommand>(Paste());
                if(result == null) throw new NullReferenceException();
                selected.Commands.Add(result);
            }
            catch(Exception e)
            {
                Notify.Error(e.Message);
                e.Log();
            }
        }
        ImGui.SameLine();
        ImGui.Checkbox("##en", ref selected.Enabled);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(100f.Scale());
        if(!selected.Enabled) ImGui.BeginDisabled();
        ImGui.InputText($"##Alias", ref selected.Alias, 50);
        if(!selected.Enabled) ImGui.EndDisabled();
        ImGuiEx.Tooltip("启用");
        ImGui.SameLine();
        ImGuiEx.HelpMarker($"可通过“/li {selected.Alias}”执行");
        ImGui.SameLine();
        if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Play, "运行", enabled: !Utils.IsBusy()))
        {
            selected.Enqueue();
        }
        ImGui.SameLine();
        ImGuiEx.Text("可视化");
        ImGuiEx.PluginAvailabilityIndicator([new("Splatoon")]);
        DragDrop.Begin();
        var cursor = ImGui.GetCursorPos();
        foreach(var x in PostTableActions)
        {
            x();
        }
        ImGui.SetCursorPos(cursor);
        PostTableActions.Clear();
        if(ImGuiEx.BeginDefaultTable(["操作", "~命令"], false))
        {
            for(var selectedCommandIndex = 0; selectedCommandIndex < selected.Commands.Count; selectedCommandIndex++)
            {
                var selectedCommand = selected.Commands[selectedCommandIndex];
                var index = selectedCommandIndex;

                ImGui.TableNextRow();
                DragDrop.SetRowColor(selectedCommand.ID);
                ImGui.TableNextColumn();
                DragDrop.NextRow();
                DragDrop.DrawButtonDummy(selectedCommand, selected.Commands, selectedCommandIndex);
                ImGui.TableNextColumn();
                var curpos = ImGui.GetCursorPos() + ImGui.GetContentRegionAvail() with { Y = 0 };

                var insertIndex = selectedCommandIndex + 1;
                PostTableActions.Add(() =>
                {
                    if(selectedCommand.Kind.EqualsAny(CustomAliasKind.Move_to_point, CustomAliasKind.Navmesh_to_point, CustomAliasKind.Circular_movement))
                    {
                        ImGui.PushFont(UiBuilder.IconFont);
                        var pos = curpos
                            - ImGuiHelpers.GetButtonSize("\uf0ab") with { Y = 0 }
                            - ImGuiHelpers.GetButtonSize(FontAwesomeIcon.Clone.ToIconString()) with { Y = 0 }
                            - new Vector2(ImGui.CalcTextSize(FontAwesomeIcon.Link.ToIconString()).X + ImGui.GetStyle().ItemSpacing.X * 2, 0);
                        ImGui.SetCursorPos(pos);
                        ImGui.PopFont();
                        ImGui.AlignTextToFramePadding();
                        var col = selectedCommand.ChainGroup == 0 ? Vector4.Zero : TabCustomAlias.ChainColors.SafeSelect(selectedCommand.ChainGroup - 1);
                        ImGuiEx.Text(col, UiBuilder.IconFont, FontAwesomeIcon.Link.ToIconString());
                        ImGui.SameLine();
                        if(ImGuiEx.IconButton((FontAwesomeIcon)'\uf0ab', selectedCommand.ID, enabled: Player.Available))
                        {
                            new TickScheduler(() =>
                            {
                                selected.Commands.Insert(insertIndex, new()
                                {
                                    Kind = CustomAliasKind.Move_to_point,
                                    UseFlight = selectedCommand.UseFlight,
                                    Point = Player.Position,
                                    Territory = Player.Territory == selectedCommand.Territory ? selectedCommand.Territory : (Player.Available ? Player.Territory : 0),
                                });
                            });
                        }
                        ImGuiEx.Tooltip($"在此命令后添加移动命令，目标为角色当前的位置和地图");
                        ImGui.SameLine();
                    }
                    else
                    {
                        ImGui.PushFont(UiBuilder.IconFont);
                        var pos = curpos
                            - ImGuiHelpers.GetButtonSize(FontAwesomeIcon.Clone.ToIconString()) with { Y = 0 };
                        ImGui.SetCursorPos(pos);
                        ImGui.PopFont();
                        ImGui.AlignTextToFramePadding();
                    }
                    if(ImGuiEx.IconButton(FontAwesomeIcon.Clone, selectedCommand.ID + "Clone"))
                    {
                        selected.Commands.Add(selectedCommand.DSFClone());
                    }
                    ImGuiEx.Tooltip("复制此命令并添加到列表末尾");
                });

                ImGuiEx.TreeNodeCollapsingHeader($"命令 {selectedCommandIndex + 1}：{CommandKindNames.SafeSelect(selectedCommand.Kind, "未知命令")}{GetExtraText(selectedCommand)}###{selectedCommand.ID}", () => DrawCommand(selectedCommand, selected, selectedCommandIndex), ImGuiTreeNodeFlags.CollapsingHeader);
                DrawSplatoon(selectedCommand, selectedCommandIndex);
            }
            ImGui.EndTable();
        }
        DragDrop.End();
    }

    private static string GetExtraText(CustomAliasCommand x)
    {
        if(x.Kind.EqualsAny(CustomAliasKind.Move_to_point, CustomAliasKind.Navmesh_to_point))
        {
            if(x.Territory == 0)
            {
                return $" {x.Point:F1}";
            }
            else
            {
                return $" {x.Point:F1} [{ExcelTerritoryHelper.GetName(x.Territory)}]";
            }
        }
        else if(x.Kind == CustomAliasKind.Circular_movement)
        {
            if(x.Territory != 0)
            {
                return $" [{ExcelTerritoryHelper.GetName(x.Territory)}]";
            }
        }
        else if(x.Kind == CustomAliasKind.Teleport_to_Aetheryte)
        {
            if(AetherytePlaceNames.TryGetValue(x.Aetheryte, out var ret))
            {
                return $" [{ret}]";
            }
        }
        else if(x.Kind == CustomAliasKind.Use_Aethernet)
        {
            return $" [{Utils.KnownAetherytes.SafeSelect(x.Aetheryte, x.Aetheryte.ToString())}]";
        }
        else if(x.Kind == CustomAliasKind.Change_world)
        {
            return $" [{ExcelWorldHelper.GetName(x.World)}]";
        }
        else if(x.Kind == CustomAliasKind.Interact)
        {
            return $" [{x.DataID}]";
        }
        return "";
    }

    private static void DrawSplatoon(CustomAlias alias)
    {
        if(!Splatoon.IsConnected()) return;
        {
            var lines = Utils.GenerateGroupConnectionLines(alias);
            foreach(var x in lines)
            {
                var line = S.Ipc.SplatoonManager.GetNextLine(EColor.GreenBright, 1f);
                line.SetRefCoord(x.Start);
                line.SetOffCoord(x.End);
                Splatoon.DisplayOnce(line);
            }
        }
        {
            var lines = Utils.GenerateGroupConnectionLines(alias, 0.25f);
            foreach(var x in lines)
            {
                var line = S.Ipc.SplatoonManager.GetNextLine(EColor.YellowBright, 1f);
                line.SetRefCoord(x.Start);
                line.SetOffCoord(x.End);
                Splatoon.DisplayOnce(line);
            }
        }
    }

    private static void DrawSplatoon(CustomAliasCommand command, int index)
    {
        if(!Splatoon.IsConnected()) return;
        if(command.Kind == CustomAliasKind.Circular_movement)
        {
            {
                var point = S.Ipc.SplatoonManager.GetNextPoint($"{index + 1}：沿弧线移动");
                point.SetRefCoord(command.CenterPoint.ToVector3());
                Splatoon.DisplayOnce(point);
            }
            {
                var point = S.Ipc.SplatoonManager.GetNextPoint($"{index + 1}：离开弧线");
                point.SetRefCoord(command.CircularExitPoint);
                Splatoon.DisplayOnce(point);
            }
            {
                var point = S.Ipc.SplatoonManager.GetNextPoint();
                point.SetRefCoord(command.CenterPoint.ToVector3());
                point.Filled = false;
                point.radius = command.Clamp == null ? Math.Clamp(Player.DistanceTo(command.CenterPoint), 1f, 10f) : (command.Clamp.Value.Min + command.Clamp.Value.Max) / 2f;
                Splatoon.DisplayOnce(point);
            }
        }
        else if(command.Kind == CustomAliasKind.Move_to_point)
        {
            {
                var point = S.Ipc.SplatoonManager.GetNextPoint($"{index + 1}：步行前往");
                point.SetRefCoord(command.Point);
                point.radius = command.Scatter;
                point.color = EColor.RedBright.ToUint();
                point.thicc = 2f;
                Splatoon.DisplayOnce(point);
            }
            {
                var point = S.Ipc.SplatoonManager.GetNextPoint();
                point.SetRefCoord(command.Point);
                point.radius = command.Scatter + 0.25f;
                point.color = EColor.YellowBright.ToUint();
                point.thicc = 1f;
                Splatoon.DisplayOnce(point);
            }
        }
        else if(command.Kind == CustomAliasKind.Navmesh_to_point)
        {
            var point = S.Ipc.SplatoonManager.GetNextPoint($"{index + 1}：寻路前往");
            point.SetRefCoord(command.Point);
            Splatoon.DisplayOnce(point);
        }
    }


    private static readonly uint[] Aetherytes = Svc.Data.GetExcelSheet<Aetheryte>().Where(x => x.PlaceName.ValueNullable?.Name.ToString().IsNullOrEmpty() == false && x.IsAetheryte).Select(x => x.RowId).ToArray();
    private static readonly Dictionary<uint, string> AetherytePlaceNames = Aetherytes.Select(Svc.Data.GetExcelSheet<Aetheryte>().GetRow).ToDictionary(x => x.RowId, x => $"{x.PlaceName.Value.Name.ToString()} ({x.RowId})");

    private static void DrawCommand(CustomAliasCommand command, CustomAlias selected, int index)
    {
        ImGui.PushID(command.ID);
        if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Copy, "复制"))
        {
            Copy(EzConfig.DefaultSerializationFactory.Serialize(command, false));
        }
        ImGui.SameLine();
        if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Trash, "删除", ImGuiEx.Ctrl))
        {
            new TickScheduler(() => selected.Commands.Remove(command));
        }
        ImGuiEx.Tooltip("按住 Ctrl 并点击");

        ImGui.SameLine();
        if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Play, "运行", enabled: !Utils.IsBusy()))
        {
            selected.Enqueue(inclusiveStart: index, exclusiveEnd: index + 1);
        }
        ImGui.SameLine();
        if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.AngleDoubleDown, "从此处继续运行", enabled: !Utils.IsBusy()))
        {
            selected.Enqueue(inclusiveStart: index);
        }

        ImGui.Separator();
        ImGui.SetNextItemWidth(150f.Scale());
        ImGuiEx.EnumCombo("命令类型", ref command.Kind, names: CommandKindNames, valuesList:[..Enum.GetValues<CustomAliasKind>().OrderBy(x => x.ToString())]);

        if(command.Kind == CustomAliasKind.Teleport_to_Aetheryte)
        {
            ImGui.SetNextItemWidth(150f.Scale());
            ImGuiEx.Combo("选择要传送到的以太之光", ref command.Aetheryte, Aetherytes, names: AetherytePlaceNames);
            ImGui.SetNextItemWidth(60f.Scale());
            ImGui.DragFloat("已在以太之光附近且距离小于此值时跳过传送", ref command.SkipTeleport, 0.01f);
        }

        if(command.Kind.EqualsAny(CustomAliasKind.Move_to_point, CustomAliasKind.Navmesh_to_point))
        {
            Utils.DrawVector3Selector($"walktopoint{command.ID}", ref command.Point);
            ImGui.SameLine();
            ImGuiEx.Text(UiBuilder.IconFont, FontAwesomeIcon.ArrowsLeftRight.ToIconString());
            ImGui.SameLine(0, 1);
            ImGui.SetNextItemWidth(50f.Scale());
            ImGuiEx.SliderFloat($"##scatter", ref command.Scatter, 0f, 2f);
            ImGuiEx.Tooltip("随机偏移范围。双击可手动输入。");
        }

        if(command.Kind.EqualsAny(CustomAliasKind.Move_to_point))
        {
            drawFlight();
        }

        if(command.Kind.EqualsAny(CustomAliasKind.Move_to_point, CustomAliasKind.Navmesh_to_point, CustomAliasKind.Circular_movement))
        {
            ImGui.SetNextItemWidth(150f.Scale());
            if(ImGui.BeginCombo("仅在指定地图移动", command.Territory == 0 ? "不限制" : ExcelTerritoryHelper.GetName(command.Territory)))
            {
                _ = new TerritorySelector((TerritorySelector sel, uint territory) =>
                {
                    command.Territory = territory;
                })
                {
                    Mode = TerritorySelector.DisplayMode.PlaceNameDutyUnion,
                    SelectedCategory = TerritorySelector.Category.All,
                };
                ImGui.CloseCurrentPopup();
                ImGui.EndCombo();
            }
            ImGui.SameLine();
            if(ImGuiEx.IconButton(FontAwesomeIcon.Eraser, enabled: command.Territory != 0))
            {
                command.Territory = 0;
            }
            ImGuiEx.Tooltip("清除地图限制");
            ImGui.SameLine(0, 1);
            if(ImGuiEx.IconButton(FontAwesomeIcon.MapPin, enabled: Player.Available))
            {
                command.Territory = Player.Territory;
            }
            ImGui.SameLine(0, 1);
            ImGuiEx.Tooltip($"设为 {ExcelTerritoryHelper.GetName(Player.Territory)}");
            if(ImGuiEx.IconButton(FontAwesomeIcon.ArrowDownUpAcrossLine))
            {
                ImGui.OpenPopup("SpreadTerritory");
            }
            ImGuiEx.Tooltip("将此设置复制到相邻命令…");
            if(ImGui.BeginPopup("SpreadTerritory"))
            {
                ImGuiEx.Text($"复制地图限制：\n{ExcelTerritoryHelper.GetName(command.Territory)}");
                ImGuiEx.TextV("向上或向下复制，直到指定的命令编号");
                ImGui.SetNextItemWidth(150f.Scale());
                ImGuiEx.FilteringInputInt("##cmdNum", out var cmdNum);
                ImGui.SameLine();
                if(ImGui.Button("确定"))
                {
                    selected.CopyTerritoryRange(index, cmdNum);
                    ImGui.CloseCurrentPopup();
                }
                if(ImGui.Selectable("复制到此别名的全部命令"))
                {
                    selected.Commands.Each(x => x.Territory = command.Territory);
                }
                ImGui.EndPopup();
            }
        }


        if(command.Kind.EqualsAny(CustomAliasKind.Navmesh_to_point))
        {
            ImGui.SameLine(0, 1);
            ImGuiEx.ButtonCheckbox(FontAwesomeIcon.FastForward, ref command.UseTA, EColor.Green);
            ImGuiEx.Tooltip("通过 TextAdvance 执行移动，并沿用其飞行设置。");
            if(!command.UseTA)
            {
                drawFlight();
            }
        }

        if(command.Kind == CustomAliasKind.Move_to_point)
        {
            if(command.ExtraPoints.Count > 0)
            {
                ImGuiEx.Text("备选路径点");
            }
            ImGui.Indent();
            for(var i = 0; i < command.ExtraPoints.Count; i++)
            {
                var pointIndex = i;
                ImGui.PushID($"Point{i}");
                var x = command.ExtraPoints[i];
                Utils.DrawVector3Selector($"walktopointextra{i}{command.ID}", ref x);
                if(x != command.ExtraPoints[i])
                {
                    command.ExtraPoints[i] = x;
                }
                ImGui.SameLine(0, 1);
                if(ImGuiEx.IconButton(FontAwesomeIcon.Trash))
                {
                    new TickScheduler(() => command.ExtraPoints.RemoveAt(pointIndex));
                }
                ImGui.PopID();
            }
            ImGui.Unindent();

            if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Plus, "添加备选路径点"))
            {
                command.ExtraPoints.Add(new());
            }
            ImGuiEx.Tooltip("随机选取一个路径点。所有路径点使用相同的随机偏移范围。");
        }

        void drawFlight()
        {
            ImGui.SameLine(0, 1);
            ImGuiEx.ButtonCheckbox(FontAwesomeIcon.Plane, ref command.UseFlight, EColor.Green);
            ImGuiEx.Tooltip("飞行前请先执行“骑乘”命令。");
        }

        if(command.Kind == CustomAliasKind.Change_world)
        {
            ImGui.SetNextItemWidth(150f.Scale());
            WorldSelector.Instance.Draw(ref command.World);
            ImGui.SameLine();
            ImGuiEx.Text("选择服务器");
        }

        if(command.Kind == CustomAliasKind.Use_Aethernet)
        {
            ImGui.SetNextItemWidth(150f.Scale());
            if(ImGui.BeginCombo("选择要传送到的城内以太之晶", command.Aetheryte == 0 ? "未选择" : Utils.KnownAetherytes.SafeSelect(command.Aetheryte, command.Aetheryte.ToString()), ImGuiComboFlags.HeightLarge))
            {
                ref var filter = ref Ref<string>.Get($"Filter{command.ID}");
                ImGui.SetNextItemWidth(200f);
                ImGui.InputTextWithHint("##filter", "筛选", ref filter, 50);
                foreach(var x in Utils.KnownAetherytesByCategories)
                {
                    bool shouldHide(ref string filter, KeyValuePair<uint, string> v) => filter.Length > 0 && !v.Value.Contains(filter, StringComparison.OrdinalIgnoreCase) && !x.Key.Contains(filter, StringComparison.OrdinalIgnoreCase);
                    foreach(var v in x.Value)
                    {
                        if(!shouldHide(ref filter, v)) goto Display;
                    }
                    continue;
                Display:
                    ImGuiEx.Text(EColor.YellowBright, $"{x.Key}:");
                    ImGui.Indent();
                    foreach(var v in x.Value)
                    {
                        if(shouldHide(ref filter, v)) continue;
                        var sel = command.Aetheryte == v.Key;
                        if(sel && ImGui.IsWindowAppearing()) ImGui.SetScrollHereY();
                        if(ImGui.Selectable($"{v.Value}##{v.Key}", sel))
                        {
                            command.Aetheryte = v.Key;
                        }
                    }
                    ImGui.Unindent();
                    ImGui.Separator();
                }
                ImGui.EndCombo();
            }
        }

        if(command.Kind == CustomAliasKind.Circular_movement)
        {
            if(ImGui.BeginTable("circular", 2, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.NoSavedSettings))
            {
                ImGui.TableSetupColumn("1");
                ImGui.TableSetupColumn("1", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableNextRow();

                ImGui.TableNextColumn();
                ImGuiEx.TextV($"中心点");
                ImGui.TableNextColumn();
                Utils.DrawVector2Selector("center", ref command.CenterPoint);

                ImGui.TableNextColumn();
                ImGuiEx.TextV($"出口点");
                ImGui.TableNextColumn();
                Utils.DrawVector3Selector($"exit{command.ID}", ref command.CircularExitPoint);
                ImGui.Checkbox("最后步行到出口点", ref command.WalkToExit);

                ImGui.TableNextColumn();
                ImGuiEx.TextV($"精度");
                ImGui.TableNextColumn();
                ImGui.SetNextItemWidth(100f.Scale());
                ImGui.DragFloat("##precision", ref command.Precision.ValidateRange(4f, 100f), 0.01f);

                ImGui.TableNextColumn();
                ImGuiEx.TextV($"容差");
                ImGui.TableNextColumn();
                ImGui.SetNextItemWidth(100f.Scale());
                ImGui.DragInt("##tol", ref command.Tolerance.ValidateRange(1, (int)(command.Precision * 0.75f)), 0.01f);

                ImGui.TableNextColumn();
                ImGuiEx.TextV($"距离限制");
                ImGui.TableNextColumn();
                var en = command.Clamp != null;
                if(ImGui.Checkbox($"##clamp", ref en))
                {
                    if(en)
                    {
                        command.Clamp = (0, 10);
                    }
                    else
                    {
                        command.Clamp = null;
                    }
                }
                if(command.Clamp != null)
                {
                    var v = command.Clamp.Value;
                    ImGui.SameLine(0, 1);
                    ImGui.SetNextItemWidth(50f.Scale());
                    ImGui.DragFloat("##prec1", ref v.Min, 0.01f);
                    ImGui.SameLine(0, 1);
                    ImGuiEx.Text("-");
                    ImGui.SameLine(0, 1);
                    ImGui.SetNextItemWidth(50f.Scale());
                    ImGui.DragFloat("##prec2", ref v.Max, 0.01f);
                    if(v.Min < v.Max)
                    {
                        command.Clamp = v;
                    }
                    if(Svc.Targets.Target != null)
                    {
                        ImGui.SameLine(0, 1);
                        ImGuiEx.Text($"距目标：{Player.DistanceTo(Svc.Targets.Target):F1}");
                    }
                }

                ImGui.EndTable();
            }
        }
        if(command.Kind == CustomAliasKind.Interact)
        {
            ImGui.SetNextItemWidth(150f.Scale());
            ImGuiEx.InputUint("数据 ID", ref command.DataID);
            ImGui.SameLine(0, 1);
            if(ImGuiEx.Button("使用当前目标", Svc.Targets.Target?.DataId != 0))
            {
                command.DataID = Svc.Targets.Target.DataId;
            }
            ImGuiEx.InputFloat(100f, "接近到此距离后再交互", ref command.InteractDistance, 1, 1);
        }
        if(command.Kind == CustomAliasKind.Mount_Up)
        {
            ImGui.Checkbox("仅在设置允许时骑乘", ref command.MountUpConditional);
        }
        if(command.Kind.EqualsAny(CustomAliasKind.Select_Yes, CustomAliasKind.Select_List_Option, CustomAliasKind.Close_UI))
        {
            ImGuiEx.TextWrapped(command.Kind switch
            {
                CustomAliasKind.Select_Yes => "输入要确认的弹窗提示文本，可只输入其中一部分。",
                CustomAliasKind.Close_UI => "输入要关闭的窗口内部名称，须完全匹配。",
                _ => $"列出要选择或确认的选项。"
            });
            if(ImGuiEx.BeginDefaultTable("ItemLst", ["~1", "2"], false))
            {
                for(var i = 0; i < command.SelectOption.Count; i++)
                {
                    ImGui.PushID(i);
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    ImGuiEx.SetNextItemFullWidth();
                    var str = command.SelectOption[i];
                    if(ImGui.InputText("##selectOpt", ref str, 500))
                    {
                        command.SelectOption[i] = str;
                    }
                    ImGui.TableNextColumn();
                    if(ImGuiEx.IconButton(FontAwesomeIcon.Trash))
                    {
                        var idx = i;
                        new TickScheduler(() => command.SelectOption.RemoveAt(idx));
                    }
                    ImGui.PopID();
                }
                ImGui.EndTable();
                if(ImGuiEx.IconButtonWithText(FontAwesomeIcon.Plus, "添加选项"))
                {
                    command.SelectOption.Add("");
                }
            }
            ImGuiEx.Checkbox("查表匹配时仅使用第一项", ref command.ExcelOnlyFirst);
        }

        if(command.Kind.Equals(CustomAliasKind.Close_UI))
        {
            ImGui.Checkbox("先等待窗口打开", ref command.RequireUiOpen);
            ImGui.SetNextItemWidth(150f);
            ImGuiEx.SliderIntAsFloat("超时（秒）", ref command.Timeout, 2000, 10000);
            ImGuiEx.Text("双击可手动输入");
        }

        if(command.Kind.EqualsAny(CustomAliasKind.Wait))
        {
            ImGui.SetNextItemWidth(150f);
            ImGuiEx.SliderIntAsFloat("等待时间（秒）", ref command.Timeout, 100, 30000);
            ImGuiEx.Text("双击可手动输入");
        }

        if(command.Kind.EqualsAny(CustomAliasKind.Select_Yes, CustomAliasKind.Select_List_Option, CustomAliasKind.Confirm_Contents_Finder))
        {
            ImGui.Checkbox("画面淡出时跳过", ref command.StopOnScreenFade);
        }

        if(command.Kind.EqualsAny(CustomAliasKind.Wait_for_Transition))
        {
            ImGui.Checkbox("要求切换地图", ref command.RequireTerritoryChange);
        }

        if(command.Kind.EqualsAny(CustomAliasKind.Go_to_House, CustomAliasKind.Go_to_Apartment))
        {
            ImGui.SetNextItemWidth(150);
            Utils.ResidentialAetheryteEnumSelector("住宅区以太之光", ref command.ResidentialAetheryte);
            ImGui.SetNextItemWidth(150);
            ImGui.InputInt("小区", ref command.Ward);
        }

        if(command.Kind.EqualsAny(CustomAliasKind.Go_to_House))
        {
            ImGui.SetNextItemWidth(150);
            ImGui.InputInt("地皮编号", ref command.PlotOrApartment);
        }

        if(command.Kind.EqualsAny(CustomAliasKind.Go_to_Apartment))
        {
            ImGui.SetNextItemWidth(150);
            ImGui.InputInt("公寓房号", ref command.PlotOrApartment);
            ImGui.Checkbox("扩建区", ref command.IsSubdivision);
        }

        if(command.Kind.EqualsAny(CustomAliasKind.Use_Plugin_Command, CustomAliasKind.Send_Message))
        {
            if(command.Kind == CustomAliasKind.Use_Plugin_Command)
            {
                ImGuiEx.TextWrapped($"此命令仅由对应的插件在本地处理。请先安装提供该命令的插件。");
            }
            else
            {
                ImGuiEx.TextWrapped(ImGuiColors.DalamudYellow, $"此消息或命令可能发送到服务器。连续消息会自动限速，悄悄话和呼喊需要手动插入等待命令。");
            }
            ImGuiEx.SetNextItemFullWidth();
            ImGui.InputText("##cmd", ref command.ChatCommand);
        }

        ImGui.PopID();
    }

    public static void AssignAllChainGroups(CustomAlias alias)
    {
        var commands = alias.Commands;
        if(commands == null || commands.Count == 0)
        {
            return;
        }

        var nextChainGroup = 1;

        for(var i = 0; i < commands.Count;)
        {
            if(i < commands.Count - 1 && Utils.IsChainedWithNext(alias, i))
            {
                var start = i;
                var end = i;

                while(end < commands.Count - 1 && Utils.IsChainedWithNext(alias, end))
                {
                    end++;
                }

                for(var j = start; j <= end; j++)
                {
                    commands[j].ChainGroup = nextChainGroup;
                }

                nextChainGroup++;
                i = end + 1;
            }
            else
            {
                commands[i].ChainGroup = 0;
                i++;
            }
        }
    }
}

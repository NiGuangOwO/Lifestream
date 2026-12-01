using Dalamud.Interface.Utility;
using ECommons.DalamudServices;
using ECommons.EzSharedDataManager;
using ECommons.ImGuiMethods;
using Dalamud.Bindings.ImGui;
using System;

namespace ECommons.Funding;
public static class PatreonBanner
{
    public static Func<bool> IsOfficialPlugin = () => false;
    public static string Text = "♥ 支持作者";
    public static string DonateLink => "https://www.patreon.com/NightmareXIV";
    public static void DrawRaw()
    {
        DrawButton();
    }

    private static uint ColorNormal
    {
        get
        {
            var vector1 = ImGuiEx.Vector4FromRGB(0x022594);
            var vector2 = ImGuiEx.Vector4FromRGB(0x940238);

            var gen = GradientColor.Get(vector1, vector2).ToUint();
            var data = EzSharedData.GetOrCreate<uint[]>("ECommonsPatreonBannerRandomColor", [gen]);
            if(!GradientColor.IsColorInRange(data[0].ToVector4(), vector1, vector2))
            {
                data[0] = gen;
            }
            return data[0];
        }
    }

    private static uint ColorHovered => ColorNormal;

    private static uint ColorActive => ColorNormal;

    private static readonly uint ColorText = 0xFFFFFFFF;

    public static void DrawButton()
    {
        ImGui.PushStyleColor(ImGuiCol.Button, ColorNormal);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, ColorHovered);
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, ColorActive);
        ImGui.PushStyleColor(ImGuiCol.Text, ColorText);
        if(ImGui.Button(Text))
        {
            GenericHelpers.ShellStart(DonateLink);
        }
        Popup();
        if(ImGui.IsItemHovered())
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        }
        ImGui.PopStyleColor(4);
    }

    public static void RightTransparentTab(string? text = null)
    {
        text ??= Text;
        var textWidth = ImGui.CalcTextSize(text).X;
        var spaceWidth = ImGui.CalcTextSize(" ").X;
        ImGui.BeginDisabled();
        ImGui.PushStyleVar(ImGuiStyleVar.Alpha, 0f);
        if(ImGui.BeginTabItem(" ".Repeat((int)MathF.Ceiling(textWidth / spaceWidth)), ImGuiTabItemFlags.Trailing))
        {
            ImGui.EndTabItem();
        }
        ImGui.PopStyleVar();
        ImGui.EndDisabled();
    }

    public static void DrawRight()
    {
        var cur = ImGui.GetCursorPos();
        ImGui.SetCursorPosX(cur.X + ImGui.GetContentRegionAvail().X - ImGuiHelpers.GetButtonSize(Text).X);
        DrawRaw();
        ImGui.SetCursorPos(cur);
    }

    private static string PatreonButtonTooltip => $"""
				如果你喜欢 {Svc.PluginInterface.Manifest.Name}，欢迎通过 Patreon 等渠道支持开发者。

				你的支持有助于插件持续更新。支持者可以优先提出功能请求、获得支持和试用新版，还可以参与功能投票。

				左键打开 Patreon。
				右键查看 Ko-fi 等其他选项。
				""";

    private static string SmallPatreonButtonTooltip => $"""
				如果你喜欢 {Svc.PluginInterface.Manifest.Name}，欢迎通过 Patreon 支持开发者。

				左键打开 Patreon。
				右键查看 Ko-fi 等其他选项。
				""";

    private static void Popup()
    {
        if(ImGui.IsItemHovered())
        {
            ImGui.BeginTooltip();
            ImGui.PushTextWrapPos(ImGui.GetFontSize() * 35f);
            ImGuiEx.Text(IsOfficialPlugin() ? SmallPatreonButtonTooltip : PatreonButtonTooltip);
            ImGui.PopTextWrapPos();
            ImGui.EndTooltip();
            ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            if(ImGui.IsMouseClicked(ImGuiMouseButton.Right))
            {
                ImGui.OpenPopup("NXPS");
            }
        }
        if(ImGui.BeginPopup("NXPS"))
        {
            if(ImGui.Selectable("在 Patreon 订阅"))
            {
                GenericHelpers.ShellStart("https://subscribe.nightmarexiv.org");
            }
            if(ImGui.Selectable("通过 Ko-fi 一次性捐助"))
            {
                GenericHelpers.ShellStart("https://donate.nightmarexiv.org");
            }
            if(ImGui.Selectable("使用加密货币捐助"))
            {
                GenericHelpers.ShellStart($"https://crypto.nightmarexiv.org/{(IsOfficialPlugin() ? "?" + Svc.PluginInterface.Manifest.Name : "")}");
            }
            if(!IsOfficialPlugin())
            {
                if(ImGui.Selectable("加入 NightmareXIV 的 Discord"))
                {
                    GenericHelpers.ShellStart("https://discord.nightmarexiv.org");
                }
                if(ImGui.Selectable("查看 NightmareXIV 的其他插件"))
                {
                    GenericHelpers.ShellStart("https://explore.nightmarexiv.org");
                }
            }
            ImGui.EndPopup();
        }
    }
}

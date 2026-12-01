using ECommons.Funding;
using ECommons.SimpleGui;

namespace Lifestream.GUI;

internal class MainGui : ConfigWindow
{
    private TitleBarButton CensorButton;
    public MainGui()
    {
        CensorButton = new()
        {
            Icon = !C.CensorConfig.Enabled ? FontAwesomeIcon.Eye : FontAwesomeIcon.EyeSlash,
            Click = x =>
            {
                if(x == ImGuiMouseButton.Left)
                {
                    C.CensorConfig.Enabled = !C.CensorConfig.Enabled;
                }

                CensorButton.Icon = !C.CensorConfig.Enabled ? FontAwesomeIcon.Eye : FontAwesomeIcon.EyeSlash;
            },
            IconOffset = new(1, 1),
            ShowTooltip = () => ImGuiEx.Tooltip("隐藏角色名称")
        };
        TitleBarButtons.Add(CensorButton);
    }

    public override void Draw()
    {
        PatreonBanner.DrawRight();
        ImGuiEx.EzTabBar("LifestreamTabs", PatreonBanner.Text,
            ("地址簿", TabAddressBook.Draw, null, true),
            ("房屋登记", UIHouseReg.Draw, null, true),
            ("自定义别名", TabCustomAlias.Draw, null, true),
            ("实用工具", TabUtility.Draw, null, true),
            ("设置", UISettings.Draw, null, true),
            ("帮助", DrawHelp, null, true),
            ("调试", UIDebug.Draw, ImGuiColors.DalamudGrey3, true)
            );
    }

    private static void DrawHelp()
    {
        ImGuiEx.TextWrapped(Lang.Help);
    }
}

using Godot;

namespace TowerDefense;

/// <summary>
/// 末日废土 UI 主题（与主菜单配色一致）：冷灰金属按钮 + 辐射绿 focus 描边 + 灰白文字。
/// 供游戏内代码 new 出来的面板（BuildPanel/TowerPanel）与 Label 复用，统一换掉暖色。
/// </summary>
public static class WastelandTheme
{
    /// <summary>辐射绿（强调）。</summary>
    public static readonly Color Accent = Color.FromHtml("#8dff3d");

    /// <summary>血红（危险）。</summary>
    public static readonly Color Danger = Color.FromHtml("#b0302a");

    /// <summary>灰白正文。</summary>
    public static readonly Color Text = Color.FromHtml("#d7d7d0");

    /// <summary>面板深灰背景。</summary>
    public static readonly Color PanelBg = Color.FromHtml("#23272c");

    /// <summary>构建按钮主题（normal/hover/pressed/focus/disabled）。</summary>
    public static Theme BuildPanelTheme()
    {
        var theme = new Theme();
        theme.SetStylebox("normal", "Button", MakeButtonBox("#2a2e33", "#17191c", 2));
        theme.SetStylebox("hover", "Button", MakeButtonBox("#383e45", "#17191c", 2));
        theme.SetStylebox("pressed", "Button", MakeButtonBox("#1f2328", "#17191c", 2));
        theme.SetStylebox("focus", "Button", MakeButtonBox("#2a2e33", "#8dff3d", 3));
        theme.SetStylebox("disabled", "Button", MakeButtonBox("#1b1e22", "#17191c", 2));
        theme.SetColor("font_color", "Button", Text);
        theme.SetColor("font_hover_color", "Button", Colors.White);
        theme.SetColor("font_pressed_color", "Button", Color.FromHtml("#a9a9a2"));
        theme.SetColor("font_disabled_color", "Button", Color.FromHtml("#6a6d70"));
        theme.SetFontSize("font_size", "Button", 16);
        return theme;
    }

    private static StyleBoxFlat MakeBox(string colorHex, int radius)
    {
        var box = new StyleBoxFlat();
        box.BgColor = Color.FromHtml(colorHex);
        box.CornerRadiusTopLeft = radius;
        box.CornerRadiusTopRight = radius;
        box.CornerRadiusBottomLeft = radius;
        box.CornerRadiusBottomRight = radius;
        return box;
    }

    private static StyleBoxFlat MakeButtonBox(string fillHex, string borderHex, int borderWidth)
    {
        var box = MakeBox(fillHex, 8);
        box.BorderColor = Color.FromHtml(borderHex);
        box.SetBorderWidthAll(borderWidth);
        box.ContentMarginLeft = 10f;
        box.ContentMarginRight = 10f;
        box.ContentMarginTop = 5f;
        box.ContentMarginBottom = 5f;
        return box;
    }
}

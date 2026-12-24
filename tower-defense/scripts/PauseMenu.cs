using Godot;
using System.Linq;

namespace TowerDefense;

/// <summary>
/// 暂停菜单：ESC 弹出/收起，弹出时暂停游戏（GetTree().Paused = true）。
/// 自身 ProcessMode.Always，保证暂停后仍能接收 ESC 与按钮点击。
/// 三个选项：继续游戏 / 回到主菜单 / 退出游戏；再按一次 ESC 等同「继续」。
/// </summary>
public partial class PauseMenu : Control
{
    private const string MainMenuScenePath = "res://scenes/main_menu.tscn";

    private Label _titleLabel;

    public override void _Ready()
    {
        // 关键：暂停后菜单自己仍要能收 ESC 和按钮点击，必须 Always。
        ProcessMode = ProcessModeEnum.Always;

        CacheNodes();
        ApplyTheme();
        ConnectButtons();

        if (OS.GetCmdlineUserArgs().Contains("--test-pause"))
        {
            GD.Print("[PauseMenu] --test-pause 测试桩：自动 暂停 → 恢复。");
            CallDeferred(nameof(RunPauseTest));
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is InputEventKey key && key.Pressed && key.Keycode == Key.Escape)
        {
            if (Visible)
            {
                Resume();
            }
            else
            {
                Pause();
            }
            GetViewport().SetInputAsHandled();
        }
    }

    private void Pause()
    {
        Visible = true;
        GetTree().Paused = true;
        GD.Print("[PauseMenu] 暂停游戏。");
    }

    private void Resume()
    {
        GetTree().Paused = false;
        Visible = false;
        GD.Print("[PauseMenu] 继续游戏。");
    }

    private void ReturnToMenu()
    {
        // 先恢复，否则切过去的主菜单也处于暂停态。
        GetTree().Paused = false;
        GD.Print("[PauseMenu] 回到主菜单。");
        GetTree().ChangeSceneToFile(MainMenuScenePath);
    }

    private void Quit()
    {
        GetTree().Paused = false;
        GD.Print("[PauseMenu] 退出游戏。");
        GetTree().Quit();
    }

    /// <summary>测试桩：显示菜单→暂停→恢复，验证逻辑不崩（headless 无法模拟 ESC）。</summary>
    private void RunPauseTest()
    {
        Pause();
        // CreateTimer 默认 processAlways=true，暂停后仍会触发，借此验证恢复逻辑。
        GetTree().CreateTimer(0.2).Timeout += () =>
        {
            GD.Print($"[PauseMenu] 测试桩：暂停中（Paused={GetTree().Paused}），开始恢复。");
            Resume();
        };
    }

    private void CacheNodes()
    {
        _titleLabel = GetNode<Label>("CenterContainer/Panel/Margin/VBox/Title");
    }

    private void ApplyTheme()
    {
        var theme = new Theme();

        // 复用 WastelandTheme 配色，与主菜单 / 游戏内面板统一（冷灰金属按钮 + 辐射绿 focus）。
        theme.SetStylebox("normal", "Button", MakeButtonBox(Color.FromHtml("#2a2e33"), Color.FromHtml("#17191c"), 2));
        theme.SetStylebox("hover", "Button", MakeButtonBox(Color.FromHtml("#383e45"), Color.FromHtml("#17191c"), 2));
        theme.SetStylebox("pressed", "Button", MakeButtonBox(Color.FromHtml("#1f2328"), Color.FromHtml("#17191c"), 2));
        theme.SetStylebox("focus", "Button", MakeButtonBox(Color.FromHtml("#2a2e33"), WastelandTheme.Accent, 3));
        theme.SetColor("font_color", "Button", WastelandTheme.Text);
        theme.SetColor("font_hover_color", "Button", Colors.White);
        theme.SetColor("font_pressed_color", "Button", Color.FromHtml("#a9a9a2"));
        theme.SetFontSize("font_size", "Button", 26);

        theme.SetStylebox("panel", "PanelContainer", MakePanelBox(WastelandTheme.PanelBg, 12));

        Theme = theme;

        // 标题用辐射绿强调。
        _titleLabel.AddThemeColorOverride("font_color", WastelandTheme.Accent);
    }

    private void ConnectButtons()
    {
        GetNode<Button>("CenterContainer/Panel/Margin/VBox/ResumeButton").Pressed += Resume;
        GetNode<Button>("CenterContainer/Panel/Margin/VBox/MenuButton").Pressed += ReturnToMenu;

        Button quitButton = GetNode<Button>("CenterContainer/Panel/Margin/VBox/QuitButton");
        quitButton.Pressed += Quit;
        ApplyDangerStyle(quitButton);
    }

    /// <summary>给「退出游戏」按钮套血红危险配色（与主菜单一致）。</summary>
    private static void ApplyDangerStyle(Button button)
    {
        button.AddThemeStyleboxOverride("normal", MakeButtonBox(WastelandTheme.Danger, Color.FromHtml("#701e19"), 2));
        button.AddThemeStyleboxOverride("hover", MakeButtonBox(Color.FromHtml("#c8403a"), Color.FromHtml("#701e19"), 2));
        button.AddThemeStyleboxOverride("pressed", MakeButtonBox(Color.FromHtml("#8a251f"), Color.FromHtml("#701e19"), 2));
        button.AddThemeStyleboxOverride("focus", MakeButtonBox(WastelandTheme.Danger, WastelandTheme.Accent, 3));
        button.AddThemeColorOverride("font_color", Color.FromHtml("#f3e5e0"));
        button.AddThemeColorOverride("font_hover_color", Colors.White);
        button.AddThemeColorOverride("font_pressed_color", Color.FromHtml("#d8b5ae"));
    }

    private static StyleBoxFlat MakeBox(Color color, int radius)
    {
        var box = new StyleBoxFlat();
        box.BgColor = color;
        box.CornerRadiusTopLeft = radius;
        box.CornerRadiusTopRight = radius;
        box.CornerRadiusBottomLeft = radius;
        box.CornerRadiusBottomRight = radius;
        return box;
    }

    private static StyleBoxFlat MakeButtonBox(Color fill, Color border, int borderWidth)
    {
        var box = MakeBox(fill, 8);
        box.BorderColor = border;
        box.SetBorderWidthAll(borderWidth);
        box.ContentMarginLeft = 20f;
        box.ContentMarginRight = 20f;
        box.ContentMarginTop = 8f;
        box.ContentMarginBottom = 8f;
        return box;
    }

    private static StyleBoxFlat MakePanelBox(Color color, int radius)
    {
        return MakeBox(color, radius);
    }
}

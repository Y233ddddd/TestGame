using Godot;
using System;

namespace TowerDefense;

/// <summary>
/// 主菜单：标题 + 开始游戏 / 设置(音量) / 操作说明 / 退出游戏。
/// 点「开始游戏」切到战场 main.tscn；音量调 AudioServer 主总线并持久化到 user://settings.cfg。
/// </summary>
public partial class MainMenu : Control
{
    private const string BattleScenePath = "res://scenes/main.tscn";
    private const string SettingsPath = "user://settings.cfg";

    private Control _settingsOverlay;
    private Control _helpOverlay;
    private HSlider _volumeSlider;

    public override void _Ready()
    {
        GD.Print("[MainMenu] 主菜单就绪。");
        ApplyTheme();
        CacheNodes();
        ConnectButtons();

        _volumeSlider.Value = LoadVolume();

        if (OS.GetCmdlineUserArgs().Contains("--test-start"))
        {
            GD.Print("[MainMenu] --test-start 测试桩：自动开始，验证切换链路。");
            CallDeferred(nameof(OnStartPressed));
        }
    }

    /// <summary>构建按钮多态样式（normal/hover/pressed/focus）与面板背景，子节点自动继承。末日冷峻配色。</summary>
    private void ApplyTheme()
    {
        var theme = new Theme();

        // 按钮多态：冷灰金属底 + 圆角 + 描边；focus 用辐射绿描边强调。
        theme.SetStylebox("normal", "Button", MakeButtonBox("#2a2e33", "#17191c", 2));
        theme.SetStylebox("hover", "Button", MakeButtonBox("#383e45", "#17191c", 2));
        theme.SetStylebox("pressed", "Button", MakeButtonBox("#1f2328", "#17191c", 2));
        theme.SetStylebox("focus", "Button", MakeButtonBox("#2a2e33", "#8dff3d", 3));
        theme.SetColor("font_color", "Button", Color.FromHtml("#d7d7d0"));
        theme.SetColor("font_hover_color", "Button", Colors.White);
        theme.SetColor("font_pressed_color", "Button", Color.FromHtml("#a9a9a2"));
        theme.SetFontSize("font_size", "Button", 26);

        // 面板背景：深灰（锈蚀金属冷灰）。
        theme.SetStylebox("panel", "PanelContainer", MakePanelBox("#23272c", 12));

        Theme = theme;
    }

    /// <summary>构建圆角背景盒（不含内容边距）。</summary>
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

    /// <summary>按钮盒：圆角 + 描边 + 文字内边距。</summary>
    private static StyleBoxFlat MakeButtonBox(string fillHex, string borderHex, int borderWidth)
    {
        var box = MakeBox(fillHex, 8);
        box.BorderColor = Color.FromHtml(borderHex);
        box.SetBorderWidthAll(borderWidth);
        box.ContentMarginLeft = 20f;
        box.ContentMarginRight = 20f;
        box.ContentMarginTop = 8f;
        box.ContentMarginBottom = 8f;
        return box;
    }

    /// <summary>面板盒：圆角背景，无内边距（留白交给 MarginContainer）。</summary>
    private static StyleBoxFlat MakePanelBox(string colorHex, int radius)
    {
        return MakeBox(colorHex, radius);
    }

    /// <summary>给「退出游戏」按钮套血红危险配色（区别于普通按钮）。</summary>
    private static void ApplyDangerStyle(Button button)
    {
        button.AddThemeStyleboxOverride("normal", MakeButtonBox("#b0302a", "#701e19", 2));
        button.AddThemeStyleboxOverride("hover", MakeButtonBox("#c8403a", "#701e19", 2));
        button.AddThemeStyleboxOverride("pressed", MakeButtonBox("#8a251f", "#701e19", 2));
        button.AddThemeStyleboxOverride("focus", MakeButtonBox("#b0302a", "#8dff3d", 3));
        button.AddThemeColorOverride("font_color", Color.FromHtml("#f3e5e0"));
        button.AddThemeColorOverride("font_hover_color", Colors.White);
        button.AddThemeColorOverride("font_pressed_color", Color.FromHtml("#d8b5ae"));
    }

    private void CacheNodes()
    {
        _settingsOverlay = GetNode<Control>("SettingsOverlay");
        _helpOverlay = GetNode<Control>("HelpOverlay");
        _volumeSlider = GetNode<HSlider>("SettingsOverlay/CenterContainer/Panel/Margin/VBox/VolumeRow/VolumeSlider");
    }

    private void ConnectButtons()
    {
        GetNode<Button>("CenterContainer/VBoxContainer/StartButton").Pressed += OnStartPressed;
        GetNode<Button>("CenterContainer/VBoxContainer/SettingsButton").Pressed += () => _settingsOverlay.Visible = true;
        GetNode<Button>("CenterContainer/VBoxContainer/HelpButton").Pressed += () => _helpOverlay.Visible = true;
        Button quitButton = GetNode<Button>("CenterContainer/VBoxContainer/QuitButton");
        quitButton.Pressed += OnQuitPressed;
        ApplyDangerStyle(quitButton);

        GetNode<Button>("SettingsOverlay/CenterContainer/Panel/Margin/VBox/CloseButton").Pressed += () => _settingsOverlay.Visible = false;
        GetNode<Button>("HelpOverlay/CenterContainer/Panel/Margin/VBox/CloseButton").Pressed += () => _helpOverlay.Visible = false;

        _volumeSlider.ValueChanged += OnVolumeChanged;
    }

    private void OnStartPressed()
    {
        GD.Print("[MainMenu] 开始游戏，切换战场场景。");
        GetTree().ChangeSceneToFile(BattleScenePath);
    }

    private void OnQuitPressed()
    {
        GD.Print("[MainMenu] 退出游戏。");
        GetTree().Quit();
    }

    private void OnVolumeChanged(double value)
    {
        int masterIndex = AudioServer.GetBusIndex("Master");
        AudioServer.SetBusVolumeDb(masterIndex, Mathf.LinearToDb((float)value));
        SaveVolume((float)value);
    }

    private float LoadVolume()
    {
        try
        {
            var config = new ConfigFile();
            if (config.Load(SettingsPath) == Error.Ok)
            {
                return (float)config.GetValue("audio", "master_volume", 1.0).AsDouble();
            }
        }
        catch (Exception e)
        {
            GD.PrintErr($"[MainMenu] 读取音量设置失败：{e.Message}");
        }
        return 1.0f;
    }

    private void SaveVolume(float value)
    {
        try
        {
            var config = new ConfigFile();
            config.SetValue("audio", "master_volume", value);
            config.Save(SettingsPath);
        }
        catch (Exception e)
        {
            GD.PrintErr($"[MainMenu] 保存音量设置失败：{e.Message}");
        }
    }
}

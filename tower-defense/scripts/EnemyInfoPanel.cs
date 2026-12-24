using Godot;

namespace TowerDefense;

/// <summary>
/// 敌人信息面板：底部显示选中丧尸的种类与实时血量（当前/最大）。
/// 持有选中敌人引用，_Process 里实时读取；敌人死亡失效则清空显示。
/// </summary>
public partial class EnemyInfoPanel : CanvasLayer
{
    private Label _label;
    private Enemy _selected;

    public override void _Ready()
    {
        _label = new Label();
        _label.Position = new Vector2(20f, 650f);
        _label.AddThemeFontSizeOverride("font_size", 26);
        _label.AddThemeColorOverride("font_color", WastelandTheme.Text);
        _label.Visible = false;
        AddChild(_label);
    }

    /// <summary>选中一个敌人并开始显示。</summary>
    public void Select(Enemy enemy)
    {
        _selected = enemy;
        _label.Visible = true;
    }

    /// <summary>取消选中并隐藏。</summary>
    public void Clear()
    {
        _selected = null;
        _label.Visible = false;
    }

    public override void _Process(double delta)
    {
        if (_selected == null || !GodotObject.IsInstanceValid(_selected) || _selected.IsQueuedForDeletion())
        {
            _selected = null;
            _label.Visible = false;
            return;
        }
        _label.Text = $"{Enemy.DisplayName(_selected.Type)} 血量 {Mathf.CeilToInt(_selected.Health)}/{Mathf.CeilToInt(_selected.MaxHealth)}";
    }
}

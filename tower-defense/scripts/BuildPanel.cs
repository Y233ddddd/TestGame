using Godot;

namespace TowerDefense;

/// <summary>
/// 选塔面板：3 个按钮（箭塔/炮塔/法师），点按钮发 TowerSelected 信号通知建塔类型。
/// </summary>
public partial class BuildPanel : Control
{
    /// <summary>选中塔类型信号（以 int 传递，接收端再转回枚举）。</summary>
    [Signal] public delegate void TowerSelectedEventHandler(int type);

    public override void _Ready()
    {
        AddTowerButton("箭塔 (60 金)", TowerType.Arrow, 0);
        AddTowerButton("炮塔 (100 金)", TowerType.Cannon, 1);
        AddTowerButton("法师 (80 金)", TowerType.Mage, 2);
    }

    private void AddTowerButton(string text, TowerType type, int index)
    {
        var button = new Button();
        button.Text = text;
        button.Position = new Vector2(0f, index * 40f);
        button.Size = new Vector2(180f, 34f);
        button.Pressed += () => EmitSignal(SignalName.TowerSelected, (int)type);
        AddChild(button);
    }
}

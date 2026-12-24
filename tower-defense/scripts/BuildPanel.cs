using Godot;

namespace TowerDefense;

/// <summary>
/// 选塔面板：3 个按钮（机枪哨塔/榴弹炮塔/狙击塔），点按钮发 TowerSelected 信号通知建塔类型。
/// </summary>
public partial class BuildPanel : Control
{
    /// <summary>选中塔类型信号（以 int 传递，接收端再转回枚举）。</summary>
    [Signal] public delegate void TowerSelectedEventHandler(int type);

    public override void _Ready()
    {
        Theme = WastelandTheme.BuildPanelTheme();
        AddTowerButton("机枪哨塔 (60 废料)", TowerType.MachineGun, 0);
        AddTowerButton("榴弹炮塔 (100 废料)", TowerType.Grenade, 1);
        AddTowerButton("狙击塔 (80 废料)", TowerType.Sniper, 2);
    }

    private void AddTowerButton(string text, TowerType type, int index)
    {
        var button = new Button();
        button.Text = text;
        button.Position = new Vector2(0f, index * 40f);
        button.Size = new Vector2(200f, 34f);
        button.Pressed += () => EmitSignal(SignalName.TowerSelected, (int)type);
        AddChild(button);
    }
}

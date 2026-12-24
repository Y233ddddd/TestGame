using Godot;

namespace TowerDefense;

/// <summary>
/// 升级/卖塔面板：显示塔类型+等级，升级按钮（满级禁用、显示费用）、卖塔按钮（显示返还金额）。
/// </summary>
public partial class TowerPanel : Control
{
    [Signal] public delegate void UpgradeClickedEventHandler();
    [Signal] public delegate void SellClickedEventHandler();

    private Label _infoLabel;
    private Button _upgradeButton;
    private Button _sellButton;

    public override void _Ready()
    {
        _infoLabel = new Label();
        _infoLabel.Position = new Vector2(0f, 0f);
        _infoLabel.AddThemeFontSizeOverride("font_size", 18);
        AddChild(_infoLabel);

        _upgradeButton = new Button();
        _upgradeButton.Position = new Vector2(0f, 32f);
        _upgradeButton.Size = new Vector2(180f, 34f);
        _upgradeButton.Pressed += () => EmitSignal(SignalName.UpgradeClicked);
        AddChild(_upgradeButton);

        _sellButton = new Button();
        _sellButton.Position = new Vector2(0f, 70f);
        _sellButton.Size = new Vector2(180f, 34f);
        _sellButton.Pressed += () => EmitSignal(SignalName.SellClicked);
        AddChild(_sellButton);
    }

    /// <summary>按给定塔刷新面板显示（类型/等级/伤害、升级费、卖价）。</summary>
    public void Refresh(Tower tower)
    {
        string typeName = tower.Type switch
        {
            TowerType.Arrow => "箭塔",
            TowerType.Cannon => "炮塔",
            TowerType.Mage => "法师",
            _ => "塔",
        };
        _infoLabel.Text = $"{typeName} Lv{tower.Level}  伤害 {tower.Damage:0}";

        if (tower.IsMaxLevel)
        {
            _upgradeButton.Text = "已满级";
            _upgradeButton.Disabled = true;
        }
        else
        {
            _upgradeButton.Text = $"升级 ({tower.GetUpgradeCost()} 金)";
            _upgradeButton.Disabled = false;
        }

        int refund = (int)Mathf.Round(tower.TotalSpent * 0.7f);
        _sellButton.Text = $"卖塔 (+{refund} 金)";
    }
}

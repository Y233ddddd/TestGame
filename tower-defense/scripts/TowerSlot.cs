using Godot;

namespace TowerDefense;

/// <summary>
/// 塔位：记录建塔状态、可建造指定类型的塔。
/// 点击检测由 GameManager 用鼠标坐标距离判断（不依赖 Area2D 物理拾取，更可靠）。
/// </summary>
public partial class TowerSlot : Area2D
{
    /// <summary>点击命中半径（像素）。</summary>
    public const float ClickRadius = 24f;

    /// <summary>塔场景（运行时由 GameManager 注入）。</summary>
    [Export] public PackedScene TowerScene { get; set; }

    public Tower Tower { get; private set; }
    public bool IsBuilt => Tower != null;

    /// <summary>在此塔位建造指定类型的塔。</summary>
    public void BuildTower(TowerType type)
    {
        if (IsBuilt || TowerScene == null)
        {
            return;
        }

        Tower tower = TowerScene.Instantiate<Tower>();
        tower.Type = type;
        tower.Position = Vector2.Zero;
        AddChild(tower);
        Tower = tower;
    }
}

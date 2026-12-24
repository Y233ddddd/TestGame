using Godot;

namespace TowerDefense;

/// <summary>
/// M0 里程碑：项目骨架入口脚本，挂载在 Main 场景根节点上。
/// </summary>
public partial class GameManager : Node2D
{
    public override void _Ready()
    {
        GD.Print("[TowerDefense] M0 skeleton ready.");
    }
}

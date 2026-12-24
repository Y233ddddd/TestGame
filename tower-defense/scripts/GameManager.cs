using Godot;

namespace TowerDefense;

/// <summary>
/// 游戏统筹：M1 阶段负责挂载地图、启动波次管理。
/// 地图与 WaveManager 已在 main.tscn 中挂好，这里做初始化与启动。
/// </summary>
public partial class GameManager : Node2D
{
    private Path _map;
    private WaveManager _waveManager;

    public override void _Ready()
    {
        GD.Print("[TowerDefense] M1 启动：加载地图与波次。");

        // 地图（Path 节点，负责绘制路径与塔位）
        _map = GetNodeOrNull<Path>("Map");
        if (_map == null)
        {
            GD.PrintErr("[GameManager] 未找到 Map 节点（Path）。");
        }

        // 波次管理
        _waveManager = GetNodeOrNull<WaveManager>("WaveManager");
        if (_waveManager == null)
        {
            GD.PrintErr("[GameManager] 未找到 WaveManager 节点。");
            return;
        }

        _waveManager.Start();
    }
}

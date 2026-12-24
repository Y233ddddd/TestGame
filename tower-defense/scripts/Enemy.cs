using Godot;

namespace TowerDefense;

/// <summary>
/// 敌人：沿固定路径点匀速前进，到达终点后自行销毁。
/// 血量 / 掉落字段先备好，供 M2 的受击、死亡、掉落结算使用。
/// </summary>
public partial class Enemy : Node2D
{
    /// <summary>最大血量。</summary>
    [Export] public float MaxHealth { get; set; } = 80f;

    /// <summary>移动速度（像素/秒）。</summary>
    [Export] public float Speed { get; set; } = 60f;

    /// <summary>击杀掉落金币（M2 才结算）。</summary>
    [Export] public int DropGold { get; set; } = 10;

    /// <summary>当前血量（M2 受击扣血用）。</summary>
    public float Health { get; private set; }

    private Vector2[] _path;
    private int _targetIndex = 0; // 下一个要到达的路径点下标

    public override void _Ready()
    {
        Health = MaxHealth;
        _path = Path.Waypoints;
        if (_path.Length > 0)
        {
            GlobalPosition = _path[0];
        }
        _targetIndex = 1; // 从第二个点开始移动
    }

    public override void _Process(double delta)
    {
        if (_path == null || _targetIndex >= _path.Length)
        {
            return;
        }

        Vector2 target = _path[_targetIndex];
        Vector2 toTarget = target - GlobalPosition;
        float step = Speed * (float)delta;
        float distance = toTarget.Length();

        if (distance <= step)
        {
            GlobalPosition = target;
            _targetIndex++;

            if (_targetIndex >= _path.Length)
            {
                OnReachedEnd();
            }
        }
        else
        {
            GlobalPosition += toTarget / distance * step;
        }
    }

    /// <summary>到达路径终点：打印日志并销毁自身。</summary>
    private void OnReachedEnd()
    {
        GD.Print("[Enemy] 到达终点，销毁自身。");
        QueueFree();
    }
}

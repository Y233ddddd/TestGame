using Godot;

namespace TowerDefense;

/// <summary>
/// 敌人：沿固定路径点匀速前进，到达终点视为漏怪（发 Leaked）。
/// 加入 "enemies" 分组供塔索敌与点击选中，支持受击扣血、死亡掉钱、选中高亮。
/// </summary>
public partial class Enemy : Node2D
{
    /// <summary>点击命中半径（像素）。</summary>
    public const float ClickRadius = 20f;

    /// <summary>最大血量。</summary>
    [Export] public float MaxHealth { get; set; } = 80f;

    /// <summary>移动速度（像素/秒）。</summary>
    [Export] public float Speed { get; set; } = 60f;

    /// <summary>击杀掉落金币。</summary>
    [Export] public int DropGold { get; set; } = 10;

    /// <summary>当前血量。</summary>
    public float Health { get; private set; }

    /// <summary>敌人死亡信号，携带掉落金币数额。</summary>
    [Signal] public delegate void DiedEventHandler(int gold);

    /// <summary>敌人漏怪信号（到达终点）。</summary>
    [Signal] public delegate void LeakedEventHandler();

    private Vector2[] _path;
    private int _targetIndex = 0; // 下一个要到达的路径点下标
    private bool _dead = false;

    private bool _selected = false;
    /// <summary>是否被玩家选中（高亮显示）。</summary>
    public bool Selected
    {
        get => _selected;
        set
        {
            if (_selected == value)
            {
                return;
            }
            _selected = value;
            QueueRedraw();
        }
    }

    public override void _Ready()
    {
        Health = MaxHealth;
        _path = Path.Waypoints;
        AddToGroup("enemies");
        if (_path.Length > 0)
        {
            GlobalPosition = _path[0];
        }
        _targetIndex = 1; // 从第二个点开始移动
    }

    public override void _Process(double delta)
    {
        if (_dead || _path == null || _targetIndex >= _path.Length)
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

    /// <summary>受到伤害：扣血，血量归零则死亡掉钱并销毁。</summary>
    public void TakeDamage(float damage)
    {
        if (_dead)
        {
            return;
        }
        Health -= damage;
        if (Health <= 0f)
        {
            _dead = true;
            RemoveFromGroup("enemies");
            EmitSignal(SignalName.Died, DropGold);
            QueueFree();
        }
    }

    /// <summary>到达路径终点：视为漏怪，发 Leaked 信号并销毁。</summary>
    private void OnReachedEnd()
    {
        _dead = true;
        RemoveFromGroup("enemies");
        EmitSignal(SignalName.Leaked);
        GD.Print("[Enemy] 到达终点（漏怪）。");
        QueueFree();
    }

    public override void _Draw()
    {
        if (Selected)
        {
            DrawArc(Vector2.Zero, 16f, 0f, Mathf.Tau, 32, new Color(1f, 1f, 0.2f), 3f);
        }
    }
}

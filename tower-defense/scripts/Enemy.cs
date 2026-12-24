using Godot;

namespace TowerDefense;

/// <summary>丧尸种类。</summary>
public enum EnemyType
{
    Normal, // 普通丧尸：基础
    Fast,   // 快速丧尸：快而脆
    Tank,   // 肉盾丧尸：血厚慢速
}

/// <summary>
/// 敌人（丧尸）：沿固定路径点匀速前进，到达终点视为漏怪（发 Leaked）。
/// 宽路面多列并排：每个敌人随机选一条车道（-1/0/+1），按车道偏移后的路径行走。
/// 三种丧尸（普通/快速/肉盾）数值由 WaveManager 注入；加入 "enemies" 分组供塔索敌与点击选中。
/// </summary>
public partial class Enemy : Node2D
{
    /// <summary>点击命中半径（像素）。</summary>
    public const float ClickRadius = 20f;

    /// <summary>丧尸种类。</summary>
    [Export] public EnemyType Type { get; set; } = EnemyType.Normal;

    /// <summary>最大血量。</summary>
    [Export] public float MaxHealth { get; set; } = 80f;

    /// <summary>移动速度（像素/秒）。</summary>
    [Export] public float Speed { get; set; } = 60f;

    /// <summary>击杀掉落废料。</summary>
    [Export] public int DropGold { get; set; } = 10;

    /// <summary>当前血量。</summary>
    public float Health { get; private set; }

    /// <summary>敌人死亡信号，携带掉落废料数额。</summary>
    [Signal] public delegate void DiedEventHandler(int gold);

    /// <summary>敌人漏怪信号（到达终点）。</summary>
    [Signal] public delegate void LeakedEventHandler();

    /// <summary>车道随机数生成器（种子只初始化一次，保证每次运行车道分布随机）。</summary>
    private static readonly RandomNumberGenerator LaneRng = NewLaneRng();

    private Vector2[] _path;
    private int _targetIndex = 0; // 下一个要到达的路径点下标
    private bool _dead = false;
    private int _laneOffset = 0;  // 车道偏移 -1/0/+1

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

    /// <summary>丧尸中文名（供面板/日志统一换皮文案）。</summary>
    public static string DisplayName(EnemyType type) => type switch
    {
        EnemyType.Fast => "快速丧尸",
        EnemyType.Tank => "肉盾丧尸",
        _ => "普通丧尸",
    };

    /// <summary>丧尸身体颜色（灰绿色系，按种类区分）。</summary>
    public static Color BodyColor(EnemyType type) => type switch
    {
        EnemyType.Fast => new Color(0.58f, 0.70f, 0.40f),
        EnemyType.Tank => new Color(0.30f, 0.38f, 0.30f),
        _ => new Color(0.45f, 0.52f, 0.38f),
    };

    private static RandomNumberGenerator NewLaneRng()
    {
        var rng = new RandomNumberGenerator();
        rng.Randomize();
        return rng;
    }

    public override void _Ready()
    {
        Health = MaxHealth;
        _laneOffset = LaneRng.RandiRange(-1, 1);
        _path = BuildLanePath(_laneOffset);
        AddToGroup("enemies");
        ApplyVisual();
        if (_path.Length > 0)
        {
            GlobalPosition = _path[0];
        }
        _targetIndex = 1; // 从第二个点开始移动
    }

    /// <summary>按种类调整丧尸外观：身体颜色 + 尺寸（快速小、肉盾大）。</summary>
    private void ApplyVisual()
    {
        Polygon2D body = GetNodeOrNull<Polygon2D>("Body");
        if (body == null)
        {
            return;
        }
        body.Color = BodyColor(Type);
        float scale = Type switch
        {
            EnemyType.Fast => 0.85f,
            EnemyType.Tank => 1.35f,
            _ => 1.0f,
        };
        body.Scale = new Vector2(scale, scale);
    }

    /// <summary>选中高亮半径（随身体尺寸变化）。</summary>
    private float VisualRadius => Type switch
    {
        EnemyType.Fast => 12f,
        EnemyType.Tank => 20f,
        _ => 16f,
    };

    /// <summary>按车道偏移计算偏移后的路径点：每个点沿所在段法向量平移 laneOffset * LaneWidth。</summary>
    private static Vector2[] BuildLanePath(int laneOffset)
    {
        Vector2[] result = new Vector2[Path.Waypoints.Length];
        for (int i = 0; i < Path.Waypoints.Length; i++)
        {
            int seg = Mathf.Min(i, Path.Waypoints.Length - 2);
            Vector2 dir = (Path.Waypoints[seg + 1] - Path.Waypoints[seg]).Normalized();
            Vector2 normal = new Vector2(-dir.Y, dir.X);
            result[i] = Path.Waypoints[i] + normal * (laneOffset * Path.LaneWidth);
        }
        return result;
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
            DrawArc(Vector2.Zero, VisualRadius, 0f, Mathf.Tau, 32, new Color(0.55f, 1f, 0.24f), 3f);
        }
    }
}

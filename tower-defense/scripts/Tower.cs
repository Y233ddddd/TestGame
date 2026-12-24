using Godot;

namespace TowerDefense;

/// <summary>塔类型。</summary>
public enum TowerType
{
    Arrow,  // 箭塔：单体、高射速
    Cannon, // 炮塔：范围溅射
    Mage,   // 法师：高伤、远射程
}

/// <summary>
/// 塔：索敌、攻击、发射子弹/炮弹。
/// M2 只实现 L1；L2/L3 数值与升级费用已写入，为 M3 升级预留。
/// </summary>
public partial class Tower : Node2D
{
    /// <summary>炮塔溅射半径（像素）。</summary>
    public const float SplashRadius = 70f;

    /// <summary>三种塔的造价（按 TowerType 枚举顺序）。</summary>
    public static readonly int[] Costs = { 60, 100, 80 };

    /// <summary>三种塔的升级费用（L1→L2、L2→L3）。</summary>
    public static readonly int[,] UpgradeCosts =
    {
        { 40, 60 }, // 箭塔
        { 60, 90 }, // 炮塔
        { 50, 80 }, // 法师
    };

    /// <summary>三级伤害（[类型][等级-1]）。</summary>
    private static readonly float[][] DamageByType =
    {
        new float[] { 20f, 35f, 55f },   // 箭塔
        new float[] { 35f, 60f, 90f },   // 炮塔
        new float[] { 40f, 70f, 110f },  // 法师
    };

    /// <summary>攻击间隔（秒，按类型）。</summary>
    private static readonly float[] AttackIntervalByType = { 0.5f, 1.5f, 1.0f };

    /// <summary>射程（像素，按类型）。</summary>
    private static readonly float[] RangeByType = { 180f, 160f, 220f };

    [Export] public TowerType Type { get; set; } = TowerType.Arrow;
    [Export] public PackedScene ProjectileScene { get; set; }

    public int Level { get; private set; } = 1;
    public float Damage { get; private set; }
    public float AttackInterval { get; private set; }
    public float Range { get; private set; }

    private float _cooldown = 0f;

    public override void _Ready()
    {
        if (ProjectileScene == null)
        {
            ProjectileScene = GD.Load<PackedScene>("res://scenes/projectile.tscn");
        }
        ApplyLevel(Level);
        QueueRedraw();
    }

    private void ApplyLevel(int level)
    {
        Level = level;
        int typeIdx = (int)Type;
        Damage = DamageByType[typeIdx][level - 1];
        AttackInterval = AttackIntervalByType[typeIdx];
        Range = RangeByType[typeIdx];
    }

    public override void _Process(double delta)
    {
        _cooldown -= (float)delta;
        if (_cooldown > 0f)
        {
            return;
        }

        Enemy target = FindTarget();
        if (target == null)
        {
            return;
        }

        _cooldown = AttackInterval;
        Fire(target);
    }

    /// <summary>在射程内找最近的敌人。</summary>
    private Enemy FindTarget()
    {
        Enemy best = null;
        float bestDistance = float.MaxValue;

        foreach (Node node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node is not Enemy enemy)
            {
                continue;
            }
            if (!GodotObject.IsInstanceValid(enemy) || enemy.IsQueuedForDeletion())
            {
                continue;
            }
            float distance = GlobalPosition.DistanceTo(enemy.GlobalPosition);
            if (distance <= Range && distance < bestDistance)
            {
                bestDistance = distance;
                best = enemy;
            }
        }
        return best;
    }

    /// <summary>朝目标发射子弹/炮弹。</summary>
    private void Fire(Enemy target)
    {
        if (ProjectileScene == null)
        {
            GD.PrintErr("[Tower] ProjectileScene 未设置，无法攻击。");
            return;
        }

        Node currentScene = GetTree().CurrentScene;
        if (currentScene == null)
        {
            GD.PrintErr("[Tower] 无法获取当前场景，子弹发射失败。");
            return;
        }

        Projectile projectile = ProjectileScene.Instantiate<Projectile>();
        currentScene.AddChild(projectile);
        projectile.GlobalPosition = GlobalPosition;
        projectile.Init(target, Damage, Type == TowerType.Cannon);
    }

    public override void _Draw()
    {
        Color body = Type switch
        {
            TowerType.Arrow => new Color(0.25f, 0.75f, 0.35f),
            TowerType.Cannon => new Color(0.65f, 0.4f, 0.25f),
            TowerType.Mage => new Color(0.55f, 0.4f, 0.85f),
            _ => new Color(0.5f, 0.5f, 0.5f),
        };
        DrawCircle(Vector2.Zero, 14f, body);
        DrawArc(Vector2.Zero, 14f, 0f, Mathf.Tau, 24, new Color(0.1f, 0.1f, 0.1f), 2f);
    }
}

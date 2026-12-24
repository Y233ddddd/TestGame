using Godot;

namespace TowerDefense;

/// <summary>塔类型。</summary>
public enum TowerType
{
    MachineGun, // 机枪哨塔：单体、高射速
    Grenade,    // 榴弹炮塔：范围溅射
    Sniper,     // 狙击塔：高伤、远射程
}

/// <summary>
/// 塔：索敌、攻击、发射子弹/炮弹。
/// 支持 3 级升级（只提升伤害，攻速/射程按类型固定），累计投入用于卖塔返还。
/// </summary>
public partial class Tower : Node2D
{
    /// <summary>榴弹炮塔溅射半径（像素）。</summary>
    public const float SplashRadius = 70f;

    /// <summary>最高等级。</summary>
    public const int MaxLevel = 3;

    /// <summary>三种塔的造价（按 TowerType 枚举顺序）。</summary>
    public static readonly int[] Costs = { 60, 100, 80 };

    /// <summary>三种塔的升级费用（L1→L2、L2→L3）。</summary>
    public static readonly int[,] UpgradeCosts =
    {
        { 40, 60 }, // 机枪哨塔
        { 60, 90 }, // 榴弹炮塔
        { 50, 80 }, // 狙击塔
    };

    /// <summary>三级伤害（[类型][等级-1]）。</summary>
    private static readonly float[][] DamageByType =
    {
        new float[] { 20f, 35f, 55f },   // 机枪哨塔
        new float[] { 35f, 60f, 90f },   // 榴弹炮塔
        new float[] { 40f, 70f, 110f },  // 狙击塔
    };

    /// <summary>攻击间隔（秒，按类型）。</summary>
    private static readonly float[] AttackIntervalByType = { 0.5f, 1.5f, 1.0f };

    /// <summary>射程（像素，按类型）。</summary>
    private static readonly float[] RangeByType = { 180f, 160f, 220f };

    [Export] public TowerType Type { get; set; } = TowerType.MachineGun;
    [Export] public PackedScene ProjectileScene { get; set; }

    public int Level { get; private set; } = 1;
    public float Damage { get; private set; }
    public float AttackInterval { get; private set; }
    public float Range { get; private set; }

    /// <summary>累计投入（造价 + 升级费），卖塔按它返 70%。</summary>
    public int TotalSpent { get; private set; } = 0;

    public bool IsMaxLevel => Level >= MaxLevel;

    private float _cooldown = 0f;

    /// <summary>塔的中文显示名（供面板/日志统一换皮文案）。</summary>
    public static string DisplayName(TowerType type) => type switch
    {
        TowerType.MachineGun => "机枪哨塔",
        TowerType.Grenade => "榴弹炮塔",
        TowerType.Sniper => "狙击塔",
        _ => "哨塔",
    };

    public override void _Ready()
    {
        if (ProjectileScene == null)
        {
            ProjectileScene = GD.Load<PackedScene>("res://scenes/projectile.tscn");
        }
        TotalSpent = Costs[(int)Type];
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

    /// <summary>当前升到下一级所需的费用；满级返回 0。</summary>
    public int GetUpgradeCost()
    {
        if (Level >= MaxLevel)
        {
            return 0;
        }
        return UpgradeCosts[(int)Type, Level - 1];
    }

    /// <summary>升级一级：累计投入增加、只提升伤害（攻速/射程固定）。</summary>
    public void Upgrade()
    {
        if (Level >= MaxLevel)
        {
            return;
        }
        TotalSpent += GetUpgradeCost();
        ApplyLevel(Level + 1);
        QueueRedraw();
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
        projectile.Init(target, Damage, Type == TowerType.Grenade);
    }

    public override void _Draw()
    {
        // 末日哨塔配色：灰/金属冷色，随等级加深。
        Color body = Type switch
        {
            TowerType.MachineGun => new Color(0.42f, 0.45f, 0.50f),
            TowerType.Grenade => new Color(0.45f, 0.47f, 0.38f),
            TowerType.Sniper => new Color(0.36f, 0.50f, 0.54f),
            _ => new Color(0.45f, 0.45f, 0.45f),
        };
        // 升级可见变化：圆半径随等级 +2，颜色随等级变深。
        float radius = 14f + (Level - 1) * 2f; // L1=14、L2=16、L3=18
        body = body.Darkened((Level - 1) * 0.12f);
        DrawCircle(Vector2.Zero, radius, body);
        DrawArc(Vector2.Zero, radius, 0f, Mathf.Tau, 24, new Color(0.1f, 0.1f, 0.1f), 2f);
    }
}

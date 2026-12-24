using Godot;

namespace TowerDefense;

/// <summary>
/// 波次管理：按波次表定时实例化丧尸，共 8 波。
/// 同波敌人间隔约 0.8 秒，波与波之间间隔约 4 秒（留足消化时间）。
/// 三种丧尸混编：前期普通为主、中期混入快速、后期混入肉盾；数值随波递增（血量 ×1.18、速度 +2、掉落 +2）。
/// </summary>
public partial class WaveManager : Node2D
{
    /// <summary>生成一个敌人时发出，携带该敌人引用（供 GameManager 绑定信号）。</summary>
    [Signal] public delegate void EnemySpawnedEventHandler(Enemy enemy);

    /// <summary>每波开始时发出，携带该波下标（0 起，供 HUD 显示波次）。</summary>
    [Signal] public delegate void WaveStartedEventHandler(int waveIndex);

    /// <summary>每波生成完毕时发出，携带该波下标（0 起，供 GameManager 发通关奖励）。</summary>
    [Signal] public delegate void WaveCompletedEventHandler(int waveIndex);

    /// <summary>敌人场景；场景里未指定时用默认路径加载。</summary>
    [Export] public PackedScene EnemyScene { get; set; }

    /// <summary>8 波各自的敌人数量。</summary>
    private static readonly int[] WaveCounts = { 5, 6, 8, 10, 12, 14, 16, 18 };

    /// <summary>每波三种丧尸的数量（普通/快速/肉盾），与 WaveCounts 逐波求和一致。</summary>
    private static readonly (int normal, int fast, int tank)[] WaveComposition =
    {
        (5, 0, 0),  // 第1波：普通
        (6, 0, 0),  // 第2波：普通
        (6, 2, 0),  // 第3波：混入快速
        (7, 3, 0),  // 第4波
        (8, 4, 0),  // 第5波
        (9, 3, 2),  // 第6波：混入肉盾
        (8, 4, 4),  // 第7波
        (8, 4, 6),  // 第8波
    };

    /// <summary>三种丧尸的基础数值（血量/速度/掉落），按 EnemyType 枚举顺序。</summary>
    private static readonly (float hp, float speed, int drop)[] BaseStats =
    {
        (80f, 60f, 10),   // 普通丧尸
        (45f, 110f, 8),   // 快速丧尸
        (220f, 35f, 20),  // 肉盾丧尸
    };

    /// <summary>同波敌人出生间隔（秒）。</summary>
    private const float SpawnInterval = 0.8f;

    /// <summary>波与波之间的间隔（秒）。</summary>
    private const float WaveInterval = 4.0f;

    private bool _started = false;    // 是否已由 GameManager 启动
    private bool _waveActive = false; // 当前是否处于出怪阶段
    private int _waveIndex = 0;       // 当前波下标（0~7）
    private int _spawnedInWave = 0;   // 当前波已生成数量
    private float _timer = 0f;        // 累计计时

    /// <summary>8 波是否全部生成完毕。</summary>
    public bool AllWavesDone { get; private set; } = false;

    /// <summary>总波数（与 WaveCounts 长度一致）。</summary>
    public static int TotalWaves => WaveCounts.Length;

    public override void _Ready()
    {
        // 兜底：场景里没指定敌人场景时，用默认路径加载。
        if (EnemyScene == null)
        {
            EnemyScene = GD.Load<PackedScene>("res://scenes/enemy.tscn");
        }
    }

    /// <summary>由 GameManager 调用，开始波次调度。</summary>
    public void Start()
    {
        if (_started)
        {
            return;
        }
        _started = true;
        GD.Print("[WaveManager] 波次调度启动：共 8 波。");
    }

    /// <summary>停止波次生成（游戏结束时调用）。</summary>
    public void Stop()
    {
        _started = false;
    }

    public override void _Process(double delta)
    {
        if (!_started || AllWavesDone)
        {
            return;
        }

        _timer += (float)delta;

        if (!_waveActive)
        {
            // 等待波间间隔（含第一波开始前的准备时间）
            if (_timer >= WaveInterval)
            {
                _timer = 0f;
                _waveActive = true;
                _spawnedInWave = 0; // 每波开始时重置本波已生成数量
                GD.Print($"[WaveManager] 第 {_waveIndex + 1} 波开始，数量 {WaveCounts[_waveIndex]}。");
                EmitSignal(SignalName.WaveStarted, _waveIndex);
            }
            return;
        }

        // 出怪阶段
        if (_spawnedInWave < WaveCounts[_waveIndex])
        {
            if (_timer >= SpawnInterval)
            {
                _timer -= SpawnInterval;
                SpawnEnemy();
            }
        }
        else
        {
            // 当前波出完，进入波间阶段
            _waveActive = false;
            GD.Print($"[WaveManager] 第 {_waveIndex + 1} 波生成完毕（{WaveCounts[_waveIndex]} 只）。");
            EmitSignal(SignalName.WaveCompleted, _waveIndex);
            _waveIndex++;
            if (_waveIndex >= WaveCounts.Length)
            {
                AllWavesDone = true;
                GD.Print("[WaveManager] 全部 8 波生成完毕。");
            }
        }
    }

    /// <summary>按波次组成决定当前只丧尸的种类（普通在前、快速居中、肉盾殿后）。</summary>
    private EnemyType PickType(int waveIndex, int spawnIndex)
    {
        (int normal, int fast, int tank) = WaveComposition[waveIndex];
        if (spawnIndex < normal)
        {
            return EnemyType.Normal;
        }
        if (spawnIndex < normal + fast)
        {
            return EnemyType.Fast;
        }
        return EnemyType.Tank;
    }

    /// <summary>生成一只丧尸并加入场景，按种类与当前波设置数值。</summary>
    private void SpawnEnemy()
    {
        if (EnemyScene == null)
        {
            GD.PrintErr("[WaveManager] EnemyScene 未设置，无法生成敌人。");
            return;
        }

        EnemyType type = PickType(_waveIndex, _spawnedInWave);
        Enemy enemy = EnemyScene.Instantiate<Enemy>();
        enemy.Type = type;

        (float baseHp, float baseSpeed, int baseDrop) = BaseStats[(int)type];
        enemy.MaxHealth = baseHp * Mathf.Pow(1.18f, _waveIndex);
        enemy.Speed = baseSpeed + 2f * _waveIndex;
        enemy.DropGold = baseDrop + 2 * _waveIndex;

        // 每波第一只生成时打印该波组成，便于验证混编。
        if (_spawnedInWave == 0)
        {
            (int n, int f, int t) = WaveComposition[_waveIndex];
            GD.Print($"[WaveManager] 第 {_waveIndex + 1} 波组成：普通丧尸 {n} / 快速丧尸 {f} / 肉盾丧尸 {t}。");
        }

        AddChild(enemy);
        _spawnedInWave++;
        EmitSignal(SignalName.EnemySpawned, enemy);
    }
}

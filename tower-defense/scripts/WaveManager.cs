using Godot;

namespace TowerDefense;

/// <summary>
/// 波次管理：按波次表定时实例化敌人，共 8 波。
/// 同波敌人间隔约 0.8 秒，波与波之间间隔约 4 秒（留足消化时间）。
/// 逐波递增敌人数值：血量 ×1.18、速度 +2、掉落 +2。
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

    /// <summary>生成一个敌人并加入场景，按当前波设置逐波递增数值。</summary>
    private void SpawnEnemy()
    {
        if (EnemyScene == null)
        {
            GD.PrintErr("[WaveManager] EnemyScene 未设置，无法生成敌人。");
            return;
        }

        Enemy enemy = EnemyScene.Instantiate<Enemy>();
        enemy.MaxHealth = 80f * Mathf.Pow(1.18f, _waveIndex);
        enemy.Speed = 60f + 2f * _waveIndex;
        enemy.DropGold = 10 + 2 * _waveIndex;

        // 每波第一只生成时打印该波数值，便于验证公式。
        if (_spawnedInWave == 0)
        {
            GD.Print($"[WaveManager] 第 {_waveIndex + 1} 波敌人：血量 {enemy.MaxHealth:0}，速度 {enemy.Speed:0}，掉落 {enemy.DropGold}。");
        }

        AddChild(enemy);
        _spawnedInWave++;
        EmitSignal(SignalName.EnemySpawned, enemy);
    }
}

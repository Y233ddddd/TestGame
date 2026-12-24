using Godot;
using System.Collections.Generic;
using System.Linq;

namespace TowerDefense;

/// <summary>
/// 游戏统筹：挂载地图、启动波次；管理废料/防线耐久；按 Path.TowerSlots 创建塔位；
/// 连接敌人死亡/漏怪信号、管理建塔/升级/卖塔面板、点击敌人看血量、胜负判定。
/// </summary>
public partial class GameManager : Node2D
{
    private const int StartingGold = 200;
    private const int StartingLives = 20;
    private const int WaveReward = 20;

    private Path _map;
    private WaveManager _waveManager;
    private BuildPanel _buildPanel;
    private TowerPanel _towerPanel;
    private EnemyInfoPanel _enemyInfoPanel;
    private TowerSlot _selectedSlot;
    private Enemy _selectedEnemy;
    private readonly List<TowerSlot> _slots = new();

    private CanvasLayer _resultLayer;
    private Label _resultLabel;

    private int _gold = StartingGold;
    private int _lives = StartingLives;
    private int _aliveEnemies = 0;
    private bool _gameOver = false;

    /// <summary>废料变化信号（废料 setter 里自动 emit，沿用 Gold 内部命名）。</summary>
    [Signal] public delegate void GoldChangedEventHandler(int gold);

    /// <summary>防线耐久变化信号（漏怪扣耐久时 emit，沿用 Lives 内部命名）。</summary>
    [Signal] public delegate void LivesChangedEventHandler(int lives);

    public int Gold
    {
        get => _gold;
        private set
        {
            if (_gold == value)
            {
                return;
            }
            _gold = value;
            EmitSignal(SignalName.GoldChanged, _gold);
        }
    }

    public int Lives
    {
        get => _lives;
        private set
        {
            if (_lives == value)
            {
                return;
            }
            _lives = value;
            EmitSignal(SignalName.LivesChanged, _lives);
        }
    }

    public override void _Ready()
    {
        GD.Print($"[TowerDefense] 启动：初始废料 {Gold}，防线耐久 {Lives}。");

        _map = GetNodeOrNull<Path>("Map");
        if (_map == null)
        {
            GD.PrintErr("[GameManager] 未找到 Map 节点（Path）。");
        }

        _waveManager = GetNodeOrNull<WaveManager>("WaveManager");
        if (_waveManager == null)
        {
            GD.PrintErr("[GameManager] 未找到 WaveManager 节点。");
            return;
        }

        _waveManager.EnemySpawned += OnEnemySpawned;
        _waveManager.WaveCompleted += OnWaveCompleted;

        CreateTowerSlots();
        CreateBuildPanel();
        CreateTowerPanel();
        CreateEnemyInfoPanel();
        CreateResultLayer();

        bool testUpgrade = OS.GetCmdlineUserArgs().Contains("--test-upgrade");
        bool testAutobuild = OS.GetCmdlineUserArgs().Contains("--test-autobuild");
        bool testFail = OS.GetCmdlineUserArgs().Contains("--test-fail");

        if (testUpgrade)
        {
            // 升级/卖塔测试桩：不启动波次，避免敌人干扰废料序列。
            UpgradeForTest();
        }
        else if (testFail)
        {
            // 失败分支测试桩：不建塔，敌人全部漏怪直到防线耐久归零。
            GD.Print("[GameManager] --test-fail 测试桩：不建塔，验证失败分支。");
            _waveManager.Start();
        }
        else
        {
            _waveManager.Start();
            if (testAutobuild)
            {
                AutoBuildForTest();
            }
        }
    }

    /// <summary>鼠标左键点击：塔位优先；未命中塔位则命中敌人看血量；点空白取消选中并关闭面板。</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (_gameOver)
        {
            return;
        }

        if (@event is not InputEventMouseButton mouseButton
            || !mouseButton.Pressed
            || mouseButton.ButtonIndex != MouseButton.Left)
        {
            return;
        }

        Vector2 mouseWorld = GetCanvasTransform().AffineInverse() * mouseButton.Position;

        // 1) 塔位优先
        TowerSlot nearestSlot = null;
        float nearestSlotDistance = TowerSlot.ClickRadius;
        foreach (TowerSlot slot in _slots)
        {
            float distance = mouseWorld.DistanceTo(slot.GlobalPosition);
            if (distance <= nearestSlotDistance)
            {
                nearestSlotDistance = distance;
                nearestSlot = slot;
            }
        }
        if (nearestSlot != null)
        {
            OnTowerSlotClicked(nearestSlot);
            GetViewport().SetInputAsHandled();
            return;
        }

        // 2) 未命中塔位，命中敌人
        Enemy nearestEnemy = null;
        float nearestEnemyDistance = Enemy.ClickRadius;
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
            float distance = mouseWorld.DistanceTo(enemy.GlobalPosition);
            if (distance <= nearestEnemyDistance)
            {
                nearestEnemyDistance = distance;
                nearestEnemy = enemy;
            }
        }
        if (nearestEnemy != null)
        {
            SelectEnemy(nearestEnemy);
            GetViewport().SetInputAsHandled();
            return;
        }

        // 3) 点空白：关闭面板并取消选中
        ClosePanels();
        DeselectEnemy();
    }

    /// <summary>按 Path.TowerSlots 坐标创建塔位。</summary>
    private void CreateTowerSlots()
    {
        PackedScene towerScene = GD.Load<PackedScene>("res://scenes/tower.tscn");
        for (int i = 0; i < Path.TowerSlots.Length; i++)
        {
            var slot = new TowerSlot();
            slot.TowerScene = towerScene;
            slot.Position = Path.TowerSlots[i];
            AddChild(slot);
            _slots.Add(slot);
        }
        GD.Print($"[GameManager] 创建 {_slots.Count} 个塔位。");
    }

    private void CreateBuildPanel()
    {
        _buildPanel = new BuildPanel();
        _buildPanel.Position = new Vector2(1050f, 80f);
        _buildPanel.Visible = false;
        AddChild(_buildPanel);
        _buildPanel.TowerSelected += OnTowerSelected;
    }

    private void CreateTowerPanel()
    {
        _towerPanel = new TowerPanel();
        _towerPanel.Position = new Vector2(1050f, 80f);
        _towerPanel.Visible = false;
        AddChild(_towerPanel);
        _towerPanel.UpgradeClicked += OnUpgradeClicked;
        _towerPanel.SellClicked += OnSellClicked;
    }

    private void CreateEnemyInfoPanel()
    {
        _enemyInfoPanel = new EnemyInfoPanel();
        AddChild(_enemyInfoPanel);
    }

    private void CreateResultLayer()
    {
        _resultLayer = new CanvasLayer();
        AddChild(_resultLayer);

        _resultLabel = new Label();
        _resultLabel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _resultLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _resultLabel.VerticalAlignment = VerticalAlignment.Center;
        _resultLabel.AddThemeFontSizeOverride("font_size", 80);
        _resultLabel.Visible = false;
        _resultLayer.AddChild(_resultLabel);
    }

    private void OnEnemySpawned(Enemy enemy)
    {
        _aliveEnemies++;
        enemy.Died += gold => OnEnemyDied(enemy, gold);
        enemy.Leaked += () => OnEnemyLeaked(enemy);
    }

    private void OnEnemyDied(Enemy enemy, int gold)
    {
        if (_selectedEnemy == enemy)
        {
            DeselectEnemy();
        }
        _aliveEnemies--;
        Gold += gold;
        GD.Print($"[GameManager] 丧尸死亡，掉落 +{gold} 废料，当前废料 {Gold}。");
        CheckGameResult();
    }

    private void OnEnemyLeaked(Enemy enemy)
    {
        if (_selectedEnemy == enemy)
        {
            DeselectEnemy();
        }
        _aliveEnemies--;
        if (Lives > 0)
        {
            Lives--;
            GD.Print($"[GameManager] 丧尸突破防线，防线耐久 -1，当前防线耐久 {Lives}。");
        }
        else
        {
            GD.Print("[GameManager] 丧尸突破防线，防线耐久已为 0。");
        }
        CheckGameResult();
    }

    private void OnWaveCompleted(int waveIndex)
    {
        Gold += WaveReward;
        GD.Print($"[GameManager] 第 {waveIndex + 1} 波通关奖励 +{WaveReward}，当前废料 {Gold}。");
    }

    /// <summary>胜负判定：防线耐久归零失败；8 波出完且场上无存活丧尸胜利。</summary>
    private void CheckGameResult()
    {
        if (_gameOver)
        {
            return;
        }

        if (Lives <= 0)
        {
            _gameOver = true;
            GD.Print($"[GameManager] 游戏结束：防线失守！防线耐久归零，最终废料 {Gold}。");
            ShowResult(false);
            return;
        }

        if (_waveManager.AllWavesDone && _aliveEnemies == 0)
        {
            _gameOver = true;
            GD.Print($"[GameManager] 游戏结束：守住了！剩余防线耐久 {Lives}，最终废料 {Gold}。");
            ShowResult(true);
        }
    }

    private void ShowResult(bool win)
    {
        _resultLabel.Text = win ? "守住了！" : "防线失守！";
        _resultLabel.AddThemeColorOverride("font_color", win ? WastelandTheme.Accent : WastelandTheme.Danger);
        _resultLabel.Visible = true;
        _waveManager.Stop();
    }

    /// <summary>点击塔位分流：未建塔弹建塔面板，已建塔弹升级/卖塔面板。</summary>
    private void OnTowerSlotClicked(TowerSlot slot)
    {
        _selectedSlot = slot;
        DeselectEnemy();
        if (slot.IsBuilt)
        {
            _buildPanel.Visible = false;
            _towerPanel.Visible = true;
            _towerPanel.Refresh(slot.Tower);
        }
        else
        {
            _towerPanel.Visible = false;
            _buildPanel.Visible = true;
        }
    }

    private void SelectEnemy(Enemy enemy)
    {
        if (_selectedEnemy != null && GodotObject.IsInstanceValid(_selectedEnemy) && _selectedEnemy != enemy)
        {
            _selectedEnemy.Selected = false;
        }
        _selectedEnemy = enemy;
        enemy.Selected = true;
        _enemyInfoPanel.Select(enemy);
        _buildPanel.Visible = false;
        _towerPanel.Visible = false;
        _selectedSlot = null;
    }

    private void DeselectEnemy()
    {
        if (_selectedEnemy != null && GodotObject.IsInstanceValid(_selectedEnemy))
        {
            _selectedEnemy.Selected = false;
        }
        _selectedEnemy = null;
        _enemyInfoPanel.Clear();
    }

    private void ClosePanels()
    {
        _buildPanel.Visible = false;
        _towerPanel.Visible = false;
        _selectedSlot = null;
    }

    private void OnTowerSelected(int type)
    {
        if (_selectedSlot == null)
        {
            return;
        }

        TowerType towerType = (TowerType)type;
        int cost = Tower.Costs[(int)towerType];
        if (Gold < cost)
        {
            GD.Print($"[GameManager] 废料不足：建 {Tower.DisplayName(towerType)} 需 {cost}，当前 {Gold}。");
            return;
        }

        Gold -= cost;
        _selectedSlot.BuildTower(towerType);
        GD.Print($"[GameManager] 建造 {Tower.DisplayName(towerType)} 花费 {cost}，剩余废料 {Gold}。");
        _buildPanel.Visible = false;
        _selectedSlot = null;
    }

    private void OnUpgradeClicked()
    {
        if (_selectedSlot == null || !_selectedSlot.IsBuilt)
        {
            return;
        }

        Tower tower = _selectedSlot.Tower;
        if (tower.IsMaxLevel)
        {
            GD.Print("[GameManager] 塔已满级，无法升级。");
            return;
        }

        int cost = tower.GetUpgradeCost();
        if (Gold < cost)
        {
            GD.Print($"[GameManager] 废料不足：升级需 {cost}，当前 {Gold}。");
            return;
        }

        Gold -= cost;
        tower.Upgrade();
        GD.Print($"[GameManager] 升级 {Tower.DisplayName(tower.Type)} 到 Lv{tower.Level} 花费 {cost}，伤害 {tower.Damage:0}，剩余废料 {Gold}。");
        _towerPanel.Refresh(tower);
    }

    private void OnSellClicked()
    {
        if (_selectedSlot == null || !_selectedSlot.IsBuilt)
        {
            return;
        }

        int refund = _selectedSlot.SellTower();
        Gold += refund;
        GD.Print($"[GameManager] 卖出塔返还 {refund} 废料，当前废料 {Gold}。");
        _towerPanel.Visible = false;
        _selectedSlot = null;
    }

    /// <summary>测试桩：建满 10 座满级塔（覆盖整条路径，跳过面板、不扣废料），验证胜利分支。</summary>
    private void AutoBuildForTest()
    {
        GD.Print("[GameManager] --test-autobuild 测试桩：建满 10 座满级塔（不扣废料）。");
        BuildAndMax(0, TowerType.MachineGun);
        BuildAndMax(1, TowerType.Sniper);
        BuildAndMax(2, TowerType.MachineGun);
        BuildAndMax(3, TowerType.Sniper);
        BuildAndMax(4, TowerType.Sniper);
        BuildAndMax(5, TowerType.Grenade);
        BuildAndMax(6, TowerType.Sniper);
        BuildAndMax(7, TowerType.Grenade);
        BuildAndMax(8, TowerType.Grenade);
        BuildAndMax(9, TowerType.MachineGun);
        GD.Print("[GameManager] 已建满 10 座满级塔。");
    }

    private void BuildAndMax(int slotIndex, TowerType type)
    {
        if (slotIndex < 0 || slotIndex >= _slots.Count)
        {
            return;
        }
        TowerSlot slot = _slots[slotIndex];
        slot.BuildTower(type);
        Tower tower = slot.Tower;
        while (!tower.IsMaxLevel)
        {
            tower.Upgrade();
        }
    }

    /// <summary>测试桩：slot0 建机枪哨塔→升级 L2/L3→卖塔，验证废料序列 200→140→100→40→152。</summary>
    private void UpgradeForTest()
    {
        GD.Print("[GameManager] --test-upgrade 测试桩：建塔→升级→卖塔。");
        if (_slots.Count < 1)
        {
            GD.PrintErr("[GameManager] 塔位不足，无法测试升级。");
            return;
        }

        TowerSlot slot = _slots[0];

        // 建机枪哨塔 -60
        int buildCost = Tower.Costs[(int)TowerType.MachineGun];
        slot.BuildTower(TowerType.MachineGun);
        Gold -= buildCost;
        GD.Print($"[GameManager] 建机枪哨塔(-{buildCost})，废料 {Gold}。");

        Tower tower = slot.Tower;

        // 升级 L2
        int costL2 = tower.GetUpgradeCost();
        Gold -= costL2;
        tower.Upgrade();
        GD.Print($"[GameManager] 升级 L2(-{costL2})，Lv{tower.Level} 伤害 {tower.Damage:0}，废料 {Gold}。");

        // 升级 L3
        int costL3 = tower.GetUpgradeCost();
        Gold -= costL3;
        tower.Upgrade();
        GD.Print($"[GameManager] 升级 L3(-{costL3})，Lv{tower.Level} 伤害 {tower.Damage:0}，废料 {Gold}。");

        // 卖塔 +112
        int refund = slot.SellTower();
        Gold += refund;
        GD.Print($"[GameManager] 卖塔(+{refund})，废料 {Gold}。");
    }
}

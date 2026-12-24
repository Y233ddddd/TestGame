using Godot;
using System.Collections.Generic;
using System.Linq;

namespace TowerDefense;

/// <summary>
/// 游戏统筹：挂载地图、启动波次；管理金币/生命；按 Path.TowerSlots 创建塔位；
/// 连接敌人死亡信号加钱、管理建塔/升级/卖塔面板与扣费返还。
/// </summary>
public partial class GameManager : Node2D
{
    private const int StartingGold = 200;
    private const int StartingLives = 20;

    private Path _map;
    private WaveManager _waveManager;
    private BuildPanel _buildPanel;
    private TowerPanel _towerPanel;
    private TowerSlot _selectedSlot;
    private readonly List<TowerSlot> _slots = new();

    private int _gold = StartingGold;
    private int _lives = StartingLives;

    /// <summary>金币变化信号（金币 setter 里自动 emit）。</summary>
    [Signal] public delegate void GoldChangedEventHandler(int gold);

    /// <summary>生命变化信号（M3 生命不变，M4 才扣，先备好）。</summary>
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
        GD.Print($"[TowerDefense] M3 启动：初始金币 {Gold}，生命 {Lives}。");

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

        CreateTowerSlots();
        CreateBuildPanel();
        CreateTowerPanel();

        bool testUpgrade = OS.GetCmdlineUserArgs().Contains("--test-upgrade");
        bool testAutobuild = OS.GetCmdlineUserArgs().Contains("--test-autobuild");

        if (testUpgrade)
        {
            // 升级/卖塔测试桩：不启动波次，避免敌人干扰金币序列。
            UpgradeForTest();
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

    /// <summary>鼠标左键点击：用世界坐标做距离命中，命中塔位则弹对应面板。</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventMouseButton mouseButton
            || !mouseButton.Pressed
            || mouseButton.ButtonIndex != MouseButton.Left)
        {
            return;
        }

        Vector2 mouseWorld = GetCanvasTransform().AffineInverse() * mouseButton.Position;
        TowerSlot nearest = null;
        float nearestDistance = TowerSlot.ClickRadius;

        foreach (TowerSlot slot in _slots)
        {
            float distance = mouseWorld.DistanceTo(slot.GlobalPosition);
            if (distance <= nearestDistance)
            {
                nearestDistance = distance;
                nearest = slot;
            }
        }

        if (nearest != null)
        {
            OnTowerSlotClicked(nearest);
            GetViewport().SetInputAsHandled();
        }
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

    private void OnEnemySpawned(Enemy enemy)
    {
        enemy.Died += OnEnemyDied;
    }

    private void OnEnemyDied(int gold)
    {
        Gold += gold;
        GD.Print($"[GameManager] 敌人死亡，掉落 +{gold} 金币，当前金币 {Gold}。");
    }

    /// <summary>点击塔位分流：未建塔弹建塔面板，已建塔弹升级/卖塔面板。</summary>
    private void OnTowerSlotClicked(TowerSlot slot)
    {
        _selectedSlot = slot;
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
            GD.Print($"[GameManager] 金币不足：建 {towerType} 需 {cost}，当前 {Gold}。");
            return;
        }

        Gold -= cost;
        _selectedSlot.BuildTower(towerType);
        GD.Print($"[GameManager] 建造 {towerType} 花费 {cost}，剩余金币 {Gold}。");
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
            GD.Print($"[GameManager] 金币不足：升级需 {cost}，当前 {Gold}。");
            return;
        }

        Gold -= cost;
        tower.Upgrade();
        GD.Print($"[GameManager] 升级 {tower.Type} 到 Lv{tower.Level} 花费 {cost}，伤害 {tower.Damage:0}，剩余金币 {Gold}。");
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
        GD.Print($"[GameManager] 卖出塔返还 {refund} 金币，当前金币 {Gold}。");
        _towerPanel.Visible = false;
        _selectedSlot = null;
    }

    /// <summary>测试桩：在能覆盖路径的塔位自动建 3 座塔（箭/炮/法），不扣金币。</summary>
    private void AutoBuildForTest()
    {
        GD.Print("[GameManager] --test-autobuild 测试桩：自动建塔（跳过面板、不扣金币）。");
        if (_slots.Count < 10)
        {
            GD.PrintErr("[GameManager] 塔位不足，无法自动建塔。");
            return;
        }
        // 选能实际打到路径的塔位：slot0(箭塔,距路径100)、slot5(炮塔,距路径120)、slot8(法师,距路径140)。
        _slots[0].BuildTower(TowerType.Arrow);
        _slots[5].BuildTower(TowerType.Cannon);
        _slots[8].BuildTower(TowerType.Mage);
        GD.Print("[GameManager] 已自动建塔：slot0=箭塔, slot5=炮塔, slot8=法师。");
    }

    /// <summary>测试桩：slot0 建箭塔→升级 L2/L3→卖塔，验证金币序列 200→140→100→40→152。</summary>
    private void UpgradeForTest()
    {
        GD.Print("[GameManager] --test-upgrade 测试桩：建塔→升级→卖塔。");
        if (_slots.Count < 1)
        {
            GD.PrintErr("[GameManager] 塔位不足，无法测试升级。");
            return;
        }

        TowerSlot slot = _slots[0];

        // 建箭塔 -60
        int buildCost = Tower.Costs[(int)TowerType.Arrow];
        slot.BuildTower(TowerType.Arrow);
        Gold -= buildCost;
        GD.Print($"[GameManager] 建箭塔(-{buildCost})，金币 {Gold}。");

        Tower tower = slot.Tower;

        // 升级 L2
        int costL2 = tower.GetUpgradeCost();
        Gold -= costL2;
        tower.Upgrade();
        GD.Print($"[GameManager] 升级 L2(-{costL2})，Lv{tower.Level} 伤害 {tower.Damage:0}，金币 {Gold}。");

        // 升级 L3
        int costL3 = tower.GetUpgradeCost();
        Gold -= costL3;
        tower.Upgrade();
        GD.Print($"[GameManager] 升级 L3(-{costL3})，Lv{tower.Level} 伤害 {tower.Damage:0}，金币 {Gold}。");

        // 卖塔 +112
        int refund = slot.SellTower();
        Gold += refund;
        GD.Print($"[GameManager] 卖塔(+{refund})，金币 {Gold}。");
    }
}

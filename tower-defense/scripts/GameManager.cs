using Godot;
using System.Collections.Generic;
using System.Linq;

namespace TowerDefense;

/// <summary>
/// 游戏统筹：挂载地图、启动波次；管理金币/生命；按 Path.TowerSlots 创建塔位；
/// 连接敌人死亡信号加钱、管理选塔面板的弹出与建塔扣钱。
/// </summary>
public partial class GameManager : Node2D
{
    private const int StartingGold = 200;
    private const int StartingLives = 20;

    private Path _map;
    private WaveManager _waveManager;
    private BuildPanel _buildPanel;
    private TowerSlot _selectedSlot;
    private readonly List<TowerSlot> _slots = new();

    public int Gold { get; private set; } = StartingGold;
    public int Lives { get; private set; } = StartingLives;

    public override void _Ready()
    {
        GD.Print($"[TowerDefense] M2 启动：初始金币 {Gold}，生命 {Lives}。");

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

        _waveManager.Start();

        // 测试桩：headless 下自动建塔验证击杀掉钱（跳过面板、不扣钱）。
        if (OS.GetCmdlineUserArgs().Contains("--test-autobuild"))
        {
            AutoBuildForTest();
        }
    }

    /// <summary>鼠标左键点击：用世界坐标做距离命中，命中未建塔的塔位则弹选塔面板。</summary>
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
            if (slot.IsBuilt)
            {
                continue;
            }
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

    private void OnEnemySpawned(Enemy enemy)
    {
        enemy.Died += OnEnemyDied;
    }

    private void OnEnemyDied(int gold)
    {
        Gold += gold;
        GD.Print($"[GameManager] 敌人死亡，掉落 +{gold} 金币，当前金币 {Gold}。");
    }

    private void OnTowerSlotClicked(TowerSlot slot)
    {
        _selectedSlot = slot;
        _buildPanel.Visible = true;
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
}

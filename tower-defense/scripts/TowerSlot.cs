using Godot;

namespace TowerDefense;

/// <summary>
/// 塔位：Area2D，可点击；未建塔时点击发出 Clicked 信号，供 GameManager 弹选塔面板。
/// </summary>
public partial class TowerSlot : Area2D
{
    /// <summary>塔位被点击信号（携带自身引用）。</summary>
    [Signal] public delegate void ClickedEventHandler(TowerSlot slot);

    /// <summary>塔场景（运行时由 GameManager 注入）。</summary>
    [Export] public PackedScene TowerScene { get; set; }

    public Tower Tower { get; private set; }
    public bool IsBuilt => Tower != null;

    public override void _Ready()
    {
        InputPickable = true;

        var shape = new CollisionShape2D();
        shape.Shape = new CircleShape2D { Radius = 24f };
        AddChild(shape);

        InputEvent += OnInputEvent;
    }

    private void OnInputEvent(Node viewport, InputEvent @event, long shapeIdx)
    {
        if (@event is InputEventMouseButton mouseButton
            && mouseButton.Pressed
            && mouseButton.ButtonIndex == MouseButton.Left)
        {
            if (!IsBuilt)
            {
                EmitSignal(SignalName.Clicked, this);
            }
        }
    }

    /// <summary>在此塔位建造指定类型的塔。</summary>
    public void BuildTower(TowerType type)
    {
        if (IsBuilt || TowerScene == null)
        {
            return;
        }

        Tower tower = TowerScene.Instantiate<Tower>();
        tower.Type = type;
        tower.Position = Vector2.Zero;
        AddChild(tower);
        Tower = tower;
    }
}

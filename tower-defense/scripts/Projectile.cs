using Godot;

namespace TowerDefense;

/// <summary>
/// 子弹/炮弹：从塔飞向目标敌人，命中后对敌人扣血；炮塔炮弹命中时做范围溅射。
/// </summary>
public partial class Projectile : Node2D
{
    /// <summary>飞行速度（像素/秒）。</summary>
    public float Speed { get; set; } = 500f;

    private Enemy _target;
    private float _damage;
    private bool _splash;
    private bool _initialized = false;

    public void Init(Enemy target, float damage, bool splash)
    {
        _target = target;
        _damage = damage;
        _splash = splash;
        _initialized = true;
    }

    public override void _Ready()
    {
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (!_initialized)
        {
            return;
        }

        // 目标失效（已死亡或销毁）则自毁。
        if (_target == null || !GodotObject.IsInstanceValid(_target) || _target.IsQueuedForDeletion())
        {
            QueueFree();
            return;
        }

        Vector2 toTarget = _target.GlobalPosition - GlobalPosition;
        float step = Speed * (float)delta;
        float distance = toTarget.Length();

        if (distance <= step)
        {
            Hit();
        }
        else
        {
            GlobalPosition += toTarget / distance * step;
        }
    }

    private void Hit()
    {
        if (_splash)
        {
            // 范围溅射：以目标位置为圆心，对半径内所有敌人各扣一次伤害。
            Vector2 center = _target.GlobalPosition;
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
                if (center.DistanceTo(enemy.GlobalPosition) <= Tower.SplashRadius)
                {
                    enemy.TakeDamage(_damage);
                }
            }
        }
        else
        {
            _target.TakeDamage(_damage);
        }
        QueueFree();
    }

    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, 4f, new Color(0.95f, 0.9f, 0.3f));
    }
}

using Godot;

namespace TowerDefense;

/// <summary>
/// 地图路径：定义敌人行走的固定蛇形路径点与固定塔位，并负责绘制占位图形。
/// </summary>
public partial class Path : Node2D
{
    /// <summary>路径带宽（像素）。</summary>
    public const float PathWidth = 100f;

    /// <summary>车道数（宽路面多列并排）。</summary>
    public const int LaneCount = 3;

    /// <summary>相邻车道间距（像素）。</summary>
    public const float LaneWidth = 30f;

    /// <summary>敌人行走路径点（Godot 坐标，Y 向下）。入口在左、出口在右。</summary>
    public static readonly Vector2[] Waypoints =
    {
        new Vector2(0f, 200f),
        new Vector2(300f, 200f),
        new Vector2(300f, 480f),
        new Vector2(600f, 480f),
        new Vector2(600f, 200f),
        new Vector2(980f, 200f),
        new Vector2(980f, 480f),
        new Vector2(1280f, 480f),
    };

    /// <summary>固定塔位（10 个，均匀分布在路径两侧）。M1 只画占位标记，不实现建塔。</summary>
    public static readonly Vector2[] TowerSlots =
    {
        new Vector2(150f, 100f),
        new Vector2(450f, 100f),
        new Vector2(750f, 100f),
        new Vector2(1100f, 100f),
        new Vector2(150f, 600f),
        new Vector2(450f, 600f),
        new Vector2(750f, 600f),
        new Vector2(1100f, 600f),
        new Vector2(450f, 340f),
        new Vector2(790f, 340f),
    };

    private static readonly Color PathColor = new Color(0.4f, 0.4f, 0.42f);
    private static readonly Color TowerSlotColor = new Color(0.95f, 0.8f, 0.25f);
    private static readonly Color TowerSlotOutline = new Color(0.15f, 0.15f, 0.15f);
    private static readonly Color EntranceColor = new Color(0.2f, 0.9f, 0.3f);
    private static readonly Color ExitColor = new Color(0.9f, 0.2f, 0.25f);

    public override void _Ready()
    {
        QueueRedraw();
    }

    public override void _Draw()
    {
        // 1) 画路径灰色带：每段粗线 + 转角圆，保证连贯
        for (int i = 0; i < Waypoints.Length - 1; i++)
        {
            DrawLine(Waypoints[i], Waypoints[i + 1], PathColor, PathWidth);
        }
        foreach (Vector2 p in Waypoints)
        {
            DrawCircle(p, PathWidth / 2f, PathColor);
        }

        // 2) 画塔位占位标记（小圆点 + 描边）
        foreach (Vector2 slot in TowerSlots)
        {
            DrawCircle(slot, 9f, TowerSlotColor);
            DrawArc(slot, 9f, 0f, Mathf.Tau, 24, TowerSlotOutline, 2f);
        }

        // 3) 画入口（绿）/ 出口（红）标记
        DrawCircle(Waypoints[0], 8f, EntranceColor);
        DrawCircle(Waypoints[^1], 8f, ExitColor);
    }
}

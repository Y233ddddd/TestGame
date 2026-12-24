using Godot;

namespace TowerDefense;

/// <summary>
/// 地图路径：定义敌人行走的固定蛇形路径点与固定塔位，并负责绘制废土占位图形。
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

    /// <summary>固定塔位（10 个，均匀分布在路径两侧）。</summary>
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

    // 末日废土配色：地面冷灰黑、公路冷灰、建塔位冷绿、出口血红。
    private static readonly Color GroundColor = new Color(0.078f, 0.086f, 0.102f);   // 废墟夜色
    private static readonly Color PathColor = new Color(0.24f, 0.26f, 0.29f);         // 废土公路
    private static readonly Color TowerSlotColor = new Color(0.45f, 0.70f, 0.35f);    // 建塔位
    private static readonly Color TowerSlotOutline = new Color(0.08f, 0.09f, 0.10f);
    private static readonly Color EntranceColor = new Color(0.55f, 0.90f, 0.30f);     // 入口 辐射绿
    private static readonly Color ExitColor = new Color(0.70f, 0.19f, 0.15f);         // 出口 血红

    public override void _Ready()
    {
        QueueRedraw();
    }

    public override void _Draw()
    {
        // 0) 废土地面底色（整屏冷灰黑，覆盖默认清屏色）
        DrawRect(new Rect2(Vector2.Zero, new Vector2(1280f, 720f)), GroundColor);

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

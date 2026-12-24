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

    /// <summary>敌人行走路径点（Godot 坐标，Y 向下）。入口在左上、终点在右下，两端留边距、同屏可见。</summary>
    public static readonly Vector2[] Waypoints =
    {
        new Vector2(80f, 180f),
        new Vector2(320f, 180f),
        new Vector2(320f, 420f),
        new Vector2(640f, 420f),
        new Vector2(640f, 180f),
        new Vector2(960f, 180f),
        new Vector2(960f, 420f),
        new Vector2(1200f, 420f),
    };

    /// <summary>固定塔位（10 个，均匀分布在路径两侧）。</summary>
    public static readonly Vector2[] TowerSlots =
    {
        new Vector2(200f, 70f),
        new Vector2(480f, 70f),
        new Vector2(800f, 70f),
        new Vector2(1080f, 70f),
        new Vector2(200f, 560f),
        new Vector2(480f, 560f),
        new Vector2(800f, 560f),
        new Vector2(1080f, 560f),
        new Vector2(480f, 300f),
        new Vector2(800f, 300f),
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

        // 3) 画入口（辐射绿）/ 终点基地（血红）标记：加大加描边，让入口和要守的终点一眼可见
        DrawCircle(Waypoints[0], 12f, EntranceColor);
        DrawArc(Waypoints[0], 12f, 0f, Mathf.Tau, 32, Colors.White, 2f);
        DrawCircle(Waypoints[^1], 14f, ExitColor);
        DrawArc(Waypoints[^1], 14f, 0f, Mathf.Tau, 32, Colors.White, 2f);
        DrawCircle(Waypoints[^1], 5f, new Color(1f, 0.85f, 0.85f));
    }
}

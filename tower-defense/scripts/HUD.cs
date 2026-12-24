using Godot;

namespace TowerDefense;

/// <summary>
/// HUD：CanvasLayer + Control，三行 Label 显示废料 / 防线耐久 / 波次。
/// 连接 GameManager 的 GoldChanged / LivesChanged 与 WaveManager 的 WaveStarted 信号更新。
/// </summary>
public partial class HUD : CanvasLayer
{
    private Label _goldLabel;
    private Label _livesLabel;
    private Label _waveLabel;

    public override void _Ready()
    {
        _goldLabel = CreateLabel(new Vector2(20f, 20f));
        _livesLabel = CreateLabel(new Vector2(20f, 56f));
        _waveLabel = CreateLabel(new Vector2(20f, 92f));

        GameManager gameManager = GetParent() as GameManager;
        if (gameManager != null)
        {
            gameManager.GoldChanged += OnGoldChanged;
            gameManager.LivesChanged += OnLivesChanged;
            OnGoldChanged(gameManager.Gold);
            OnLivesChanged(gameManager.Lives);
        }

        WaveManager waveManager = GetParent().GetNodeOrNull<WaveManager>("WaveManager");
        if (waveManager != null)
        {
            waveManager.WaveStarted += OnWaveStarted;
        }

        // 初始波次显示：第 1/8 波。
        OnWaveStarted(0);
    }

    private Label CreateLabel(Vector2 position)
    {
        var label = new Label();
        label.Position = position;
        label.AddThemeFontSizeOverride("font_size", 26);
        label.AddThemeColorOverride("font_color", WastelandTheme.Text);
        AddChild(label);
        return label;
    }

    private void OnGoldChanged(int gold)
    {
        _goldLabel.Text = $"废料 {gold}";
    }

    private void OnLivesChanged(int lives)
    {
        _livesLabel.Text = $"防线耐久 {lives}";
    }

    private void OnWaveStarted(int waveIndex)
    {
        _waveLabel.Text = $"第 {waveIndex + 1}/{WaveManager.TotalWaves} 波";
    }
}

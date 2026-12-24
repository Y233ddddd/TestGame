using Godot;

namespace TowerDefense;

/// <summary>
/// 背景音乐播放器：加载 res://assets/music/theme.wav 并循环播放。
/// 音乐走默认 Master 总线（受主菜单「音量」滑块控制）。
/// 优先用 AudioStreamWAV 的 LoopMode=Forward 无缝循环；Finished 再 Play 作兜底。
/// </summary>
public partial class MusicPlayer : AudioStreamPlayer
{
    public override void _Ready()
    {
        if (Stream is AudioStreamWav wav)
        {
            wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
            GD.Print($"[Music] 背景音乐就绪，循环模式={wav.LoopMode}");
        }
        else
        {
            GD.Print($"[Music] 背景音乐流类型异常：{(Stream == null ? "null" : Stream.GetType().Name)}");
        }

        Finished += OnFinished;
        Play();
        GD.Print("[Music] 背景音乐开始播放。");
    }

    private void OnFinished()
    {
        Play();
    }
}

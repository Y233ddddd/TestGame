# -*- coding: utf-8 -*-
"""
《废土防线》末日背景音乐合成脚本
--------------------------------
程序化合成一段小调、压抑、悬疑、荒凉氛围的 BGM，输出为 16bit/22050Hz/单声道 WAV，
时长约 47.5 秒，首尾做无缝循环（尾部与头部交叉淡入淡出后截尾）。

合成元素：
  1) 低频 drone 持续低音：A1(55Hz) + 小二度 Bb1(58.27Hz) 制造缓慢拍频的不和谐 + 少量 A0 次低频铺底。
  2) 缓慢切换的小调和弦 pad：Am -> F -> E -> Am -> F -> E，每 8 秒淡入淡出切换。
  3) 稀疏低频心跳鼓点：约每 1.5 秒一下，低频正弦快速指数衰减（带轻微下行滑音）。
  4) 低音量风噪：白噪声经低通滤波 + 慢速阵风包络，营造废土荒凉感。

只依赖 numpy + 标准库 wave，无需额外库。
"""

import os
import wave

import numpy as np

SR = 22050
DURATION = 48.0          # 循环总时长（秒）
N = int(SR * DURATION)

SEG = 8.0                # 每个和弦持续秒数
ATTACK = 1.5             # 和弦淡入秒数
RELEASE = 1.5            # 和弦淡出秒数

SEAMLESS_FADE = 0.5      # 循环点无缝交叉淡化秒数
OUT_PATH = os.path.join(
    os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
    "assets", "music", "theme.wav",
)


def note_freq(midi: float) -> float:
    """MIDI 音符号 -> 频率（十二平均律，A4=440Hz）。"""
    return 440.0 * (2.0 ** ((midi - 69) / 12.0))


def box_smooth(x: np.ndarray, w: int) -> np.ndarray:
    """O(N) 的箱式滑动平均（低通滤波），替代大核卷积，避免直接卷积 O(N*M) 过慢。"""
    if w <= 1:
        return x.copy()
    cs = np.cumsum(x)
    out = np.empty_like(x)
    out[:w] = cs[:w] / np.arange(1, w + 1)
    out[w:] = (cs[w:] - cs[:-w]) / float(w)
    return out


def main() -> None:
    rng = np.random.default_rng(2024)
    t = np.arange(N) / SR

    # ---------------------------------------------------------------
    # 1) 低频 drone：A1(55Hz) 主音 + Bb1(58.27Hz) 小二度不和谐 + A0 次低频
    # ---------------------------------------------------------------
    drone = (
        0.11 * np.sin(2 * np.pi * note_freq(33) * t)   # A1
        + 0.030 * np.sin(2 * np.pi * note_freq(34) * t)  # Bb1（小二度，缓慢拍频）
        + 0.045 * np.sin(2 * np.pi * note_freq(21) * t)  # A0 次低频铺底
    )

    # ---------------------------------------------------------------
    # 2) 小调和弦 pad：Am -> F -> E -> Am -> F -> E
    # ---------------------------------------------------------------
    chords = [
        [note_freq(45), note_freq(57), note_freq(60), note_freq(64)],  # Am: A2 A3 C4 E4
        [note_freq(53), note_freq(57), note_freq(60), note_freq(65)],  # F : F3 A3 C4 F4
        [note_freq(52), note_freq(56), note_freq(59), note_freq(64)],  # E : E3 G#3 B3 E4
        [note_freq(45), note_freq(57), note_freq(60), note_freq(64)],  # Am
        [note_freq(53), note_freq(57), note_freq(60), note_freq(65)],  # F
        [note_freq(52), note_freq(56), note_freq(59), note_freq(64)],  # E
    ]

    seg_n = int(SR * SEG)
    n_seg = len(chords)

    # 单段包络：前 ATTACK 秒余弦淡入，后 RELEASE 秒余弦淡出，中间持续。
    env = np.ones(seg_n)
    a_n = int(SR * ATTACK)
    r_n = int(SR * RELEASE)
    env[:a_n] = 0.5 - 0.5 * np.cos(np.pi * np.arange(a_n) / a_n)
    env[-r_n:] = 0.5 + 0.5 * np.cos(np.pi * np.arange(r_n) / r_n)

    pads = np.zeros(N)
    seg_t = np.arange(seg_n) / SR
    for s, chord in enumerate(chords):
        seg_sig = np.zeros(seg_n)
        for f in chord:
            # 基频 + 轻微失谐副本（合唱感）+ 柔和二次谐波
            seg_sig += (
                np.sin(2 * np.pi * f * seg_t)
                + 0.5 * np.sin(2 * np.pi * f * 1.003 * seg_t)
                + 0.25 * np.sin(2 * np.pi * 2.0 * f * seg_t)
            )
        seg_sig *= 0.030 * env
        pads[s * seg_n:(s + 1) * seg_n] += seg_sig

    # ---------------------------------------------------------------
    # 3) 低频心跳鼓点：约每 1.5 秒一下
    # ---------------------------------------------------------------
    heartbeat = np.zeros(N)
    thump_n = int(SR * 0.28)
    tt = np.arange(thump_n) / SR
    freq_sweep = 60.0 - 18.0 * (tt / 0.28)   # 60 -> 42 Hz 下行滑音
    phase = 2 * np.pi * np.cumsum(freq_sweep) / SR
    thump = np.sin(phase) * np.exp(-tt * 16.0)
    thump /= np.max(np.abs(thump))

    period = 1.5
    pos = 0.0
    while pos < DURATION - 0.3:
        i0 = int(pos * SR)
        n_put = min(thump_n, N - i0)
        heartbeat[i0:i0 + n_put] += thump[:n_put] * 0.20
        pos += period

    # ---------------------------------------------------------------
    # 4) 低音量风噪：白噪声 -> 低通滤波 -> 慢速阵风包络
    # ---------------------------------------------------------------
    noise = rng.standard_normal(N)
    wind = box_smooth(box_smooth(noise, 24), 24)   # 二重低通，更柔

    gust_raw = rng.standard_normal(N)
    gust = box_smooth(gust_raw, int(SR * 4))
    gust = (gust - gust.min()) / (gust.max() - gust.min() + 1e-9)
    wind *= (0.45 + 0.55 * gust)
    wind *= 0.040

    # ---------------------------------------------------------------
    # 混合
    # ---------------------------------------------------------------
    mix = drone + pads + heartbeat + wind

    # 无缝循环：把结尾 fade 秒交叉淡入到开头，再截掉结尾，使循环点两侧样本原为相邻。
    fade_n = int(SR * SEAMLESS_FADE)
    tail = mix[N - fade_n:N].copy()
    for i in range(fade_n):
        w = i / fade_n
        mix[i] = tail[i] * (1.0 - w) + mix[i] * w
    mix = mix[:N - fade_n]

    # 归一化到峰值 0.70（约 -3 dBFS），留出余量，避免爆音。
    peak = float(np.max(np.abs(mix)))
    if peak > 0:
        mix = mix * (0.70 / peak)

    pcm = np.clip(mix, -1.0, 1.0)
    pcm = (pcm * 32767.0).astype(np.int16)

    os.makedirs(os.path.dirname(OUT_PATH), exist_ok=True)
    with wave.open(OUT_PATH, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())

    size = os.path.getsize(OUT_PATH)
    dur = len(mix) / SR
    print(f"[synth] 写出: {OUT_PATH}")
    print(f"[synth] 采样率={SR} 声道=1 位深=16bit 样本数={len(mix)}")
    print(f"[synth] 时长={dur:.2f}s 大小={size} 字节 ({size/1024/1024:.2f} MB) 峰值={peak:.3f}")


if __name__ == "__main__":
    main()

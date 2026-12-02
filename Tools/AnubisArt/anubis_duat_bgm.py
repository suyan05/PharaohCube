# -*- coding: utf-8 -*-
"""
아누비스 A5 '두아트의 갈림길' 배경음악 (반복 재생용, 48초, 22050Hz 모노)
- 낮은 D 드론 (D + A, 천천히 부풀었다 가라앉음)
- 히자즈 음계 하프 (D Eb F# G A Bb C#) - 이집트풍
- 심장 박동 같은 프레임 드럼 (두 번 쿵-쿵, 심장의 무게를 다는 신전)
- 가끔 시스트럼 (쇳소리 찰랑)
시작과 끝이 같은 상태라 끊김 없이 반복됨
실행: python3 Tools/AnubisArt/anubis_duat_bgm.py  -> Assets/Resources/Audio/bgm_anubis_duat.wav
"""
import os
import wave

import numpy as np

SR = 22050
BPM = 60
BEAT = 60.0 / BPM
BARS = 12                     # 4/4 x 12마디 = 48초
LEN = int(SR * BEAT * 4 * BARS)
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Resources", "Audio", "bgm_anubis_duat.wav")
t = np.arange(LEN) / SR
rng = np.random.default_rng(7)


def hz(semi):  # D3 기준 반음
    return 146.83 * 2 ** (semi / 12)


def add(buf, start, sig):
    i = int(start * SR) % LEN
    n = len(sig)
    end = i + n
    if end <= LEN:
        buf[i:end] += sig
    else:  # 끝을 넘으면 처음으로 감아 붙임 (반복 이음새 없음)
        buf[i:] += sig[:LEN - i]
        buf[:end - LEN] += sig[LEN - i:]


out = np.zeros(LEN)

# ---- 드론: D2 + A2 + 아주 낮은 D1, 16초 주기로 부풂 ----
swell = 0.6 + 0.4 * np.sin(2 * np.pi * t / 16.0 - np.pi / 2)
drone = (np.sin(2 * np.pi * 73.42 * t) * 0.5 + np.sin(2 * np.pi * 110.0 * t) * 0.28
         + np.sin(2 * np.pi * 36.71 * t) * 0.35 + np.sin(2 * np.pi * 73.42 * 2.003 * t) * 0.08)
out += drone * swell * 0.22

# ---- 하프 (히자즈 음계) ----
scale = [0, 1, 4, 5, 7, 8, 11, 12, 13, 16]
def harp(f, dur=2.4):
    n = int(SR * dur)
    tt = np.arange(n) / SR
    env = np.exp(-tt * 2.2) * np.minimum(1, tt * 400)
    s = np.sin(2 * np.pi * f * tt) + 0.35 * np.sin(2 * np.pi * f * 2 * tt) * np.exp(-tt * 4) + 0.12 * np.sin(2 * np.pi * f * 3 * tt) * np.exp(-tt * 6)
    return s * env

phrase = [  # (박, 음계 번호) 4마디 한 묶음 x 3, 조금씩 다르게
    [(0, 0), (1.5, 2), (2, 3), (3, 4), (4.5, 5), (5, 4), (6, 2), (7, 1), (8, 0), (10, 4), (11, 5), (12, 6), (13.5, 7), (14, 4)],
    [(0, 4), (1, 5), (2, 7), (3.5, 6), (4, 5), (5, 4), (6.5, 2), (8, 3), (9, 2), (10, 1), (11, 0), (12, 2), (14, 1)],
    [(0, 7), (1, 8), (2, 9), (3, 8), (4, 7), (5.5, 6), (6, 4), (8, 5), (9, 4), (10, 2), (11, 1), (12, 0), (14, 0)],
]
for k, ph in enumerate(phrase):
    base = k * 16 * BEAT
    for b, deg in ph:
        add(out, base + b * BEAT, harp(hz(scale[deg]), 2.6) * 0.16)

# ---- 심장 박동 드럼: 한 마디에 쿵-쿵 (1박, 1.35박) ----
def thump(f0=62, dur=0.5, amp=1.0):
    n = int(SR * dur)
    tt = np.arange(n) / SR
    f = f0 * (1 + 1.2 * np.exp(-tt * 30))
    s = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-tt * 9)
    s += rng.normal(0, 1, n) * np.exp(-tt * 60) * 0.15
    return s * amp

for bar in range(BARS):
    add(out, (bar * 4 + 0) * BEAT, thump(60, 0.5, 0.42))
    add(out, (bar * 4 + 0.38) * BEAT, thump(56, 0.45, 0.3))

# ---- 시스트럼: 2마디마다 3박에 찰랑 ----
def sistrum(dur=0.6):
    n = int(SR * dur)
    tt = np.arange(n) / SR
    noise = rng.normal(0, 1, n)
    ring = sum(np.sin(2 * np.pi * f * tt) for f in (3100, 4350, 5200)) / 3
    shake = 0.6 + 0.4 * np.sin(2 * np.pi * 18 * tt)
    return (noise * 0.4 + ring) * np.exp(-tt * 7) * shake

for bar in range(0, BARS, 2):
    add(out, (bar * 4 + 2) * BEAT, sistrum() * 0.05)

# ---- 마무리: 부드러운 저역 통과 + 정규화 ----
k = np.ones(3) / 3
out = np.convolve(out, k, mode="same")
out = out / np.max(np.abs(out)) * 0.8
pcm = (out * 32767).astype(np.int16)
with wave.open(OUT, "wb") as w:
    w.setnchannels(1)
    w.setsampwidth(2)
    w.setframerate(SR)
    w.writeframes(pcm.tobytes())
meta = OUT + ".meta"
if not os.path.exists(meta):
    import uuid
    with open(meta, "w") as f:
        f.write(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n")
print("saved", OUT, LEN / SR, "s")

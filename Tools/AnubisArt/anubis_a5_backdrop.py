# -*- coding: utf-8 -*-
"""
아누비스 A5 '두아트의 갈림길' 착시 퍼즐 배경 (소베크 착시 배경과 같은 도트 스타일)
만드는 것: Assets/Resources/Sobek/Illusion/Sobek_Backdrop_A5_Anubis.png (480x270)
  - 두아트의 밤하늘 (보라 -> 청록 + 별), 지평선 위 '두 진리의 방' 탑문 + 큰 저울, 양옆 자칼 석상
  - 아래는 두아트의 강 (물높이 장치를 쓰면 물띠가 이 위로 오르내림)
  - 양옆 큰 기둥 (검은 현무암 + 금/청금석 띠)
실행: python3 Tools/AnubisArt/anubis_a5_backdrop.py   (프로젝트 루트에서)
"""
import os
import random
import sys

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "SobekArt"))
import sobek_illusion_art as S  # noqa: E402  (grad, dither_bands, pylon, stars, column, water_lines, reeds)

BW, BH = S.BW, S.BH
OUT = os.path.join(S.OUT, "Sobek_Backdrop_A5_Anubis.png")


def jackal(d, x, base, s, col, face=1):
    """앉은 자칼 석상 실루엣 (받침대 + 몸 + 긴 귀)"""
    d.rectangle([x - s * 0.55, base - s * 0.25, x + s * 0.55, base], fill=col)              # 받침대
    d.polygon([(x - s * 0.45 * face, base - s * 0.25), (x - s * 0.40 * face, base - s * 0.75),
               (x + s * 0.05 * face, base - s * 0.95), (x + s * 0.35 * face, base - s * 0.6),
               (x + s * 0.45 * face, base - s * 0.25)], fill=col)                                 # 몸
    hx, hy = x + s * 0.12 * face, base - s * 1.05
    d.polygon([(hx - s * 0.12 * face, hy + s * 0.12), (hx + s * 0.38 * face, hy + s * 0.08),
               (hx + s * 0.08 * face, hy - s * 0.05)], fill=col)                                  # 주둥이
    d.polygon([(hx - s * 0.10 * face, hy), (hx - s * 0.06 * face, hy - s * 0.32), (hx + 0.0, hy - s * 0.02)], fill=col)  # 귀
    d.polygon([(hx + s * 0.02 * face, hy), (hx + s * 0.08 * face, hy - s * 0.30), (hx + s * 0.12 * face, hy - s * 0.02)], fill=col)
    d.ellipse([hx - s * 0.16, hy - s * 0.02, hx + s * 0.14, hy + s * 0.2], fill=col)            # 머리


def scale(d, x, base, h, col, gold):
    """큰 심판의 저울 (기둥 + 들보 + 접시 둘)"""
    d.rectangle([x - 2, base - h, x + 2, base], fill=col)
    d.rectangle([x - 10, base - 4, x + 10, base], fill=col)
    beam = base - h
    d.rectangle([x - h * 0.75, beam - 2, x + h * 0.75, beam + 1], fill=col)
    d.ellipse([x - 4, beam - 7, x + 4, beam + 1], fill=gold)
    for sx in (-1, 1):
        px = x + sx * h * 0.7
        d.line([(px, beam), (px - 9, beam + h * 0.35)], fill=gold)
        d.line([(px, beam), (px + 9, beam + h * 0.35)], fill=gold)
        d.chord([px - 12, beam + h * 0.30, px + 12, beam + h * 0.30 + 10], 0, 180, fill=gold)
    # 왼쪽 접시: 심장 / 오른쪽 접시: 깃털
    hx, hy = x - h * 0.7, beam + h * 0.30 - 4
    d.ellipse([hx - 4, hy - 3, hx + 4, hy + 4], fill=(200, 60, 50, 255))
    fx, fy = x + h * 0.7, beam + h * 0.30 - 12
    d.line([(fx, fy + 10), (fx + 2, fy - 2)], fill=(240, 236, 220, 255), width=3)


def main():
    rng = np.random.default_rng(55)
    prng = random.Random("A5_Anubis")
    hz = int(BH * 0.52)
    img = S.grad((18, 12, 44), (78, 58, 112))           # 두아트의 밤: 짙은 보라 -> 연보라
    img = S.dither_bands(img, 14)
    d = ImageDraw.Draw(img)
    S.stars(d, rng, 90, hz - 30, (236, 228, 200, 255))
    # 큰 은빛 달 (토트의 달) + 테두리
    mx, my, mr = BW * 0.72, hz - 78, 16
    d.ellipse([mx - mr - 5, my - mr - 5, mx + mr + 5, my + mr + 5], fill=(120, 110, 150, 255))
    d.ellipse([mx - mr, my - mr, mx + mr, my + mr], fill=(236, 232, 214, 255))
    d.ellipse([mx - mr + 6, my - mr + 3, mx + mr - 2, my + mr - 6], fill=(214, 208, 190, 255))

    sil = (34, 24, 48)
    sil_c, sil_s = sil + (255,), tuple(int(c * 0.65) for c in sil) + (255,)
    gold = (226, 176, 70, 255)
    # 지평선: 두 진리의 방 탑문 + 문 안의 금빛 + 저울, 양옆 자칼 석상
    S.pylon(d, BW * 0.5, hz, 150, 66, sil_c, sil_s)
    d.rectangle([BW * 0.5 - 6, hz - 26, BW * 0.5 + 6, hz], fill=(255, 210, 120, 255))
    d.rectangle([BW * 0.5 - 3, hz - 22, BW * 0.5 + 3, hz], fill=(255, 240, 190, 255))
    scale(d, BW * 0.5, hz - 70, 30, sil_c, gold)
    jackal(d, BW * 0.5 - 112, hz, 34, sil_c, 1)
    jackal(d, BW * 0.5 + 112, hz, 34, sil_c, -1)
    for x in (70, 100, 380, 410):
        S.palm(d, x, hz, prng.randint(22, 32), sil_c)
    d.rectangle([0, hz - 2, BW, hz], fill=sil_c)

    # 두아트의 강
    w0, w1 = (40, 52, 96), (10, 12, 34)
    arr = np.asarray(img).astype(np.float32)
    t = np.linspace(0, 1, BH - hz)[:, None]
    river = np.array(w0)[None, :] * (1 - t) + np.array(w1)[None, :] * t
    arr[hz:, :, :3] = river[:, None, :]
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGBA")
    img = S.dither_bands(img, 18)
    # 물에 비친 탑문 (거꾸로, 흐리게)
    refl = img.crop((0, hz - 70, BW, hz)).transpose(Image.FLIP_TOP_BOTTOM)
    refl = Image.blend(refl, Image.new("RGBA", refl.size, w0 + (255,)), 0.6)
    img.paste(refl, (0, hz))
    d = ImageDraw.Draw(img)
    # 물에 비친 문빛 + 달빛
    d.rectangle([BW * 0.5 - 6, hz + 6, BW * 0.5 + 6, hz + 8], fill=(255, 210, 120, 255))
    d.rectangle([BW * 0.5 - 3, hz + 14, BW * 0.5 + 3, hz + 15], fill=(255, 210, 120, 255))
    d.rectangle([mx - 10, hz + 10, mx + 10, hz + 11], fill=(200, 196, 180, 255))
    S.water_lines(d, hz + 12, BH, (92, 104, 160, 255), rng)
    # 앞쪽 파피루스 (아래 모서리)
    S.reeds(d, 0, 110, BH, 64, (16, 12, 26, 255), prng)
    S.reeds(d, BW - 110, BW, BH, 64, (16, 12, 26, 255), prng)
    # 양옆 큰 기둥: 검은 현무암 + 금 / 청금석 띠
    S.column(img, -10, 52, (58, 50, 70, 255), [(226, 176, 70, 255), (44, 70, 150, 255)], rng)
    S.column(img, BW - 42, 52, (58, 50, 70, 255), [(226, 176, 70, 255), (44, 70, 150, 255)], rng)
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, BW, 7], fill=(30, 24, 40, 255))
    for i, x in enumerate(range(0, BW, 12)):
        d.rectangle([x + 1, 2, x + 9, 5], fill=[(226, 176, 70, 255), (44, 70, 150, 255)][i % 2])
    img.convert("RGB").save(OUT)  # meta는 이미 있음 (guid 유지)
    print("saved", OUT)


if __name__ == "__main__":
    main()

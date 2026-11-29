# -*- coding: utf-8 -*-
"""
아누비스의 신전 벽화 4장 + 아누비스 비석 그림 생성기 (바스테트, 소베크 벽화와 같은 평면 이집트 벽화 화풍, 임시 그림)
그리기 도구는 Tools/BastetMural/bastet_murals.py, Tools/SobekArt/sobek_murals.py 것을 빌려 씀 (그 파일들은 안 고침)

만드는 것
  Assets/Resources/Horus/Mural/MU_AnubisP{n}_bg               : E를 누르면 먼저 크게 보여 주는 깨끗한 벽화
  Assets/Resources/Horus/Mural/MU_AnubisW{n}_bg / _rays / _player : 플레이어 등 뒤에서 낡은 벽화를 올려다보는 장면
  Assets/Resources/Horus/Mural/MU_AnubisS{n}_bg / _<조각>       : 벽화 속 인물이 움직이는 이야기 장면
  Assets/image/Anubis/Story/Anubis_Mural{n}.png                : 벽화 복도 벽에 걸리는 작은 도트 벽화 (128x64, 32 PPU = 4x2칸)
  Assets/image/Anubis/World/Anubis_Obj_Stele.png               : 아누비스 방 비석 (32x48 도트, 검은 현무암 + 금 자칼)
  Assets/Scripts/Puzzles/Anubis/Story/AnubisMuralArt.cs        : 조각 위치표

벽화 이야기 (네 시험의 뿌리)
  1 미라를 만든 신   : 오시리스의 몸을 거두어 처음 미라를 만들고 장기를 네 단지에 담았다      -> A1 카노푸스 단지
  2 마아트의 회랑    : 망자는 42 심판관 앞에서 하지 않은 죄를 고백한다. 거짓은 바닥을 무너뜨린다 -> A2 고백의 회랑
  3 심장의 저울      : 토트가 적고 아누비스가 단다. 깃털보다 무거우면 암무트가 삼킨다           -> A3 저울, 메인
  4 자칼의 길        : 어둠 속에서 자칼이 망자를 이끌고, 저울 너머 마지막 형판이 기다린다      -> A4 자칼의 길

실행: python3 Tools/AnubisArt/anubis_murals.py   (프로젝트 루트에서)
"""
import importlib.util
import math
import os
import random
import sys

from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "Tools", "SobekArt"))
from unity_meta import write_meta, write_folder_meta  # noqa: E402


def _load(name, path):
    spec = importlib.util.spec_from_file_location(name, path)
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


sm = _load("sobek_murals", os.path.join(ROOT, "Tools", "SobekArt", "sobek_murals.py"))
bm = sm.bm

W, H, SS = bm.W, bm.H, bm.SS
Pen, place, smooth, blank, finish = bm.Pen, bm.place, bm.smooth, bm.blank, bm.finish
INK, GOLD, GOLD_D, LAPIS, LAPIS_D, RED = bm.INK, bm.GOLD, bm.GOLD_D, bm.LAPIS, bm.LAPIS_D, bm.RED
GREEN, GREEN_D, SKIN, WHITE, SAND, SAND_D, BROWN = bm.GREEN, bm.GREEN_D, bm.SKIN, bm.WHITE, bm.SAND, bm.SAND_D, bm.BROWN
LINEN, LINEN_D = bm.LINEN, bm.LINEN_D
JACKAL = sm.JACKAL
JACKAL_L = (78, 70, 92, 255)
ALABASTER = (232, 222, 196, 255)
ALABASTER_D = (190, 176, 146, 255)
AMMIT_C = (96, 120, 70, 255)
AMMIT_L = (198, 150, 70, 255)
AMMIT_H = (150, 104, 92, 255)

OUT_MURAL = bm.OUT_MURAL
OUT_PIXEL = os.path.join(ROOT, "Assets", "image", "Anubis", "Story")
OUT_WORLD = os.path.join(ROOT, "Assets", "image", "Anubis", "World")
OUT_CS = os.path.join(ROOT, "Assets", "Scripts", "Puzzles", "Anubis", "Story", "AnubisMuralArt.cs")
PREVIEW = os.environ.get("ANUBIS_MURAL_PREVIEW")

bm.GLYPHS = ["ankh", "eye", "sun", "reed", "bread", "star", "ankh", "eye", "snake", "star"]


# ================= 인물 =================
def _head_human(pen, P, h):
    """사람 머리 (검은 가발 + 맨얼굴)"""
    pen.poly(P([(-0.07, -0.80), (-0.08, -0.93), (-0.02, -0.98), (0.06, -0.97), (0.09, -0.90), (0.08, -0.80)]), (30, 26, 36, 255), INK, 2.5)
    pen.poly(P([(0.02, -0.92), (0.10, -0.90), (0.115, -0.86), (0.09, -0.82), (0.03, -0.80)]), SKIN, INK, 2)
    ex, ey = P([(0.07, -0.885)])[0]
    pen.ellipse(ex, ey, h * 0.010, h * 0.007, INK, None, 0)


def _head_ibis(pen, P, h):
    """따오기 머리 토트 (검은 머리 + 길게 휜 부리)"""
    pen.poly(P([(-0.06, -0.80), (-0.06, -0.92), (0.0, -0.98), (0.06, -0.95), (0.07, -0.88), (0.03, -0.80)]), (40, 36, 44, 255), INK, 2.5)
    pen.poly(P([(0.05, -0.93), (0.15, -0.90), (0.24, -0.83), (0.28, -0.75), (0.26, -0.75), (0.20, -0.82), (0.12, -0.87), (0.05, -0.88)]), (60, 54, 60, 255), INK, 1.5)
    ex, ey = P([(0.03, -0.92)])[0]
    pen.ellipse(ex, ey, h * 0.011, h * 0.009, GOLD, INK, 1.2)
    # 달 원반
    cx, cy = P([(0.0, -1.05)])[0]
    pen.ellipse(cx, cy, h * 0.05, h * 0.05, (230, 230, 210, 255), INK, 2)


def figure(pen, x, y, h, face=1, head="jackal", item="was"):
    """서 있는 이집트 인물 옆모습 (몸은 소베크 벽화 그리기 도구를 그대로 쓰고 머리만 바꿈)"""
    heads = {"jackal": sm.jackal_head, "human": _head_human, "ibis": _head_ibis}
    original = sm.jackal_head
    sm.jackal_head = heads.get(head, original)
    try:
        sm.sobek_god(pen, x, y, h, face=face, item=item, crown=False, head_kind="jackal")
    finally:
        sm.jackal_head = original


def soul(pen, x, y, h, face=1):
    """망자 (흰 옷, 두 손을 든 사람)"""
    P = lambda pts: place(pts, x, y, h, face)
    pen.thick(P([(-0.04, -0.40), (-0.06, -0.04)]), SKIN, h * 0.04)
    pen.thick(P([(0.03, -0.40), (0.10, -0.04)]), SKIN, h * 0.04)
    pen.poly(P([(-0.09, -0.78), (0.07, -0.78), (0.12, -0.05), (-0.11, -0.05)]), WHITE, INK, 3)
    for k in range(5):
        yy = -0.65 + k * 0.12
        pen.line(P([(-0.08, yy), (0.08, yy + 0.02)]), LINEN_D, 1.5)
    pen.thick(P([(0.04, -0.72), (0.14, -0.86), (0.16, -0.98)]), SKIN, h * 0.032)
    pen.thick(P([(0.0, -0.72), (0.08, -0.88), (0.09, -1.0)]), SKIN, h * 0.032)
    _head_human(pen, P, h)


def mummy(pen, cx, y, L):
    """누운 미라 (리넨 띠 + 금 가면). cx = 가운데, y = 등 밑"""
    pts = smooth([(cx - L * 0.5, y), (cx - L * 0.52, y - L * 0.09), (cx - L * 0.3, y - L * 0.12), (cx + L * 0.3, y - L * 0.11),
                  (cx + L * 0.48, y - L * 0.13), (cx + L * 0.52, y - L * 0.06), (cx + L * 0.5, y)], 5, closed=True)
    pen.poly(pts, LINEN, INK, 3)
    for k in range(10):
        xx = cx - L * 0.45 + k * L * 0.085
        pen.line([(xx, y - L * 0.01), (xx + L * 0.03, y - L * 0.115)], LINEN_D, 2)
    pen.ellipse(cx + L * 0.44, y - L * 0.08, L * 0.07, L * 0.06, GOLD, INK, 2.5)
    pen.poly([(cx + L * 0.40, y - L * 0.14), (cx + L * 0.48, y - L * 0.16), (cx + L * 0.50, y - L * 0.03), (cx + L * 0.40, y - L * 0.02)], LAPIS, INK, 2)


def lion_bier(pen, cx, base, L):
    """사자 모양 침상"""
    top = base - L * 0.16
    pen.rect(cx - L * 0.5, top, cx + L * 0.5, top + L * 0.05, GOLD, INK, 2.5)
    for lx in (-0.42, 0.40):
        pen.thick([(cx + L * lx, top + L * 0.05), (cx + L * lx, base)], GOLD_D, L * 0.03, INK, 2)
        pen.ellipse(cx + L * lx + L * 0.02, base - L * 0.01, L * 0.03, L * 0.015, GOLD_D, INK, 1.5)
    # 사자 머리 (오른쪽)
    hx, hy = cx + L * 0.52, top - L * 0.05
    pen.ellipse(hx, hy, L * 0.06, L * 0.06, GOLD, INK, 2.5)
    pen.ellipse(hx + L * 0.02, hy - L * 0.01, L * 0.01, L * 0.008, INK, None, 0)
    pen.thick([(cx - L * 0.5, top), (cx - L * 0.56, top - L * 0.07)], GOLD, L * 0.02, INK, 1.5)  # 꼬리


def canopic(pen, x, base, h, head):
    """카노푸스 단지 (몸통 + 신의 머리 뚜껑)"""
    body = smooth([(x - h * 0.22, base), (x - h * 0.28, base - h * 0.35), (x - h * 0.20, base - h * 0.62), (x + h * 0.20, base - h * 0.62),
                   (x + h * 0.28, base - h * 0.35), (x + h * 0.22, base)], 5, closed=True)
    pen.poly(body, ALABASTER, INK, 2.5)
    for k in range(3):
        pen.line([(x - h * 0.08, base - h * (0.18 + k * 0.1)), (x + h * 0.08, base - h * (0.18 + k * 0.1))], ALABASTER_D, 2)
    hy = base - h * 0.78
    col = {"human": SKIN, "baboon": (120, 100, 80, 255), "jackal": JACKAL, "falcon": (110, 80, 50, 255)}[head]
    pen.ellipse(x, hy, h * 0.17, h * 0.16, col, INK, 2.5)
    if head == "jackal":
        pen.poly([(x - h * 0.12, hy - h * 0.08), (x - h * 0.08, hy - h * 0.32), (x - h * 0.02, hy - h * 0.12)], JACKAL, INK, 2)
        pen.poly([(x + h * 0.02, hy - h * 0.12), (x + h * 0.08, hy - h * 0.32), (x + h * 0.12, hy - h * 0.08)], JACKAL, INK, 2)
        pen.poly([(x + h * 0.1, hy - h * 0.02), (x + h * 0.32, hy + h * 0.02), (x + h * 0.12, hy + h * 0.08)], JACKAL, INK, 2)
    elif head == "falcon":
        pen.poly([(x + h * 0.12, hy - h * 0.04), (x + h * 0.24, hy + h * 0.04), (x + h * 0.12, hy + h * 0.08)], GOLD, INK, 2)
    elif head == "baboon":
        pen.ellipse(x + h * 0.1, hy + h * 0.04, h * 0.09, h * 0.07, (170, 140, 110, 255), INK, 2)
    else:
        pen.poly([(x - h * 0.17, hy - h * 0.02), (x - h * 0.2, hy + h * 0.2), (x - h * 0.08, hy + h * 0.1)], LAPIS, INK, 2)
    ex, ey = x + h * 0.06, hy - h * 0.02
    pen.ellipse(ex, ey, h * 0.025, h * 0.018, WHITE, INK, 1)


def judge(pen, x, base, h, seed):
    """앉아 있는 작은 심판관 (머리에 마아트의 깃털)"""
    rng = random.Random(seed)
    col = [LAPIS, GREEN, RED, GOLD][rng.randrange(4)]
    pen.rect(x - h * 0.2, base - h * 0.35, x + h * 0.22, base, (120, 90, 60, 255), INK, 2)  # 의자
    pen.poly([(x - h * 0.16, base - h * 0.35), (x + h * 0.14, base - h * 0.35), (x + h * 0.12, base - h * 0.75), (x - h * 0.14, base - h * 0.75)], col, INK, 2)
    pen.ellipse(x, base - h * 0.86, h * 0.13, h * 0.13, SKIN, INK, 2)
    pen.poly([(x - h * 0.03, base - h * 0.98), (x + h * 0.03, base - h * 0.98), (x + h * 0.02, base - h * 1.28), (x - h * 0.04, base - h * 1.25)], WHITE, INK, 1.5)


def feather(pen, x, base, h):
    pen.poly([(x, base), (x - h * 0.12, base - h * 0.5), (x - h * 0.02, base - h), (x + h * 0.11, base - h * 0.52)], WHITE, INK, 2.5)
    pen.line([(x, base), (x - h * 0.02, base - h * 0.97)], LINEN_D, 2)
    for k in range(6):
        yy = base - h * (0.2 + k * 0.12)
        pen.line([(x - h * 0.01, yy), (x - h * 0.1, yy - h * 0.05)], LINEN_D, 1.2)


def ammit(pen, x, base, L, face=1, mouth=0.0):
    """암무트 (악어 머리 + 사자 앞몸 + 하마 뒷몸)"""
    P = lambda pts: [(x + px * L * face, base + py * L) for px, py in pts]
    # 하마 뒷몸
    pen.poly(P(smooth([(-0.50, 0.0), (-0.52, -0.22), (-0.38, -0.36), (-0.10, -0.38), (0.0, -0.30), (0.0, 0.0)], 5, closed=True)), AMMIT_H, INK, 3)
    # 사자 앞몸 + 갈기
    pen.poly(P(smooth([(-0.05, 0.0), (-0.05, -0.36), (0.10, -0.50), (0.26, -0.48), (0.30, -0.30), (0.26, 0.0)], 5, closed=True)), AMMIT_L, INK, 3)
    pen.poly(P(smooth([(0.08, -0.36), (0.06, -0.58), (0.20, -0.66), (0.34, -0.56), (0.32, -0.38)], 5, closed=True)), (170, 110, 50, 255), INK, 2.5)
    for lx in (-0.42, -0.18, 0.04, 0.20):
        pen.thick(P([(lx, -0.05), (lx, 0.0), (lx + 0.06, 0.0)]), AMMIT_L if lx > 0 else AMMIT_H, L * 0.05, INK, 2)
    # 악어 머리
    up = -0.06 - mouth * 0.06
    pen.poly(P([(0.26, -0.58), (0.62, -0.54 + up), (0.64, -0.50 + up), (0.30, -0.46)]), AMMIT_C, INK, 2.5)
    pen.poly(P([(0.30, -0.46), (0.62, -0.44 + mouth * 0.04), (0.60, -0.40 + mouth * 0.04), (0.28, -0.40)]), (76, 98, 56, 255), INK, 2.5)
    for k in range(6):
        tx = 0.34 + k * 0.045
        pen.poly(P([(tx, -0.47 + up * 0.5), (tx + 0.012, -0.44), (tx + 0.024, -0.47 + up * 0.5)]), WHITE, None, 0)
    ex, ey = P([(0.34, -0.56)])[0]
    pen.ellipse(ex, ey, L * 0.016, L * 0.012, (230, 60, 40, 255), INK, 1.2)


def jackal_walk(pen, x, base, L, face=1, JACKAL=JACKAL):
    """걷는 검은 자칼"""
    P = lambda pts: [(x + px * L * face, base + py * L) for px, py in pts]
    pen.poly(P(smooth([(-0.40, -0.30), (-0.30, -0.42), (0.10, -0.44), (0.26, -0.40), (0.30, -0.30), (0.0, -0.24), (-0.36, -0.22)], 5, closed=True)), JACKAL, INK, 3)
    pen.thick(P(smooth([(-0.38, -0.36), (-0.55, -0.30), (-0.62, -0.18)], 5)), JACKAL, L * 0.05, INK, 2)  # 꼬리
    for lx, k in ((-0.30, 1), (-0.18, -1), (0.12, 1), (0.22, -1)):
        pen.thick(P([(lx, -0.28), (lx + 0.04 * k, -0.12), (lx + 0.02 * k, 0.0)]), JACKAL, L * 0.035, INK, 2)
    pen.poly(P([(0.24, -0.42), (0.30, -0.56), (0.36, -0.60), (0.40, -0.52), (0.56, -0.46), (0.54, -0.42), (0.36, -0.38)]), JACKAL, INK, 2.5)
    pen.poly(P([(0.31, -0.56), (0.30, -0.74), (0.37, -0.60)]), JACKAL, INK, 2)
    pen.poly(P([(0.36, -0.58), (0.38, -0.76), (0.42, -0.58)]), JACKAL, INK, 2)
    ex, ey = P([(0.40, -0.52)])[0]
    pen.ellipse(ex, ey, L * 0.014, L * 0.01, GOLD, INK, 1)
    pen.thick(P([(0.26, -0.44), (0.30, -0.40)]), RED, L * 0.02, None, 0)  # 붉은 목줄


def paw_trail(pen, pts, s):
    for i, (x, y) in enumerate(pts):
        off = s * 0.4 * (1 if i % 2 else -1)
        pen.ellipse(x, y + off, s * 0.45, s * 0.35, GOLD, None, 0)
        for k in range(4):
            a = -0.9 + k * 0.6
            pen.ellipse(x + math.cos(a) * s * 0.7, y + off - math.sin(a + 1.57) * s * 0.0 - s * 0.55 + abs(k - 1.5) * s * 0.1, s * 0.16, s * 0.16, GOLD, None, 0)


def plate(pen, cx, cy, s):
    """마지막 형판 (금 테두리 + 검은 판 + 자칼)"""
    pen.rect(cx - s, cy - s, cx + s, cy + s, GOLD, INK, 3)
    pen.rect(cx - s * 0.8, cy - s * 0.8, cx + s * 0.8, cy + s * 0.8, (30, 30, 36, 255), INK, 2)
    pen.poly([(cx - s * 0.3, cy + s * 0.5), (cx - s * 0.35, cy - s * 0.1), (cx - s * 0.2, cy - s * 0.6), (cx - s * 0.1, cy - s * 0.2),
              (cx + s * 0.4, cy - s * 0.1), (cx + s * 0.05, cy + s * 0.15), (cx + s * 0.05, cy + s * 0.5)], GOLD, None, 0)


def pylon(pen, cx, base, w, h):
    pen.poly([(cx - w * 0.6, base), (cx - w * 0.5, base - h), (cx + w * 0.5, base - h), (cx + w * 0.6, base)], (150, 112, 74, 255), INK, 3)
    pen.rect(cx - w * 0.2, base - h * 0.6, cx + w * 0.2, base, (30, 24, 22, 255), INK, 3)


def tiles(pen, x0, y0, cols, rows, cell, seed, broken=()):
    for r in range(rows):
        for c in range(cols):
            x, y = x0 + c * cell, y0 + r * cell * 0.45
            col = (196, 160, 104, 255) if (r + c) % 2 == 0 else (178, 140, 90, 255)
            if (c, r) in broken:
                col = (40, 30, 26, 255)
            pen.poly([(x, y), (x + cell, y), (x + cell * 1.08, y + cell * 0.45), (x + cell * 0.08, y + cell * 0.45)], col, INK, 1.5)


# ================= 벽화 4장 =================
def scene1():
    """미라를 만든 신: 아누비스가 사자 침상 위 오시리스를 미라로 만들고, 장기를 네 단지에 담음"""
    bg = bm.wall_base(81)
    pen = Pen(bg)
    bm.cracks(pen, 81)
    bm.borders(pen)
    bm.ground(pen, 600)
    bm.glyph_panel(pen, W - 52 - 2 * 54, 64, 2, 5, 54, 81)
    anubis = blank(); figure(Pen(anubis), 640, 598, 420, face=-1, head="jackal", item=None)
    bier = blank(); bp = Pen(bier)
    lion_bier(bp, 560, 598, 480)
    mummy(bp, 560, 520, 440)
    jars = blank(); jp = Pen(jars)
    for k, hd in enumerate(["human", "baboon", "jackal", "falcon"]):
        canopic(jp, 140 + k * 72, 598, 110, hd)
    glow = blank(); sm.rays(glow, 560, 420, 40, 220, 12, (255, 230, 170, 110))
    return bg, {"glow": glow, "anubis": anubis, "bier": bier, "jars": jars}


def scene2():
    """마아트의 회랑: 42 심판관 앞을 지나는 망자, 거짓 고백에 무너지는 바닥"""
    bg = bm.wall_base(82)
    pen = Pen(bg)
    bm.cracks(pen, 82)
    bm.borders(pen)
    bm.ground(pen, 600)
    judges = blank(); jp = Pen(judges)
    for k in range(14):
        judge(jp, 90 + k * 82, 250, 110, 82 + k)
    pen.thick([(40, 250), (W - 40, 250)], (88, 62, 40, 255), 4, None)
    floor = blank(); tiles(Pen(floor), 220, 520, 10, 2, 84, 82, broken={(6, 0), (7, 1)})
    sp = blank(); soul(Pen(sp), 420, 600, 230, face=1)
    big = blank(); feather(Pen(big), 1080, 600, 230)
    return bg, {"judges": judges, "floor": floor, "soul": sp, "feather": big}


def scene3():
    """심장의 저울: 아누비스가 저울을 맞추고 토트가 기록, 암무트가 기다림"""
    bg = bm.wall_base(83, night=True)
    pen = Pen(bg)
    bm.cracks(pen, 83)
    bm.borders(pen)
    bm.stars(pen, 83, 40, 160, 12)
    bm.ground(pen, 600)
    scale = blank(); sm.balance_scale(Pen(scale), 640, 598, 380, tilt=0.0)
    anubis = blank(); figure(Pen(anubis), 380, 598, 360, face=1, head="jackal", item=None)
    thoth = blank(); figure(Pen(thoth), 900, 598, 360, face=-1, head="ibis", item=None)
    beast = blank(); ammit(Pen(beast), 1110, 598, 270, face=-1, mouth=0.6)
    soul_ = blank(); soul(Pen(soul_), 150, 598, 220, face=1)
    return bg, {"scale": scale, "anubis": anubis, "thoth": thoth, "ammit": beast, "soul": soul_}


def scene4():
    """자칼의 길: 어둠 속 발자국을 따라가는 망자, 길 끝 문 위의 마지막 형판"""
    bg = bm.wall_base(84, night=True)
    pen = Pen(bg)
    pen.rect(22, 40, W - 22, 680, (36, 30, 40, 235), None, 0)
    bm.borders(pen)
    bm.stars(pen, 84, 40, 300, 24)
    bm.ground(pen, 600)
    trail = blank(); paw_trail(Pen(trail), [(260 + k * 70, 590 - (k % 3) * 6) for k in range(9)], 12)
    jackal = blank(); jackal_walk(Pen(jackal), 900, 598, 240, face=1, JACKAL=JACKAL_L)
    sp = blank(); soul(Pen(sp), 220, 598, 220, face=1)
    gate = blank(); pylon(Pen(gate), 1140, 598, 220, 360)
    plt = blank(); plate(Pen(plt), 1140, 160, 52)
    light = blank(); sm.rays(light, 1140, 160, 60, 200, 14, (255, 220, 140, 140))
    return bg, {"gate": gate, "light": light, "plate": plt, "trail": trail, "jackal": jackal, "soul": sp}


SCENES = [scene1, scene2, scene3, scene4]
PLAYER_X = [1140, 160, 160, 640]
PATCHES = [[(200, 160), (1100, 540), (760, 200)], [(150, 520), (1120, 140), (560, 400)],
           [(200, 160), (700, 230), (1150, 620)], [(1120, 140), (420, 200), (150, 540)]]


# ================= 비석 (32x48 도트) =================
def stele(path):
    im = Image.new("RGBA", (32, 48), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    rim, body, dark, gold, gold_d = (18, 14, 20, 255), (46, 42, 54, 255), (32, 28, 38, 255), (214, 168, 66, 255), (150, 110, 40, 255)
    d.rectangle([2, 40, 29, 47], fill=rim)
    d.rectangle([3, 41, 28, 46], fill=(96, 72, 46, 255))
    d.rectangle([5, 3, 26, 40], fill=rim)
    d.rectangle([6, 4, 25, 40], fill=body)
    d.rectangle([6, 2, 25, 3], fill=rim)
    d.line([(6, 4), (6, 40)], fill=dark)
    d.line([(25, 4), (25, 40)], fill=gold_d)
    d.rectangle([7, 4, 24, 5], fill=gold)
    # 엎드린 자칼 (금)
    for x, y in [(10, 13), (11, 13), (12, 13), (13, 13), (14, 13), (15, 13), (16, 13), (17, 13), (18, 13), (11, 12), (12, 12), (13, 12), (14, 12),
                 (15, 12), (16, 12), (17, 12), (18, 12), (18, 11), (19, 11), (19, 10), (20, 10), (21, 10), (19, 9), (20, 8), (21, 9), (22, 11),
                 (9, 12), (8, 11), (10, 14), (17, 14)]:
        d.point((x, y), fill=gold)
    d.point((20, 10), fill=(240, 220, 140, 255))
    # 글 줄
    for k in range(5):
        y = 19 + k * 4
        for x in range(9, 23, 3):
            d.line([(x, y), (x + 1, y)], fill=gold_d if (x + k) % 2 else (120, 100, 70, 255))
    os.makedirs(os.path.dirname(path), exist_ok=True)
    im.save(path)
    write_meta(path, "sprite", ppu=32, pivot=(0.5, 0.0), point=True)


# ================= 저장 =================
def save_layer(img_ss, art, layer, positions):
    small = finish(img_ss)
    box = small.getbbox()
    if box is None:
        print("빈 조각:", art, layer)
        return
    crop = small.crop(box)
    p = os.path.join(OUT_MURAL, f"MU_{art}_{layer}.png")
    crop.save(p)
    write_meta(p, "sprite", ppu=100, point=False)
    positions[f"{art}/{layer}"] = ((box[0] + box[2]) / 2.0, (box[1] + box[3]) / 2.0)


def save_bg(img, art):
    out = finish(img) if img.size[0] == W * SS else img
    p = os.path.join(OUT_MURAL, f"MU_{art}_bg.png")
    out.convert("RGB").save(p)
    write_meta(p, "sprite", ppu=100, point=False)
    return out


def pixel_mural(full, path):
    """벽에 걸 작은 도트 벽화 128x64 (검은 현무암 + 금 테두리)"""
    crop = full.crop((0, 40, W, 680)).convert("RGB")
    inner = crop.resize((120, 56), Image.LANCZOS).quantize(colors=40, method=Image.MEDIANCUT, dither=Image.NONE).convert("RGBA")
    out = Image.new("RGBA", (128, 64), (0, 0, 0, 0))
    d = ImageDraw.Draw(out)
    d.rectangle([0, 0, 127, 63], fill=(20, 16, 22, 255))
    d.rectangle([1, 1, 126, 62], fill=(196, 150, 60, 255))
    d.rectangle([3, 3, 124, 60], fill=(40, 34, 44, 255))
    out.paste(inner, (4, 4))
    out.save(path)
    write_meta(path, "sprite", ppu=32, pivot=(0.5, 0.0), point=True)


def write_cs(positions):
    lines = [
        "using System.Collections.Generic;",
        "using UnityEngine;",
        "",
        "// [자동 생성] Tools/AnubisArt/anubis_murals.py 가 만든 아누비스 벽화 조각 위치표 (직접 고치지 말 것)",
        "// 벽화 1280x720 픽셀, 왼쪽 위 0,0 / 조각 그림의 가운데. 그림을 다시 뽑으면 이 파일도 같이 바뀜",
        "public static class AnubisMuralArt",
        "{",
        "    private static readonly Dictionary<string, Vector2> Table = new Dictionary<string, Vector2>",
        "    {",
    ]
    for k in sorted(positions):
        x, y = positions[k]
        lines.append(f'        {{ "{k}", new Vector2({x:.1f}f, {y:.1f}f) }},')
    lines += [
        "    };",
        "",
        "    public static Vector2 Pos(string art, string layer)",
        "    {",
        "        if (Table.TryGetValue($\"{art}/{layer}\", out Vector2 p)) return p;",
        "        Debug.LogWarning($\"[아누비스 벽화] 위치표에 없음: {art}/{layer}\");",
        "        return new Vector2(640f, 360f);",
        "    }",
        "}",
        "",
    ]
    os.makedirs(os.path.dirname(OUT_CS), exist_ok=True)
    with open(OUT_CS, "w", encoding="utf-8") as f:
        f.write("\n".join(lines))


def main():
    if not os.path.isdir(OUT_MURAL):
        sys.exit("프로젝트 루트에서 실행하세요 (Assets/Resources/Horus/Mural 없음)")
    for folder in (os.path.join(ROOT, "Assets", "image", "Anubis"), OUT_PIXEL, OUT_WORLD):
        os.makedirs(folder, exist_ok=True)
        write_folder_meta(folder)
    rays_img = bm.horus_layer("rays")
    player = bm.horus_layer("player")
    positions = {}
    previews = []
    for i, fn in enumerate(SCENES, start=1):
        bg, layers = fn()
        s_art, w_art = f"AnubisS{i}", f"AnubisW{i}"
        save_bg(bg, s_art)
        for name, img in layers.items():
            save_layer(img, s_art, name, positions)
        full_ss = bm.composite(bg, list(layers.values()))
        clean = finish(full_ss)
        p = os.path.join(OUT_MURAL, f"MU_AnubisP{i}_bg.png")
        clean.convert("RGB").save(p)
        write_meta(p, "sprite", ppu=100, point=False)
        old = bm.aged(full_ss, 300 + i, PATCHES[i - 1])
        save_bg(old, w_art)
        for nm, im in (("rays", rays_img), ("player", player)):
            p = os.path.join(OUT_MURAL, f"MU_{w_art}_{nm}.png")
            im.save(p)
            write_meta(p, "sprite", ppu=100, point=False)
        positions[f"{w_art}/rays"] = (807.0, 360.0)
        positions[f"{w_art}/player"] = (float(PLAYER_X[i - 1]), 474.5)
        pixel_mural(old, os.path.join(OUT_PIXEL, f"Anubis_Mural{i}.png"))
        if PREVIEW:
            previews.append(clean)
        print(f"벽화 {i}: 조각 {len(layers)}개")
    stele(os.path.join(OUT_WORLD, "Anubis_Obj_Stele.png"))
    write_cs(positions)
    print("위치표:", OUT_CS)
    if PREVIEW and previews:
        sheet = Image.new("RGB", (W * 2, H * 2))
        for k, im in enumerate(previews):
            sheet.paste(im.convert("RGB"), ((k % 2) * W, (k // 2) * H))
        sheet.resize((W, H)).save(PREVIEW)
        print("미리보기:", PREVIEW)


if __name__ == "__main__":
    main()

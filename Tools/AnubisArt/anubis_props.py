# -*- coding: utf-8 -*-
"""
아누비스의 신전 오브젝트 도트 그림 생성기 (바닥/벽 타일과 같은 24px = 1칸, 같은 보랏빛 돌 색 + 검정, 금, 청금석)
아트팀 그림 대신 쓰는 임시 그림. 모두 실제 크기 그대로(크기 배율 1) 쓰도록 만듦

만드는 것 (Assets/image/Anubis/World/)
  Anubis_Obj_Pillar.png        24x72  기둥 (파피루스 머리 + 금 띠 + 자칼 문양)
  Anubis_Obj_Statue.png        36x48  아누비스 신상 (상자 위에 엎드린 검은 자칼)
  Anubis_Obj_Altar.png / _On   30x30  시험의 제단 (꺼짐 / 푸른 불)
  Anubis_Obj_JudgeGate.png     72x78  심판의 문 (탑문 + 저울 문양)
  Anubis_Obj_Stele.png         24x36  비석 (현무암 + 금 자칼 + 글 줄)
  Anubis_Obj_Scroll1~3.png     12x10  바닥의 양피지 조각
  Anubis_Obj_SealStone.png    168x36  석문 봉인석 (보물 홈 넷)
  Anubis_Obj_Jar1~4.png        12x20  카노푸스 단지 장식 (사람, 개코원숭이, 자칼, 매 뚜껑)
  Anubis_Obj_Scarab.png        14x12  스카라베
  Anubis_Obj_FloorSeal.png     96x96  홀 바닥 아누비스 문양 (상감)
  Anubis_Obj_Device.png / _On  24x24  시험 판 안의 장치 (꺼짐 / 풀림)

실행: python3 Tools/AnubisArt/anubis_props.py   (프로젝트 루트에서)
"""
import math
import os
import sys

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "Tools", "SobekArt"))
from unity_meta import write_meta, write_folder_meta  # noqa: E402

OUT = os.path.join(ROOT, "Assets", "image", "Anubis", "World")
PREVIEW = os.environ.get("ANUBIS_PROPS_PREVIEW")
PPU = 24

# ---- 색 (타일과 같은 계열) ----
T = (0, 0, 0, 0)
OUTL = (14, 11, 16, 255)
ST0 = (28, 24, 33, 255)    # 가장 어두운 돌
ST1 = (41, 35, 47, 255)
ST2 = (56, 49, 64, 255)
ST3 = (74, 66, 84, 255)
ST4 = (96, 88, 108, 255)   # 밝은 돌 가장자리
BK0 = (16, 14, 20, 255)    # 자칼 검정
BK1 = (30, 27, 38, 255)
BK2 = (52, 48, 64, 255)
GD0 = (120, 82, 30, 255)   # 금
GD1 = (176, 128, 46, 255)
GD2 = (222, 176, 72, 255)
GD3 = (250, 220, 130, 255)
LP0 = (24, 36, 84, 255)    # 청금석
LP1 = (40, 64, 140, 255)
LP2 = (78, 110, 190, 255)
RD = (156, 52, 40, 255)
LN0 = (150, 124, 84, 255)  # 양피지 / 리넨
LN1 = (196, 172, 120, 255)
LN2 = (226, 206, 160, 255)
AL0 = (150, 140, 118, 255)  # 설화석고 (단지)
AL1 = (196, 186, 160, 255)
AL2 = (230, 222, 200, 255)
SKIN = (176, 108, 62, 255)
BLUE0 = (60, 140, 200, 255)
BLUE1 = (140, 220, 255, 255)
BLUE2 = (230, 250, 255, 255)


class Pix:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.im = Image.new("RGBA", (w, h), T)
        self.p = self.im.load()

    def put(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.p[x, y] = c

    def rect(self, x0, y0, x1, y1, c):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.put(x, y, c)

    def hline(self, x0, x1, y, c):
        self.rect(x0, y, x1, y, c)

    def vline(self, x, y0, y1, c):
        self.rect(x, y0, x, y1, c)

    def ellipse(self, cx, cy, rx, ry, c):
        for y in range(int(cy - ry) - 1, int(cy + ry) + 2):
            for x in range(int(cx - rx) - 1, int(cx + rx) + 2):
                if ((x + 0.5 - cx) / max(rx, 0.1)) ** 2 + ((y + 0.5 - cy) / max(ry, 0.1)) ** 2 <= 1.0:
                    self.put(x, y, c)

    def poly(self, pts, c):
        ys = [p[1] for p in pts]
        for y in range(int(min(ys)), int(max(ys)) + 1):
            yc = y + 0.5
            xs = []
            for i in range(len(pts)):
                (x0, y0), (x1, y1) = pts[i], pts[(i + 1) % len(pts)]
                if (y0 <= yc < y1) or (y1 <= yc < y0):
                    xs.append(x0 + (yc - y0) * (x1 - x0) / (y1 - y0))
            xs.sort()
            for k in range(0, len(xs) - 1, 2):
                for x in range(int(math.ceil(xs[k] - 0.5)), int(math.floor(xs[k + 1] - 0.5)) + 1):
                    self.put(x, y, c)

    def outline(self, c=OUTL):
        """그림 둘레에 1px 검은 테두리 (투명한 칸 중 그림과 맞닿은 칸)"""
        src = self.im.copy().load()
        for y in range(self.h):
            for x in range(self.w):
                if src[x, y][3] != 0:
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx, y + dy
                    if 0 <= nx < self.w and 0 <= ny < self.h and src[nx, ny][3] != 0 and src[nx, ny] != c:
                        self.p[x, y] = c
                        break

    def save(self, name, pivot=(0.5, 0.0)):
        path = os.path.join(OUT, name)
        self.im.save(path)
        write_meta(path, "sprite", ppu=PPU, pivot=pivot, point=True)
        return self.im


# ================= 무늬 =================
def jackal_lying(g, x, y, s=1, body=BK0, rim=BK2, eye=GD2, collar=GD2):
    """엎드린 자칼 옆모습 (오른쪽을 봄). x, y = 왼쪽 아래. s = 1 또는 2배"""
    def r(x0, y0, x1, y1, c):
        g.rect(x + x0 * s, y - y1 * s, x + x1 * s + s - 1, y - y0 * s + s - 1, c)
    r(0, 0, 13, 2, body)      # 몸 (바닥에 닿음)
    r(1, 3, 11, 3, body)      # 등
    r(2, 4, 9, 4, rim)        # 등 윤기
    r(-2, 0, -1, 1, body)     # 꼬리
    r(-3, 1, -2, 2, body)
    r(11, 3, 14, 6, body)     # 목, 머리
    r(15, 4, 17, 5, body)     # 주둥이
    r(12, 7, 12, 9, body)     # 귀
    r(14, 7, 14, 9, body)
    r(13, 5, 13, 5, eye)      # 눈
    r(11, 2, 12, 2, collar)   # 목걸이
    r(14, 0, 17, 0, body)     # 앞발


def ankh(g, x, y, c=GD2):
    """앙크 (x = 가운데, y = 아래)"""
    g.vline(x, y - 4, y, c)
    g.hline(x - 2, x + 2, y - 4, c)
    g.put(x - 1, y - 5, c); g.put(x + 1, y - 5, c)
    g.put(x - 1, y - 6, c); g.put(x + 1, y - 6, c)
    g.put(x, y - 7, c)


def scale_glyph(g, cx, y, c=GD2):
    """저울 문양 (cx = 가운데, y = 받침 아래)"""
    g.vline(cx, y - 9, y, c)
    g.hline(cx - 2, cx + 2, y, c)
    g.hline(cx - 6, cx + 6, y - 9, c)
    for sx in (-6, 6):
        g.vline(cx + sx, y - 8, y - 6, c)
        g.hline(cx + sx - 2, cx + sx + 2, y - 5, c)


# ================= 오브젝트 =================
def pillar():
    g = Pix(24, 72)
    g.rect(5, 6, 18, 66, ST2)          # 기둥 몸
    g.rect(5, 6, 6, 66, ST3)
    g.rect(17, 6, 18, 66, ST1)
    for y in range(10, 64, 6):         # 세로 홈
        g.put(9, y, ST1); g.put(14, y + 3, ST1)
    g.rect(3, 66, 20, 71, ST3)         # 받침
    g.rect(3, 69, 20, 71, ST1)
    g.rect(2, 0, 21, 2, ST3)           # 머리 판
    g.poly([(2, 3), (21, 3), (18, 7), (5, 7)], GD1)   # 파피루스 머리 (금)
    g.hline(4, 19, 3, GD3)
    for x in (6, 9, 12, 15, 18):
        g.vline(x, 4, 6, GD0)
    g.rect(5, 10, 18, 11, GD1)         # 금 띠
    g.rect(5, 12, 18, 12, LP1)
    g.rect(5, 58, 18, 59, GD1)
    g.rect(5, 60, 18, 60, LP1)
    g.rect(8, 18, 15, 54, BK1)         # 세로 카르투슈 (상형문자 판)
    g.rect(8, 18, 15, 18, GD1); g.rect(8, 54, 15, 54, GD1)
    g.vline(8, 18, 54, GD0); g.vline(15, 18, 54, GD0)
    g.rect(10, 21, 13, 23, BK0); g.put(10, 20, BK0); g.put(13, 20, BK0); g.put(12, 22, GD2)   # 자칼 머리
    ankh(g, 11, 33, GD2)
    g.ellipse(11.5, 38.5, 2, 1.2, LP2); g.put(11, 38, BK0)    # 우제트 눈
    g.vline(11, 42, 47, GD1); g.hline(10, 13, 42, GD1)        # 와스 지팡이
    g.rect(10, 50, 13, 51, RD)
    g.outline()
    return g


def statue():
    g = Pix(36, 48)
    g.rect(3, 26, 32, 45, ST2)         # 상자(사당)
    g.rect(3, 26, 32, 27, ST3)
    g.rect(3, 44, 32, 47, ST1)
    g.rect(5, 30, 30, 42, ST1)
    for x in range(7, 29, 4):          # 상자 옆 금 무늬
        g.rect(x, 32, x + 1, 40, GD1)
        g.put(x, 36, LP2)
    g.rect(3, 26, 32, 26, GD2)
    # 엎드린 자칼 (2배)
    jackal_lying(g, 4, 24, 2)
    g.outline()
    return g


def altar(lit):
    g = Pix(30, 30)
    g.rect(3, 14, 26, 27, ST2)         # 제단 몸
    g.rect(3, 14, 26, 15, ST3)
    g.rect(2, 26, 27, 29, ST1)
    g.rect(6, 18, 23, 24, ST1)
    ankh(g, 14, 24, GD2 if lit else GD0)
    g.rect(1, 11, 28, 13, GD1 if lit else ST3)   # 윗판
    g.hline(1, 28, 11, GD3 if lit else ST4)
    g.ellipse(14.5, 9.5, 6, 2.5, ST1)            # 그릇
    g.ellipse(14.5, 9, 5, 1.6, BK0)
    if lit:
        g.poly([(10, 9), (19, 9), (17, 3), (14.5, 0), (12, 3)], BLUE0)
        g.poly([(12, 9), (17, 9), (16, 4), (14.5, 2), (13, 4)], BLUE1)
        g.rect(14, 5, 15, 8, BLUE2)
    g.outline()
    return g


def judge_gate():
    g = Pix(72, 78)
    # 탑문 두 날개
    g.poly([(2, 77), (8, 10), (30, 10), (30, 77)], ST2)
    g.poly([(42, 77), (42, 10), (64, 10), (70, 77)], ST2)
    g.poly([(2, 77), (8, 10), (10, 10), (5, 77)], ST3)
    g.poly([(67, 77), (62, 10), (64, 10), (70, 77)], ST1)
    g.rect(6, 4, 66, 10, ST3)           # 처마
    g.hline(6, 66, 4, ST4)
    g.rect(6, 8, 66, 10, GD1)
    for x in range(8, 66, 4):
        g.put(x, 9, LP1 if (x // 4) % 2 else RD)
    # 가운데 문
    g.rect(30, 22, 42, 77, BK0)
    g.rect(28, 16, 44, 21, ST3)
    g.hline(28, 44, 16, GD2)
    # 날개마다 저울 문양 + 자칼
    scale_glyph(g, 18, 40, GD2)
    scale_glyph(g, 54, 40, GD2)
    jackal_lying(g, 9, 62, 1, rim=BK2)
    jackal_lying(g, 45, 62, 1, rim=BK2)
    for y in range(46, 52, 2):
        g.hline(10, 26, y, ST1)
        g.hline(46, 62, y, ST1)
    # 문 안의 금빛 (심판정)
    g.rect(33, 64, 39, 77, GD0)
    g.rect(35, 68, 37, 77, GD2)
    g.outline()
    return g


def stele():
    g = Pix(24, 36)
    g.rect(1, 31, 22, 35, ST1)          # 받침
    g.hline(1, 22, 31, ST3)
    g.rect(3, 2, 20, 31, BK1)           # 현무암 몸
    g.ellipse(11.5, 3, 8.5, 3, BK1)     # 둥근 머리
    g.vline(3, 2, 31, BK2)
    g.vline(20, 2, 31, BK0)
    g.hline(5, 18, 6, GD1)
    jackal_lying(g, 4, 14, 1, body=GD2, rim=GD3, eye=BK0, collar=LP2)   # 금 자칼
    for k in range(4):                  # 글 줄
        y = 18 + k * 3
        for x in range(5, 19, 3):
            g.hline(x, x + 1, y, GD0 if (x + k) % 2 else (90, 80, 70, 255))
    g.outline()
    return g


def scroll(variant):
    g = Pix(12, 10)
    shapes = [
        [(0, 2), (11, 0), (11, 8), (2, 9), (0, 7)],
        [(1, 0), (10, 1), (11, 7), (6, 9), (0, 8)],
        [(0, 1), (8, 0), (11, 4), (10, 9), (1, 8)],
    ]
    g.poly(shapes[variant], LN1)
    g.poly([(p[0] * 0.8 + 1, p[1] * 0.8 + 1) for p in shapes[variant]], LN2)
    for k in range(3):
        y = 3 + k * 2
        g.hline(2 + k % 2, 8, y, LN0)
    g.put(9, 2, RD)
    g.outline((70, 52, 30, 255))
    return g


def seal_stone():
    g = Pix(168, 36)
    g.rect(0, 4, 167, 35, ST2)
    g.rect(0, 4, 167, 6, ST3)
    g.hline(0, 167, 4, ST4)
    g.rect(0, 32, 167, 35, ST1)
    for x in range(0, 168, 24):         # 돌 이음매
        g.vline(x, 7, 31, ST1)
    g.hline(0, 167, 19, ST1)
    g.rect(64, 9, 103, 29, BK1)         # 가운데 봉인 판
    g.rect(64, 9, 103, 10, GD1)
    g.rect(64, 28, 103, 29, GD1)
    jackal_lying(g, 72, 24, 1, body=GD2, rim=GD3, eye=BK0, collar=LP2)
    for k, x in enumerate((18, 42, 126, 150)):   # 보물 홈 넷
        g.ellipse(x + 0.5, 19.5, 6, 6, BK0)
        g.ellipse(x + 0.5, 19.5, 4, 4, (36, 30, 40, 255))
        g.put(x, 13, GD2)
    g.outline()
    return g


def canopic(head):
    g = Pix(12, 20)
    g.poly([(2, 19), (1, 13), (2, 9), (9, 9), (10, 13), (9, 19)], AL1)
    g.vline(2, 10, 18, AL2)
    g.vline(9, 10, 18, AL0)
    g.hline(3, 8, 13, AL0)
    g.hline(3, 8, 16, AL0)
    col = {"human": SKIN, "baboon": (130, 110, 90, 255), "jackal": BK0, "falcon": (120, 86, 54, 255)}[head]
    g.ellipse(5.5, 6, 3.5, 3, col)
    if head == "jackal":
        g.vline(3, 0, 3, BK0); g.vline(7, 0, 3, BK0)
        g.rect(8, 5, 10, 6, BK0)
        g.put(6, 5, GD2)
    elif head == "falcon":
        g.rect(8, 5, 9, 6, GD1)
        g.put(6, 5, BK0)
    elif head == "baboon":
        g.rect(6, 6, 9, 8, (170, 146, 120, 255))
        g.put(6, 5, BK0)
    else:
        g.rect(2, 4, 3, 9, LP1)
        g.put(6, 5, BK0)
    g.hline(2, 9, 9, GD1)
    g.outline()
    return g


def scarab():
    g = Pix(14, 12)
    g.ellipse(7, 7, 4.5, 4.5, (40, 90, 110, 255))
    g.vline(7, 3, 11, (24, 56, 70, 255))
    g.ellipse(7, 2.5, 2.5, 1.6, (30, 70, 90, 255))
    for y in (5, 8):
        g.put(1, y, BK1); g.put(2, y, BK1); g.put(12, y, BK1); g.put(11, y, BK1)
    g.put(5, 5, (120, 200, 210, 255))
    g.outline()
    return g


def floor_seal():
    g = Pix(96, 96)
    c = 47.5
    g.ellipse(c, c, 47, 47, ST1)
    g.ellipse(c, c, 45, 45, GD0)
    g.ellipse(c, c, 43, 43, ST2)
    g.ellipse(c, c, 36, 36, ST1)
    g.ellipse(c, c, 34, 34, BK1)
    for k in range(16):                 # 둘레 금 점
        a = k / 16 * math.tau
        g.rect(int(c + math.cos(a) * 39.5) - 1, int(c + math.sin(a) * 39.5) - 1, int(c + math.cos(a) * 39.5), int(c + math.sin(a) * 39.5), GD1 if k % 2 else LP1)
    jackal_lying(g, 26, 58, 2, body=GD1, rim=GD2, eye=BK0, collar=LP2)
    scale_glyph(g, 48, 78, GD1)
    return g


def device(lit):
    g = Pix(24, 24)
    g.rect(2, 12, 21, 23, ST2)
    g.hline(2, 21, 12, ST3)
    g.rect(2, 21, 21, 23, ST1)
    g.ellipse(11.5, 9.5, 8, 8, ST3)     # 원판
    g.ellipse(11.5, 9.5, 6.5, 6.5, BK1)
    for k in range(8):
        a = k / 8 * math.tau
        g.put(int(11.5 + math.cos(a) * 5), int(9.5 + math.sin(a) * 5), BLUE1 if lit else GD0)
    g.ellipse(11.5, 9.5, 2, 2, BLUE2 if lit else GD1)
    if lit:
        g.rect(9, 15, 14, 18, BLUE0)
        g.rect(10, 16, 13, 17, BLUE1)
    g.outline()
    return g


def main():
    os.makedirs(OUT, exist_ok=True)
    write_folder_meta(OUT)
    made = [
        ("Anubis_Obj_Pillar.png", pillar()),
        ("Anubis_Obj_Statue.png", statue()),
        ("Anubis_Obj_Altar.png", altar(False)),
        ("Anubis_Obj_Altar_On.png", altar(True)),
        ("Anubis_Obj_JudgeGate.png", judge_gate()),
        ("Anubis_Obj_Stele.png", stele()),
        ("Anubis_Obj_Scroll1.png", scroll(0)),
        ("Anubis_Obj_Scroll2.png", scroll(1)),
        ("Anubis_Obj_Scroll3.png", scroll(2)),
        ("Anubis_Obj_SealStone.png", seal_stone()),
        ("Anubis_Obj_Jar1.png", canopic("human")),
        ("Anubis_Obj_Jar2.png", canopic("baboon")),
        ("Anubis_Obj_Jar3.png", canopic("jackal")),
        ("Anubis_Obj_Jar4.png", canopic("falcon")),
        ("Anubis_Obj_Scarab.png", scarab()),
        ("Anubis_Obj_FloorSeal.png", floor_seal()),
        ("Anubis_Obj_Device.png", device(False)),
        ("Anubis_Obj_Device_On.png", device(True)),
    ]
    for name, g in made:
        pivot = (0.5, 0.5) if name.startswith("Anubis_Obj_FloorSeal") or name.startswith("Anubis_Obj_Device") else (0.5, 0.0)
        g.save(name, pivot)
        print("그림:", name, g.im.size)
    if PREVIEW:
        floor = Image.open(os.path.join(ROOT, "Assets", "image", "Test", "Anubis_tiles", "Anubis_floor_1.png")).convert("RGBA")
        W = sum(g.im.width for _, g in made) + 8 * len(made)
        sheet = Image.new("RGBA", (W, 100), (0, 0, 0, 255))
        for y in range(0, 100, 24):
            for x in range(0, W, 24):
                sheet.paste(floor, (x, y))
        x = 4
        for _, g in made:
            sheet.alpha_composite(g.im, (x, 98 - g.im.height))
            x += g.im.width + 8
        sheet.resize((W * 3, 300), Image.NEAREST).save(PREVIEW)
        print("미리보기:", PREVIEW)


if __name__ == "__main__":
    main()

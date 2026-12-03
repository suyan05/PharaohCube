# -*- coding: utf-8 -*-
"""
게임 클리어 에필로그 소품 (발굴 현장에서 깨어날 때 손에 든 깃털, 옆에 놓인 큐브)
- End_Feather.png: 마아트의 깃털 (흰 깃 + 금빛 깃대), 10x22, 32 PPU
- End_Cube.png: 여섯 면이 채워져 금빛으로 빛나는 큐브 (중앙 홀 큐브 그림에서 받침을 빼고 잘라 씀), 32 PPU
출력: Assets/Resources/Ending/ (+meta, 점 필터)
"""
import os
import uuid

from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Resources", "Ending")
CUBE_SRC = os.path.join(ROOT, "Assets", "image", "Hall", "World", "Hall_Obj_Cube_On.png")
META_SRC = os.path.join(ROOT, "Assets", "image", "Horus", "Object", "HO_Feather.png.meta")
os.makedirs(OUT, exist_ok=True)


def save(img, name, pivot_bottom=False):
    path = os.path.join(OUT, name + ".png")
    img.save(path)
    meta = path + ".meta"
    guid = None
    if os.path.exists(meta):
        guid = [l.split(": ")[1].strip() for l in open(meta, encoding="utf-8") if l.startswith("guid:")][0]
    lines = open(META_SRC, encoding="utf-8").read().split("\n")
    lines[1] = "guid: " + (guid or uuid.uuid4().hex)
    t = "\n".join(lines)
    if pivot_bottom:
        t = t.replace("  alignment: 0\n  spritePivot: {x: 0.5, y: 0.5}", "  alignment: 7\n  spritePivot: {x: 0.5, y: 0}", 1)
    # 원본(깃털)의 조각 정보는 지움 (한 장짜리 그림)
    import re
    t = re.sub(r"  internalIDToNameTable:\n(?:  - first:\n      213: -?\d+\n    second: \S+\n)+", "  internalIDToNameTable: []\n", t)
    t = re.sub(r"    sprites:\n    - serializedVersion: 2\n.*?      weights: \[\]\n", "    sprites: []\n", t, flags=re.S)
    t = re.sub(r"    nameFileIdTable:\n(?:      \S+: -?\d+\n)+", "    nameFileIdTable: {}\n", t)
    open(meta, "w", encoding="utf-8", newline="\n").write(t)
    print("saved", path)


# ---- 마아트의 깃털 ----
f = Image.new("RGBA", (10, 22), (0, 0, 0, 0))
d = ImageDraw.Draw(f)
OUTL, WHITE, SHADE, GOLD, GOLD_D = (70, 58, 40, 255), (250, 248, 236, 255), (206, 214, 224, 255), (240, 196, 80, 255), (176, 128, 40, 255)
d.polygon([(5, 0), (8, 4), (9, 10), (8, 16), (5, 19), (2, 16), (1, 10), (2, 4)], fill=OUTL)
d.polygon([(5, 1), (7, 4), (8, 10), (7, 15), (5, 18), (3, 15), (2, 10), (3, 4)], fill=WHITE)
d.polygon([(5, 2), (7, 5), (7, 14), (5, 17)], fill=SHADE)
d.line([5, 1, 5, 21], fill=GOLD)
d.point([(5, 20), (5, 21)], fill=GOLD_D)
for y in (6, 10, 14):
    d.point([(3, y), (7, y + 1)], fill=SHADE)
save(f, "End_Feather", pivot_bottom=True)

# ---- 큐브 (받침 빼고, 금빛 테두리 강하게) ----
src = Image.open(CUBE_SRC).convert("RGBA")
w, h = src.size
px = src.load()
rows = []
for y in range(h):  # 보랏빛(큐브) 픽셀이 있는 줄만
    if any(px[x, y][3] > 0 and px[x, y][2] > px[x, y][0] + 10 for x in range(w)):
        rows.append(y)
top, bottom = rows[0], rows[-1]
cols = [x for x in range(w) if any(px[x, y][3] > 0 and px[x, y][2] > px[x, y][0] + 10 for y in range(top, bottom + 1))]
cube = src.crop((cols[0] - 1, max(0, top - 1), cols[-1] + 2, bottom + 2))
# 받침 색(갈색) 지우기
cp = cube.load()
for y in range(cube.size[1]):
    for x in range(cube.size[0]):
        r, g, b, a = cp[x, y]
        if a and r > b + 20 and g > b:  # 갈색/금색 중 받침 쪽(아래 가장자리)만
            if y > cube.size[1] * 0.82:
                cp[x, y] = (0, 0, 0, 0)
cube = cube.resize((cube.size[0] // 3, cube.size[1] // 3), Image.NEAREST)
save(cube, "End_Cube", pivot_bottom=True)

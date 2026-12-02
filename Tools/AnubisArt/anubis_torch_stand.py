# -*- coding: utf-8 -*-
"""
아누비스 신전 바닥에 세우는 횃대 (호루스/바스테트 벽 횃대와 같은 금빛 그릇 + 검은 현무암 기둥)
- 불꽃은 그림에 없음: HorusPixelFlame이 그릇 테두리(맨 위에서 8px) 위에 움직이는 불꽃을 얹음
- 32 PPU, 기준점 아래 가운데 (바닥에 세움)
출력: Assets/image/Anubis/World/Anubis_Obj_TorchStand.png (+meta)
"""
import os
import uuid

from PIL import Image, ImageDraw

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SRC = os.path.join(ROOT, "Assets", "Resources", "Horus", "PixelFx", "HO_Sconce_Base.png")
OUT = os.path.join(ROOT, "Assets", "image", "Anubis", "World", "Anubis_Obj_TorchStand.png")

sconce = Image.open(SRC).convert("RGBA")
W, H = sconce.size[0], 48
img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
cup = sconce.crop((0, 0, W, 15))           # 벽 횃대의 금빛 그릇 부분만 (테두리가 맨 위에서 8px)
img.alpha_composite(cup, (0, 0))
d = ImageDraw.Draw(img)
OUTL, STONE, STONE_L, GOLD, GOLD_D, LAP = (28, 20, 14, 255), (46, 40, 52, 255), (72, 64, 80, 255), (232, 184, 74, 255), (168, 122, 34, 255), (44, 70, 150, 255)
cx = W // 2
# 기둥 (위는 그릇 아래에 붙음)
d.rectangle([cx - 3, 14, cx + 2, 40], fill=OUTL)
d.rectangle([cx - 2, 14, cx + 1, 40], fill=STONE)
d.line([cx - 2, 14, cx - 2, 40], fill=STONE_L)
for y in (19, 30):                          # 금 + 청금석 띠
    d.rectangle([cx - 3, y, cx + 2, y + 2], fill=GOLD)
    d.line([cx - 3, y + 1, cx + 2, y + 1], fill=LAP)
# 받침 (두 단)
d.rectangle([cx - 6, 40, cx + 5, 43], fill=OUTL); d.rectangle([cx - 5, 40, cx + 4, 42], fill=GOLD_D)
d.rectangle([cx - 8, 43, cx + 7, 47], fill=OUTL); d.rectangle([cx - 7, 43, cx + 6, 46], fill=STONE); d.line([cx - 7, 43, cx + 6, 43], fill=STONE_L)
img.save(OUT)

meta = OUT + ".meta"
guid = None
if os.path.exists(meta):
    guid = [l.split(": ")[1].strip() for l in open(meta, encoding="utf-8") if l.startswith("guid:")][0]
tmpl = open(SRC + ".meta", encoding="utf-8").read()
lines = tmpl.split("\n")
lines[1] = "guid: " + (guid or uuid.uuid4().hex)
t = "\n".join(lines)
t = t.replace("  alignment: 0\n  spritePivot: {x: 0.5, y: 0.5}", "  alignment: 7\n  spritePivot: {x: 0.5, y: 0}", 1)
# 원본(벽 횃대)의 여러 조각 정보는 지움 (한 장짜리 그림)
import re
t = re.sub(r"  internalIDToNameTable:\n(?:  - first:\n      213: -?\d+\n    second: \S+\n)+", "  internalIDToNameTable: []\n", t)
t = re.sub(r"    sprites:\n    - serializedVersion: 2\n.*?      weights: \[\]\n", "    sprites: []\n", t, flags=re.S)
t = re.sub(r"    nameFileIdTable:\n(?:      \S+: -?\d+\n)+", "    nameFileIdTable: {}\n", t)
open(meta, "w", encoding="utf-8", newline="\n").write(t)
print("saved", OUT)

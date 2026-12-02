# 아누비스 새 시험(라/바스테트/토트/호루스 방식) 그림
# 출력: Assets/Resources/Anubis/Trial2/*.png (24 PPU, 포인트 필터)
import os, math, uuid
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Anubis', 'Trial2')
os.makedirs(OUT, exist_ok=True)
META = open(os.path.join(ROOT, 'Assets/image/Anubis/World/Anubis_Obj_Pillar.png.meta'), encoding='utf-8').read()

def C(h, a=255):
    h = h.lstrip('#'); return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)

def save(img, name, ppu=24, pivot=(0.5, 0.5)):
    p = os.path.join(OUT, name + '.png'); img.save(p)
    m = p + '.meta'
    guid = None
    if os.path.exists(m):
        guid = [l.split(': ')[1] for l in open(m, encoding='utf-8') if l.startswith('guid:')][0].strip()
    t = META.replace(META.split('\n')[1], 'guid: ' + (guid or uuid.uuid4().hex))
    t = t.replace('spritePixelsToUnits: 24', 'spritePixelsToUnits: %d' % ppu)
    t = t.replace('spritePivot: {x: 0.5, y: 0.0}', 'spritePivot: {x: %s, y: %s}' % pivot).replace('alignment: 7', 'alignment: 9')
    open(m, 'w', encoding='utf-8', newline='\n').write(t)

GOLD, GOLD_D, LAP, LAP_L, INK, SAND, SAND_D, RED, WHITE = C('e8b84a'), C('a87a22'), C('22407f'), C('3a63b8'), C('1c140c'), C('d8c08a'), C('a88f5c'), C('b8362c'), C('f2ead6')

def plate(base=SAND, rim=SAND_D):
    im = Image.new('RGBA', (24, 24), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rectangle([1, 1, 22, 22], fill=rim); d.rectangle([2, 2, 21, 21], fill=base)
    d.line([3, 21, 21, 21], fill=rim); d.line([21, 3, 21, 21], fill=rim)
    return im, d

# ---- 의식 바닥판 6종 (바스테트 방식) ----
def rite(i):
    im, d = plate()
    if i == 0:   # 물 항아리 (정화)
        d.ellipse([7, 8, 16, 19], fill=LAP_L); d.rectangle([9, 5, 14, 8], fill=LAP); d.line([10, 11, 13, 11], fill=WHITE)
    elif i == 1: # 나트론 소금 더미
        d.polygon([(5, 18), (12, 6), (19, 18)], fill=WHITE); d.line([5, 18, 19, 18], fill=SAND_D); d.point([(10, 13), (14, 15), (12, 10)], fill=SAND_D)
    elif i == 2: # 갈고리
        d.line([12, 4, 12, 15], fill=INK, width=2); d.arc([7, 11, 15, 19], 0, 180, fill=INK, width=2); d.point([(7, 15)], fill=INK)
    elif i == 3: # 카노푸스 단지
        d.rectangle([8, 10, 16, 19], fill=GOLD); d.ellipse([8, 5, 16, 12], fill=GOLD_D); d.point([(10, 8), (14, 8)], fill=INK)
    elif i == 4: # 붕대 두루마리
        d.ellipse([6, 8, 17, 17], fill=WHITE); d.ellipse([10, 11, 13, 14], fill=SAND_D); d.line([16, 13, 21, 18], fill=WHITE, width=2)
    else:        # 황금 가면
        d.rectangle([7, 5, 16, 19], fill=GOLD); d.rectangle([5, 6, 7, 16], fill=LAP); d.rectangle([16, 6, 18, 16], fill=LAP)
        d.point([(9, 10), (14, 10)], fill=INK); d.line([10, 15, 13, 15], fill=GOLD_D)
    return im
NAMES_R = ['물', '나트론', '갈고리', '단지', '붕대', '가면']
for i in range(6): save(rite(i), f'Rite_{i}')

# ---- 상형문자 바닥판 6종 (토트 방식) ----
def glyph(i):
    im, d = plate(C('cdbb8e'), C('8f7b52'))
    if i == 0:   # 앙크
        d.ellipse([9, 4, 15, 11], outline=INK, width=2); d.line([12, 11, 12, 20], fill=INK, width=2); d.line([7, 13, 17, 13], fill=INK, width=2)
    elif i == 1: # 깃털
        d.line([12, 4, 12, 20], fill=INK); d.polygon([(12, 4), (16, 9), (15, 18), (12, 20)], fill=C('4a5f8a'))
    elif i == 2: # 자칼 (엎드린)
        d.rectangle([6, 13, 18, 17], fill=INK); d.polygon([(15, 13), (18, 7), (19, 13)], fill=INK); d.polygon([(16, 9), (17, 5), (18, 9)], fill=INK); d.line([5, 15, 3, 12], fill=INK)
    elif i == 3: # 물결
        for y in (7, 12, 17):
            for x in range(4, 20, 4): d.line([x, y + 1, x + 2, y - 1], fill=LAP, width=2); d.line([x + 2, y - 1, x + 4, y + 1], fill=LAP, width=2)
    elif i == 4: # 눈
        d.ellipse([5, 8, 19, 15], outline=INK, width=2); d.ellipse([10, 9, 14, 14], fill=INK); d.line([8, 16, 7, 20], fill=INK, width=2)
    else:        # 갈대
        d.line([12, 20, 12, 6], fill=C('3d5a2a'), width=2); d.polygon([(12, 4), (16, 9), (12, 10)], fill=C('3d5a2a')); d.line([12, 12, 8, 9], fill=C('3d5a2a'))
    return im
for i in range(6): save(glyph(i), f'Glyph_{i}')

# ---- 비석, 사제 석상, 방울, 회전 발판 ----
st = Image.new('RGBA', (24, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(st)
d.rounded_rectangle([4, 2, 19, 30], 6, fill=C('6b5e4c')); d.rounded_rectangle([5, 3, 18, 29], 5, fill=C('8a7a62'))
for y in range(8, 26, 4): d.line([8, y, 15, y], fill=C('4a3f30'))
d.rectangle([2, 28, 21, 31], fill=C('4a3f30'))
save(st, 'Stele', 24, (0.5, 0.0))

def priest(on):
    im = Image.new('RGBA', (24, 40), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rectangle([4, 34, 19, 39], fill=C('4a3f30'))
    d.rectangle([7, 16, 16, 34], fill=C('2a2622')); d.rectangle([7, 18, 16, 21], fill=GOLD)  # 몸 + 목걸이
    d.polygon([(8, 16), (16, 16), (17, 8), (13, 5), (9, 7)], fill=C('1a1714'))            # 자칼 머리
    d.polygon([(10, 7), (11, 0), (13, 6)], fill=C('1a1714')); d.polygon([(13, 6), (15, 1), (16, 8)], fill=C('1a1714'))
    d.line([16, 11, 20, 12], fill=C('1a1714'), width=2)                                   # 주둥이
    eye = C('ffd34a') if on else C('5a4a2a')
    d.point([(14, 10), (15, 10)], fill=eye)
    if on:
        for r in range(4, 0, -1):
            a = 50 + 40 * (4 - r)
            d.ellipse([14 - r, 10 - r, 15 + r, 10 + r], outline=(255, 210, 80, a))
        d.point([(14, 10), (15, 10)], fill=C('fff2b0'))
    return im
save(priest(False), 'Priest_Off', 24, (0.5, 0.0)); save(priest(True), 'Priest_On', 24, (0.5, 0.0))

bell = Image.new('RGBA', (24, 24), (0, 0, 0, 0)); d = ImageDraw.Draw(bell)
d.rectangle([3, 2, 20, 4], fill=C('5a4630')); d.line([5, 4, 5, 21], fill=C('5a4630'), width=2); d.line([18, 4, 18, 21], fill=C('5a4630'), width=2)
d.ellipse([7, 7, 16, 16], fill=GOLD); d.ellipse([9, 9, 14, 14], fill=GOLD_D); d.rectangle([3, 20, 20, 22], fill=C('3a2c1c'))
save(bell, 'Bell')

rot, d = plate(C('9a8a6a'), C('5a4e3a'))
d.arc([5, 5, 18, 18], 30, 330, fill=C('3fb0a8'), width=2); d.polygon([(17, 6), (20, 11), (14, 10)], fill=C('3fb0a8'))
save(rot, 'Rotator')

# ---- 라 방식: 밤의 시간 아이콘 6종 (32x32) ----
def hour(i):
    im = Image.new('RGBA', (32, 32), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.ellipse([1, 1, 30, 30], fill=C('1d2440')); d.ellipse([2, 2, 29, 29], outline=GOLD_D)
    if i == 0:   # 숫양 머리의 라 (뿔 + 해)
        d.ellipse([11, 4, 20, 13], fill=C('e05a2a')); d.ellipse([9, 12, 22, 26], fill=C('c9b48a'))
        d.arc([5, 12, 15, 22], 90, 300, fill=GOLD, width=2); d.arc([16, 12, 26, 22], 240, 90, fill=GOLD, width=2); d.point([(13, 18), (18, 18)], fill=INK)
    elif i == 1: # 메헨 (똬리 튼 뱀)
        for r in (11, 8, 5): d.arc([16 - r, 16 - r, 16 + r, 16 + r], 0, 330, fill=C('7fbf5a'), width=2)
        d.ellipse([24, 13, 28, 17], fill=C('7fbf5a'))
    elif i == 2: # 아펩 (붉은 큰 뱀)
        pts = [(4, 22), (9, 14), (14, 22), (19, 14), (24, 22)]
        d.line(pts, fill=RED, width=3); d.polygon([(24, 22), (29, 17), (28, 24)], fill=RED); d.point([(27, 20)], fill=C('ffe060'))
    elif i == 3: # 케프리 (쇠똥구리 + 해)
        d.ellipse([12, 3, 20, 10], fill=C('f0a030')); d.ellipse([10, 11, 22, 26], fill=C('2f6f6a')); d.line([16, 11, 16, 26], fill=INK)
        for y in (14, 19, 24): d.line([10, y, 6, y + 1], fill=INK); d.line([22, y, 26, y + 1], fill=INK)
    elif i == 4: # 오시리스 (흰 왕관 + 초록 얼굴)
        d.polygon([(12, 4), (20, 4), (19, 14), (13, 14)], fill=WHITE); d.ellipse([15, 2, 18, 5], fill=WHITE)
        d.rectangle([12, 14, 20, 24], fill=C('4f9a5a')); d.point([(14, 18), (18, 18)], fill=INK); d.line([16, 24, 16, 28], fill=C('5a3a1a'))
    else:        # 문지기 뱀 (문 + 코브라)
        d.rectangle([6, 6, 10, 27], fill=C('8a7a62')); d.rectangle([22, 6, 26, 27], fill=C('8a7a62')); d.rectangle([6, 5, 26, 8], fill=C('6b5e4c'))
        d.line([16, 27, 16, 16], fill=GOLD, width=2); d.ellipse([12, 10, 20, 18], fill=GOLD); d.point([(15, 13), (17, 13)], fill=INK)
    return im
for i in range(6): save(hour(i), f'Hour_{i}', 32)
print('done')

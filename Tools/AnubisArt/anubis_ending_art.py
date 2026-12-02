# 아누비스 실패 엔딩 그림 + 소리 (암무트 1인칭 턱, 눈, 미라, 관)
# 실행: python anubis_ending_art.py  (프로젝트 루트에서)
# 출력: Assets/Resources/Anubis/Ending/*.png, Assets/Resources/Audio/sfx_ammit_*.wav
import os, random, math, struct, wave, uuid
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Anubis', 'Ending')
AUD = os.path.join(ROOT, 'Assets', 'Resources', 'Audio')
os.makedirs(OUT, exist_ok=True)

def C(h, a=255):
    h = h.lstrip('#'); return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)

# ---------------- 메타 (스프라이트, 포인트 필터) ----------------
META = open(os.path.join(ROOT, 'Assets/image/Anubis/World/Anubis_Obj_Pillar.png.meta'), encoding='utf-8').read()
def write_meta(path, ppu, pivot):
    m = path + '.meta'
    if os.path.exists(m):  # guid 유지 (다시 만들어도 참조가 안 깨지게)
        guid = [l.split(': ')[1] for l in open(m, encoding='utf-8') if l.startswith('guid:')][0].strip()
    else:
        guid = uuid.uuid4().hex
    t = META
    t = t.replace(t.split('\n')[1], 'guid: ' + guid)
    t = t.replace('spritePixelsToUnits: 24', 'spritePixelsToUnits: %d' % ppu)
    t = t.replace('spritePivot: {x: 0.5, y: 0.0}', 'spritePivot: {x: %s, y: %s}' % pivot)
    t = t.replace('alignment: 7', 'alignment: 9')
    open(m, 'w', encoding='utf-8', newline='\n').write(t)

def save(img, name, ppu=24, pivot=(0.5, 0.5)):
    p = os.path.join(OUT, name + '.png'); img.save(p); write_meta(p, ppu, pivot); print('saved', name, img.size)

# ---------------- 암무트 턱 (입 안에서 본 모습) ----------------
SKIN = [C('2e3a1f'), C('3b4a27'), C('4a5a30'), C('26301a')]
GUM = [C('7a2328'), C('962c31'), C('5e1a1e')]
TOOTH = C('efe6cf'); TOOTH_S = C('c8bb98'); TOOTH_D = C('8f8366')

def jaw(seed, w=160, h=60):
    rnd = random.Random(seed)
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    px = im.load()
    skin_h, gum_h = 24, 10
    for y in range(skin_h):
        for x in range(w):
            k = (x // 3 + y // 2 + (x * 7 + y * 3) % 5) % 4
            c = SKIN[k] if y < skin_h - 2 else SKIN[3]
            if (x + y * 2) % 9 == 0 and y < skin_h - 4: c = C('56683a')  # 비늘 반짝
            px[x, y] = c
    for y in range(skin_h, skin_h + gum_h):
        for x in range(w):
            px[x, y] = GUM[0] if (x + y) % 5 else GUM[1]
            if y == skin_h + gum_h - 1: px[x, y] = GUM[2]
    # 이빨: 불규칙한 삼각형
    x = rnd.randint(0, 4)
    while x < w - 3:
        tw = rnd.randint(5, 9); th = rnd.randint(12, h - skin_h - gum_h + 8)
        top = skin_h + gum_h - 3
        for yy in range(th):
            half = (tw / 2) * (1 - yy / th)
            cx = x + tw / 2
            for xx in range(int(cx - half), int(math.ceil(cx + half))):
                if 0 <= xx < w and top + yy < h:
                    c = TOOTH
                    if xx < cx - half * 0.4: c = TOOTH_S
                    if yy > th * 0.75: c = TOOTH_D if xx > cx else TOOTH_S
                    px[xx, top + yy] = c
        x += tw + rnd.randint(1, 4)
    return im

top = jaw(7)
bottom = jaw(11).transpose(Image.FLIP_TOP_BOTTOM)
save(top, 'Ammit_JawTop', 24)
save(bottom, 'Ammit_JawBottom', 24)

# ---------------- 어둠 속 두 눈 ----------------
def eyes():
    w, h = 72, 22
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); px = im.load()
    for cx in (16, 56):
        cy = 11
        for y in range(h):
            for x in range(w):
                dx, dy = (x - cx) / 13, (y - cy) / 7
                d = dx * dx + dy * dy
                if d < 1:
                    c = C('f2c230') if d < 0.55 else C('c98a1c')
                    if abs(x - cx) <= 1 and abs(y - cy) < 6: c = C('140b06')  # 세로 동공
                    px[x, y] = c
                elif d < 1.9:
                    a = int(110 * (1.9 - d) / 0.9)
                    if px[x, y][3] < a: px[x, y] = (255, 170, 40, a)  # 빛 번짐
    return im
save(eyes(), 'Ammit_Eyes', 24)

# ---------------- 미라 (서 있는 모습, 24x44) ----------------
def mummy():
    w, h = 24, 44
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); px = im.load()
    BAN = [C('e8dcbc'), C('d6c79f'), C('bfae84')]
    LINE = C('8c7a55'); OUT_ = C('3b2f1e')
    def inside(x, y):
        if 2 <= y <= 11:  # 머리
            return ((x - 11.5) / 5.2) ** 2 + ((y - 6.5) / 5.2) ** 2 <= 1
        if 12 <= y <= 13: return 9 <= x <= 14  # 목
        if 14 <= y <= 30: return 4 <= x <= 19 - (0 if y < 26 else 0)  # 몸통
        if 31 <= y <= 42: return 6 + (y - 31) // 6 <= x <= 17 - (y - 31) // 6  # 다리 (모은 채)
        return False
    for y in range(h):
        for x in range(w):
            if not inside(x, y): continue
            k = ((y * 2 + x // 4) // 3) % 3
            c = BAN[k]
            if (y * 2 + x // 2) % 7 == 0: c = LINE  # 비스듬한 붕대 줄
            if x >= 15: c = tuple(max(0, v - 28) if i < 3 else v for i, v in enumerate(c))  # 오른쪽 그늘
            px[x, y] = c
    # 팔짱 (가슴 앞에 교차)
    for i in range(10):
        for t in (0, 1):
            x1, y1 = 5 + i, 17 + i // 2 + t
            x2, y2 = 18 - i, 17 + i // 2 + t
            for (xx, yy) in ((x1, y1), (x2, y2)):
                if 0 <= xx < w: px[xx, yy] = BAN[0] if t == 0 else LINE
    # 눈 (붕대 틈 사이로 빛남)
    for (ex, ey) in ((9, 6), (14, 6)):
        px[ex, ey] = C('ff5a3c'); px[ex + 1, ey] = C('ffb070')
    # 테두리
    src = im.copy(); sp = src.load()
    for y in range(h):
        for x in range(w):
            if sp[x, y][3] == 0 and any(0 <= x + dx < w and 0 <= y + dy < h and sp[x + dx, y + dy][3] > 0 for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                px[x, y] = OUT_
    # 풀린 붕대 끝
    for i in range(6): px[min(w - 1, 19 + i // 2), 24 + i] = BAN[1]
    return im
save(mummy(), 'Anubis_Mummy', 24, (0.5, 0.0))

# ---------------- 관 (안쪽, 뚜껑) 30x52 ----------------
def coffin(lid):
    w, h = 30, 52
    im = Image.new('RGBA', (w, h), (0, 0, 0, 0)); px = im.load()
    GOLD = [C('f0c64a'), C('c99a2e'), C('8a6418')]; LAP = [C('23408a'), C('2f56b0')]
    def half(y):  # 머리는 둥글고 발로 갈수록 좁아짐
        if y < 12: return 9 + int(5 * math.sin(math.pi * (y + 2) / 28))
        return int(14 - (y - 12) * 0.12)
    for y in range(h):
        hw = half(y)
        for x in range(w):
            if abs(x - 14.5) > hw: continue
            edge = abs(x - 14.5) > hw - 1.5 or y in (0, h - 1)
            if not lid:
                c = GOLD[1] if edge else (C('1a1410') if y > 2 else GOLD[2])
            else:
                c = GOLD[1] if edge else (LAP[(y // 3) % 2] if 16 <= y <= 46 and (y // 3) % 2 == 0 else GOLD[0])
                if 2 <= y <= 13 and abs(x - 14.5) < 5:  # 황금 얼굴
                    c = GOLD[0] if abs(x - 14.5) < 4 else GOLD[2]
                    if y == 7 and abs(abs(x - 14.5) - 2) < 1: c = C('101418')
                if 16 <= y <= 20 and abs(x - 14.5) < 7:  # 가슴 장식
                    c = LAP[1] if (x + y) % 2 else GOLD[0]
            px[x, y] = c
    return im
save(coffin(False), 'Anubis_Coffin_Open', 24, (0.5, 0.0))
save(coffin(True), 'Anubis_Coffin_Lid', 24, (0.5, 0.0))

# ---------------- 소리 ----------------
AMETA = open(os.path.join(AUD, 'sfx_rumble.wav.meta'), encoding='utf-8').read()
def wav(name, samples, sr=44100):
    p = os.path.join(AUD, name + '.wav')
    with wave.open(p, 'w') as f:
        f.setnchannels(1); f.setsampwidth(2); f.setframerate(sr)
        f.writeframes(b''.join(struct.pack('<h', int(max(-1, min(1, s)) * 32000)) for s in samples))
    m = p + '.meta'
    if not os.path.exists(m):
        t = AMETA.replace(AMETA.split('\n')[1], 'guid: ' + uuid.uuid4().hex)
        open(m, 'w', encoding='utf-8', newline='\n').write(t)
    print('saved', name)

rnd = random.Random(3)
sr = 44100
# 으르렁 (1.6초, 낮은 소리가 떨림)
g = []
for i in range(int(sr * 1.6)):
    t = i / sr
    env = min(1, t / 0.25) * max(0, 1 - max(0, t - 1.2) / 0.4)
    f = 55 + 8 * math.sin(2 * math.pi * 5 * t)
    s = 0.55 * math.sin(2 * math.pi * f * t) + 0.25 * math.sin(2 * math.pi * 2.01 * f * t)
    s += 0.25 * (rnd.random() * 2 - 1) * (0.6 + 0.4 * math.sin(2 * math.pi * 23 * t))
    g.append(s * env * 0.9)
wav('sfx_ammit_growl', g)
# 콱 (턱이 닫히는 소리: 낮은 쿵 + 딱)
c = []
for i in range(int(sr * 0.55)):
    t = i / sr
    thump = math.sin(2 * math.pi * (70 - 40 * t) * t) * math.exp(-t * 9)
    clack = (rnd.random() * 2 - 1) * math.exp(-t * 60) * 0.9
    crunch = (rnd.random() * 2 - 1) * math.exp(-(t - 0.06) ** 2 / 0.0008) * 0.5 if t > 0.03 else 0
    c.append((thump + clack + crunch) * 0.95)
wav('sfx_ammit_chomp', c)

# 96px 남쪽 자루 찍기 핵심 포즈 4장 (2026-11-30, 직접 픽셀 편집, 생성 미사용).
# 64px 승인 15장(14_shared_butt_tap_s)의 움직임을 1.5배: 망치 올림 4→6px, 몸 −1→−2 / +1→+2px. 발(y>=75) 고정.
# 부위: 망치(머리+자루) + 주손(자루 위쪽을 쥔 손·아래팔)은 함께, 몸은 dy, 보조 팔(몸을 가로질러 자루 아래를 쥔 팔)은 떼면 오른쪽 허리 옆에 늘어뜨림.
import os
from PIL import Image, ImageDraw
os.chdir(os.path.dirname(os.path.abspath(__file__)))
H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
OUTL, HAFT2, SK_L, SK_D, SK_S = H('342026'), H('442d2c'), H('c4866e'), H('7e5744'), H('5a433b')
CAPE = {H('292749'), H('3a4375'), H('291f31'), H('161218')}
HEADC = {H(s) for s in ('504a41', '60594f', '3e3932', '8e8179', '75665b', '38342e', 'c3ae8c', 'c6b8ae')}
HAFTC = {H(s) for s in ('342026', '442d2c', '5a433b', '96775e', 'a89079', '60594f', 'c3ae8c', '7e5744')}
FEET_Y = 75

im = Image.open('../02_base_s/servant96_s_base.png').convert('RGBA')
B = {(x, y): im.getpixel((x, y)) for x in range(96) for y in range(96) if im.getpixel((x, y))[3]}

head = {p for p, v in B.items() if v in HEADC and p[1] <= 31 and 26 <= p[0] <= 40}
haft = {p for p, v in B.items() if 32 <= p[1] <= 84 and not 49 <= p[1] <= 53 and
        (p[0] in (32, 33) or (p[0] == 34 and v in HAFTC))}
hand = {p for p, v in B.items() if 29 <= p[0] <= 38 and 40 <= p[1] <= 45 and v not in CAPE}
HAMMER = head | haft | hand
AUX = {(x, y) for x in range(34, 49) for y in range(49, 54)}               # 몸을 가로지른 보조 팔


def released_body():
    b = {p: v for p, v in B.items() if p not in AUX}
    for x in range(34, 49):                                                 # 팔 뒤 몸: 위(48)·아래(54) 줄로 메움
        for y in range(49, 54):
            src = (x, 48) if y <= 50 else (x, 54)
            if src in B: b[(x, y)] = B[src]
    for y in range(49, 54):                                                 # 보조 손이 가리던 자루
        b[(32, y)], b[(33, y)], b[(34, y)] = OUTL, OUTL, HAFT2
    return b


def relaxed_arm(out, dy, frac=1.0):
    """보조 팔. frac 1 = 오른쪽 허리 옆으로 늘어짐(어깨 (54,43) → 손 (56,58), 64처럼 옷 오른쪽 끝·망토 경계),
    0~1 = 자루 쪽으로 돌아오는 중(손이 잡던 자리 (36,52)와 사이를 보간, 몸 앞을 비스듬히 가로지름)."""
    gx, gy = 36, 52
    x0, y0 = 54, 43 + dy
    x1, y1 = round(gx + (56 - gx) * frac), round(gy + (58 - gy) * frac) + dy
    n = max(abs(x1 - x0), abs(y1 - y0), 1); flat = abs(x1 - x0) > abs(y1 - y0)
    for i in range(n + 1):
        x = round(x0 + (x1 - x0) * i / n); y = round(y0 + (y1 - y0) * i / n)
        if flat: out[(x, y - 1)], out[(x, y)], out[(x, y + 1)] = SK_L, SK_L, SK_D
        else: out[(x - 1, y)], out[(x, y)], out[(x + 1, y)] = SK_L, SK_L, SK_D
    for dx in (-1, 0, 1):
        out[(x1 + dx, y1 + 1)] = SK_L if dx < 1 else SK_D
        out[(x1 + dx, y1 + 2)] = SK_D if dx < 1 else SK_S
        out[(x1 + dx, y1 + 3)] = OUTL


def pose(up, dy, release):
    frac = float(release)
    body_src = released_body() if release else dict(B)
    ham = HAMMER | ({(x, y) for x in (32, 33, 34) for y in range(49, 54)} if release else set())   # 뗀 뒤 드러난 자루도 망치와 함께
    body = {p: v for p, v in body_src.items() if p not in ham}
    out = {}
    for (x, y), v in body.items(): out[(x, y + dy) if y < FEET_Y else (x, y)] = v
    if dy < 0:
        for x in range(96):
            if (x, FEET_Y) in body and (x, FEET_Y - 1) not in out: out[(x, FEET_Y - 1)] = body[(x, FEET_Y)]
    if up:                                                                   # 손이 떠난 자리: 같은 줄 오른쪽 망토 색으로
        for (x, y) in hand:
            q = (x, y + dy)
            if q in out or x < 34: continue
            for nx in range(x + 1, x + 8):
                if body_src.get((nx, y)) in CAPE: out[q] = body_src[(nx, y)]; break
    if release: relaxed_arm(out, dy, frac)
    for p in ham: out[(p[0], p[1] - up)] = body_src[p]
    return out


def to_img(d):
    im = Image.new('RGBA', (96, 96))
    for p, v in d.items():
        if 0 <= p[0] < 96 and 0 <= p[1] < 96: im.putpixel(p, v)
    return im


KEYS = [('f1', 0, 0, False), ('f2', 0, 0, True), ('f6', 6, -2, True), ('f8', 0, 2, True)]
os.makedirs('02_keypose', exist_ok=True)
S = 5; box = (18, 6, 76, 90); w, h = (box[2] - box[0]) * S, (box[3] - box[1]) * S
sheet = Image.new('RGBA', (w * 4, h + 20), (46, 48, 58, 255)); d = ImageDraw.Draw(sheet)
for i, (lab, up, dy, rel) in enumerate(KEYS):
    f = to_img(pose(up, dy, rel)); f.save(f'02_keypose/{lab}.png')
    sheet.alpha_composite(f.crop(box).resize((w, h), Image.NEAREST), (i * w, 20))
    d.text((i * w + 4, 4), {'f1': 'f1 idle', 'f2': 'f2 RELEASE', 'f6': 'f6 PEAK', 'f8': 'f8 CONTACT'}[lab], fill='yellow')
    d.line([(i * w, 20 + (85 - box[1]) * S), ((i + 1) * w, 20 + (85 - box[1]) * S)], fill=(60, 140, 255))
    print(lab, 'colors', len({v for v in pose(up, dy, rel).values()}), 'bbox', f.getbbox())
sheet.save('02_keypose/keyposes_s96_x5.png')

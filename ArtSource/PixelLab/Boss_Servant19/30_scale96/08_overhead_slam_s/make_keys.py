# 96px 남쪽 두 손 내려찍기 핵심 포즈 (2026-11-30, 직접 픽셀 편집, 생성 미사용). 승인 밑그림(make_rough.py) 자세.
# 몸 = 정지 그림에서 망치·두 팔을 뗀 것(06 make_keys의 released_body·HAMMER 재사용), 팔·자루는 새로 그림, 망치 머리는 정지 그림에서 잘라 씀.
import os, runpy, math
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__)); os.chdir(HERE)
S6 = runpy.run_path(os.path.join(HERE, '..', '06_butt_tap_s', 'make_keys.py'), run_name='lib')
os.chdir(HERE)
B, HAMMER, CAPE, released_body = S6['B'], S6['HAMMER'], S6['CAPE'], S6['released_body']
H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
OUTL, HAFT2, SK_L, SK_D, CAPE_D = H('342026'), H('442d2c'), H('c4866e'), H('7e5744'), H('292749')
FEET_Y = 75

# 망치 머리 스프라이트: 정지 그림 (27,18)~(39,31), 자루 붙는 곳 = 아래 가운데 (33,32)
HEAD = {(x - 33, y - 32): v for (x, y), v in B.items() if 27 <= x <= 39 and 18 <= y <= 31 and (x, y) in S6['head'] | {(32, 18), (33, 18), (34, 18), (32, 19), (33, 19), (34, 19)}}


def torso():
    b = released_body()
    for p in list(b):
        if p in HAMMER or (32 <= p[0] <= 34 and 32 <= p[1] <= 84) or (27 <= p[0] <= 39 and 18 <= p[1] <= 31): del b[p]
    for x in range(30, 42):                                       # 보조 손이 남긴 갈색 조각: 망토 왼쪽 끝으로
        for y in range(39, 76):
            if (x, y) in b and b[(x, y)] not in CAPE:
                if x <= 34: del b[(x, y)]
                else: b[(x, y)] = CAPE_D
    for (x, y) in S6['hand']:                                     # 주팔이 가리던 망토
        if x >= 37 and (x, y) not in b: b[(x, y)] = CAPE_D
    return b


def thick(a, b, w):
    (x0, y0), (x1, y1) = a, b; n = max(abs(x1 - x0), abs(y1 - y0), 1); pts = set()
    for i in range(n + 1):
        cx, cy = x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n
        for dx in range(-w, w + 1):
            for dy in range(-w, w + 1):
                if dx * dx + dy * dy <= w * w + 0.5: pts.add((round(cx + dx), round(cy + dy)))
    return pts


def ring(pts):
    return {(x + dx, y + dy) for x, y in pts for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))} - pts


def draw_arm(out, sh, hd, bend=3):
    """11/30 사용자: 팔이 인위적 → 외곽선 없음, 어깨→팔꿈치→손 두 마디(팔꿈치는 몸 바깥으로 bend px)."""
    mx, my = (sh[0] + hd[0]) / 2, (sh[1] + hd[1]) / 2
    vx, vy = hd[0] - sh[0], hd[1] - sh[1]; L = math.hypot(vx, vy) or 1
    nx, ny = -vy / L, vx / L
    if (mx + nx - 48) ** 2 < (mx - nx - 48) ** 2: nx, ny = -nx, -ny   # 몸 가운데(x48)에서 먼 쪽으로
    el = (round(mx + nx * bend), round(my + ny * bend))
    for a, b in ((sh, el), (el, hd)):
        core = thick(a, b, 1)
        ux, uy = b[0] - a[0], b[1] - a[1]; l = math.hypot(ux, uy) or 1
        for (x, y) in core:                                       # 몸 바깥쪽 면은 어둡게
            d = ((x - a[0]) * -uy + (y - a[1]) * ux) / l
            out[(x, y)] = SK_D if d * (1 if nx * -uy / l + ny * ux / l > 0 else -1) > 0.6 else SK_L


def draw_haft(out, a, b):
    core = thick(a, b, 1)
    for p in core: out[p] = OUTL
    for p in thick(a, b, 0): out[p] = HAFT2


def draw_hand(out, c):
    blob = {(c[0] + dx, c[1] + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1)}
    for p in blob: out[p] = SK_L
    out[(c[0] + 1, c[1] + 1)] = SK_D


def draw_head(out, anchor, flip=False, squash=None):
    pts = HEAD
    if squash:                                                    # 세로로 줄임(뒤로 넘어간 망치)
        ys = sorted({y for _, y in pts}); keep = {ys[round(i * (len(ys) - 1) / (squash - 1))]: i for i in range(squash)}
        pts = {(x, -squash + keep[y]): v for (x, y), v in pts.items() if y in keep}
    for (x, y), v in pts.items():
        out[(anchor[0] + x, anchor[1] + (-y - 1 if flip else y))] = v


# (라벨, 몸 dy, 손(위쪽 손), 자루 방향 단위로 머리 붙는 점, 자루 끝, 머리 그리기 옵션)
KEYS = {
    'f3': dict(dy=0, hand=(34, 46), head=(33, 32), butt=(33, 58), opt={}),
    'f5': dict(dy=-1, hand=(38, 29), head=(26, 15), butt=(44, 36), opt={}),
    'f6': dict(dy=-4, hand=(48, 14), head=(48, 9), butt=None, opt=dict(squash=8), behind=True),
    'f8': dict(dy=4, hand=(48, 63), head=(48, 81), butt=(48, 57), opt=dict(flip=True)),
}


def pose(k):
    c = KEYS[k] if isinstance(k, str) else k; dy = c['dy']; body = torso(); out = {}
    for (x, y), v in body.items(): out[(x, y + dy) if y < FEET_Y else (x, y)] = v
    for r in range(dy, 0):
        for x in range(96):
            if (x, FEET_Y) in body and (x, FEET_Y + r) not in out: out[(x, FEET_Y + r)] = body[(x, FEET_Y)]
    hd, top = c['hand'], c['head']
    ux, uy = hd[0] - top[0], hd[1] - top[1]; L = math.hypot(ux, uy); ux, uy = ux / L, uy / L
    h2 = (round(hd[0] + ux * 4), round(hd[1] + uy * 4))           # 아래쪽 손 = 자루 끝 쪽으로 4px
    behind = c.get('behind', k == 'f6')                           # 최고점: 망치가 머리 뒤
    if behind: draw_head(out, top, **c['opt']); draw_haft(out, top, hd)
    for sh in ((42, 45 + dy), (54, 45 + dy)):
        draw_arm(out, sh, h2 if sh[0] < 48 else hd)
    if not behind:
        draw_haft(out, c['butt'], top)
        draw_head(out, top, **c['opt'])
    draw_hand(out, hd); draw_hand(out, h2)
    return out


def to_img(d):
    im = Image.new('RGBA', (96, 96))
    for p, v in d.items():
        if 0 <= p[0] < 96 and 0 <= p[1] < 96: im.putpixel(p, v)
    return im


if __name__ == '__main__':
    os.makedirs('02_keypose', exist_ok=True)
    base = Image.open('../02_base_s/servant96_s_base.png').convert('RGBA')
    fr = [('f1 idle', base)] + [(f'{k}', to_img(pose(k))) for k in KEYS]
    S = 5; box = (14, 0, 82, 96); w, h = (box[2] - box[0]) * S, (box[3] - box[1]) * S
    sheet = Image.new('RGBA', (w * len(fr), h + 20), (46, 48, 58, 255)); d = ImageDraw.Draw(sheet)
    LAB = {'f3': 'f3 grip', 'f5': 'f5 lift', 'f6': 'f6 PEAK', 'f8': 'f8 CONTACT'}
    for i, (lab, f) in enumerate(fr):
        if lab in KEYS: f.save(f'02_keypose/{lab}.png')
        sheet.alpha_composite(f.crop(box).resize((w, h), Image.NEAREST), (i * w, 20))
        d.text((i * w + 4, 4), LAB.get(lab, lab), fill='yellow')
        d.line([(i * w, 20 + 85 * S), ((i + 1) * w, 20 + 85 * S)], fill=(60, 140, 255))
    sheet.save('02_keypose/slam_s_keys_x5.png')
    print('ok')

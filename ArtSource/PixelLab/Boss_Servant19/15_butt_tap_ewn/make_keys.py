# 자루 찍기 동·서·북 핵심 포즈 (2026-11-30, 직접 픽셀 편집, 생성 미사용).
# idle f1을 부위로 나눠 옮김: 망치(+주손)는 up px 위로, 몸은 dy(발 y>=50 고정), 보조 손은 지우고 허리 옆에 새로 그림.
from PIL import Image, ImageDraw
import os
os.chdir(os.path.dirname(os.path.abspath(__file__))); os.makedirs('02_keypose', exist_ok=True)
SK_L, SK_M, SK_D = (0xc4, 0x86, 0x6e, 255), (0xaa, 0x7d, 0x64, 255), (0x82, 0x5a, 0x4b, 255)
T = (0, 0, 0, 0)

D = {
    'east': dict(
        head=(37, 15, 48, 23), haft=((40, 42), (24, 53)),
        hand={(40, 28), (40, 29), (40, 30), (41, 29), (41, 30), (42, 30), (43, 29)},
        arm={(37, 32), (38, 31), (38, 32), (39, 30), (39, 31)}, root=(36, 32),
        aux={(36, 33), (36, 34), (37, 33), (39, 34), (40, 34), (40, 35), (42, 35)}, refill_from=37,
        # 11/30 사용자: 옷 위에 묻혀 안 보임 → 몸과 자루 사이 빈 곳(x38~39)으로 내리고 아래 어두운 테두리
        rel=[((37, 33), SK_M), ((37, 34), SK_M), ((38, 34), SK_D), ((38, 35), SK_L), ((38, 36), SK_M), ((39, 36), SK_D),
             ((38, 37), SK_L), ((39, 37), SK_M), ((38, 38), SK_M), ((39, 38), SK_D), ((38, 39), (0x34, 0x20, 0x26, 255)), ((39, 39), (0x34, 0x20, 0x26, 255))]),
    'west': dict(
        head=(15, 14, 26, 21), haft=((20, 22), (22, 52)),
        hand={(20, 28), (21, 28), (22, 28), (23, 28), (22, 29), (23, 29)},
        arm={(24, 29), (24, 30), (25, 30), (26, 30), (27, 30), (26, 31), (27, 31), (28, 31), (27, 32)}, root=(29, 31),
        aux={(x, y) for x in range(19, 28) for y in (34, 35)}, refill_from=37,
        rel=[((28, 36), SK_M), ((28, 37), SK_M), ((27, 37), SK_D), ((28, 38), SK_L), ((27, 38), SK_M), ((28, 39), SK_M), ((27, 39), SK_D)]),
    # 북쪽: 머리 y11~18, 어깨 위 크림색 = 자루 쥔 주손(망치와 함께 움직임)
    'north': dict(head=(31, 10, 39, 18), haft=((35, 36), (19, 27)), hand={(34, 25), (35, 25), (35, 26)}, arm=set(), root=None, aux=set(), rel=[]),
}
HAFT_COLS = {(0x34, 0x20, 0x26), (0x44, 0x2d, 0x2c), (0x5a, 0x43, 0x3b), (0x65, 0x50, 0x49), (0x8e, 0x81, 0x79), (0x70, 0x59, 0x4d), (0x50, 0x4a, 0x41), (0x3c, 0x37, 0x31), (0xc3, 0xae, 0x8c), (0x96, 0x77, 0x5e), (0x80, 0x70, 0x64), (0x74, 0x65, 0x5b), (0xa8, 0x90, 0x79)}


def load(name):
    im = Image.open(f'../21_idle_4dir/{name}/idle_{name[0]}_sheet.png').convert('RGBA').crop((0, 0, 64, 64))
    return {(x, y): im.getpixel((x, y)) for x in range(64) for y in range(64) if im.getpixel((x, y))[3]}


def is_hammer(c, p, k):
    x, y = p; hx0, hy0, hx1, hy1 = c['head']; (ax0, ax1), (ay0, ay1) = c['haft']
    if p in c['hand'] or p in c['arm'] or p in c['aux']: return False
    if hx0 <= x <= hx1 and hy0 <= y <= hy1: return True
    if ax0 <= x <= ax1 and ay0 <= y <= ay1: return k != 'north' or px0[k][p][:3] in HAFT_COLS   # 북쪽은 망토 위 자루 색만
    return False


def line(a, b):
    (x0, y0), (x1, y1) = a, b; n = max(abs(x1 - x0), abs(y1 - y0), 1)
    return [(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n)) for i in range(n + 1)]


# 11/30 사용자: 보조 손이 어색함 → 남쪽처럼 어깨부터 몸 옆으로 편하게 늘어진 팔.
# 어깨 → 팔꿈치 → 손, 2px 굵기(앞 밝게·뒤 중간), 손 2×2 + 아래 어두운 테두리. 되잡기 중간은 팔꿈치·손을 잡던 자리 쪽으로 보간.
RELAX = {
    'east': dict(sh=(36, 30), elbow=(37, 35), hand=(38, 39), g_elbow=(37, 33), g_hand=(39, 34), side=1),
    'west': dict(sh=(29, 32), elbow=(28, 36), hand=(27, 40), g_elbow=(26, 35), g_hand=(22, 34), side=-1),
}


def relaxed_arm(out, k, frac, dy):
    r = RELAX[k]; lerp = lambda a, b: (round(a[0] + (b[0] - a[0]) * frac), round(a[1] + (b[1] - a[1]) * frac))
    sh = (r['sh'][0], r['sh'][1] + dy); el = lerp(r['g_elbow'], r['elbow']); hd = lerp(r['g_hand'], r['hand'])
    el = (el[0], el[1] + dy); hd = (hd[0], hd[1] + dy); s = r['side']
    for a, b in ((sh, el), (el, hd)):
        for p in line(a, b):
            out[p] = SK_L if s > 0 else SK_M; out[(p[0] + s, p[1])] = SK_M if s > 0 else SK_L
    for dx in (0, s):
        out[(hd[0] + dx, hd[1])] = SK_L; out[(hd[0] + dx, hd[1] + 1)] = SK_M; out[(hd[0] + dx, hd[1] + 2)] = (0x34, 0x20, 0x26, 255)


def pose(k, up, dy, release):
    """release: False/0 = 잡음, True/1 = 뗌, 0~1 사이 = 허리에서 자루로 돌아가는 중(팔 전체를 그만큼 들어 올림)."""
    c, src = D[k], px0[k]
    frac = float(release)
    ham = {p: v for p, v in src.items() if is_hammer(c, p, k)}
    hand = {p: v for p, v in src.items() if p in c['hand']}
    body = {p: v for p, v in src.items() if p not in ham and p not in hand and p not in c['arm'] and not (release and p in c['aux'])}
    out = {}
    for (x, y), v in body.items():                                            # 몸: 발(y>=50) 고정
        out[(x, y + dy) if y < 50 else (x, y)] = v
    if dy < 0:
        for x in range(64):
            if (x, 50) in body and (x, 49) not in out: out[(x, 49)] = body[(x, 50)]
    if k == 'north' and up:                                                    # 망토 위를 지나던 자루 자리: 옆 망토 색으로 메움
        for (x, y) in ham:
            if y + dy > c['head'][3] and (x, y + dy) not in out:
                for nx in (x - 2, x + 2, x - 3):
                    if (nx, y) in body and (nx, y) not in ham: out[(x, y + dy)] = body[(nx, y)]; break
    for (x, y), v in ham.items(): out[(x, y - up)] = v
    if release:                                                                # 보조 손이 가리던 자루 다시 칠함
        (ax0, ax1), _ = c['haft']
        for (x, y) in c['aux']:
            if ax0 <= x <= ax1 and (x, c['refill_from']) in src: out[(x, y - up)] = src[(x, c['refill_from'])]
        # 11/30 사용자: 동쪽이 왼손으로 망치를 든 것처럼 보임 → 동쪽에서 쉬는 팔 = 먼 쪽 왼팔, 몸 뒤라 안 보임.
        # 되잡기 끝(frac<0.5)에만 앞으로 돌아와 자루를 잡는 팔을 그림.
        if k in RELAX and not (k == 'east' and frac >= 0.5): relaxed_arm(out, k, frac, dy)
    else:
        for p in c['aux']:
            if p in src: out[(p[0], p[1] + dy)] = src[p]
    for (x, y), v in hand.items(): out[(x, y - up)] = v
    if c['root']:                                                              # 주팔: 어깨 뿌리 → 옮겨진 손
        hx = min(hand, key=lambda p: abs(p[0] - c['root'][0]))
        tgt = (hx[0] + (1 if hx[0] < c['root'][0] else -1), hx[1] - up + 1)
        for i, p in enumerate(line((c['root'][0], c['root'][1] + dy), tgt)):
            out[p] = SK_L if i % 2 == 0 else SK_M
            out.setdefault((p[0], p[1] + 1), SK_M)
    im = Image.new('RGBA', (64, 64))
    for p, v in out.items():
        if 0 <= p[0] < 64 and 0 <= p[1] < 64: im.putpixel(p, v)
    return im


px0 = {k: load(k) for k in D}
KEYS = [('f1 idle', 0, 0, False), ('f2 RELEASE', 0, 0, True), ('f6 PEAK', 4, -1, True), ('f8 CONTACT', 0, 1, True)]
S = 6; W = 64 * S
sheet = Image.new('RGBA', (W * 4, (W + 20) * 3), (46, 48, 58, 255)); dd = ImageDraw.Draw(sheet)
for r, k in enumerate(('east', 'west', 'north')):
    for i, (lab, up, dy, rel) in enumerate(KEYS):
        im = pose(k, up, dy, rel); im.save(f'02_keypose/{k}_{lab.split()[0]}.png')
        bg = Image.new('RGBA', (64, 64), (46, 48, 58, 255)); bg.alpha_composite(im)
        b = bg.resize((W, W), Image.NEAREST); d = ImageDraw.Draw(b)
        d.line([(0, 57 * S), (W, 57 * S)], fill=(60, 140, 255)); d.rectangle([0, 0, W - 1, W - 1], outline=(90, 90, 90))
        sheet.paste(b, (i * W, r * (W + 20) + 20)); dd.text((i * W + 4, r * (W + 20) + 4), f'{k} {lab}', fill='yellow')
sheet.save('02_keypose/keyposes_ewn_x6.png')
print('ok')

# 96px 동·서·북 자루 찍기 핵심 포즈 (2026-11-30, 직접 픽셀 편집, 생성 미사용).
# 남쪽 96(06_butt_tap_s)과 같은 값: 망치 올림 6px, 몸 −2/+2, 발(y>=75) 고정.
# 망치(머리+자루)+주손은 up만큼 위로, 주팔은 어깨(dy)→손(−up) 사이를 x 비율로 기울여 옮김.
# 보조 팔: 동쪽 = 먼 쪽 팔이라 떼면 몸 뒤로 숨김(64 결정), 서쪽 = 몸과 자루 사이로 늘어뜨림, 북쪽 = 망토에 가려 없음.
import os
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__)); os.chdir(HERE)
H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
OUTL, HAFT2, SK_L, SK_D = H('342026'), H('442d2c'), H('c4866e'), H('7e5744')
HOOD = H('3a4375')
HEADC = {H(s) for s in ('504a41', '3e3932', '38342e', 'c3ae8c', '60594f', '8e8179', '442d2c')}
SKIN = H('c4866e')
FEET_Y = 75

D = {
    'e': dict(head=(50, 20, 67, 31), haft=(59, 61, 31, 84),
              arm=lambda p, v: 51 <= p[0] <= 58 and 43 <= p[1] <= 46 and (v == SKIN or (p[1] >= 45 and p[0] >= 54)),
              handbox=(56, 62, 40, 44), root_x=50, hand_x=57,
              aux=lambda p, v: (52 <= p[0] <= 58 and 49 <= p[1] <= 53) or (p[0] == 62 and 48 <= p[1] <= 53) or (60 <= p[0] <= 61 and 49 <= p[1] <= 53),
              aux_rows=(49, 53), body_max_x=53, hood_edge=lambda y: 55 - round((y - 23) * 3 / 5)),
    'w': dict(head=(25, 20, 42, 30), haft=(31, 33, 31, 84),
              arm=lambda p, v: 35 <= p[0] <= 41 and 37 <= p[1] <= 41,
              handbox=(30, 34, 33, 39), root_x=42, hand_x=34,
              aux=lambda p, v: 30 <= p[0] <= 41 and 43 <= p[1] <= 47,
              aux_rows=(43, 47), body_min_x=41, hood_edge=lambda y: 42 + round((y - 23) * 2 / 5)),
    'n': dict(head=(55, 18, 69, 32), haft=(60, 62, 33, 35), handbox=(59, 63, 34, 39), arm_col=(59, 63, 40, 47)),
}


def load(k):
    im = Image.open(f'../04_still/servant96_{"s" if k == "s" else k}_still.png' if k != 's' else '../02_base_s/servant96_s_base.png').convert('RGBA')
    return {(x, y): im.getpixel((x, y)) for x in range(96) for y in range(96) if im.getpixel((x, y))[3]}


def line(a, b):
    (x0, y0), (x1, y1) = a, b; n = max(abs(x1 - x0), abs(y1 - y0), 1)
    return [(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n)) for i in range(n + 1)]


def west_arm(out, frac, dy):
    """서쪽 보조 팔: 어깨 (42,44) → 손. frac 1 = 몸 앞 빈 곳으로 늘어짐 (39,56), 0 = 자루 잡던 자리 (34,45)."""
    sh = (42, 44 + dy); g, r = (34, 45), (39, 56)
    hd = (round(g[0] + (r[0] - g[0]) * frac), round(g[1] + (r[1] - g[1]) * frac) + dy)
    pts = line(sh, hd); flat = abs(hd[0] - sh[0]) > abs(hd[1] - sh[1])
    for x, y in pts:
        if flat: out[(x, y - 1)], out[(x, y)], out[(x, y + 1)] = SK_L, SK_L, SK_D
        else: out[(x - 1, y)], out[(x, y)], out[(x + 1, y)] = SK_D, SK_L, SK_L
    x1, y1 = hd
    for dx in (-1, 0, 1):
        out[(x1 + dx, y1 + 1)] = SK_D if dx < 0 else SK_L
        out[(x1 + dx, y1 + 2)] = SK_D
        out[(x1 + dx, y1 + 3)] = OUTL


def pose(k, up, dy, release):
    c, B = D[k], P[k]; frac = float(release)
    hx0, hy0, hx1, hy1 = c['head']; ax0, ax1, ay0, ay1 = c['haft']; bx0, bx1, by0, by1 = c['handbox']
    head = {p for p, v in B.items() if hx0 <= p[0] <= hx1 and hy0 <= p[1] <= hy1 and v in HEADC}
    haft = {p for p in B if ax0 <= p[0] <= ax1 and ay0 <= p[1] <= ay1}
    hand = {p for p in B if bx0 <= p[0] <= bx1 and by0 <= p[1] <= by1}
    aux = {p for p, v in B.items() if 'aux' in c and c['aux'](p, v)}
    src = dict(B)
    if release and aux:                                       # 보조 팔 뗌: 가리던 자루·몸 복원
        a0, a1 = c['aux_rows']
        for p in aux: src.pop(p, None)
        for y in range(a0, a1 + 1):
            src[(ax0, y)], src[(ax0 + 1, y)], src[(ax1, y)] = OUTL, OUTL, HAFT2
            for x in range(96):
                inside = x <= c['body_max_x'] if 'body_max_x' in c else x >= c['body_min_x']
                if inside and (x, y) in aux:
                    s = (x, a0 - 1) if y <= (a0 + a1) // 2 else (x, a1 + 1)
                    if s in B and s not in aux: src[(x, y)] = B[s]
        haft = {p for p in src if ax0 <= p[0] <= ax1 and ay0 <= p[1] <= ay1}
    if not release: haft -= aux; hand -= aux
    arm = {p for p, v in src.items() if 'arm' in c and c['arm'](p, v)} - hand - haft
    ham = (head | haft | hand)
    body = {p: v for p, v in src.items() if p not in ham and p not in arm}
    out = {}
    for (x, y), v in body.items(): out[(x, y + dy) if y < FEET_Y else (x, y)] = v
    for r in range(dy, 0):                                    # 몸이 펴져 생긴 틈: 발 윗줄로 메움
        for x in range(96):
            if (x, FEET_Y) in body and (x, FEET_Y + r) not in out: out[(x, FEET_Y + r)] = body[(x, FEET_Y)]
    if up and 'hood_edge' in c:                               # 망치 머리가 떠난 두건 자리
        for (x, y) in head:
            q = (x, y + dy)
            if q in out: continue
            e = c['hood_edge'](y)
            if (k == 'e' and x <= e) or (k == 'w' and x >= e): out[q] = HOOD
    if 'arm' in c:                                            # 주팔: 어깨 dy, 손 −up, 사이는 x 비율
        rx, hx = c['root_x'], c['hand_x']
        for (x, y) in sorted(arm, key=lambda p: p[1]):
            t = min(1, max(0, (x - rx) / (hx - rx)))
            out[(x, y + round(-up * t + dy * (1 - t)))] = src[(x, y)]
    if k == 'n':                                              # 북쪽 주팔: 손 −up, 아래팔은 세로로 늘림
        cx0, cx1, cy0, cy1 = c['arm_col']
        for x in range(cx0, cx1 + 1):
            col = [y for y in range(cy0, cy1 + 1) if (x, y) in B and B[(x, y)] not in (H('291f31'), H('3a4375'), H('2e3463'))]
            if not col: continue
            ys, ye = col[0], col[-1]; nt, nb = ys - up, ye + dy
            for y in range(ys, ye + 1): out.pop((x, y + dy), None)
            for ty in range(nt, nb + 1):
                sy = ys + round((ty - nt) * (ye - ys) / max(nb - nt, 1))
                if (x, sy) in B and sy in col: out[(x, ty)] = B[(x, sy)]
    if release and k == 'w': west_arm(out, frac, dy)
    if k == 'e' and release and frac < 0.5:                   # 동쪽 되잡기 끝: 원래 잡은 팔로
        for p in aux: out[(p[0], p[1] + dy)] = B[p]
    if not release:
        for p in aux: out[(p[0], p[1] + dy)] = B[p]
    for p in ham: out[(p[0], p[1] - up)] = src[p]
    return out


def to_img(d):
    im = Image.new('RGBA', (96, 96))
    for p, v in d.items():
        if 0 <= p[0] < 96 and 0 <= p[1] < 96: im.putpixel(p, v)
    return im


P = {k: load(k) for k in D}
if __name__ == '__main__':
    KEYS = [('f1', 0, 0, False), ('f2', 0, 0, True), ('f6', 6, -2, True), ('f8', 0, 2, True)]
    LAB = {'f1': 'f1 idle', 'f2': 'f2 RELEASE', 'f6': 'f6 PEAK', 'f8': 'f8 CONTACT'}
    os.makedirs('02_keypose', exist_ok=True)
    S = 4; box = (14, 4, 82, 90); w, h = (box[2] - box[0]) * S, (box[3] - box[1]) * S
    rows = ['s', 'e', 'w', 'n']
    sheet = Image.new('RGBA', (w * 4, (h + 20) * 4), (46, 48, 58, 255)); d = ImageDraw.Draw(sheet)
    for r, k in enumerate(rows):
        for i, (lab, up, dy, rel) in enumerate(KEYS):
            if k == 's': f = Image.open(f'../06_butt_tap_s/02_keypose/{lab}.png').convert('RGBA')
            else:
                f = to_img(pose(k, up, dy, rel)); f.save(f'02_keypose/{k}_{lab}.png')
            y0 = r * (h + 20)
            sheet.alpha_composite(f.crop(box).resize((w, h), Image.NEAREST), (i * w, y0 + 20))
            d.text((i * w + 4, y0 + 4), f'{k} {LAB[lab]}', fill='yellow')
            d.line([(i * w, y0 + 20 + (85 - box[1]) * S), ((i + 1) * w, y0 + 20 + (85 - box[1]) * S)], fill=(60, 140, 255))
            d.line([(i * w, y0 + 20 + (20 - box[1]) * S), ((i + 1) * w, y0 + 20 + (20 - box[1]) * S)], fill=(255, 80, 80))
    sheet.save('02_keypose/keyposes_sewn96_x4.png')
    print('ok')

# 96px idle 4방향 (2026-11-30, 직접 픽셀 편집, 생성 미사용).
# 64px 승인 idle(21_idle_4dir)과 같은 구성: f1 기준 / f2 머리·어깨 n px 내림 / f3 내림 + 망토 끝 바깥으로 n px / f4 망토 끝만. 300·200·300·200ms.
# 망치(머리·자루)와 자루 쥔 손은 고정.
import os
from PIL import Image, ImageDraw
os.chdir(os.path.dirname(os.path.abspath(__file__)))
SRC = {'s': '../02_base_s/servant96_s_base.png', 'e': '../04_still/servant96_e_still.png',
       'w': '../04_still/servant96_w_still.png', 'n': '../04_still/servant96_n_still.png'}
# lim = 머리·어깨로 움직일 마지막 줄, haft = 자루 열, out = 망토 끝이 퍼지는 쪽(+1 오른쪽)
CFG = {'s': dict(lim=39, haft=(32, 33), out=1), 'e': dict(lim=39, haft=(59, 60), out=-1),
       'w': dict(lim=33, haft=(31, 33), out=1), 'n': dict(lim=39, haft=(55, 57), out=-1)}
HEADC = {(0x50, 0x4a, 0x41), (0x60, 0x59, 0x4f), (0x3e, 0x39, 0x32), (0x8e, 0x81, 0x79), (0x75, 0x66, 0x5b), (0x38, 0x34, 0x2e), (0xc3, 0xae, 0x8c), (0xc6, 0xb8, 0xae)}
HOOD = {(0x3a, 0x43, 0x75), (0x2e, 0x34, 0x63), (0x29, 0x27, 0x49), (0x29, 0x1f, 0x31)}
SKIN = {(0xc4, 0x86, 0x6e), (0xaa, 0x7d, 0x64), (0x82, 0x5a, 0x4b)}
DUR = [300, 200, 300, 200]


def load(k):
    im = Image.open(SRC[k]).convert('RGBA')
    return {(x, y): im.getpixel((x, y)) for x in range(96) for y in range(96) if im.getpixel((x, y))[3]}


def fixed_mask(px, c):
    a0, a1 = c['haft']
    near = lambda x, d: a0 - d <= x <= a1 + d
    return {p for p, v in px.items() if
            near(p[0], 0) or (v[:3] in HEADC and p[1] < 40 and near(p[0], 14)) or (v[:3] in SKIN and near(p[0], 5))}


def head_down(px, c, n, fix):
    out = dict(px)
    mov = {p: v for p, v in px.items() if p[1] <= c['lim'] and p not in fix}
    for p in mov: del out[p]
    for (x, y), v in mov.items():
        if (x, y + n) not in fix: out[(x, y + n)] = v
    return out


def hem_out(px, c, n):
    cape = [p for p, v in px.items() if v[:3] in HOOD]
    cb = max(y for _, y in cape); s = c['out']; out = dict(px)
    for y in range(cb - 6, cb + 1):
        row = [x for (x, yy) in px if yy == y]
        if not row: continue
        edge = max(row) if s > 0 else min(row); start = edge - 5 * s
        seg = {x: px[(x, y)] for x in row if (x - start) * s >= 0}
        for x, v in seg.items(): out[(x + n * s, y)] = v           # 바깥으로 밀고, 빈 자리는 원래 색이 남아 이어짐
    return out


def holes(d):
    return {(x, y) for x in range(1, 95) for y in range(1, 95) if (x, y) not in d and
            sum((x + a, y + b) in d for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))) >= 3}


def patch(d, base_holes):                                                   # 옮기면서 생긴 1px 구멍만 위(없으면 옆) 색으로 메움
    d = dict(d)
    while holes(d) - base_holes:
      for (x, y) in holes(d) - base_holes:
        d[(x, y)] = d.get((x, y - 1)) or d.get((x - 1, y)) or d.get((x + 1, y)) or d[(x, y + 1)]
    return d


def to_img(d):
    im = Image.new('RGBA', (96, 96))
    for p, v in d.items():
        if 0 <= p[0] < 96 and 0 <= p[1] < 96: im.putpixel(p, v)
    return im


S = 4
for n in (1, 2):
    os.makedirs(f'idle_{n}px', exist_ok=True)
    gif = [Image.new('RGB', (96 * S * 4, 96 * S), (46, 48, 58)) for _ in range(4)]
    for j, k in enumerate('sewn'):
        c = CFG[k]; px = load(k); fix = fixed_mask(px, c)
        fr = [px, head_down(px, c, n, fix), hem_out(head_down(px, c, n, fix), c, n), hem_out(px, c, n)]
        h0 = holes(px); fr = [fr[0]] + [patch(f, h0) for f in fr[1:]]
        assert all(not (holes(f) - h0) for f in fr)
        sheet = Image.new('RGBA', (96 * 4, 96))
        for i, f in enumerate(fr):
            im = to_img(f); sheet.paste(im, (96 * i, 0))
            bg = Image.new('RGBA', (96, 96), (46, 48, 58, 255)); bg.alpha_composite(im)
            gif[i].paste(bg.resize((96 * S, 96 * S), Image.NEAREST).convert('RGB'), (96 * S * j, 0))
        sheet.save(f'idle_{n}px/servant96_idle_{k}_sheet.png')
        cs = {v[:3] for f in fr for v in f.values()}
        print(n, k, 'colors', len(cs), 'feet', [max(y for _, y in f) for f in fr])
    for g in gif:
        d = ImageDraw.Draw(g)
        for j in range(4): d.line([(96 * S * j, 85 * S), (96 * S * (j + 1), 85 * S)], fill=(60, 140, 255))
    gif[0].save(f'idle_{n}px_4dir_x4.gif', save_all=True, append_images=gif[1:], duration=DUR, loop=0)

# 1px·2px 나란히 (위 1px, 아래 2px), 프레임 2(내림)만 겹친 확인용 strip
strip = Image.new('RGBA', (96 * 3 * 4 * 4, 96 * 3 * 2 + 20), (46, 48, 58, 255)); d = ImageDraw.Draw(strip)
for r, n in enumerate((1, 2)):
    for j, k in enumerate('sewn'):
        sh = Image.open(f'idle_{n}px/servant96_idle_{k}_sheet.png')
        for i in range(4):
            strip.alpha_composite(sh.crop((96 * i, 0, 96 * i + 96, 96)).resize((288, 288), Image.NEAREST), ((j * 4 + i) * 288, 20 + r * 288))
    d.text((4, 4 + r * 288), f'{n}px', fill='yellow')
strip.save('idle_1px_vs_2px_x3.png')

# 각반 굵기를 정지 그림처럼 (2026-11-30 사용자). 대상 = 웅크림·흡수·일어서기 f12~f20, a1~a7.
# 하체(y>=100)의 각반 회색(60594f + 붙은 504a41) 덩어리마다, 짧은 쪽 방향 두께를 1px로: 가로로 긴 띠면 열마다 가운데 1px,
# 세로로 긴 띠면 줄마다 가운데 1px만 남기고 나머지는 옆 바지·신발 색으로. 망치 머리(같은 회색 계열 큰 덩어리)는 제외.
import os, shutil
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); os.chdir(HERE)
H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
WRAP = {H('60594f'), H('504a41')}
HEADC = {H('3e3932'), H('504a41'), H('60594f'), H('c3ae8c')}
FIN = '../08_final'
items = [f'{FIN}/frames/f{i:02d}.png' for i in range(12, 21)] + [f'{FIN}/absorb/frames/a{i:02d}.png' for i in range(1, 8)]
os.makedirs('before_wraps', exist_ok=True)
N4 = ((1, 0), (-1, 0), (0, 1), (0, -1))


def comps(pts):
    pts = set(pts); seen = set(); out = []
    for p in pts:
        if p in seen: continue
        c, st = set(), [p]
        while st:
            q = st.pop()
            if q in seen or q not in pts: continue
            seen.add(q); c.add(q); st += [(q[0] + a, q[1] + b) for a, b in N4]
        out.append(c)
    return out


def fix(f):
    w, h = f.size; px = lambda p: f.getpixel(p)
    op = lambda p: 0 <= p[0] < w and 0 <= p[1] < h and px(p)[3]
    head = set().union(*[c for c in comps([(x, y) for y in range(60, h) for x in range(w) if op((x, y)) and px((x, y))[:3] in HEADC]) if len(c) > 40] or [set()])
    grey = [(x, y) for y in range(100, h) for x in range(w) if op((x, y)) and px((x, y))[:3] in WRAP and (x, y) not in head]
    out = f.copy(); n = 0
    # 정지 그림 정강이 = 2px(밝은 회색 1 + 어두운 회색 1). 웅크린 장은 3px 회색 덩어리 → 몸 바깥쪽 1px을 지우고 안쪽을 어두운 회색으로.
    for c in comps(grey):
        for y in {p[1] for p in c}:
            row = sorted(p[0] for p in c if p[1] == y)
            if len(row) < 3: continue
            far = row[0] if abs(row[0] - 65) > abs(row[-1] - 65) else row[-1]
            near = row[-1] if far == row[0] else row[0]
            out.putpixel((far, y), (0, 0, 0, 0)); out.putpixel((near, y), H('504a41') + (255,)); n += 2
    return out, n


def unused(f, out, grey, head, op, px, n):
    for c in comps(grey):
        xs = [p[0] for p in c]; ys = [p[1] for p in c]; bw, bh = max(xs) - min(xs) + 1, max(ys) - min(ys) + 1
        keep = set()
        if bw >= bh:
            for x in set(xs):
                col = sorted(p[1] for p in c if p[0] == x); keep.add((x, col[len(col) // 2]))
        else:
            for y in set(ys):
                row = sorted(p[0] for p in c if p[1] == y); keep.add((row[len(row) // 2], y))
        for p in c - keep:
            for a, b in N4:
                q = (p[0] + a, p[1] + b)
                if op(q) and q not in c and q not in head: out.putpixel(p, px(q)); n += 1; break
    return out, n


for p in items:
    b = os.path.join('before_wraps', os.path.basename(p))
    if not os.path.exists(b): shutil.copy(p, b)
    out, n = fix(Image.open(b).convert('RGBA')); out.save(p); print(os.path.basename(p), n, end=' | ')
sh = Image.new('RGBA', (128 * 21, 128))
for i in range(21): sh.paste(Image.open(f'{FIN}/frames/f{i + 1:02d}.png'), (128 * i, 0))
sh.save(f'{FIN}/boss_servant19_overhead_slam_s128.png')
sh = Image.new('RGBA', (128 * 7, 128))
for i in range(7): sh.paste(Image.open(f'{FIN}/absorb/frames/a{i + 1:02d}.png'), (128 * i, 0))
sh.save(f'{FIN}/absorb/boss_servant19_slam_absorb_s128.png')
print()

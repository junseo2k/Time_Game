# 흡수 클립 손질 (2026-11-30): pixminimax 8장(첫·끝 = 승인 내려찍기 f17). 10_pmm/clean.py와 같은 규칙:
# 몸과 떨어진 조각 삭제 → 남쪽 정지 16색 → 바닥 먼지(망치 머리 x59~72 밖) 삭제 → 망치 머리 아래 먼지는 머리 색.
import os
from PIL import Image, ImageDraw
os.chdir(os.path.dirname(os.path.abspath(__file__))); os.makedirs('clean', exist_ok=True)
H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
base = Image.open('../../02_base_s/servant96_s_base.png').convert('RGBA')
PAL = sorted({q[:3] for q in base.get_flattened_data() if q[3]})
DUST = {H(s) for s in ('c6b8ae', 'c3ae8c', 'a89079', '96775e')}
near = lambda c: min(PAL, key=lambda p: (p[0] - c[0]) ** 2 * 3 + (p[1] - c[1]) ** 2 * 4 + (p[2] - c[2]) ** 2 * 2)


def largest(im):
    px = {(x, y) for x in range(im.width) for y in range(im.height) if im.getpixel((x, y))[3] > 127}
    seen, best = set(), set()
    for p in px:
        if p in seen: continue
        comp, st = set(), [p]
        while st:
            q = st.pop()
            if q in seen or q not in px: continue
            seen.add(q); comp.add(q); st += [(q[0] + dx, q[1] + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1)]
        if len(comp) > len(best): best = comp
    return best


def keep_largest(im):
    out = Image.new('RGBA', im.size)
    for p in largest(im): out.putpixel(p, im.getpixel(p))
    return out


ref = Image.open('input_f17.png').convert('RGBA')
fs = []
for i in range(9):
    if i in (0, 8): fs.append(ref.copy()); continue                  # 처음·끝 = 승인 f17 그대로
    src = Image.open(f'raw/r{i:02d}.png').convert('RGBA'); out = Image.new('RGBA', src.size)
    for p in largest(src): out.putpixel(p, near(src.getpixel(p)[:3]) + (255,))
    for x in range(128):
        for y in range(104, 128):
            if not 59 <= x <= 72 and out.getpixel((x, y))[:3] in DUST: out.putpixel((x, y), (0, 0, 0, 0))
            elif 59 <= x <= 72 and y >= 119 and out.getpixel((x, y))[3] and out.getpixel((x, y))[:3] in DUST: out.putpixel((x, y), H('504a41') + (255,))
    fs.append(keep_largest(out))
for i, f in enumerate(fs): f.save(f'clean/a{i:02d}.png')
bad = [i for i, f in enumerate(fs) if {q[:3] for q in f.get_flattened_data() if q[3]} - set(PAL)]
print('팔레트 밖', bad, 'bbox', [f.getbbox() for f in fs])

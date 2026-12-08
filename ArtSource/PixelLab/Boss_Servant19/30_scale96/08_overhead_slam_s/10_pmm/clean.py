# pixminimax 내려찍기 21장 손질 (2026-11-30, 생성 미사용): 몸과 떨어진 조각(먼지) 삭제 → 남쪽 정지 16색에 가장 가까운 색으로.
import os
from PIL import Image, ImageDraw
os.chdir(os.path.dirname(os.path.abspath(__file__))); os.makedirs('clean', exist_ok=True)
base = Image.open('../../02_base_s/servant96_s_base.png').convert('RGBA')
PAL = sorted({q[:3] for q in base.get_flattened_data() if q[3]})


H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
DUST = {H(s) for s in ('c6b8ae', 'c3ae8c', 'a89079', '96775e')}
GREY = {H('161218'): H('3e3932'), H('291f31'): H('3e3932'), H('342026'): H('3e3932'), H('442d2c'): H('504a41'),
        H('5a433b'): H('504a41'), H('7e5744'): H('60594f'), H('96775e'): H('60594f'), H('a89079'): H('60594f')}


def near(c):
    return min(PAL, key=lambda p: (p[0] - c[0]) ** 2 * 3 + (p[1] - c[1]) ** 2 * 4 + (p[2] - c[2]) ** 2 * 2)


def largest(im):
    px = {(x, y) for x in range(im.width) for y in range(im.height) if im.getpixel((x, y))[3] > 127}
    seen, best = set(), set()
    for p in px:
        if p in seen: continue
        comp, st = set(), [p]
        while st:
            q = st.pop()
            if q in seen or q not in px: continue
            seen.add(q); comp.add(q)
            st += [(q[0] + dx, q[1] + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1)]
        if len(comp) > len(best): best = comp
    return best


fs = []
for i in range(21):
    src = Image.open(f'raw/r{i:02d}.png').convert('RGBA')
    if i == 0: out = src
    else:
        keep = largest(src); out = Image.new('RGBA', src.size)
        for p in keep: out.putpixel(p, near(src.getpixel(p)[:3]) + (255,))
        if 11 <= i <= 16:                                         # 발에 붙은 먼지: 망치 머리(x59~72) 밖 바닥의 밝은 색
            for x in range(128):
                for y in range(104, 128):
                    if not 59 <= x <= 72 and out.getpixel((x, y))[:3] in DUST: out.putpixel((x, y), (0, 0, 0, 0))
            k2 = largest(out); out2 = Image.new('RGBA', out.size)
            for p in k2: out2.putpixel(p, out.getpixel(p))
            out = out2
            for x in range(59, 73):                                # 망치 머리 아래쪽을 덮은 먼지 → 머리 색
                for y in range(119, 128):
                    if out.getpixel((x, y))[:3] in DUST and out.getpixel((x, y))[3]: out.putpixel((x, y), H('504a41') + (255,))
        if 6 <= i <= 10:                                          # 치켜든 망치 머리 갈색 → 정지 그림 회색
            skin_top = min(y for x in range(128) for y in range(128) if out.getpixel((x, y))[:3] == (0xc4, 0x86, 0x6e))
            for y in range(skin_top - 1):
                row = [x for x in range(128) if out.getpixel((x, y))[3]]
                if len(row) < 5: continue
                for x in row: out.putpixel((x, y), GREY.get(out.getpixel((x, y))[:3], out.getpixel((x, y))[:3]) + (255,))
    if 6 <= i <= 10:                                              # 11/30 사용자: 점프 빼기 → 발 바닥을 y122(정지와 같은 줄)에 내려붙임
        drop = 122 - (out.getbbox()[3] - 1)
        moved = Image.new('RGBA', out.size); moved.paste(out, (0, drop)); out = moved
    out.save(f'clean/c{i:02d}.png'); fs.append(out)

# 11/30 사용자: 점프를 빼면 발 모션도 바뀌어야 함 → f7~f10(발끝 선 다리)을 f11의 벌려 디딘 다리로 교체.
# 같은 날 사용자: 들 때 몸이 늘어나는 것 줄이기 → 다리는 f11 그대로(밑단 y100, 22줄),
# 윗몸은 밑단 위 몸통 줄 2개(밑단에서 13·7줄 위)를 빼서 몸통 47→45줄(정지 42, f11 44). 키는 정지보다 3px만 큼.
TUNIC = {H('c3ae8c'), H('c6b8ae')}
hem = lambda f: max(y for y in range(60, 124) for x in range(50, 80) if f.getpixel((x, y))[:3] in TUNIC)
src = fs[10]; s0 = hem(src)
for i in range(6, 10):
    f = fs[i]; t = hem(f)
    rows = [y for y in range(0, t + 1) if y not in (t - 13, t - 7)]
    new = Image.new('RGBA', f.size)
    for j, sy in enumerate(reversed(rows)):
        ty = s0 - j
        if ty < 0: break
        for x in range(128):
            v = f.getpixel((x, sy))
            if v[3]: new.putpixel((x, ty), v)
    for y in range(s0 + 1, 128):
        for x in range(128):
            v = src.getpixel((x, y))
            if v[3]: new.putpixel((x, y), v)
    new.save(f'clean/c{i:02d}.png'); fs[i] = new
S = 2; g = Image.new('RGBA', (128 * S * 7, (128 * S + 14) * 3), (46, 48, 58, 255)); d = ImageDraw.Draw(g)
for i, f in enumerate(fs):
    x, y = 128 * S * (i % 7), (128 * S + 14) * (i // 7)
    g.alpha_composite(f.resize((128 * S, 128 * S), Image.NEAREST), (x, y + 14)); d.text((x + 3, y + 1), f'c{i}', fill='yellow')
g.save('clean_sheet_x2.png'); print('ok')

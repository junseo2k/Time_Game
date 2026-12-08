# 하체 선 굵기 맞추기 (2026-11-30 사용자: 하체 선이 장마다 굵어졌다 얇아졌다 함).
# 다리 구간(y>=100)에서 가장 어두운 3색이 가로로 2px 이상 이어진 곳을 1px로: 바깥쪽(투명에 가까운 쪽) 1px만 남기고
# 나머지는 옆 바지 색으로. 망치 머리(접촉·흡수 장 x58~73)와 자루(서 있는 장 x46~51)는 제외.
# 망치 머리 밑줄은 장마다 검정/갈색이 섞여 있어 모두 머리 색(3e3932)으로 통일.
import os, shutil
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__)); os.chdir(HERE)
H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
DARK = {H('161218'), H('291f31'), H('342026')}
FIN = '../08_final'
items = [(f'{FIN}/frames/f{i:02d}.png', i) for i in range(1, 22)] + [(f'{FIN}/absorb/frames/a{i:02d}.png', 100 + i) for i in range(1, 8)]
os.makedirs('before_thin', exist_ok=True)


def thin(f, k):
    w, h = f.size; out = f.copy(); n = 0
    op = lambda x, y: 0 <= x < w and 0 <= y < h and f.getpixel((x, y))[3] > 0
    dk = lambda x, y: op(x, y) and f.getpixel((x, y))[:3] in DARK
    crouch = 12 <= k <= 18 or k > 100
    standing = k in (1, 2, 19, 20, 21)
    skip = lambda x, y: (crouch and 58 <= x <= 73 and y >= 108) or (standing and 46 <= x <= 51)
    for y in range(100, h):
        x = 0
        while x < w:
            if not dk(x, y) or skip(x, y): x += 1; continue
            x0 = x
            while x < w and dk(x, y) and not skip(x, y): x += 1
            run = list(range(x0, x))
            if len(run) < 2: continue
            # 바깥쪽 = 투명에 더 가까운 끝
            dl = next((d for d in range(1, 12) if not op(x0 - d, y)), 99); dr = next((d for d in range(1, 12) if not op(x - 1 + d, y)), 99)
            keep = run[0] if dl <= dr else run[-1]
            for xx in run:
                if xx == keep: continue
                side = 1 if keep == run[0] else -1
                q = (run[-1] + 1, y) if side == 1 else (run[0] - 1, y)
                c = f.getpixel(q) if op(*q) and not dk(*q) else (0x5a, 0x43, 0x3b, 255)
                out.putpixel((xx, y), c); n += 1
    if crouch:                                                   # 망치 머리 밑줄 통일
        for y in range(118, h):
            for x in range(58, 74):
                if out.getpixel((x, y))[3] and out.getpixel((x, y))[:3] in DARK | {H('5a433b'), H('442d2c')}:
                    out.putpixel((x, y), H('3e3932') + (255,)); n += 1
    return out, n


for p, k in items:
    b = os.path.join('before_thin', os.path.basename(p))
    if not os.path.exists(b): shutil.copy(p, b)
    out, n = thin(Image.open(b).convert('RGBA'), k); out.save(p); print(os.path.basename(p), n, end=' | ')
sh = Image.new('RGBA', (128 * 21, 128))
for i in range(21): sh.paste(Image.open(f'{FIN}/frames/f{i + 1:02d}.png'), (128 * i, 0))
sh.save(f'{FIN}/boss_servant19_overhead_slam_s128.png')
sh = Image.new('RGBA', (128 * 7, 128))
for i in range(7): sh.paste(Image.open(f'{FIN}/absorb/frames/a{i + 1:02d}.png'), (128 * i, 0))
sh.save(f'{FIN}/absorb/boss_servant19_slam_absorb_s128.png')
# 확인용: 물 찍기 순서(28장) 하체만 전·후 나란히 GIF
seq = [f'frames/f{i:02d}.png' for i in range(1, 18)] + [f'absorb/frames/a{i:02d}.png' for i in range(1, 8)] + [f'frames/f{i:02d}.png' for i in range(18, 22)]
S = 5; box = (36, 90, 94, 127); w, hh = (box[2] - box[0]) * S, (box[3] - box[1]) * S; gif = []
for s in seq:
    g = Image.new('RGBA', (w * 2 + 8, hh + 14), (46, 48, 58, 255)); d = ImageDraw.Draw(g)
    for j, src in enumerate((os.path.join('before_thin', os.path.basename(s)), f'{FIN}/{s}')):
        g.alpha_composite(Image.open(src).convert('RGBA').crop(box).resize((w, hh), Image.NEAREST), (j * (w + 8), 14))
    d.text((4, 1), os.path.basename(s) + '   before | after', fill='yellow'); gif.append(g.convert('RGB'))
gif[0].save('legs_before_after_12fps_x5.gif', save_all=True, append_images=gif[1:], duration=83, loop=0)
print()

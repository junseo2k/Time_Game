# 11/30 사용자: 팔을 몸통 쪽으로 더 붙이면? → 현재본·1px·2px 안쪽 비교 (생성 미사용)
import os, runpy, copy
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__))
ns = runpy.run_path(os.path.join(HERE, 'make_keys.py'))
pose = ns['pose']; G = ns['relaxed_arm'].__globals__; BASE = copy.deepcopy(G['RELAX'])
T = runpy.run_path(os.path.join(HERE, 'make_rough.py'))['T']
FR = [1, 7, 9, 12]   # f2 뗌, f8 접촉, f10 판정, f13 되잡기
S = 8; W = 64 * S
out = Image.new('RGBA', (W * len(FR) * 3 + 40, (W + 24) * 2), (30, 30, 36, 255)); d = ImageDraw.Draw(out)
for r, k in enumerate(('east', 'west')):
    for v, inward in enumerate((0, 1, 2)):
        G['RELAX'] = copy.deepcopy(BASE); c = G['RELAX'][k]; s = -c['side'] * inward
        for key in ('sh', 'elbow', 'hand'): c[key] = (c[key][0] + s, c[key][1])
        for j, i in enumerate(FR):
            t = T[i]; im = pose(k, t['up'], t['dy'], t['aux'])
            bg = Image.new('RGBA', (64, 64), (46, 48, 58, 255)); bg.alpha_composite(im)
            b = bg.crop((12, 8, 52, 60)).resize((40 * S * W // (40 * S), 52 * S), Image.NEAREST) if False else bg.resize((W, W), Image.NEAREST)
            x = (v * len(FR) + j) * W + v * 20
            out.paste(b, (x, r * (W + 24) + 24))
            d.text((x + 6, r * (W + 24) + 6), f'{k} {"현재" if v == 0 else f"안쪽{inward}px"} f{i + 1}'.replace('현재', 'NOW').replace('안쪽', 'IN'), fill='yellow')
os.makedirs('04_candidate', exist_ok=True)
out.crop((0, 0, out.width, out.height)).save('04_candidate/arm_inward_compare_x8.png')
print('ok', out.size)

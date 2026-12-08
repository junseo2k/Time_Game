# 외곽선 0px 정리 (2026-11-30 사용자: 바지까지 정리). 대상 = 승인 내려찍기 21장 + 흡수 7장.
# 바깥 가장자리 픽셀 중 가장 어두운 3색을, 바로 안쪽(투명 반대편) 이웃 색으로 바꿈. 실루엣 크기는 그대로.
# 범위: 다리·바지(y>=95)와 망치 머리 밑. 자루(x46~51, 서 있는 장)는 원래 어두운 막대라 제외.
import os, shutil
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); os.chdir(HERE)
H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4))
DARK = {H('161218'), H('291f31'), H('342026')}
FIN = '../08_final'
items = [(f'{FIN}/frames/f{i:02d}.png', i in (1, 2, 19, 20, 21)) for i in range(1, 22)] + \
        [(f'{FIN}/absorb/frames/a{i:02d}.png', False) for i in range(1, 8)]
os.makedirs('before', exist_ok=True)


def fix(f, standing):
    # 1차: 안쪽 밝은 색으로 바꿈. 안쪽도 어두운 2px 띠(망치 머리 밑, 사타구니)는 맨 바깥 1px을 지우고 한 번 더.
    out, n = fix1(f, standing, False)
    out, m = fix1(out, standing, True)
    out, k = fix1(out, standing, False)
    return out, n + m + k


def fix1(f, standing, delete):
    w, h = f.size; a = lambda x, y: 0 <= x < w and 0 <= y < h and f.getpixel((x, y))[3] > 0
    out = f.copy(); n = 0
    for y in range(95, h):
        for x in range(w):
            if not a(x, y) or f.getpixel((x, y))[:3] not in DARK: continue
            if standing and 46 <= x <= 51: continue
            holes = [(dx, dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)) if not a(x + dx, y + dy)]
            if not holes: continue
            if delete: out.putpixel((x, y), (0, 0, 0, 0)); n += 1; continue
            cand = [(x - dx, y - dy) for dx, dy in holes] + [(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))]
            for q in cand:
                if a(*q) and f.getpixel(q)[:3] not in DARK: out.putpixel((x, y), f.getpixel(q)); n += 1; break
    return out, n


for p, standing in items:
    b = os.path.join('before', os.path.basename(p))
    if not os.path.exists(b): shutil.copy(p, b)                       # 원본 보관(다시 돌려도 원본 기준)
    f = Image.open(b).convert('RGBA'); out, n = fix(f, standing); out.save(p)
    print(os.path.basename(p), '바꾼 픽셀', n)
sh = Image.new('RGBA', (128 * 21, 128))
for i in range(21): sh.paste(Image.open(f'{FIN}/frames/f{i + 1:02d}.png'), (128 * i, 0))
sh.save(f'{FIN}/boss_servant19_overhead_slam_s128.png')
sh = Image.new('RGBA', (128 * 7, 128))
for i in range(7): sh.paste(Image.open(f'{FIN}/absorb/frames/a{i + 1:02d}.png'), (128 * i, 0))
sh.save(f'{FIN}/absorb/boss_servant19_slam_absorb_s128.png')

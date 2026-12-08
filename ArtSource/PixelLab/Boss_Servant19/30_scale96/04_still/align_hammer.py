# 11/30 사용자: 방향마다 망치 높낮이가 다름 → 남쪽 기준(머리 y20~31, 가운데 25.5)으로 머리 가운데를 맞춤. 자루 끝 y84는 그대로(자루가 짧아짐).
# 망치 머리 = 머리 상자 안 망치 색 픽셀. 비게 된 자리 옆이 망토 색이면 그 색으로 메움.
import os, shutil
from PIL import Image
os.chdir(os.path.dirname(os.path.abspath(__file__)))
HEADC = {(0x50, 0x4a, 0x41), (0x60, 0x59, 0x4f), (0x3e, 0x39, 0x32), (0x8e, 0x81, 0x79), (0x75, 0x66, 0x5b), (0x38, 0x34, 0x2e), (0xc3, 0xae, 0x8c), (0xc6, 0xb8, 0xae)}
HOOD = {(0x3a, 0x43, 0x75), (0x2e, 0x34, 0x63), (0x29, 0x27, 0x49), (0x29, 0x1f, 0x31)}
S_CENTER = (20 + 31) / 2
# 방향: (x0, x1, 뚜껑 위 y, 머리 위 y, 머리 아래 y, 몸 쪽 +1/-1)
BOX = {'e': (50, 67, 18, 19, 28, -1), 'w': (25, 45, 16, 17, 26, 1), 'n': (55, 68, 10, 11, 24, -1)}

for k, (x0, x1, top, h0, h1, side) in BOX.items():
    src = f'servant96_{k}_still.png'; bak = f'servant96_{k}_still_before_align.png'
    if not os.path.exists(bak): shutil.copy(src, bak)
    im = Image.open(bak).convert('RGBA'); p = im.load()
    d = round(S_CENTER - (h0 + h1) / 2)
    head = {(x, y): p[x, y] for x in range(x0, x1 + 1) for y in range(top, h1 + 1) if p[x, y][3] and p[x, y][:3] in HEADC}
    for q in head: p[q] = (0, 0, 0, 0)
    for (x, y) in head:                                               # 비운 자리: 몸 쪽 이웃이 망토면 망토 색
        nb = p[x + side, y]
        if nb[3] and nb[:3] in HOOD and (x, y - d) not in head: p[x, y] = nb
    for (x, y), v in head.items(): p[x, y + d] = v
    im.save(src); print(k, 'down', d, 'head now', h0 + d, h1 + d)

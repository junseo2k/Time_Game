# 십자 눈빛 2색 (2026-11-30, 직접 그림, 생성 미사용). 찍은 뒤 될 지형 색: 물 = 파랑, 흙 = 마른 땅 갈색.
# 17×17, 가운데 (8,8)이 얼굴(두건 안 어둠) 중심에 오게. 8장 12fps = 0.67초(기획서 눈 색 깜빡임 0.65초).
import os
from PIL import Image, ImageDraw
os.chdir(os.path.dirname(os.path.abspath(__file__)))
H = lambda s: tuple(int(s[i:i + 2], 16) for i in (0, 2, 4)) + (255,)
RAMP = {   # 가운데 → 끝: 흰 심, 밝은색, 중간색, 끝색(지형 타일 색)
    'water': [H('ffffff'), H('b8d0ff'), H('5f86e8'), H('26357a')],
    'earth': [H('fff4dc'), H('e2c08a'), H('a8784a'), H('625849')],
}
# (팔 길이, 대각 길이, 밝기 단계 시작) — 점 → 커짐 → 최고 → 줄어듦
FR = [(0, 0, 2), (2, 0, 1), (5, 1, 0), (7, 2, 0), (8, 2, 0), (6, 1, 0), (3, 0, 1), (1, 0, 2)]
C = 8


def frame(ramp, arm, diag, s):
    im = Image.new('RGBA', (17, 17))
    def put(x, y, k):
        k = min(3, k + s); im.putpixel((x, y), ramp[k])
    for d in range(arm, 0, -1):
        k = 0 if d <= arm * 0.3 else 1 if d <= arm * 0.6 else 2 if d < arm else 3
        for x, y in ((C + d, C), (C - d, C), (C, C + d), (C, C - d)): put(x, y, k)
    for d in range(diag, 0, -1):
        for sx in (-1, 1):
            for sy in (-1, 1): put(C + sx * d, C + sy * d, 1 + d)
    if arm >= 5:                                    # 굵은 심: 가운데 3×3 십자
        for x, y in ((C + 1, C), (C - 1, C), (C, C + 1), (C, C - 1)): put(x, y, 0)
    put(C, C, 0)
    return im


os.makedirs('out', exist_ok=True)
for name, ramp in RAMP.items():
    fs = [frame(ramp, *f) for f in FR]
    sh = Image.new('RGBA', (17 * len(fs), 17))
    for i, f in enumerate(fs): sh.paste(f, (17 * i, 0))
    sh.save(f'out/fx_servant19_eye_glint_{name}.png')
print('ok')

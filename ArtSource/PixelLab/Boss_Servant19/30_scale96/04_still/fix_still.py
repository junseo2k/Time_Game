# 11/30 96px 동·서·북 정지: rotate 결과 → 20색 맞춤, 후드 중심 x48·바닥 y84, 동·서 망치 머리 옆면, 북쪽 초승달. 생성 미사용.
import os
from PIL import Image
os.chdir(os.path.dirname(os.path.abspath(__file__)))
H = lambda s: tuple(int(s[i:i+2], 16) for i in (1, 3, 5))
PAL = [H(c) for c in ("#3a4375 #2e3463 #342026 #442d2c #292749 #7e5744 #3e3932 #5a433b #96775e #161218 "
                      "#c3ae8c #291f31 #a89079 #c4866e #75665b #504a41 #38342e #8e8179 #c6b8ae #60594f").split()]
HOOD = {H('#3a4375'), H('#2e3463'), H('#292749'), H('#161218'), H('#291f31')}
HEADC = {H('#504a41'), H('#60594f'), H('#3e3932'), H('#8e8179'), H('#75665b'), H('#38342e')}
OUT, FILL, LIT, SHD, CAP = H('#342026'), H('#504a41'), H('#8e8179'), H('#3e3932'), H('#c3ae8c')


def snap(c): return min(PAL, key=lambda p: sum((a - b) ** 2 for a, b in zip(p, c)))


def load(f):
    im = Image.open(f'../03_rotate/{f}.png').convert('RGBA')
    return {(x, y): snap(im.getpixel((x, y))[:3]) for x in range(96) for y in range(96) if im.getpixel((x, y))[3] >= 128}


def place(px, k):
    # 후드: 망치 머리 색이 아닌 파란 계열 픽셀 중 맨 위 6줄의 가운데
    hp = [(x, y) for (x, y), c in px.items() if c in HOOD]
    top = min(y for _, y in hp); row = [x for x, y in hp if y <= top + 5]
    print(k, 'hood top', top, 'x', min(row), max(row))
    dx = 48 - (min(row) + max(row) + 1) // 2; dy = 84 - max(y for _, y in px)
    return {(x + dx, y + dy): c for (x, y), c in px.items()}, dx, dy


def side_head(px, face):
    """face=+1: 때리는 면이 오른쪽(동), -1: 왼쪽(서). 정면 네모 머리를 지우고 64 승인본 옆면 모양을 1.5배로 그림."""
    head = [(x, y) for (x, y), c in px.items() if c in HEADC and y < 40]
    x0, x1 = min(x for x, _ in head), max(x for x, _ in head); y0, y1 = min(y for _, y in head), max(y for _, y in head)
    for p in head: del px[p]
    # 자루: 머리 바로 아래 줄의 어두운 픽셀 가운데
    below = [x for (x, y), c in px.items() if y == y1 + 2 and x0 - 2 <= x <= x1 + 2]
    hx = (min(below) + max(below)) // 2
    # 본체 12×10 (면 쪽으로 치우침) + 뒤쪽 뿔 6×4
    bx0 = hx - 4 if face > 0 else hx - 7; bx1 = bx0 + 11; by0 = y0 + 1; by1 = by0 + 9
    sx0, sx1 = (bx0 - 6, bx0 - 1) if face > 0 else (bx1 + 1, bx1 + 6); sy0, sy1 = by0 + 3, by0 + 6
    DK = H('#38342e'); fx = bx1 if face > 0 else bx0
    for x in range(bx0, bx1 + 1):                                      # 11/30 사용자: 망치 외곽선 삭제 → 남쪽 머리 색 규칙
        for y in range(by0, by1 + 1):
            px[(x, y)] = FILL if (y == by0 or x == fx) else DK if y == by1 else SHD
    for x in range(sx0, sx1 + 1):
        for y in range(sy0, sy1 + 1):
            px[(x, y)] = FILL if y == sy0 else DK if y == sy1 else SHD
    for x in (hx, hx + 1): px[(x, by0 - 1)] = CAP                     # 자루 끝 마개
    # 머리를 옮기며 생긴 머리 아래~자루 위 빈칸: 자루 위쪽 색으로 이어 칠함
    for x, col in ((hx, OUT), (hx + 1, H('#442d2c'))):                 # 자루 두 줄(어두운 테·갈색)
        y = by1 + 1
        while y < 60 and (x, y) not in px: px[(x, y)] = col; y += 1
    return hx


def moon(px):
    # 64 북쪽 초승달(#161218, 왼쪽이 둥글고 오른쪽이 열린 C)을 1.5배로: 망토 가운데 y53~63
    ink = H('#161218'); cx, cy = 48, 58
    for y in range(cy - 6, cy + 6):
        for x in range(cx - 6, cx + 6):
            o = (x - cx) ** 2 + (y - cy) ** 2 <= 5.5 ** 2
            i = (x - cx - 2.5) ** 2 + (y - cy) ** 2 <= 4.8 ** 2
            if o and not i and px.get((x, y)) in HOOD: px[(x, y)] = ink


def lower_w(px, dy=7, hands=(33, 47)):
    """11/30 사용자: 서쪽만 망치를 들고 있음 → 자루 끝이 바닥(y84)에 닿게 dy 내림. 손(y33~47)은 그대로, 자루가 손 사이로 미끄러짐."""
    head = {p for p in px if 25 <= p[0] <= 45 and p[1] <= 19}
    haft = {p for p in px if 31 <= p[0] <= 33 and 20 <= p[1] <= 77 and not hands[0] <= p[1] <= hands[1]}
    mv = {p: px.pop(p) for p in head | haft}
    for (x, y), c in mv.items():
        if not hands[0] <= y + dy <= hands[1]: px[(x, y + dy)] = c
    for y in range(hands[1] + 1, hands[1] + 1 + dy):                  # 손 아래 빈 자루
        for x, c in ((31, OUT), (32, OUT), (33, H('#442d2c'))): px.setdefault((x, y), c)


def back_head(px):
    """11/30 사용자: 북쪽은 망치 뒷면이 보이게 + 외곽선 삭제. 어두운 뒷면, 가운데 아래로 자루 구멍(64 북쪽처럼)."""
    head = [(x, y) for (x, y), c in px.items() if c in HEADC | {OUT, CAP, H('#c6b8ae')} and y <= 24 and x >= 52]
    x0, x1 = min(x for x, _ in head), max(x for x, _ in head); y0, y1 = min(y for _, y in head), max(y for _, y in head)
    for p in head: del px[p]
    by0 = y0 + 1; hx = 60
    # 11/30 사용자: 뒷면 강조 안 됨 → 테두리 단차(위·왼쪽 밝게, 오른쪽·아래 어둡게) + 가운데 쇠띠(자루 고정 띠)와 못 4개
    DK, MID, LT, RV = H('#38342e'), H('#504a41'), H('#60594f'), H('#8e8179')
    for x in range(x0, x1 + 1):
        for y in range(by0, y1 + 1):
            c = SHD
            if y == by0: c = LT
            elif x == x0: c = MID
            elif x == x1 or y == y1: c = DK
            elif hx - 1 <= x <= hx + 2: c = MID if x in (hx, hx + 1) else DK      # 쇠띠: 가운데 밝게, 양옆 그늘
            px[(x, y)] = c
    for y in (by0 + 2, y1 - 2):
        for x in (hx, hx + 1): px[(x, y)] = RV
    for x in (hx, hx + 1): px[(x, by0 - 1)] = CAP


res = {}
for k, f in (('e', '2_e'), ('w', '6_w'), ('n', '4_n')):
    px, dx, dy = place(load(f), k)
    if k in 'ew': side_head(px, 1 if k == 'e' else -1)
    if k == 'w': lower_w(px)
    if k == 'n': moon(px); back_head(px)
    im = Image.new('RGBA', (96, 96))
    for p, c in px.items():
        if 0 <= p[0] < 96 and 0 <= p[1] < 96: im.putpixel(p, c + (255,))
    im.save(f'servant96_{k}_still.png'); res[k] = im
    cs = {q[:3] for q in im.get_flattened_data() if q[3]}
    print(k, 'shift', dx, dy, 'bbox', im.getbbox(), 'colors', len(cs), 'bottom', im.getbbox()[3] - 1)

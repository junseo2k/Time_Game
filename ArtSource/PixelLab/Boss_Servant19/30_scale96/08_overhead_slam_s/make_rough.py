# 96px 남쪽 두 손 내려찍기 도형 밑그림 (2026-11-30, 생성 미사용). 정지 그림 위에 핵심 자세를 도형으로.
# 15장·12fps·접촉 f8 유지(게임 판정 시점 그대로). 망치 머리가 발 앞(화면 아래쪽) 땅에 닿음.
import os
from PIL import Image, ImageDraw
os.chdir(os.path.dirname(os.path.abspath(__file__)))
BODY, ARM, HAFT, HEAD = (90, 110, 200), (230, 150, 120), (150, 100, 70), (200, 200, 200)
# (라벨, 몸 dy, 두 손 위치, 망치 머리 중심, 머리 반폭·반높이)
K = [('f1 idle', 0, None, None, None),
     ('f3 grip', 0, (40, 46), (30, 26), (6, 6)),        # 두 손이 자루를 모아 쥠
     ('f5 lift', -1, (40, 26), (26, 10), (6, 5)),       # 오른 어깨 위로 들어 올림
     ('f6 PEAK', -3, (48, 14), (48, 4), (6, 3)),        # 머리 위, 망치는 뒤로 넘어가 짧아 보임
     ('f8 CONTACT', 4, (48, 60), (48, 86), (7, 5)),     # 발 앞 땅에 머리, 몸 웅크림
     ('f11 hold', 3, (48, 60), (48, 86), (7, 5)),       # 판정 후 버팀
     ('f13 return', 1, (38, 48), (30, 30), (6, 6))]     # 옆으로 되돌림 → f15 idle
base = Image.open('../02_base_s/servant96_s_base.png').convert('RGBA')
S = 4; W = 96 * S
sheet = Image.new('RGBA', (W * len(K), W + 20), (46, 48, 58, 255)); ds = ImageDraw.Draw(sheet)
for i, (lab, dy, hands, head, hs) in enumerate(K):
    f = Image.new('RGBA', (96, 96), (46, 48, 58, 255))
    if hands is None: f.alpha_composite(base)
    else:
        ghost = base.copy(); ghost.putalpha(ghost.getchannel('A').point(lambda a: a * 0.25)); f.alpha_composite(ghost)
        d = ImageDraw.Draw(f)
        d.ellipse([39, 19 + dy, 57, 39 + dy], outline=BODY)                     # 두건
        d.rectangle([40, 40 + dy, 56, 66 + dy], outline=BODY)                   # 몸통
        d.line([(44, 66 + dy), (42, 84)], fill=BODY); d.line([(52, 66 + dy), (54, 84)], fill=BODY)   # 다리(발 고정)
        for sh in ((41, 42 + dy), (55, 42 + dy)): d.line([sh, hands], fill=ARM, width=2)
        d.line([hands, head], fill=HAFT, width=2)
        # 자루 끝(손 반대쪽 짧게)
        ex, ey = hands[0] - (head[0] - hands[0]) // 5, hands[1] - (head[1] - hands[1]) // 5
        d.line([hands, (ex, ey)], fill=HAFT, width=2)
        d.rectangle([head[0] - hs[0], head[1] - hs[1], head[0] + hs[0], head[1] + hs[1]], fill=HEAD)
        d.ellipse([hands[0] - 2, hands[1] - 2, hands[0] + 2, hands[1] + 2], fill=ARM)
    sheet.paste(f.resize((W, W), Image.NEAREST), (i * W, 20))
    ds.text((i * W + 4, 4), lab, fill='yellow')
    ds.line([(i * W, 20 + 85 * S), ((i + 1) * W, 20 + 85 * S)], fill=(60, 140, 255))
sheet.save('slam_s_rough_keys_x4.png')
print('ok')

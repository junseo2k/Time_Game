# 96px 남쪽 두 손 내려찍기 v2 (2026-11-30): 11/30 사용자 "크게 들어올렸다가 쾅", 장 수 자유.
# 웅크려 모으기 → 오른 어깨 위로 크게 호를 그리며 올림 → 최고점 버팀 → 한 장 만에 휘두름 → 접촉 후 깊게 눌러 버팀 → 되돌림. 12fps. 생성 미사용.
import os, runpy
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__))
ns = runpy.run_path(os.path.join(HERE, 'make_keys.py'), run_name='lib'); os.chdir(HERE)
pose, to_img, K = ns['pose'], ns['to_img'], ns['KEYS']
D = lambda dy, hand, head, butt=None, **opt: dict(dy=dy, hand=hand, head=head, butt=butt, opt=opt)

G, P, C = K['f3'], K['f6'], K['f8']
F = ['idle',
     G,                                                   # 두 손 모음
     D(2, (35, 50), (33, 36), (34, 62)),                  # 웅크리며 망치 살짝 내림(예비)
     D(3, (36, 51), (32, 38), (35, 63)),
     D(1, (36, 38), (22, 22), (42, 46)),                  # 오른 어깨 위로 크게 호
     D(-1, (38, 28), (21, 14), (45, 36)),
     D(-3, (43, 19), (33, 11), (50, 26), squash=11),
     P, P, P,                                             # 최고점 버팀(망치 머리 뒤)
     D(-1, (48, 34), (48, 46), (48, 28), flip=True),      # 한 장 만에 휘두름
     C,                                                   # 접촉 = f12
     dict(C, dy=6), dict(C, dy=6), dict(C, dy=6),         # 쾅: 깊게 눌러 버팀
     dict(C, dy=4), dict(C, dy=3),
     D(2, (44, 56), (42, 72), (45, 50), flip=True),       # 뽑아 올림
     D(1, (36, 47), (33, 34), (34, 60)),                  # 옆으로 세움
     G, 'idle']
CONTACT = 12
LAB = {2: 'grip', 3: 'crouch', 5: 'lift', 8: 'PEAK', 11: 'swing', 12: 'CONTACT', 18: 'pull'}

base = Image.open('../02_base_s/servant96_s_base.png').convert('RGBA')
pal = {q[:3] for q in base.get_flattened_data() if q[3]}
fr = [base.copy() if f == 'idle' else to_img(pose(f)) for f in F]
N = len(fr)
os.makedirs('04_candidate_v2/frames', exist_ok=True)
sheet = Image.new('RGBA', (96 * N, 96)); bad = []
for i, f in enumerate(fr):
    f.save(f'04_candidate_v2/frames/f{i + 1:02d}.png'); sheet.paste(f, (96 * i, 0))
    if {q[:3] for q in f.get_flattened_data() if q[3]} - pal: bad.append(f'f{i + 1} 팔레트 밖')
    if set(f.getchannel('A').get_flattened_data()) - {0, 255}: bad.append(f'f{i + 1} 반투명')
sheet.save('04_candidate_v2/boss_servant19_overhead_slam_s96.png')
print(N, '장, 검사', '통과' if not bad else bad)
S = 4; box = (14, 0, 82, 96); w, h = (box[2] - box[0]) * S, (box[3] - box[1]) * S
gif = []
for i, f in enumerate(fr):
    g = Image.new('RGBA', (w, h), (46, 48, 58, 255)); g.alpha_composite(f.crop(box).resize((w, h), Image.NEAREST))
    d = ImageDraw.Draw(g); d.line([(0, 85 * S), (w, 85 * S)], fill=(60, 140, 255))
    d.text((4, 4), f'f{i + 1} ' + LAB.get(i + 1, ''), fill='yellow'); gif.append(g.convert('RGB'))
gif[0].save('04_candidate_v2/overhead_slam_s96_12fps_x4.gif', save_all=True, append_images=gif[1:], duration=83, loop=0)
s2 = 2; w2, h2 = (box[2] - box[0]) * s2, (box[3] - box[1]) * s2
strip = Image.new("RGBA", (w2 * 11, (h2 + 14) * 2), (46, 48, 58, 255)); ds = ImageDraw.Draw(strip)
for i, f in enumerate(fr):
    x, y = w2 * (i % 11), (h2 + 14) * (i // 11)
    strip.alpha_composite(f.crop(box).resize((w2, h2), Image.NEAREST), (x, y + 14)); ds.text((x + 2, y + 1), f'f{i + 1} ' + LAB.get(i + 1, ''), fill='yellow')
strip.save('04_candidate_v2/overhead_slam_s96_frames_x2.png')

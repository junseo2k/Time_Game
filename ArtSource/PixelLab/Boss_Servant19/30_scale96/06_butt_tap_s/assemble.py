# 96px 남쪽 자루 찍기 15장 조립 (2026-11-30): 승인 핵심 포즈와 같은 pose(), 64px 15장 타이밍(12fps, 접촉 f8)을 1.5배. 생성 미사용.
import os, runpy
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__))
pose, to_img = (lambda n: (n['pose'], n['to_img']))(runpy.run_path(os.path.join(HERE, 'make_keys.py')))
os.chdir(HERE); os.makedirs('04_candidate/frames', exist_ok=True)
# (망치 올림, 몸 dy, 보조 팔 0 잡음 ~ 1 뗌). 64: up 0,0,1,2,3,4,4,0..  dy 0,0,0,0,-1,-1,-1,1,2,2,1,1,0..  aux 0,1..1,0.6,0.3,0,0
T = [(0, 0, 0), (0, 0, 1), (2, 0, 1), (3, 0, 1), (5, -2, 1), (6, -2, 1), (6, -2, 1), (0, 2, 1), (0, 3, 1), (0, 3, 1),
     (0, 2, 1), (0, 2, 0.6), (0, 0, 0.3), (0, 0, 0.1), (0, 0, 0)]
base = Image.open('../02_base_s/servant96_s_base.png').convert('RGBA')
pal = {q[:3] for q in base.get_flattened_data() if q[3]}
fr = [base.copy() if a == 0 and u == 0 and d == 0 else to_img(pose(u, d, a)) for u, d, a in T]
sheet = Image.new('RGBA', (96 * 15, 96)); bad = []
for i, f in enumerate(fr):
    f.save(f'04_candidate/frames/f{i + 1:02d}.png'); sheet.paste(f, (96 * i, 0))
    cs = {q[:3] for q in f.get_flattened_data() if q[3]}
    if cs - pal: bad.append(f'f{i + 1} 팔레트 밖')
    if set(f.getchannel('A').get_flattened_data()) - {0, 255}: bad.append(f'f{i + 1} 반투명')
    if f.getbbox()[3] - 1 != 84: bad.append(f'f{i + 1} 바닥 y{f.getbbox()[3] - 1}')
sheet.save('04_candidate/boss_servant19_shared_butt_tap_s96.png')
print('검사', '통과' if not bad else bad)
S = 4; box = (18, 6, 76, 90); w, h = (box[2] - box[0]) * S, (box[3] - box[1]) * S
gif = []
for i, f in enumerate(fr):
    g = Image.new('RGBA', (w, h), (46, 48, 58, 255)); g.alpha_composite(f.crop(box).resize((w, h), Image.NEAREST))
    d = ImageDraw.Draw(g); d.line([(0, (85 - box[1]) * S), (w, (85 - box[1]) * S)], fill=(60, 140, 255))
    d.text((4, 4), f'f{i + 1}' + (' CONTACT' if i == 7 else ''), fill='yellow'); gif.append(g.convert('RGB'))
gif[0].save('04_candidate/butt_tap_s96_12fps_x4.gif', save_all=True, append_images=gif[1:], duration=83, loop=0)
strip = Image.new('RGBA', ((box[2] - box[0]) * 3 * 15, (box[3] - box[1]) * 3), (46, 48, 58, 255))
for i, f in enumerate(fr): strip.alpha_composite(f.crop(box).resize(((box[2] - box[0]) * 3, (box[3] - box[1]) * 3), Image.NEAREST), ((box[2] - box[0]) * 3 * i, 0))
strip.save('04_candidate/butt_tap_s96_frames_x3.png')

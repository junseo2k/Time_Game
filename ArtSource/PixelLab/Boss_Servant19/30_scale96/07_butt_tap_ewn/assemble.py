# 96px 동·서·북 자루 찍기 15장 조립 (2026-11-30): 승인 핵심 포즈와 같은 pose(), 남쪽 96 타이밍(12fps, 접촉 f8). 생성 미사용.
import os, runpy
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__))
ns = runpy.run_path(os.path.join(HERE, 'make_keys.py'))
pose, to_img = ns['pose'], ns['to_img']
T = [(0, 0, 0), (0, 0, 1), (2, 0, 1), (3, 0, 1), (5, -2, 1), (6, -2, 1), (6, -2, 1), (0, 2, 1), (0, 3, 1), (0, 3, 1),
     (0, 2, 1), (0, 2, 0.6), (0, 0, 0.3), (0, 0, 0.1), (0, 0, 0)]   # 06_butt_tap_s/assemble.py의 T와 같음
os.chdir(HERE); frames = {}
for k in ('e', 'w', 'n'):
    base = Image.open(f'../04_still/servant96_{k}_still.png').convert('RGBA')
    pal = {q[:3] for q in base.get_flattened_data() if q[3]}
    fr = [base.copy() if u == 0 and d == 0 and a == 0 else to_img(pose(k, u, d, a)) for u, d, a in T]
    os.makedirs(f'04_candidate/{k}', exist_ok=True)
    sheet = Image.new('RGBA', (96 * 15, 96)); bad = []
    for i, f in enumerate(fr):
        f.save(f'04_candidate/{k}/f{i + 1:02d}.png'); sheet.paste(f, (96 * i, 0))
        cs = {q[:3] for q in f.get_flattened_data() if q[3]}
        if cs - pal: bad.append(f'f{i + 1} 팔레트 밖')
        if set(f.getchannel('A').get_flattened_data()) - {0, 255}: bad.append(f'f{i + 1} 반투명')
        if f.getbbox()[3] - 1 != 84: bad.append(f'f{i + 1} 바닥 y{f.getbbox()[3] - 1}')
    sheet.save(f'04_candidate/boss_servant19_shared_butt_tap_{k}96.png'); frames[k] = fr
    print(k, '검사', '통과' if not bad else bad)
south = [Image.open(f'../06_butt_tap_s/08_final/frames/f{i:02d}.png').convert('RGBA') for i in range(1, 16)]
S = 3; box = (14, 4, 82, 90); w, h = (box[2] - box[0]) * S, (box[3] - box[1]) * S
gif = []
for i in range(15):
    g = Image.new('RGBA', (w * 4, h), (46, 48, 58, 255)); d = ImageDraw.Draw(g)
    for j, f in enumerate([south[i]] + [frames[k][i] for k in ('e', 'w', 'n')]):
        g.alpha_composite(f.crop(box).resize((w, h), Image.NEAREST), (w * j, 0))
        d.line([(w * j, (85 - box[1]) * S), (w * (j + 1), (85 - box[1]) * S)], fill=(60, 140, 255))
    d.text((4, 4), f'f{i + 1}' + (' CONTACT' if i == 7 else ''), fill='yellow'); gif.append(g.convert('RGB'))
gif[0].save('04_candidate/butt_tap_sewn96_12fps_x3.gif', save_all=True, append_images=gif[1:], duration=83, loop=0)
s2 = 2; w2, h2 = (box[2] - box[0]) * s2, (box[3] - box[1]) * s2
strip = Image.new('RGBA', (w2 * 15, h2 * 3), (46, 48, 58, 255))
for r, k in enumerate(('e', 'w', 'n')):
    for i, f in enumerate(frames[k]): strip.alpha_composite(f.crop(box).resize((w2, h2), Image.NEAREST), (w2 * i, h2 * r))
strip.save('04_candidate/butt_tap_ewn96_frames_x2.png')

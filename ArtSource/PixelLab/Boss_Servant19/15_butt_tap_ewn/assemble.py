# 동·서·북 15장 조립 (2026-11-30): 승인 핵심 포즈와 같은 pose()로 남쪽 15장 타이밍을 채움. 생성 미사용.
import os, runpy
from PIL import Image, ImageDraw
HERE = os.path.dirname(os.path.abspath(__file__))
ns = runpy.run_path(os.path.join(HERE, 'make_keys.py'))
pose, T = ns['pose'], runpy.run_path(os.path.join(HERE, 'make_rough.py'))['T']
os.chdir(HERE); os.makedirs('04_candidate', exist_ok=True)
ref = {}
frames = {}
for k in ('east', 'west', 'north'):
    idle = Image.open(f'../21_idle_4dir/{k}/idle_{k[0]}_sheet.png').convert('RGBA').crop((0, 0, 64, 64))
    ref[k] = {q[:3] for q in idle.get_flattened_data() if q[3]}
    fr = [pose(k, t['up'], t['dy'], t['aux']) for t in T]
    fr[0] = idle.copy(); fr[-1] = idle.copy()                                  # 처음·끝 = 승인 idle 그대로
    os.makedirs(f'04_candidate/{k}', exist_ok=True)
    sheet = Image.new('RGBA', (64 * 15, 64))
    for i, f in enumerate(fr):
        f.save(f'04_candidate/{k}/f{i + 1:02d}.png'); sheet.paste(f, (64 * i, 0))
    sheet.save(f'04_candidate/boss_servant19_shared_butt_tap_{k[0]}.png'); frames[k] = fr
    # 검사: 팔레트 밖 색, 반투명, 발 바닥, 가로 이탈
    bad = []
    for i, f in enumerate(fr):
        cs = {q[:3] for q in f.get_flattened_data() if q[3]}; al = set(f.getchannel('A').get_flattened_data())
        bb = f.getbbox()
        if cs - ref[k]: bad.append(f'f{i+1} 팔레트 밖 {len(cs - ref[k])}')
        if al - {0, 255}: bad.append(f'f{i+1} 반투명')
        if bb[3] - 1 != 56 and bb[3] - 1 != 55: bad.append(f'f{i+1} 바닥 y{bb[3]-1}')
    print(k, '검사', '통과' if not bad else bad, '| 색', len(set().union(*[{q[:3] for q in f.get_flattened_data() if q[3]} for f in fr])))
south = [Image.open(f'../14_shared_butt_tap_s/08_final/frames/f{i:02d}.png').convert('RGBA') for i in range(1, 16)]
S = 4; gif = []
for i in range(15):
    g = Image.new('RGBA', (64 * S * 4, 64 * S), (46, 48, 58, 255)); d = ImageDraw.Draw(g)
    for j, f in enumerate([south[i]] + [frames[k][i] for k in ('east', 'west', 'north')]):
        g.alpha_composite(f.resize((64 * S, 64 * S), Image.NEAREST), (64 * S * j, 0))
        d.line([(64 * S * j, 57 * S), (64 * S * (j + 1), 57 * S)], fill=(60, 140, 255))
    d.text((4, 4), f'f{i + 1}' + (' CONTACT' if i == 7 else ''), fill='yellow'); gif.append(g.convert('RGB'))
gif[0].save('04_candidate/butt_tap_sewn_12fps_x4.gif', save_all=True, append_images=gif[1:], duration=83, loop=0)
strip = Image.new('RGBA', (64 * 15 * 3, 64 * 3 * 3), (46, 48, 58, 255))
for r, k in enumerate(('east', 'west', 'north')):
    for i, f in enumerate(frames[k]): strip.alpha_composite(f.resize((192, 192), Image.NEAREST), (192 * i, 192 * r))
strip.save('04_candidate/butt_tap_ewn_frames_x3.png')

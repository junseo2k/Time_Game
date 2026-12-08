# 19시 시종 자루 끝 찍기 동·서·북 밑그림 (2026-11-30). 남쪽 승인 15장 12fps 타이밍 그대로.
# 흐린 그림 = 그 방향 idle f1, 막대기 = 망치(머리 회색·자루 갈색·자루 끝 노랑), 주손 M 주황, 보조 손 X 하늘, 몸 상자 = 내려앉음.
from PIL import Image, ImageDraw
import os
os.chdir(os.path.dirname(os.path.abspath(__file__))); os.makedirs('01_rough', exist_ok=True)
HAFT, HEAD, BUTT, ARM_M, ARM_X, BODY = (150, 100, 60), (130, 130, 130), (255, 215, 0), (240, 130, 90), (120, 200, 230), (220, 220, 220)

# 남쪽 15장: up = 망치 올림, dy = 몸 내림(−는 펴짐), aux = 보조 손 상태(0 잡음, 1 뗌, 0.5 돌아오는 중)
T = [dict(up=0, dy=0, aux=0), dict(up=0, dy=0, aux=1), dict(up=1, dy=0, aux=1), dict(up=2, dy=0, aux=1), dict(up=3, dy=-1, aux=1),
     dict(up=4, dy=-1, aux=1), dict(up=4, dy=-1, aux=1), dict(up=0, dy=1, aux=1), dict(up=0, dy=2, aux=1), dict(up=0, dy=2, aux=1),
     dict(up=0, dy=1, aux=1), dict(up=0, dy=1, aux=0.6), dict(up=0, dy=0, aux=0.3), dict(up=0, dy=0, aux=0), dict(up=0, dy=0, aux=0)]
LAB = {2: 'RELEASE', 6: 'PEAK', 7: 'hold', 8: 'CONTACT', 10: 'judge', 14: 'REGRIP'}

# 방향별 idle 좌표(64px, 피벗 32,56): 망치 머리 상자, 자루 x·위·끝 y, 주손(자루 위), 보조 손(잡음·뗌), 어깨, 몸 상자
D = {
    'east':  dict(head=(38, 16, 47, 23), hx=41, ht=24, hb=55, M=(41, 27), Xg=(38, 32), Xr=(33, 41), shM=(34, 26), shX=(31, 27), body=(25, 19, 35, 50)),
    'west':  dict(head=(16, 16, 26, 20), hx=21, ht=21, hb=53, M=(21, 28), Xg=(22, 33), Xr=(30, 41), shM=(29, 27), shX=(31, 28), body=(28, 18, 38, 50)),
    'north': dict(head=(32, 11, 38, 16), hx=35, ht=17, hb=55, M=None, Xg=None, Xr=None, shM=(36, 24), shX=(28, 24), body=(25, 18, 40, 51)),
}


def frame(cfg, ghost, t):
    up, dy, aux = t['up'], t['dy'], t['aux']
    im = Image.new('RGBA', (64, 64), (0, 0, 0, 0))
    g = ghost.copy(); g.putalpha(g.getchannel('A').point(lambda a: 60 if a else 0)); im.alpha_composite(g, (0, max(dy, 0)))
    d = ImageDraw.Draw(im)
    x0, y0, x1, y1 = cfg['body']; d.rectangle([x0, y0 + dy, x1, y1 + max(dy, 0) // 2], outline=BODY + (255,))
    hx = cfg['hx']; behind = cfg['M'] is None
    a = 120 if behind else 255                                                # 북쪽: 망토 뒤 자루는 흐리게
    hx0, hy0, hx1, hy1 = cfg['head']; d.rectangle([hx0, hy0 - up, hx1, hy1 - up], fill=HEAD + (255,))
    d.line([(hx, cfg['ht'] - up), (hx, cfg['hb'] - up)], fill=HAFT + (a,), width=2)
    d.point((hx, cfg['hb'] - up), fill=BUTT + (a,)); d.point((hx + 1, cfg['hb'] - up), fill=BUTT + (a,))
    if behind:                                                                 # 손은 안 보임 → 어깨만 표시
        for s in ('shM', 'shX'):
            sx, sy = cfg[s]; d.rectangle([sx - 1, sy + dy - (1 if s == 'shM' and up else 0), sx, sy + dy], fill=(ARM_M if s == 'shM' else ARM_X) + (255,))
        return im
    mx, my = cfg['M']; M = (mx, my - up)
    X = tuple(round(g_ + (r - g_) * aux) for g_, r in zip(cfg['Xg'], cfg['Xr']))
    for sh, hand, col in ((cfg['shM'], M, ARM_M), (cfg['shX'], X, ARM_X)):
        d.line([(sh[0], sh[1] + dy), hand], fill=col + (255,), width=2); d.rectangle([hand[0] - 1, hand[1] - 1, hand[0], hand[1]], fill=col + (255,))
    return im


S = 4
rows = {}
for name, cfg in D.items():
    ghost = Image.open(f'../21_idle_4dir/{name}/idle_{name[0]}_sheet.png').convert('RGBA').crop((0, 0, 64, 64))
    fr = [frame(cfg, ghost, t) for t in T]
    sheet = Image.new('RGBA', (64 * 15, 64)); [sheet.paste(f, (64 * i, 0)) for i, f in enumerate(fr)]
    sheet.save(f'01_rough/butt_tap_{name}_rough_sheet.png'); rows[name] = (fr, cfg)
south = [Image.open(f'../14_shared_butt_tap_s/08_final/frames/f{i:02d}.png').convert('RGBA') for i in range(1, 16)]


def tile(img, n, cfg=None):
    b = Image.new('RGBA', (64, 64), (46, 48, 58, 255)); b.alpha_composite(img); b = b.resize((64 * S, 64 * S), Image.NEAREST); d = ImageDraw.Draw(b)
    d.line([(0, 57 * S), (64 * S, 57 * S)], fill=(60, 140, 255)); d.rectangle([0, 0, 64 * S - 1, 64 * S - 1], outline=(90, 90, 90))
    if cfg and n >= 8:
        cx, cy = cfg['hx'], cfg['hb']; d.ellipse([cx * S - 6, cy * S - 6, cx * S + 10, cy * S + 10], outline=(255, 40, 40), width=2)
    d.text((4, 4), f'f{n}' + (' ' + LAB[n] if n in LAB else ''), fill=(255, 255, 255))
    return b


order = [('south', south, None)] + [(n, rows[n][0], rows[n][1]) for n in ('east', 'west', 'north')]
grid = Image.new('RGBA', (64 * S * 15, 64 * S * 4), (30, 30, 36, 255))
gif = []
for i in range(15):
    g = Image.new('RGBA', (64 * S * 4, 64 * S), (30, 30, 36, 255))
    for r, (n, fr, cfg) in enumerate(order):
        t = tile(fr[i], i + 1, cfg); grid.paste(t, (64 * S * i, 64 * S * r)); g.paste(t, (64 * S * r, 0))
    gif.append(g.convert('RGB'))
grid.save('01_rough/butt_tap_ewn_rough_frames_x4.png')
gif[0].save('01_rough/butt_tap_sewn_rough_12fps_x4.gif', save_all=True, append_images=gif[1:], duration=83, loop=0)
print('ok')

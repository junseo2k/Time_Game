# 북쪽 등판 초승달 채움 0~5단계 (2026-11-30, 직접 그림, 생성 미사용). 물 흡수 1번마다 1단계, 5단계 = 꽉 참(즉사기).
# 64px 승인 방식(21_idle_4dir/north/north_moon_fill_white.png)과 같이 아래에서 위로 흰색 채움.
# 96 북쪽 정지·idle 2px 4장에서 초승달(161218) 39px, x43~50·y53~63, 장마다 위치 같음 → 겹침 PNG는 96×96 좌표 그대로.
import os
from PIL import Image, ImageDraw
os.chdir(os.path.dirname(os.path.abspath(__file__))); os.makedirs('out', exist_ok=True)
still = Image.open('../04_still/servant96_n_still.png').convert('RGBA')
MOON = [(x, y) for y in range(45, 70) for x in range(38, 58) if still.getpixel((x, y))[3] and still.getpixel((x, y))[:3] == (0x16, 0x12, 0x18)]
y0, y1 = min(y for _, y in MOON), max(y for _, y in MOON)
WHITE = (255, 255, 255, 255)
layers = []
for k in range(6):
    top = y1 + 1 - round((y1 - y0 + 1) * k / 5)
    im = Image.new('RGBA', (96, 96))
    for x, y in MOON:
        if y >= top: im.putpixel((x, y), WHITE)
    im.save(f'out/moon_fill_n_{k}.png'); layers.append(im)
sheet = Image.new('RGBA', (96 * 6, 96))
for k, im in enumerate(layers): sheet.paste(im, (96 * k, 0))
sheet.save('out/moon_fill_n_0to5_sheet.png')
idle = Image.open('../05_idle/idle_2px/servant96_idle_n_sheet.png').convert('RGBA').crop((0, 0, 96, 96))
S = 5; box = (28, 36, 66, 74); w, h = (box[2] - box[0]) * S, (box[3] - box[1]) * S
prev = Image.new('RGBA', (w * 6, h + 16), (46, 48, 58, 255)); d = ImageDraw.Draw(prev)
for k, im in enumerate(layers):
    f = idle.copy(); f.alpha_composite(im)
    prev.alpha_composite(f.crop(box).resize((w, h), Image.NEAREST), (w * k, 16)); d.text((w * k + 4, 2), f'absorb x{k}', fill='yellow')
prev.save('moon_stages_x5.png')
print(len(MOON), 'px, y', y0, y1, [sum(1 for p in MOON if p[1] >= y1 + 1 - round((y1 - y0 + 1) * k / 5)) for k in range(6)])

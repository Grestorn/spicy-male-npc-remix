"""Make the banner for the Nexus page: docs/banner-2.png (1300x372).

Each panel is a crop of one screenshot, slanted like the old banner. Nexus
shows the image in its real size and prints its own path and title over it,
from LEFT and BOTTOM on. Our text starts at the same left edge and has to end
above them, otherwise the script stops. Change the times in P to use different pictures:

    python tools/banner.py
"""
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance, ImageChops
import glob

W, H, S = 1300, 372, 2
SLANT = 62
LEFT, BOTTOM = 20, 225  # where the text of Nexus starts, measured on the page
# time in the screenshot name, centre x, top, bottom, brightness
P = [('00.18.11', 1100, 85, 790, 1.15), ('00.08.09', 1190, 0, 690, 1.2), ('00.22.53', 1610, 85, 640, 1.0),
     ('00.19.28', 1130, 20, 710, 1.35), ('23.59.55', 800, 150, 610, 1.1)]
edges = [487, 665, 848, 1030, 1212, 1300 + SLANT]

im = Image.new('RGB', (W * S, H * S), (13, 12, 18))
for i, (t, cx, top, bot, br) in enumerate(P):
    src = Image.open(glob.glob(f'docs/screenshots/*{t}*')[0]).convert('RGB')
    x0, x1 = edges[i] - SLANT, edges[i + 1]
    w = (x1 - x0) * (bot - top) / H
    panel = src.crop((int(cx - w / 2), top, int(cx + w / 2), bot)).resize(((x1 - x0) * S, H * S), Image.LANCZOS)
    panel = ImageEnhance.Brightness(panel).enhance(br)
    mask = Image.new('L', im.size, 0)
    ImageDraw.Draw(mask).polygon([(edges[i] * S, 0), (edges[i + 1] * S, 0), ((edges[i + 1] - SLANT) * S, H * S), ((edges[i] - SLANT) * S, H * S)], fill=255)
    layer = Image.new('RGB', im.size)
    layer.paste(panel, (x0 * S, 0))
    im.paste(layer, (0, 0), mask)

draw = ImageDraw.Draw(im)
for i, e in enumerate(edges[:-1]):
    draw.line([(e * S, 0), ((e - SLANT) * S, H * S)], fill=(255, 222, 20) if i == 0 else (13, 12, 18), width=(6 if i == 0 else 4) * S)

def font(size, name):
    f = ImageFont.truetype('C:/Windows/Fonts/bahnschrift.ttf', size * S)
    f.set_variation_by_name(name)
    return f

def text(y, s, f, colour, glow):
    # Letters have different gaps at their left side, so place the visible edge.
    left, _, _, bottom = f.getbbox(s, anchor='ls')
    x = LEFT - left / S
    if y + bottom / S > BOTTOM - 12:
        raise SystemExit(f'"{s}" is too low, the text of Nexus would cover it')
    if glow:
        g = Image.new('RGB', im.size)
        ImageDraw.Draw(g).text((x * S, y * S), s, font=f, fill=colour, anchor='ls')
        g = ImageChops.add(im, ImageEnhance.Brightness(g.filter(ImageFilter.GaussianBlur(9 * S))).enhance(.7))
        im.paste(g)
    ImageDraw.Draw(im).text((x * S, y * S), s, font=f, fill=colour, anchor='ls')

bold, semi = 'Bold Condensed', 'SemiBold Condensed'
text(91, 'SPICY', font(106, bold), (255, 62, 84), True)
text(143, 'MALE NPC REMIX', font(54, bold), (255, 222, 20), True)
text(177, 'Mix bodies and skins from your mods', font(25, semi), (235, 235, 240), False)
text(206, 'Clothes optional', font(25, semi), (90, 215, 225), False)
im.resize((W, H), Image.LANCZOS).save('docs/banner-2.png')

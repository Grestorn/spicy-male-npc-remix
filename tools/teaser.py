"""Make the pictures for the Nexus page (1920x1080), before and after in the style of the banner:
docs/teaser.png with two men, docs/teaser-2.png with four, seen from the front and from behind.

Both screenshots of a picture were taken from the same place, so one crop fits both. It leaves out the HUD and naked men in the
background: the main picture is shown to everyone.

    python tools/teaser.py
"""
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance, ImageChops
import glob

W, H, S = 1920, 1080, 2
SLANT = 60  # how far the line between the pictures leans
DARK, RED, YELLOW, CYAN = (13, 12, 18), (255, 62, 84), (255, 222, 20), (90, 215, 225)
# panel: height of the pictures. top, bottom, left: the crop. size, title, tagline: the lettering and where it stands.
# marker: where the HUD draws over a man, with the time in the name of the screenshot.
PICTURES = {
    'teaser': dict(before='10.58.36', after='10.57.00', panel=770, top=92, bottom=738, left=1205, size=208, title=952, tagline=1038, marker={}),
    'teaser-2': dict(before='11.15.52', after='11.16.33', panel=690, top=72, bottom=852, left=702, size=244, title=910, tagline=1016,
                     marker={'11.15.52': (1676, 180, 1706, 202), '11.16.33': (1652, 180, 1682, 202)}),
}



def without_marker(src, box):
    """Paint over the yellow arrow with the colours around it."""
    part = src.crop(box)
    mask = Image.new('L', part.size)
    mask.putdata([255 if min(r, g) - b > 25 else 0 for r, g, b in part.getdata()])
    mask = mask.filter(ImageFilter.MaxFilter(7))
    # An average of the neighbours that leaves out the arrow itself.
    blur = ImageFilter.GaussianBlur(5)
    around = Image.composite(Image.new('RGB', part.size), part, mask).filter(blur)
    weight = ImageChops.invert(mask).filter(blur)
    filled = Image.new('RGB', part.size)
    filled.putdata([tuple(min(255, c * 255 // max(w, 1)) for c in pixel) for pixel, w in zip(around.getdata(), weight.getdata())])
    result = src.copy()
    result.paste(filled, box[:2], mask.filter(ImageFilter.GaussianBlur(1)))
    return result


def make(name, P):
    im = Image.new('RGB', (W * S, H * S), DARK)
    half = W // 2 + SLANT // 2
    PANEL = P['panel']

    def panel(time, x, saturation, brightness):
        src = Image.open(glob.glob(f'docs/screenshots/*{time}*')[0]).convert('RGB')
        if time in P['marker']:
            src = without_marker(src, P['marker'][time])
        width = half * (P['bottom'] - P['top']) / PANEL
        part = src.crop((P['left'], P['top'], round(P['left'] + width), P['bottom'])).resize((half * S, PANEL * S), Image.LANCZOS)
        part = ImageEnhance.Brightness(ImageEnhance.Color(part).enhance(saturation)).enhance(brightness)
        layer = Image.new('RGB', im.size, DARK)
        layer.paste(part, (x * S, 0))
        return layer

    def font(size, style='Bold Condensed'):
        f = ImageFont.truetype('C:/Windows/Fonts/bahnschrift.ttf', size * S)
        f.set_variation_by_name(style)
        return f

    def glowing(draw_it, radius, strength):
        g = Image.new('RGB', im.size)
        draw_it(ImageDraw.Draw(g))
        im.paste(ImageChops.add(im, ImageEnhance.Brightness(g.filter(ImageFilter.GaussianBlur(radius * S))).enhance(strength)))
        draw_it(ImageDraw.Draw(im))

    im.paste(panel(P['before'], 0, .55, .95))
    mask = Image.new('L', im.size, 0)
    ImageDraw.Draw(mask).polygon([(half * S, 0), (W * S, 0), (W * S, PANEL * S), ((half - SLANT) * S, PANEL * S)], fill=255)
    im.paste(panel(P['after'], W - half, 1.12, 1.25), (0, 0), mask)

    # The pictures fade into the ground for the title.
    fade = Image.new('L', (1, H * S), 0)
    for y in range(H * S):
        fade.putpixel((0, y), max(0, min(255, round(255 * (y / S - PANEL + 110) / 110))))
    im.paste(Image.new('RGB', im.size, DARK), (0, 0), fade.resize(im.size))

    line = [(half * S, 0), ((half - SLANT) * S, PANEL * S)]
    glowing(lambda d: d.line(line, fill=YELLOW, width=9 * S), 12, .8)

    # The arrow sits on the line.
    ay = PANEL - 180
    ax = half - SLANT * ay / PANEL
    arrow = [(-62, -24), (8, -24), (8, -60), (76, 0), (8, 60), (8, 24), (-62, 24)]
    points = [((ax + x) * S, (ay + y) * S) for x, y in arrow]
    ImageDraw.Draw(im).line(points + points[:2], fill=DARK, width=22 * S, joint='curve')
    glowing(lambda d: d.polygon(points, fill=YELLOW), 12, .5)

    def tag(x, text, colour, ink, right=False):
        f = font(58)
        w = f.getlength(text) / S + 56
        x0 = x - w if right else x
        ImageDraw.Draw(im).polygon([((x0 + 16) * S, (PANEL - 106) * S), ((x0 + w) * S, (PANEL - 106) * S), ((x0 + w - 16) * S, (PANEL - 32) * S), (x0 * S, (PANEL - 32) * S)], fill=colour)
        ImageDraw.Draw(im).text(((x0 + w / 2) * S, (PANEL - 68) * S), text, font=f, fill=ink, anchor='mm')

    tag(36, 'BEFORE', (60, 60, 72), (235, 235, 240))
    tag(W - 36, 'AFTER', RED, (255, 255, 255), right=True)

    big, gap = font(P['size']), 44 * S
    words = [('SPICY', RED), ('MALE NPC REMIX', YELLOW)]
    x = (W * S - sum(big.getlength(t) for t, _ in words) - gap) / 2
    if x < 30 * S:
        raise SystemExit('the title is too wide')
    for t, colour in words:
        glowing(lambda d: d.text((x, P['title'] * S), t, font=big, fill=colour, anchor='ls'), 14, .6)
        x += big.getlength(t) + gap

    small = font(60, 'SemiBold Condensed')
    parts = [('Mix bodies and skins from your mods.  ', (235, 235, 240)), ('Clothes optional.', CYAN)]
    x = (W * S - sum(small.getlength(t) for t, _ in parts)) / 2
    for t, colour in parts:
        ImageDraw.Draw(im).text((x, P['tagline'] * S), t, font=small, fill=colour, anchor='ls')
        x += small.getlength(t)

    im.resize((W, H), Image.LANCZOS).save(f'docs/{name}.png')


for name, settings in PICTURES.items():
    make(name, settings)

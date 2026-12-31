"""Makes the images of the README, in docs/images. Needs Pillow and the Inter font.

python tools/make_readme_images.py <folder with the pictures of Shots.exe> [folder of the font]

hero.gif is an illustration. screenshot.png joins the pictures of the real windows that `build.ps1 -Test -Zoom 1.6` saves,
always with the original colors of the app."""
import os, sys
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.join(os.path.dirname(__file__), "..", "docs", "images")
FONT_DIR = sys.argv[2] if len(sys.argv) > 2 else "/usr/share/fonts/opentype/inter"
def F(w, size): return ImageFont.truetype(os.path.join(FONT_DIR, f"Inter-{w}.otf"), size)

W, H = 1200, 480
BG = (16, 16, 24); LABEL = (158, 152, 169)
WIN = (24, 26, 31); WIN_BORDER = (60, 64, 76); CARD = (38, 41, 49); CARD_HOT = (56, 60, 72)
FG = (235, 236, 240); DIM = (150, 155, 168); SCREEN = (30, 33, 42)

# The gaming mode goes up: from 1440p to the highest resolution and refresh rate, alone.
SIDE = (1920, 1080, 60)
MODES = [
    ("Work", (88, 166, 255), {"L": SIDE, "M": (2560, 1440, 60), "R": SIDE}),
    ("Gaming", (230, 110, 90), {"M": (3840, 2160, 144)}),
    ("Two screens", (120, 200, 140), {"L": SIDE, "M": (2560, 1440, 60)}),
]
SCALE = 0.068
AREA = (600, 64, 1160, 440)          # the part of "Your displays"

def layout(mode):
    """Rectangle of each monitor: the main one in the middle and the others at its sides, also the ones that are off."""
    mw, mh = (v * SCALE for v in mode[2]["M"][:2])
    w, h = (v * SCALE for v in SIDE[:2])
    cx, cy = (AREA[0] + AREA[2]) / 2, (AREA[1] + AREA[3]) / 2
    x0, x1 = cx - mw / 2, cx + mw / 2
    return {"M": [x0, cy - mh / 2, x1, cy + mh / 2], "L": [x0 - w - 14, cy - h / 2, x0 - 14, cy + h / 2], "R": [x1 + 14, cy - h / 2, x1 + 14 + w, cy + h / 2]}

def lerp(a, b, t): return a + (b - a) * t
def ease(t): return t * t * (3 - 2 * t)
def mix(c1, c2, t): return tuple(int(lerp(a, b, t)) for a, b in zip(c1, c2))

def sliders(d, x, y):
    """The icon of Settings."""
    for x0, x1, yy in [(2, 9, 5), (13.4, 16, 5), (2, 4.5, 13), (8.9, 16, 13)]: d.line([x + x0, y + yy, x + x1, y + yy], fill=FG, width=2)
    for cx, cy in [(11.2, 5), (6.7, 13)]: d.ellipse([x + cx - 2.6, y + cy - 2.6, x + cx + 2.6, y + cy + 2.6], outline=FG, width=2)

BTN_Y = [150, 216, 282]
def draw_app(d, selected, pressed, status):
    d.rounded_rectangle([40, 64, 440, 400], radius=12, fill=WIN, outline=WIN_BORDER)
    d.text((64, 88), "Pick a mode", font=F("SemiBold", 24), fill=FG)
    d.rounded_rectangle([304, 88, 374, 118], radius=6, fill=CARD)
    d.text((339, 103), "Edit", font=F("Medium", 14), fill=FG, anchor="mm")
    d.rounded_rectangle([382, 88, 416, 118], radius=6, fill=CARD)
    sliders(d, 390, 94)
    for i, (name, color, _) in enumerate(MODES):
        y = BTN_Y[i]
        hot = i == selected
        fill = CARD_HOT if (hot and pressed) else CARD
        d.rounded_rectangle([64, y, 416, y + 54], radius=6, fill=fill)
        d.rounded_rectangle([64, y, 70, y + 54], radius=3, fill=color)
        d.text((88, y + 27), name, font=F("SemiBold", 21), fill=FG, anchor="lm")
        if hot and not pressed:
            d.text((400, y + 27), "✓", font=F("SemiBold", 18), fill=color, anchor="rm")
    d.text((64, 356), status, font=F("Regular", 14), fill=DIM)

def draw_cursor(d, x, y):
    pts = [(x, y), (x, y + 22), (x + 6, y + 17), (x + 10, y + 26), (x + 14, y + 24), (x + 10, y + 15), (x + 17, y + 15)]
    d.polygon(pts, fill=(250, 250, 252), outline=(20, 20, 24))

def draw_monitor(img, rect, info, color, alpha, is_main):
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0)); d = ImageDraw.Draw(layer)
    x0, y0, x1, y1 = rect
    a = int(255 * alpha)
    if info is None:   # off
        d.rounded_rectangle([x0, y0, x1, y1], radius=8, fill=(22, 23, 31, a), outline=(70, 72, 84, a), width=2)
        d.text(((x0 + x1) / 2, (y0 + y1) / 2), "Off", font=F("Medium", 14), fill=(110, 112, 124, a), anchor="mm")
    else:
        w, h, hz = info
        d.rounded_rectangle([x0, y0, x1, y1], radius=8, fill=SCREEN + (a,), outline=color + (a,), width=3)
        big = (x1 - x0) > 180
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        d.text((cx, cy - (12 if big else 9)), f"{w} × {h}", font=F("SemiBold", 18 if big else 13), fill=FG + (a,), anchor="mm")
        d.text((cx, cy + (14 if big else 10)), f"{hz} Hz", font=F("Regular", 15 if big else 12), fill=DIM + (a,), anchor="mm")
        if is_main:
            d.text((x0 + 10, y0 + 8), "Main", font=F("SemiBold", 11), fill=color + (a,))
    img.alpha_composite(layer)

def frame(sel, pressed, t, prev, cur, cursor):
    img = Image.new("RGBA", (W, H), BG + (255,)); d = ImageDraw.Draw(img)
    d.text((40, 28), "Your modes", font=F("SemiBold", 18), fill=LABEL)
    d.text((600, 28), "Your displays", font=F("SemiBold", 18), fill=LABEL)
    draw_app(d, sel, pressed, ("✓ " + cur[0] + " applied") if t >= 1 else ("Applying " + cur[0] + "…" if cur is not prev else "✓ " + prev[0] + " applied"))
    ax, ay = 520, 232
    d.polygon([(ax - 22, ay - 12), (ax + 2, ay - 12), (ax + 2, ay - 26), (ax + 26, ay), (ax + 2, ay + 26), (ax + 2, ay + 12), (ax - 22, ay + 12)], fill=(122, 140, 255))
    pr, cr = layout(prev), layout(cur)
    e = ease(t)
    col = mix(prev[1], cur[1], e)
    for key in ["L", "R", "M"]:
        a, b = prev[2].get(key), cur[2].get(key)
        rect = [lerp(p, q, e) for p, q in zip(pr[key], cr[key])]
        if a and b: draw_monitor(img, rect, b if t > 0.5 else a, col, 1, key == "M")
        elif a or b:                         # it turns off, or on
            on = e if b else 1 - e
            draw_monitor(img, rect, None, col, 1 - on, False)
            draw_monitor(img, rect, a or b, col, on, False)
        else: draw_monitor(img, rect, None, col, 1, False)
    if cursor: draw_cursor(d, *cursor)
    return img.convert("RGB")

frames = []
order = [0, 1, 2]
prev = MODES[2]
cur_pos = (300, BTN_Y[2] + 30)
for i in order:
    mode = MODES[i]
    target = (300, BTN_Y[i] + 24)
    for f in range(7):     # the cursor goes to the button
        tt = ease((f + 1) / 7)
        pos = (lerp(cur_pos[0], target[0], tt), lerp(cur_pos[1], target[1], tt))
        frames.append(frame((i - 1) % 3, False, 0, prev, prev, pos))
    for f in range(2):     # click
        frames.append(frame(i, True, 0, prev, prev, target))
    for f in range(9):     # change
        frames.append(frame(i, False, (f + 1) / 9, prev, mode, target))
    for f in range(20):    # rest
        frames.append(frame(i, False, 1, mode, mode, target))
    prev, cur_pos = mode, target

os.makedirs(OUT, exist_ok=True)
pal = [fr.quantize(colors=128, method=Image.Quantize.MEDIANCUT) for fr in frames]
pal[0].save(os.path.join(OUT, "hero.gif"), save_all=True, append_images=pal[1:], duration=80, loop=0)
print(len(frames), "frames")

# ---------- screenshot.png: the real windows, on a plain background ----------
main, editor = (Image.open(os.path.join(sys.argv[1], n + "-en.png")).convert("RGB") for n in ("main", "editor"))
K, GAP, BAR = 1.6, 48, 52
img = Image.new("RGB", (main.width + editor.width + GAP * 3, editor.height + BAR + GAP * 2), BG)
d = ImageDraw.Draw(img)
img.paste(main, (GAP, GAP))
x = GAP * 2 + main.width                     # the title bar of Windows, which the picture does not have
d.rectangle([x - 1, GAP - 1, x + editor.width, GAP + BAR + editor.height], fill=(32, 32, 32), outline=(70, 70, 70))
d.text((x + 18, GAP + BAR / 2), "Edit modes", font=F("Regular", 19), fill=(230, 230, 230), anchor="lm")
cx, cy = x + editor.width - 28, GAP + BAR / 2
for s in (1, -1): d.line([cx - 7, cy - 7 * s, cx + 7, cy + 7 * s], fill=(230, 230, 230), width=2)
img.paste(editor, (x, GAP + BAR))
img.save(os.path.join(OUT, "screenshot.png"), optimize=True)

"""Genera docs/images/hero.gif para el README (ilustración, no captura).
Uso: python tools/make_readme_images.py  (necesita Pillow y la fuente Inter)."""
import os, sys
from PIL import Image, ImageDraw, ImageFont

OUT = os.path.join(os.path.dirname(__file__), "..", "docs", "images")
FONT_DIR = sys.argv[1] if len(sys.argv) > 1 else "/usr/share/fonts/opentype/inter"
def F(w, size): return ImageFont.truetype(os.path.join(FONT_DIR, f"Inter-{w}.otf"), size)

W, H = 1200, 480
BG = (16, 16, 24); LABEL = (158, 152, 169)
WIN = (24, 26, 31); WIN_BORDER = (60, 64, 76); CARD = (38, 41, 49); CARD_HOT = (56, 60, 72)
FG = (235, 236, 240); DIM = (150, 155, 168); SCREEN = (30, 33, 42)

MODES = [
    ("Desk", (88, 166, 255), {"L": (1920, 1080, 60), "M": (3840, 2160, 144), "R": (1920, 1080, 60)}),
    ("Gaming", (230, 110, 90), {"M": (1920, 1080, 144)}),
    ("Two screens", (120, 200, 140), {"L": (1920, 1080, 60), "M": (3840, 2160, 144)}),
]
SCALE = 0.065
AREA = (600, 64, 1160, 440)          # zona de "Your displays"

def layout(mode):
    """Rectángulos en pantalla de cada monitor activo: el principal en el centro y el resto a sus lados, centrados."""
    mons = mode[2]
    mw, mh = mons["M"][0] * SCALE, mons["M"][1] * SCALE
    rects = {"M": [0, 0, mw, mh]}
    if "L" in mons:
        w, h = mons["L"][0] * SCALE, mons["L"][1] * SCALE
        rects["L"] = [-w - 14, (mh - h) / 2, -14, (mh + h) / 2]
    if "R" in mons:
        w, h = mons["R"][0] * SCALE, mons["R"][1] * SCALE
        rects["R"] = [mw + 14, (mh - h) / 2, mw + 14 + w, (mh + h) / 2]
    # El principal queda siempre centrado, así los apagados no se solapan con nada.
    cx = (AREA[0] + AREA[2]) / 2 - mw / 2; cy = (AREA[1] + AREA[3]) / 2 + 10 - mh / 2
    return {k: [r[0] + cx, r[1] + cy, r[2] + cx, r[3] + cy] for k, r in rects.items()}

def lerp(a, b, t): return a + (b - a) * t
def ease(t): return t * t * (3 - 2 * t)
def mix(c1, c2, t): return tuple(int(lerp(a, b, t)) for a, b in zip(c1, c2))

BTN_Y = [150, 216, 282]
def draw_app(d, selected, pressed, status):
    d.rounded_rectangle([40, 64, 440, 400], radius=12, fill=WIN, outline=WIN_BORDER)
    d.text((64, 88), "Pick a mode", font=F("SemiBold", 24), fill=FG)
    d.rounded_rectangle([336, 88, 416, 118], radius=6, fill=CARD)
    d.text((376, 103), "Edit", font=F("Medium", 14), fill=FG, anchor="mm")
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
    if info is None:   # apagado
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
    for key in ["L", "R", "M"]:
        a_on, b_on = key in prev[2], key in cur[2]
        ra = pr.get(key) or LAST.get(key); rb = cr.get(key) or ra
        if ra is None: continue
        rect = [lerp(p, q, ease(t)) for p, q in zip(ra, rb)]
        if b_on:
            LAST[key] = rb
            col = mix(prev[1], cur[1], ease(t))
            if not a_on:   # se enciende
                draw_monitor(img, rect, None, col, 1 - ease(t), False)
                draw_monitor(img, rect, cur[2][key], col, ease(t), key == "M")
            else:
                info = cur[2][key] if t > 0.5 else prev[2][key]
                draw_monitor(img, rect, info, col, 1, key == "M")
        else:
            rect = ra
            if a_on:       # se apaga
                draw_monitor(img, rect, None, prev[1], ease(t), False)
                draw_monitor(img, rect, prev[2][key], prev[1], 1 - ease(t), key == "M")
            else:
                draw_monitor(img, rect, None, prev[1], 1, False)
    if cursor: draw_cursor(d, *cursor)
    return img.convert("RGB")

LAST = {}
frames = []
order = [0, 1, 2]
prev = MODES[2]
cur_pos = (300, BTN_Y[2] + 30)
for i in order:
    mode = MODES[i]
    target = (300, BTN_Y[i] + 24)
    for f in range(7):     # el cursor va al botón
        tt = ease((f + 1) / 7)
        pos = (lerp(cur_pos[0], target[0], tt), lerp(cur_pos[1], target[1], tt))
        frames.append(frame((i - 1) % 3, False, 0, prev, prev, pos))
    for f in range(2):     # clic
        frames.append(frame(i, True, 0, prev, prev, target))
    for f in range(9):     # transición
        frames.append(frame(i, False, (f + 1) / 9, prev, mode, target))
    for f in range(16):    # reposo
        frames.append(frame(i, False, 1, mode, mode, target))
    prev, cur_pos = mode, target

os.makedirs(OUT, exist_ok=True)
pal = [fr.quantize(colors=128, method=Image.Quantize.MEDIANCUT) for fr in frames]
pal[0].save(os.path.join(OUT, "hero.gif"), save_all=True, append_images=pal[1:], duration=80, loop=0)
frames[len(frames) // 3 - 6].save("/tmp/hero_mid.png")
frames[-1].save("/tmp/hero_end.png")
print(len(frames), "frames")


# ───────── docs/images/screenshot.png: la ventana principal y el editor, dibujados igual que en la app ─────────
def screenshot():
    K = 1.25                                    # escala, como una pantalla al 125 %
    def s(v): return int(round(v * K))
    def font(w, pt): return F(w, s(pt * 96 / 72))   # pt de WinForms → px
    SYM = ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", s(13))
    BLUE = (48, 92, 150); INPUT = (46, 50, 59)
    img = Image.new("RGB", (s(1250), s(560)), BG); d = ImageDraw.Draw(img)

    # Ventana principal (MainForm): 420 px de ancho
    ox, oy = s(30), s(40)
    def R(x0, y0, x1, y1, **kw): d.rectangle([ox + s(x0), oy + s(y0), ox + s(x1), oy + s(y1)], **kw)
    def T(x, y, text, f, fill, anchor="la"): d.text((ox + s(x), oy + s(y)), text, font=f, fill=fill, anchor=anchor)
    modes = [("Normal", (88, 166, 255)), ("Doble", (120, 200, 140)), ("Juegos", (230, 110, 90))]
    status = ["Ahora mismo:", "Monitor 3840×2160 (DEL41A3): 3840×2160 · 144 Hz · principal",
              "Monitor 1920×1080 (AOC2402): 1920×1080 · 60 Hz"]
    hgt = 66 + 64 * len(modes) + 6 + 17 * len(status) + 16
    R(0, 0, 420, hgt, fill=WIN, outline=WIN_BORDER)
    T(20, 16, "Elige un modo", font("SemiBold", 15), FG)
    R(214, 20, 304, 50, fill=CARD)
    d.text((ox + s(232), oy + s(35)), "⚙", font=SYM, fill=FG, anchor="lm")
    T(250, 35, "Editar", font("Regular", 9.5), FG, "lm")
    T(329, 35, "—", font("Regular", 10), FG, "mm"); T(383, 35, "✕", SYM, FG, "mm")
    y = 66
    for name, col in modes:
        R(20, y, 400, y + 54, fill=CARD); R(20, y, 25, y + 54, fill=col)
        T(38, y + 27, name, font("SemiBold", 13), FG, "lm")
        y += 64
    y += 6
    for line in status:
        T(20, y, line, font("Regular", 8.5), DIM); y += 17

    # Editor (EditorForm): 760 × 480, con el borde normal de Windows 11
    ex, ey = s(470), s(48)
    def R2(x0, y0, x1, y1, **kw): d.rectangle([ex + s(x0), ey + s(y0), ex + s(x1), ey + s(y1)], **kw)
    def T2(x, y, text, f, fill, anchor="la"): d.text((ex + s(x), ey + s(y)), text, font=f, fill=fill, anchor=anchor)
    R2(-1, -33, 761, 481, fill=(32, 32, 32), outline=(70, 70, 70))
    T2(12, -17, "Editar modos", font("Regular", 9), (230, 230, 230), "lm"); T2(740, -17, "✕", SYM, (230, 230, 230), "mm")
    R2(0, 0, 760, 480, fill=WIN)
    R2(16, 16, 216, 316, fill=CARD)
    for i, (name, col) in enumerate(modes):
        if i == 1: R2(16, 16 + i * 26, 216, 16 + (i + 1) * 26, fill=(0, 120, 215))
        T2(22, 29 + i * 26, name, font("Regular", 11), FG, "lm")
    for (label, x, yy, w) in [("+ Añadir", 16, 324, 98), ("Borrar", 118, 324, 98), ("▲ Subir", 16, 358, 98),
                              ("▼ Bajar", 118, 358, 98), ("Copiar lo que tengo ahora", 16, 392, 200)]:
        R2(x, yy, x + w, yy + 30, fill=CARD); T2(x + w / 2, yy + 15, label, font("Regular", 9), FG, "mm")
    px = 236
    T2(px, 20, "Nombre", font("Regular", 9.5), DIM, "lm")
    R2(px + 70, 6, px + 320, 34, fill=INPUT, outline=(90, 94, 106)); T2(px + 78, 20, "Doble", font("Regular", 10.5), FG, "lm")
    R2(px + 336, 6, px + 436, 36, fill=CARD); T2(px + 386, 21, "■  Color", font("Regular", 9.5), (120, 200, 140), "mm")
    for h, hx in zip(["Monitor", "Posición", "Resolución", "Hz"], [0, 180, 290, 408]):
        T2(px + hx, 64, h, font("Regular", 8.5), DIM)
    rows = [("Monitor 3840×2160", "(DEL41A3)", "Principal", "3840×2160", "144", FG),
            ("Monitor 1920×1080", "(AOC2402)", "Izquierda", "1920×1080", "60", FG),
            ("Monitor 1920×1080", "(BNQ7F31) (apagado)", "Apagado", "1920×1080", "60", DIM)]
    yy = 86
    for name, sub, pos, res, hz, col in rows:
        T2(px, yy + 12, name, font("Regular", 9), col, "lm")
        T2(px, yy + 28, sub, font("Regular", 9), col, "lm")
        off = pos == "Apagado"
        for cx, cw, val, enabled in [(180, 104, pos, True), (290, 112, res, not off), (408, 70, hz, not off)]:
            R2(px + cx, yy + 8, px + cx + cw, yy + 32, fill=INPUT if enabled else (36, 39, 46), outline=(70, 74, 86))
            T2(px + cx + 6, yy + 20, val, font("Regular", 9.5), FG if enabled else (110, 114, 126), "lm")
            T2(px + cx + cw - 10, yy + 20, "▾", SYM, DIM, "mm")
        yy += 46
    T2(px, 316, "Los monitores que no sean el principal se colocan centrados en el lado que elijas.", font("Regular", 8.5), DIM)
    T2(px, 333, "Si un modo usa un monitor desactivado, la app lo vuelve a activar.", font("Regular", 8.5), DIM)
    R2(16, 446, 30, 460, outline=(150, 155, 168), fill=(0, 120, 215)); T2(23, 453, "✓", font("SemiBold", 8), FG, "mm")
    T2(36, 453, "Pedir confirmación al cambiar de modo", font("Regular", 9), DIM, "lm")
    R2(516, 434, 626, 464, fill=CARD); T2(571, 449, "Cancelar", font("Regular", 9.5), FG, "mm")
    R2(634, 434, 744, 464, fill=BLUE); T2(689, 449, "Guardar", font("Regular", 9.5), FG, "mm")
    img.save(os.path.join(OUT, "screenshot.png"))

screenshot()

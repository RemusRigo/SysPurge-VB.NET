import sys, math
from PIL import Image, ImageDraw, ImageFilter, ImageChops

S = 1024
out = sys.argv[1]
CLEAR = (0, 0, 0, 0)
ACCENT = (139, 92, 246, 255)
ACCENT_DEEP = (118, 60, 232, 255)
SUCCESS = (52, 199, 112, 255)
CHIP = (44, 44, 44, 255)
CHIP_EDGE = (64, 64, 64, 255)

def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))

img = Image.new("RGBA", (S, S), CLEAR)

# background: dark rounded square, vertical gradient + faint grid
bg = Image.new("RGBA", (S, S))
bd = ImageDraw.Draw(bg)
for y in range(S):
    bd.line([(0, y), (S, y)], fill=lerp((36, 36, 36, 255), (21, 21, 21, 255), y / S))
grid = Image.new("RGBA", (S, S), CLEAR)
gd = ImageDraw.Draw(grid)
for g in range(40, S, 64):
    gd.line([(g, 0), (g, S)], fill=(255, 255, 255, 14), width=2)
    gd.line([(0, g), (S, g)], fill=(255, 255, 255, 14), width=2)
bg.alpha_composite(grid)
mask = Image.new("L", (S, S), 0)
ImageDraw.Draw(mask).rounded_rectangle([40, 40, S - 40, S - 40], radius=200, fill=255)
img.paste(bg, (0, 0), mask)
# thin border
ImageDraw.Draw(img).rounded_rectangle([42, 42, S - 42, S - 42], radius=198, outline=(64, 64, 64, 255), width=6)

cx = cy = S // 2

# scan ring: arc whose colour fades from deep accent to accent, with glow
ring = Image.new("RGBA", (S, S), CLEAR)
rd = ImageDraw.Draw(ring)
R, W = 380, 46
start, span = -60, 290
steps = 120
for i in range(steps):
    t = i / steps
    a0 = start + span * t
    col = lerp((70, 40, 150, 255), ACCENT, t)
    rd.arc([cx - R, cy - R, cx + R, cy + R], a0, a0 + span / steps + 0.8, fill=col, width=W)
# rounded head of the arc
ang = math.radians(start + span)
hx, hy = cx + (R - W / 2) * math.cos(ang), cy + (R - W / 2) * math.sin(ang)
rd.ellipse([hx - W / 2, hy - W / 2, hx + W / 2, hy + W / 2], fill=ACCENT)
ang = math.radians(start)
tx, ty = cx + (R - W / 2) * math.cos(ang), cy + (R - W / 2) * math.sin(ang)
rd.ellipse([tx - W / 2, ty - W / 2, tx + W / 2, ty + W / 2], fill=(70, 40, 150, 255))
glow = ring.filter(ImageFilter.GaussianBlur(28))
img.alpha_composite(glow)
img.alpha_composite(ring)

# chip
chip = Image.new("RGBA", (S, S), CLEAR)
cd = ImageDraw.Draw(chip)
half = 190
pin_len, pin_w, npins = 60, 30, 4
pitch = (2 * half - 80) / (npins - 1)
for k in range(npins):
    o = -half + 40 + k * pitch
    # top/bottom pins
    cd.rounded_rectangle([cx + o - pin_w / 2, cy - half - pin_len, cx + o + pin_w / 2, cy - half + 10], radius=8, fill=ACCENT_DEEP)
    cd.rounded_rectangle([cx + o - pin_w / 2, cy + half - 10, cx + o + pin_w / 2, cy + half + pin_len], radius=8, fill=ACCENT_DEEP)
    # left/right pins
    cd.rounded_rectangle([cx - half - pin_len, cy + o - pin_w / 2, cx - half + 10, cy + o + pin_w / 2], radius=8, fill=ACCENT_DEEP)
    cd.rounded_rectangle([cx + half - 10, cy + o - pin_w / 2, cx + half + pin_len, cy + o + pin_w / 2], radius=8, fill=ACCENT_DEEP)
cd.rounded_rectangle([cx - half, cy - half, cx + half, cy + half], radius=44, fill=CHIP, outline=ACCENT, width=14)
# inner die
cd.rounded_rectangle([cx - half + 50, cy - half + 50, cx + half - 50, cy + half - 50], radius=24, fill=(30, 30, 30, 255), outline=CHIP_EDGE, width=6)
# corner dot (pin-1 marker)
cd.ellipse([cx - half + 22, cy - half + 22, cx - half + 46, cy - half + 46], fill=(118, 118, 118, 255))

shadow = Image.new("RGBA", (S, S), (0, 0, 0, 255))
shadow.putalpha(chip.split()[3].point(lambda v: int(v * 0.6)))
img.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(18)), (0, 14))
img.alpha_composite(chip)

# green check inside the die, with glow
chk = Image.new("RGBA", (S, S), CLEAR)
kd = ImageDraw.Draw(chk)
pts = [(cx - 78, cy + 4), (cx - 22, cy + 62), (cx + 86, cy - 60)]
kd.line(pts, fill=SUCCESS, width=44, joint="curve")
for p in (pts[0], pts[2]):
    kd.ellipse([p[0] - 22, p[1] - 22, p[0] + 22, p[1] + 22], fill=SUCCESS)
img.alpha_composite(chk.filter(ImageFilter.GaussianBlur(16)))
img.alpha_composite(chk)

img.save(out.replace(".ico", "_preview.png"))
sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
img.resize((256, 256), Image.LANCZOS).save(
    out, format="ICO", sizes=[(s, s) for s in sizes],
    append_images=[img.resize((s, s), Image.LANCZOS) for s in sizes])

prev = Image.new("RGBA", (400, 140), (240, 240, 240, 255))
x = 10
for s in (16, 24, 32, 48, 64, 128):
    prev.alpha_composite(img.resize((s, s), Image.LANCZOS), (x, 5))
    x += s + 12
prev.save(out.replace(".ico", "_sizes.png"))

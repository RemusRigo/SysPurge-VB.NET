import sys, math
from PIL import Image, ImageDraw, ImageFilter

S = 1024
out = sys.argv[1]
CLEAR = (0, 0, 0, 0)
ACCENT = (139, 92, 246, 255)
WARNING = (240, 170, 60, 255)

def lerp(a, b, t):
    t = max(0.0, min(1.0, t))
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))

def bez(p0, p1, p2, p3, n=40):
    pts = []
    for i in range(n + 1):
        t = i / n
        u = 1 - t
        pts.append((u**3 * p0[0] + 3 * u * u * t * p1[0] + 3 * u * t * t * p2[0] + t**3 * p3[0],
                    u**3 * p0[1] + 3 * u * u * t * p1[1] + 3 * u * t * t * p2[1] + t**3 * p3[1]))
    return pts

def path(segs):
    pts = []
    for s in segs:
        pts += bez(*s)
    return pts

def vgrad(stops, y0, y1):
    """Vertical gradient image with colour stops [(t, col), ...] between y0 (t=0) and y1 (t=1)."""
    g = Image.new("RGBA", (S, S))
    d = ImageDraw.Draw(g)
    for y in range(S):
        t = (y - y0) / (y1 - y0)
        t = max(0.0, min(1.0, t))
        for (ta, ca), (tb, cb) in zip(stops, stops[1:]):
            if ta <= t <= tb:
                d.line([(0, y), (S, y)], fill=lerp(ca, cb, (t - ta) / (tb - ta)))
                break
    return g

def fill_shape(pts, tex):
    m = Image.new("L", (S, S), 0)
    ImageDraw.Draw(m).polygon(pts, fill=255)
    layer = Image.new("RGBA", (S, S), CLEAR)
    layer.paste(tex, (0, 0), m)
    return layer

img = Image.new("RGBA", (S, S), CLEAR)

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
ImageDraw.Draw(img).rounded_rectangle([42, 42, S - 42, S - 42], radius=198, outline=(64, 64, 64, 255), width=6)

cx = cy = S // 2

ring = Image.new("RGBA", (S, S), CLEAR)
rd = ImageDraw.Draw(ring)
R, W = 380, 46
start, span = -60, 290
DEEP = (70, 40, 150, 255)
steps = 120
for i in range(steps):
    t = i / steps
    a0 = start + span * t
    rd.arc([cx - R, cy - R, cx + R, cy + R], a0, a0 + span / steps + 0.8, fill=lerp(DEEP, ACCENT, t), width=W)
for a, col in ((start + span, ACCENT), (start, DEEP)):
    ang = math.radians(a)
    hx, hy = cx + (R - W / 2) * math.cos(ang), cy + (R - W / 2) * math.sin(ang)
    rd.ellipse([hx - W / 2, hy - W / 2, hx + W / 2, hy + W / 2], fill=col)
img.alpha_composite(ring.filter(ImageFilter.GaussianBlur(28)))
img.alpha_composite(ring)

# outer flame: base centred at (cx, 790), tip at (cx+40, 200), with a side lick on the left
outer = path([
    ((cx, 790), (cx - 170, 790), (cx - 250, 680), (cx - 240, 560)),      # bottom-left round
    ((cx - 240, 560), (cx - 230, 450), (cx - 170, 400), (cx - 150, 330)), # up left side
    ((cx - 150, 330), (cx - 100, 390), (cx - 90, 440), (cx - 80, 470)),   # notch
    ((cx - 80, 470), (cx - 60, 360), (cx - 20, 270), (cx + 40, 200)),     # to tip
    ((cx + 40, 200), (cx + 60, 300), (cx + 150, 360), (cx + 200, 460)),   # down right
    ((cx + 200, 460), (cx + 260, 580), (cx + 250, 700), (cx + 170, 760)), # right belly
    ((cx + 170, 760), (cx + 120, 785), (cx + 60, 790), (cx, 790)),        # bottom
])
outer_tex = vgrad([(0.0, (255, 120, 90, 255)), (0.45, (236, 72, 153, 255)), (1.0, (118, 60, 232, 255))], 200, 790)
outer_tex = vgrad([(0.0, (250, 110, 70, 255)), (0.4, (225, 70, 150, 255)), (1.0, (118, 60, 232, 255))], 200, 790)

# inner flame
inner = path([
    ((cx, 760), (cx - 100, 760), (cx - 140, 690), (cx - 130, 620)),
    ((cx - 130, 620), (cx - 120, 540), (cx - 50, 490), (cx - 20, 400)),
    ((cx - 20, 400), (cx + 30, 470), (cx + 130, 540), (cx + 130, 640)),
    ((cx + 130, 640), (cx + 130, 720), (cx + 80, 760), (cx, 760)),
])
inner_tex = vgrad([(0.0, (255, 214, 110, 255)), (0.6, WARNING), (1.0, (245, 120, 60, 255))], 400, 760)

# core highlight
core = path([
    ((cx, 740), (cx - 55, 740), (cx - 70, 700), (cx - 60, 660)),
    ((cx - 60, 660), (cx - 50, 610), (cx - 10, 590), (cx, 550)),
    ((cx, 550), (cx + 20, 600), (cx + 65, 630), (cx + 62, 680)),
    ((cx + 62, 680), (cx + 60, 720), (cx + 35, 740), (cx, 740)),
])
core_tex = vgrad([(0.0, (255, 250, 225, 255)), (1.0, (255, 225, 150, 255))], 550, 740)

flame = fill_shape(outer, outer_tex)
flame.alpha_composite(fill_shape(inner, inner_tex))
flame.alpha_composite(fill_shape(core, core_tex))

# glow behind flame
glow = Image.new("RGBA", (S, S), (240, 110, 120, 255))
glow.putalpha(flame.split()[3].point(lambda v: int(v * 0.55)))
img.alpha_composite(glow.filter(ImageFilter.GaussianBlur(45)))
img.alpha_composite(flame)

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

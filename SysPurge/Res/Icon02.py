import sys, math
from PIL import Image, ImageDraw, ImageFilter

S = 1024
out = sys.argv[1]
CLEAR = (0, 0, 0, 0)

def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))

img = Image.new("RGBA", (S, S), CLEAR)

# background: rounded square, diagonal teal -> deep blue
grad = Image.new("RGBA", (S, S))
px = grad.load()
c1, c2 = (20, 200, 190, 255), (20, 70, 160, 255)
for y in range(S):
    for x in range(0, S, 4):
        col = lerp(c1, c2, (x + y) / (2 * S))
        for k in range(4):
            px[x + k, y] = col
mask = Image.new("L", (S, S), 0)
ImageDraw.Draw(mask).rounded_rectangle([40, 40, S - 40, S - 40], radius=210, fill=255)
img.paste(grad, (0, 0), mask)

# bin drawn on its own layer
fg = Image.new("RGBA", (S, S), CLEAR)
d = ImageDraw.Draw(fg)
WHITE = (255, 255, 255, 255)
SLOT = (40, 120, 170, 255)
# body (tapered)
d.polygon([(300, 420), (724, 420), (680, 860), (344, 860)], fill=WHITE)
d.rounded_rectangle([344, 820, 680, 880], radius=40, fill=WHITE)
# ribs
for x0, x1 in ((415, 425), (512, 512), (609, 599)):
    d.line([(x0, 480), (x1, 800)], fill=SLOT, width=34)

# lid, tilted open
lid = Image.new("RGBA", (S, S), CLEAR)
ld = ImageDraw.Draw(lid)
ld.rounded_rectangle([270, 340, 754, 400], radius=30, fill=WHITE)
ld.rounded_rectangle([450, 290, 574, 350], radius=24, fill=WHITE)
lid = lid.rotate(18, resample=Image.BICUBIC, center=(290, 400), translate=(-10, -30))
fg.alpha_composite(lid)

# shadow
a = fg.split()[3].point(lambda v: int(v * 0.4))
shadow = Image.new("RGBA", (S, S), (5, 30, 60, 255))
shadow.putalpha(a)
shadow = shadow.filter(ImageFilter.GaussianBlur(20))
img.alpha_composite(shadow, (12, 22))
img.alpha_composite(fg)

def sparkle(d, x, y, r, col):
    w = r * 0.28
    pts = []
    for k in range(8):
        ang = k * math.pi / 4 - math.pi / 2
        rad = r if k % 2 == 0 else w
        pts.append((x + rad * math.cos(ang), y + rad * math.sin(ang)))
    d.polygon(pts, fill=col)

sd = ImageDraw.Draw(img)
sparkle(sd, 840, 300, 105, WHITE)
sparkle(sd, 620, 120, 50, (255, 215, 90, 255))
sparkle(sd, 880, 130, 45, WHITE)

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

import sys, math
from PIL import Image, ImageDraw, ImageFilter

S = 1024  # supersampled canvas
out = sys.argv[1]

def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))

img = Image.new("RGBA", (S, S), (0, 0, 0, 0))

# --- background: rounded square with diagonal blue gradient ---
grad = Image.new("RGBA", (S, S))
top, bot = (64, 170, 255, 255), (16, 60, 170, 255)
gd = ImageDraw.Draw(grad)
for y in range(S):
    gd.line([(0, y), (S, y)], fill=lerp(top, bot, y / S))
mask = Image.new("L", (S, S), 0)
m = 40
ImageDraw.Draw(mask).rounded_rectangle([m, m, S - m, S - m], radius=210, fill=255)
img.paste(grad, (0, 0), mask)

# subtle top gloss
gloss = Image.new("RGBA", (S, S), (0, 0, 0, 0))
ImageDraw.Draw(gloss).ellipse([-200, -620, S + 200, 430], fill=(255, 255, 255, 38))
gmask = Image.new("L", (S, S), 0)
gmask.paste(mask)
img = Image.alpha_composite(img, Image.composite(gloss, Image.new("RGBA", (S, S), (0, 0, 0, 0)), gmask))

# --- broom (drawn upright, then rotated) ---
broom = Image.new("RGBA", (S, S), (0, 0, 0, 0))
bd = ImageDraw.Draw(broom)
cx = S // 2
# handle
bd.rounded_rectangle([cx - 30, 110, cx + 30, 560], radius=30, fill=(255, 255, 255, 255))
# binding band
bd.rounded_rectangle([cx - 95, 540, cx + 95, 610], radius=22, fill=(255, 196, 60, 255))
# bristles: trapezoid fanning out
bristle_top, bristle_bot = 610, 900
bd.polygon([(cx - 95, bristle_top), (cx + 95, bristle_top),
            (cx + 200, bristle_bot), (cx - 200, bristle_bot)], fill=(255, 255, 255, 255))
# bristle grooves
for i in range(-3, 4):
    x0 = cx + i * 26
    x1 = cx + i * 55
    bd.line([(x0, bristle_top + 20), (x1, bristle_bot - 10)], fill=(150, 200, 255, 255), width=10)
broom = broom.rotate(-35, resample=Image.BICUBIC, center=(cx, 520), translate=(70, 10))

# drop shadow for broom
shadow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
shadow.putalpha(broom.split()[3].point(lambda a: a * 0.35))
shadow = Image.composite(Image.new("RGBA", (S, S), (5, 20, 70, 255)), Image.new("RGBA", (S, S), (0, 0, 0, 0)), shadow.split()[3])
shadow = shadow.filter(ImageFilter.GaussianBlur(18))
img.alpha_composite(shadow, (14, 20))
img.alpha_composite(broom)

# --- sparkles ---
def sparkle(d, x, y, r, col=(255, 255, 255, 255)):
    w = r * 0.28
    pts = []
    for k in range(8):
        ang = k * math.pi / 4 - math.pi / 2
        rad = r if k % 2 == 0 else w
        pts.append((x + rad * math.cos(ang), y + rad * math.sin(ang)))
    d.polygon(pts, fill=col)

sd = ImageDraw.Draw(img)
sparkle(sd, 260, 300, 125)
sparkle(sd, 380, 160, 60)
sparkle(sd, 800, 760, 60, (255, 220, 120, 255))

img.save(out.replace(".ico", "_preview.png"))
sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
base = img.resize((256, 256), Image.LANCZOS)
base.save(out, format="ICO", sizes=[(s, s) for s in sizes],
          append_images=[img.resize((s, s), Image.LANCZOS) for s in sizes])

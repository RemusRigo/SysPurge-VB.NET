import sys, math
from PIL import Image, ImageDraw, ImageFilter

S = 1024
out = sys.argv[1]
CLEAR = (0, 0, 0, 0)
ACCENT = (139, 92, 246, 255)
SIL = (22, 18, 34, 255)  # silhouette: near-black with a hint of purple

def lerp(a, b, t):
    t = max(0.0, min(1.0, t))
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))

def bez(p0, p1, p2, p3, n=30):
    pts = []
    for i in range(n + 1):
        t = i / n; u = 1 - t
        pts.append((u**3*p0[0] + 3*u*u*t*p1[0] + 3*u*t*t*p2[0] + t**3*p3[0],
                    u**3*p0[1] + 3*u*u*t*p1[1] + 3*u*t*t*p2[1] + t**3*p3[1]))
    return pts

def path(segs):
    pts = []
    for s in segs:
        pts += bez(*s)
    return pts

img = Image.new("RGBA", (S, S), CLEAR)

# background
bg = Image.new("RGBA", (S, S))
bd = ImageDraw.Draw(bg)
for y in range(S):
    bd.line([(0, y), (S, y)], fill=lerp((36, 32, 48, 255), (21, 21, 21, 255), y / S))
grid = Image.new("RGBA", (S, S), CLEAR)
gd = ImageDraw.Draw(grid)
for g in range(40, S, 64):
    gd.line([(g, 0), (g, S)], fill=(255, 255, 255, 12), width=2)
    gd.line([(0, g), (S, g)], fill=(255, 255, 255, 12), width=2)
bg.alpha_composite(grid)
mask = Image.new("L", (S, S), 0)
ImageDraw.Draw(mask).rounded_rectangle([40, 40, S - 40, S - 40], radius=200, fill=255)
img.paste(bg, (0, 0), mask)

# moon with glow
mx, my, mr = 560, 470, 300
moon = Image.new("RGBA", (S, S), CLEAR)
mtex = Image.new("RGBA", (S, S))
md = ImageDraw.Draw(mtex)
for y in range(S):
    md.line([(0, y), (S, y)], fill=lerp((255, 236, 190, 255), (240, 170, 60, 255), (y - (my - mr)) / (2 * mr)))
mm = Image.new("L", (S, S), 0)
ImageDraw.Draw(mm).ellipse([mx - mr, my - mr, mx + mr, my + mr], fill=255)
moon.paste(mtex, (0, 0), mm)
# a few soft craters
cr = Image.new("RGBA", (S, S), CLEAR)
cd = ImageDraw.Draw(cr)
for (x, y, r) in ((700, 330, 50), (430, 600, 38), (690, 640, 28), (420, 330, 24)):
    cd.ellipse([x - r, y - r, x + r, y + r], fill=(200, 130, 40, 60))
moon.alpha_composite(Image.composite(cr, Image.new("RGBA", (S, S), CLEAR), mm))
glow = Image.new("RGBA", (S, S), (240, 170, 60, 255))
glow.putalpha(mm.point(lambda v: int(v * 0.5)))
img.alpha_composite(Image.composite(glow.filter(ImageFilter.GaussianBlur(50)), Image.new("RGBA", (S, S), CLEAR), mask))
img.alpha_composite(moon)

# --- witch + broom silhouette (flying right, slightly upward) ---
sil = Image.new("RGBA", (S, S), CLEAR)
d = ImageDraw.Draw(sil)

# broom handle
d.line([(300, 640), (860, 470)], fill=SIL, width=26)
d.ellipse([847, 457, 873, 483], fill=SIL)
# bristles (fan out behind)
d.polygon([(330, 628), (300, 642), (150, 590), (130, 650), (150, 720), (318, 668)], fill=SIL)
d.line([(330, 620), (340, 668)], fill=SIL, width=30)

# cloak / body: hunched torso, cloak billowing back in two points
body = path([
    ((565, 405), (605, 440), (620, 520), (605, 580)),   # chest / front down to seat
    ((605, 580), (560, 595), (500, 605), (440, 600)),   # seat along broom
    ((440, 600), (400, 585), (360, 570), (300, 565)),   # lower cloak point
    ((300, 565), (350, 540), (380, 520), (400, 500)),   # fold
    ((400, 500), (360, 495), (320, 485), (270, 470)),   # upper cloak point
    ((270, 470), (360, 440), (460, 415), (565, 405)),   # back up to shoulders
])
d.polygon(body, fill=SIL)
# leg + boot hanging forward under broom
d.polygon(path([
    ((560, 570), (600, 600), (630, 630), (650, 650)),
    ((650, 650), (690, 655), (705, 640), (700, 625)),
    ((700, 625), (670, 625), (650, 615), (610, 570)),
]), fill=SIL)
# arm reaching to handle
d.line([(570, 450), (640, 520), (700, 535)], fill=SIL, width=34, joint="curve")
d.ellipse([683, 518, 717, 552], fill=SIL)
# head
d.ellipse([530, 330, 610, 410], fill=SIL)
# nose
d.polygon([(600, 360), (640, 378), (602, 385)], fill=SIL)
# hair streaming back below the brim
d.polygon(path([
    ((545, 365), (500, 380), (450, 410), (400, 440)),
    ((400, 440), (460, 425), (510, 410), (550, 400)),
]), fill=SIL)
# hat brim (tilted ellipse as polygon)
brim = []
for k in range(60):
    a = 2 * math.pi * k / 60
    x, y = 150 * math.cos(a), 24 * math.sin(a)
    t = math.radians(-12)
    brim.append((570 + x * math.cos(t) - y * math.sin(t), 340 + x * math.sin(t) + y * math.cos(t)))
d.polygon(brim, fill=SIL)
# hat cone with a crooked tip bending back
d.polygon(path([
    ((505, 345), (515, 290), (515, 230), (495, 195)),   # back edge up
    ((495, 195), (480, 170), (455, 150), (410, 140)),   # crook down-back to tip
    ((410, 140), (470, 140), (520, 160), (545, 200)),   # tip returns along top
    ((545, 200), (580, 250), (610, 300), (640, 330)),   # front edge down to brim
]), fill=SIL)

# subtle purple rim light on silhouette
rim = Image.new("RGBA", (S, S), ACCENT)
rim.putalpha(sil.split()[3])
img.alpha_composite(rim.filter(ImageFilter.GaussianBlur(10)), (-4, -4))
img.alpha_composite(sil)

# sparkle trail behind bristles
def sparkle(dd, x, y, r, col):
    w = r * 0.28
    pts = []
    for k in range(8):
        ang = k * math.pi / 4 - math.pi / 2
        rad = r if k % 2 == 0 else w
        pts.append((x + rad * math.cos(ang), y + rad * math.sin(ang)))
    dd.polygon(pts, fill=col)

sp = Image.new("RGBA", (S, S), CLEAR)
sd = ImageDraw.Draw(sp)
sparkle(sd, 150, 800, 60, (190, 160, 255, 255))
sparkle(sd, 270, 830, 36, (255, 255, 255, 255))
sparkle(sd, 110, 500, 34, (190, 160, 255, 255))
sparkle(sd, 840, 820, 44, (255, 255, 255, 255))
for (x, y, r) in ((230, 740, 12), (320, 760, 9), (190, 870, 8), (260, 690, 7), (120, 690, 9)):
    sd.ellipse([x - r, y - r, x + r, y + r], fill=(190, 160, 255, 255))
img.alpha_composite(sp.filter(ImageFilter.GaussianBlur(10)))
img.alpha_composite(sp)

# border on top
ImageDraw.Draw(img).rounded_rectangle([42, 42, S - 42, S - 42], radius=198, outline=(64, 64, 64, 255), width=6)
# clip everything to the rounded square
img.putalpha(Image.composite(img.split()[3], Image.new("L", (S, S), 0), mask))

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

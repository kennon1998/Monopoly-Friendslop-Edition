"""
The themed building for each color property, at every development level (0-4 houses, 5 = hotel).

Sizes match PropertyModels / CityView: a lot is W wide (0.6 units, 0.39 on the corner lots) and D = 0.8 W deep,
and the building's height H is 0.32 + 0.24 per house, or 1.7 for a hotel. The front faces -Z (the tile).
The FOR SALE sign stands at the front left (x = -0.4 W, z = -0.52 W), so fronts keep that corner clear.
"""
import math
from city_core import Builder, rot
from city_parts import *

TILE = 1.159861
CORNERS = {1, 9, 11, 19, 21, 29, 31, 39}
PROPERTIES = [1, 3, 6, 8, 9, 11, 13, 14, 16, 18, 19, 21, 23, 24, 26, 27, 29, 31, 32, 34, 37, 39]


def size(index, level):
    W = TILE * (0.34 if index in CORNERS else 0.52)
    houses = max(0, min(4, level))
    H = 1.7 if level == 5 else 0.32 + 0.24 * houses
    return W, W * 0.8, H


def walls(b, x, z, w, d, h, wall, y=0.0):
    """Four walls of a block standing on (x, y, z), open top and bottom."""
    b.box((x, y + h / 2, z), (w, h, d), wall, top=GRAVEL, open_bottom=True)


# ---- the properties ----

def diner(b, W, D, H):
    """Mediterranean: a chrome-trimmed stucco roadside diner with a ribbon window, canopy and rooftop sign."""
    h = H * 0.85
    w, d = W, D * 0.7
    low = min(h, 0.2)
    stucco = P("stucco", (0.96, 0.92, 0.82))
    r = 0.05
    pts = []
    for cx, cz, a0 in ((w / 2 - r, -d / 2 + r, -90), (w / 2 - r, d / 2 - r, 0), (-w / 2 + r, d / 2 - r, 90), (-w / 2 + r, -d / 2 + r, 180)):
        for k in range(4):
            a = math.radians(a0 + k * 30)
            pts.append((cx + math.cos(a) * r, cz + math.sin(a) * r))
    pts.reverse()
    b.prism(pts, 0, low, stucco, top=GRAVEL)
    # Chrome skirt, red stripe and the long window.
    b.prism([(x * 1.012, z * 1.015) for x, z in pts], 0, 0.045, C((0.82, 0.84, 0.86), 0.8, 0.7))
    b.prism([(x * 1.012, z * 1.015) for x, z in pts], low * 0.78, low * 0.86, RED)
    b.box((0, low * 0.5, -d / 2 - 0.002), (w - 0.14, low * 0.32, 0.006), GLASS_LIGHT)
    for sx in (-1, 1):
        b.box((sx * (w / 2 + 0.002), low * 0.5, 0), (0.006, low * 0.32, d - 0.12), GLASS_LIGHT)
    if h > low + 0.05:
        walls(b, 0, 0.02, w * 0.84, d * 0.8, h - low, WIN("stucco", (0.96, 0.92, 0.82)), y=low)
        cornice(b, 0, 0.02, w * 0.84, d * 0.8, h, WHITE)
        flat_roof(b, 0, 0.02, w * 0.84, d * 0.8, h, parapet=0.015)
    b.chunk("Roof")
    b.box((0, low + 0.008, 0), (w + 0.03, 0.016, d + 0.03), C((0.85, 0.2, 0.16)))
    # Entrance with a canopy.
    door(b, -w * 0.18 if False else w * 0.22, -d / 2 - 0.004, 0.045, 0.085, frame=C((0.82, 0.84, 0.86), 0.8, 0.7), leaf=GLASS)
    b.box((w * 0.22, 0.11, -d / 2 - 0.035), (0.09, 0.008, 0.07), RED)
    # The sign on a pole.
    top = h if h > low + 0.05 else low
    b.chunk("Sign")
    b.cyl((-w * 0.25, top + 0.016, 0.02), 0.014, 0.16, METAL, segs=8)
    b.box((-w * 0.25, top + 0.21, 0.02), (0.2, 0.08, 0.02), RED, bevel=0.004)
    b.box((-w * 0.25, top + 0.21, 0.008), (0.16, 0.035, 0.004), LAMP)
    b.box((-w * 0.25, top + 0.21, 0.032), (0.16, 0.035, 0.004), LAMP)


def W_(style, c=(1, 1, 1)):
    return W(style, c)


def row_houses(b, W, D, H):
    """Baltic: three brick row houses with stoops, bracketed cornices, bay windows and chimneys."""
    tints = [(1, 1, 1), (1, 0.86, 0.74), (0.82, 0.74, 0.72)]
    heights = [H, H * 0.88, H * 1.08]
    unit = W / 3
    d = D * 0.7
    for i in range(3):
        x, h = (i - 1) * unit, heights[i]
        b.chunk("House%d" % i)
        walls(b, x, 0, unit * 0.97, d, h, WIN("brick", tints[i]))
        cornice(b, x, 0, unit * 0.97, d, h + 0.012, WHITE, out=0.012, h=0.026)
        for k in range(4):
            b.box((x - unit * 0.36 + k * unit * 0.24, h - 0.008, -d / 2 - 0.01), (0.008, 0.018, 0.016), WHITE)
        flat_roof(b, x, 0, unit * 0.97, d, h + 0.012, parapet=0.0, hatch=False)
        # Stoop and door on alternate sides, a bay window on the other.
        dx = x + (unit * 0.22 if i % 2 == 0 else -unit * 0.22)
        door(b, dx, -d / 2, 0.034, 0.075, frame=WHITE, leaf=C((0.12, 0.22, 0.18)), y=0.036)
        b.box((dx, 0.096 + 0.036, -d / 2 - 0.004), (0.04, 0.012, 0.006), GLASS_LIGHT)
        steps(b, dx, -d / 2, 0.05, n=3, rise=0.012, run=0.012)
        for sx in (-1, 1):
            b.box((dx + sx * 0.028, 0.03, -d / 2 - 0.02), (0.004, 0.05, 0.04), BLACK, r=rot(-35, 0, 0))
        bx = x - (unit * 0.2 if i % 2 == 0 else -unit * 0.2)
        if h > 0.25:
            b.prism([(bx - 0.045, -d / 2), (bx + 0.045, -d / 2), (bx + 0.03, -d / 2 - 0.03), (bx - 0.03, -d / 2 - 0.03)],
                    0.04, min(h - 0.04, 0.24), WIN("brick", tints[i]), top=SLATE)
        chimney(b, x + unit * 0.25, h + 0.012, d * 0.3, 0.035, 0.07)


def pagoda(b, W, D, H):
    """Oriental: a red lacquered pagoda on a stone plinth, with flared green tile roofs on every tier."""
    tile = R("clay", (0.36, 0.72, 0.52))
    red = C((0.72, 0.12, 0.10), 0.0, 0.5)
    base = W * 0.72
    b.box((0, 0.015, 0), (W * 0.92, 0.03, D * 0.95), STONE_TRIM, bevel=0.004)
    steps(b, 0, -D * 0.475, W * 0.3, n=2, rise=0.015, run=0.016)
    tiers = max(2, int(round(H / 0.16)))
    floor = H / tiers
    y = 0.03
    for t in range(tiers):
        s = base * (1 - t * 0.5 / tiers)
        b.chunk("Tier%d" % t)
        walls(b, 0, 0, s, s * 0.9, floor - 0.02, WIN("stucco", (0.95, 0.35, 0.28)), y=y)
        for sx in (-1, 1):
            for sz in (-1, 1):
                b.cyl((sx * s * 0.47, y, sz * s * 0.42), 0.022, floor - 0.02, red, segs=8)
        b.box((0, y + floor - 0.025, 0), (s + 0.02, 0.014, s * 0.9 + 0.02), C((0.95, 0.76, 0.28), 0.5, 0.5))
        hip(b, 0, 0, y + floor - 0.02, s + 0.02, s * 0.9 + 0.02, 0.045, tile, overhang=0.05 + 0.01 * (tiers - t), soffit=red)
        y += floor
    b.chunk("Finial")
    b.cyl((0, y + 0.01, 0), 0.016, 0.18, GOLD, segs=8)
    for k in range(4):
        b.cyl((0, y + 0.05 + k * 0.03, 0), 0.04 - k * 0.006, 0.008, GOLD, segs=10)
    b.ball((0, y + 0.2, 0), (0.026, 0.03, 0.026), GOLD, segs=8, rings=6)
    b.chunk("Garden")
    tree(b, -W * 0.42, D * 0.32, 0.12, kind=2)
    b.box((W * 0.38, 0.02, -D * 0.36), (0.03, 0.04, 0.03), STONE_TRIM)
    b.ball((W * 0.38, 0.05, -D * 0.36), (0.02, 0.025, 0.02), LAMP, segs=8, rings=6)


def barn(b, W, D, H):
    """Vermont: a red plank barn with a seamed metal roof, white trim, a cross-braced door, cupola and silo."""
    h, w = H * 0.8, W * 0.66
    x = -W * 0.13
    barn_red = (0.80, 0.22, 0.16)
    walls(b, x, 0, w, D, h, WIN("planks", barn_red))
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((x + sx * w / 2, h / 2, sz * D / 2), (0.014, h, 0.014), WHITE)
    b.chunk("Roof")
    gable(b, x, 0, h, D, w, w * 0.42, R("seam", (0.58, 0.60, 0.63)), P("planks", barn_red), along_z=True)
    b.chunk("Door")
    dw, dh = w * 0.42, min(0.17, h * 0.7)
    zf = -D / 2 - 0.004
    b.box((x, dh / 2, zf), (dw, dh, 0.006), P("planks", (0.7, 0.18, 0.13)))
    b.box((x, dh, zf - 0.003), (dw + 0.01, 0.01, 0.006), WHITE)
    for sx in (-1, 1):
        b.box((x + sx * dw / 2, dh / 2, zf - 0.003), (0.01, dh, 0.006), WHITE)
    ang = math.degrees(math.atan2(dh, dw))
    for a in (ang, -ang):
        b.box((x, dh / 2, zf - 0.004), (math.hypot(dw, dh) - 0.01, 0.009, 0.004), WHITE, r=rot(0, 0, a))
    b.box((x, h - 0.03, zf), (0.045, 0.05, 0.006), DARK)
    b.chunk("Cupola")
    b.box((x, h + w * 0.42 + 0.02, 0), (0.05, 0.05, 0.05), WHITE)
    hip(b, x, 0, h + w * 0.42 + 0.045, 0.05, 0.05, 0.035, R("seam", (0.58, 0.60, 0.63)), overhang=0.01)
    b.cyl((x, h + w * 0.42 + 0.08, 0), 0.004, 0.05, BLACK, segs=6)
    b.box((x, h + w * 0.42 + 0.12, 0), (0.04, 0.012, 0.003), BLACK)
    b.chunk("Silo")
    sx, sh, sd = W * 0.34, H * 1.15, D * 0.34
    b.cyl((sx, 0, D * 0.12), sd, sh, P("metal", (0.88, 0.88, 0.86)), segs=20)
    for k in range(1, int(sh / 0.08)):
        b.cyl((sx, k * 0.08, D * 0.12), sd + 0.004, 0.006, METAL, segs=20)
    b.ball((sx, sh, D * 0.12), (sd, sd * 0.8, sd), METAL, half=True)
    b.box((sx - sd * 0.5, sh / 2, D * 0.12), (0.006, sh, 0.02), STEEL)
    b.chunk("Yard")
    fence(b, W * 0.3, -D * 0.42, W * 0.32, h=0.035, mat=WHITE, posts=4)
    for k in range(2):
        b.cyl((W * 0.18 + k * 0.06, 0, -D * 0.25), 0.045, 0.04, C((0.86, 0.74, 0.38)), segs=12, r=rot(0, 0, 90) if False else None)


def colonial(b, W, D, H):
    """Connecticut: a white clapboard colonial with a slate roof, dormers, end chimneys and a columned portico."""
    w, d = W * 0.9, D * 0.72
    walls(b, 0, 0, w, d, H, WIN("clapboard", (0.97, 0.97, 0.95)))
    for sx in (-1, 1):
        b.box((sx * w / 2, H / 2, -d / 2), (0.012, H, 0.012), WHITE)
    b.chunk("Roof")
    rise = d * 0.45
    gable(b, 0, 0, H, w, d, rise, SLATE, P("clapboard", (0.97, 0.97, 0.95)))
    for k in (-1, 1):
        dx = k * w * 0.22
        b.box((dx, H + rise * 0.35, -d * 0.18), (0.05, 0.05, 0.06), P("clapboard", (0.97, 0.97, 0.95)))
        b.box((dx, H + rise * 0.35, -d * 0.18 - 0.031), (0.028, 0.03, 0.003), GLASS)
        gable(b, dx, -d * 0.18, H + rise * 0.35 + 0.025, 0.065, 0.06, 0.03, SLATE, P("clapboard", (0.97, 0.97, 0.95)), along_z=True, overhang=0.008, thick=0.008, ridge_cap=False)
    for sx in (-1, 1):
        chimney(b, sx * w * 0.42, H + rise * 0.2, 0, 0.045, rise * 0.95, BRICK_PHOTO)
    b.chunk("Portico")
    portico(b, -d / 2, w * 0.36, min(H * 0.6, 0.2), 4, WHITE, depth=0.06)
    door(b, 0, -d / 2, 0.04, 0.08, frame=WHITE, leaf=C((0.15, 0.25, 0.45)))
    b.box((0, 0.088, -d / 2 - 0.004), (0.05, 0.02, 0.004), GLASS_LIGHT)
    b.chunk("Garden")
    for sx in (-1, 1):
        hedge(b, sx * w * 0.32, -d / 2 - 0.05, w * 0.26, 0.04)


def townhouse(b, W, D, H):
    """St. Charles: a pink stucco French Quarter townhouse with iron lace balconies and a mansard roof."""
    w, d = W * 0.85, D * 0.7
    pink = (0.96, 0.72, 0.76)
    walls(b, 0, 0, w, d, H, WIN("stucco", pink))
    iron = C((0.12, 0.30, 0.22), 0.4, 0.4)
    b.chunk("Balconies")
    y = 0.13
    while y < H - 0.06:
        b.box((0, y, -d / 2 - 0.028), (w + 0.02, 0.008, 0.056), iron)
        b.box((0, y + 0.035, -d / 2 - 0.054), (w + 0.02, 0.005, 0.004), iron)
        n = int(w / 0.025)
        for k in range(n + 1):
            b.box((-w / 2 - 0.01 + k * (w + 0.02) / n, y + 0.018, -d / 2 - 0.054), (0.002, 0.034, 0.002), iron)
        for sx in (-1, 1):
            b.box((sx * (w / 2 + 0.008), y + 0.018, -d / 2 - 0.028), (0.002, 0.034, 0.052), iron)
        for k in range(3):
            b.ball((-w * 0.3 + k * w * 0.3, y + 0.045, -d / 2 - 0.05), (0.03, 0.022, 0.018), LEAF, segs=8, rings=6)
        y += 0.22
    b.chunk("Roof")
    cornice(b, 0, 0, w, d, H + 0.02, WHITE)
    # Mansard: steep slate sides with dormers.
    mh = 0.07
    b.prism([(-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (-w / 2, d / 2)], H + 0.02, H + 0.022, WHITE)
    _mansard(b, w, d, H + 0.022, mh, SLATE)
    for k in (-1, 0, 1):
        b.box((k * w * 0.3, H + 0.022 + mh * 0.45, -d / 2 + 0.02), (0.04, mh * 0.8, 0.02), WHITE)
        b.box((k * w * 0.3, H + 0.022 + mh * 0.42, -d / 2 + 0.009), (0.024, mh * 0.55, 0.003), GLASS)
    door(b, -w * 0.2, -d / 2, 0.04, 0.1, frame=WHITE, leaf=C((0.12, 0.30, 0.22)))


def _mansard(b, w, d, y, h, mat):
    inset = 0.04
    lo = [(-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (-w / 2, d / 2)]
    hi = [(-w / 2 + inset, -d / 2 + inset), (w / 2 - inset, -d / 2 + inset), (w / 2 - inset, d / 2 - inset), (-w / 2 + inset, d / 2 - inset)]
    for i in range(4):
        j = (i + 1) % 4
        f = b.poly([(lo[i][0], y, lo[i][1]), (lo[j][0], y, lo[j][1]), (hi[j][0], y + h, hi[j][1]), (hi[i][0], y + h, hi[i][1])], mat)
        _face_out(b, f, (0, y + h / 2, 0))
    f = b.poly([(p[0], y + h, p[1]) for p in hi], GRAVEL)
    _face_out(b, f, (0, y, 0))


def _face_out(b, f, center):
    from mathutils import Vector
    inv = b.offset.inverted()
    if ((inv @ f.calc_center_median()) - Vector(center)).dot(inv.to_3x3() @ f.normal) < 0:
        f.normal_flip()


def capitol(b, W, D, H):
    """States: a cut-stone capitol with wings, a grand stair, a six-column portico, a colonnaded drum and a copper dome."""
    h = H * 0.8
    w, d = W * 0.95, D * 0.7
    stone = WIN("stone", (0.88, 0.86, 0.80))
    walls(b, 0, 0, w * 0.5, d, h, stone)
    for sx in (-1, 1):
        walls(b, sx * w * 0.36, d * 0.05, w * 0.28, d * 0.85, h * 0.8, stone)
        cornice(b, sx * w * 0.36, d * 0.05, w * 0.28, d * 0.85, h * 0.8, WHITE, out=0.01, h=0.02)
        flat_roof(b, sx * w * 0.36, d * 0.05, w * 0.28, d * 0.85, h * 0.8, parapet=0.012, wall=WHITE, hatch=False)
    cornice(b, 0, 0, w * 0.5, d, h, WHITE)
    flat_roof(b, 0, 0, w * 0.5, d, h, parapet=0.012, wall=WHITE, hatch=False)
    b.chunk("Portico")
    portico(b, -d / 2, w * 0.42, h * 0.72, 6, WHITE, depth=0.075)
    steps(b, 0, -d / 2 - 0.075, w * 0.5, n=4, rise=0.008, run=0.012)
    b.chunk("Dome")
    dome = W * 0.36
    y = h + 0.012
    b.cyl((0, y, 0), dome * 1.1, 0.03, WHITE, segs=24)
    b.cyl((0, y + 0.03, 0), dome * 0.92, 0.07, P("stone", (0.95, 0.94, 0.9)), segs=24)
    for k in range(12):
        a = k / 12 * math.tau
        b.cyl((math.cos(a) * dome * 0.5, y + 0.03, math.sin(a) * dome * 0.5), 0.012, 0.07, WHITE, segs=6)
    b.cyl((0, y + 0.1, 0), dome * 1.02, 0.014, WHITE, segs=24)
    b.ball((0, y + 0.114, 0), (dome * 0.9, dome * 0.85, dome * 0.9), COPPER, segs=24, rings=12, half=True)
    b.cyl((0, y + 0.114 + dome * 0.42, 0), 0.04, 0.04, WHITE, segs=12)
    b.ball((0, y + 0.154 + dome * 0.42, 0), (0.045, 0.04, 0.045), COPPER, segs=12, rings=6, half=True)
    b.cyl((0, y + 0.17 + dome * 0.42, 0), 0.008, 0.05, GOLD, segs=6)
    flagpole(b, w * 0.36, h * 0.8 + 0.006, d * 0.25, 0.12, RED, C((0.15, 0.25, 0.6)))


def manor(b, W, D, H):
    """Virginia: a Georgian brick manor with quoins, a white belt course, hipped slate roof, dormers and a portico."""
    w, d = W * 0.9, D * 0.7
    walls(b, 0, 0, w, d, H, WIN("brick"))
    band(b, 0, 0, w, d, min(H * 0.5, 0.13), WHITE)
    for sx in (-1, 1):
        for k in range(int(H / 0.04)):
            b.box((sx * w / 2, 0.02 + k * 0.04, -d / 2), (0.022 if k % 2 else 0.014, 0.03, 0.022 if k % 2 == 0 else 0.014), WHITE)
            b.box((sx * w / 2, 0.02 + k * 0.04, d / 2), (0.022 if k % 2 else 0.014, 0.03, 0.022 if k % 2 == 0 else 0.014), WHITE)
    b.chunk("Roof")
    cornice(b, 0, 0, w, d, H + 0.01, WHITE, out=0.01, h=0.022)
    hip(b, 0, 0, H + 0.01, w + 0.01, d + 0.01, d * 0.36, SLATE, overhang=0.018)
    for k in (-1, 1):
        dx = k * w * 0.2
        b.box((dx, H + d * 0.12, -d * 0.3), (0.045, 0.05, 0.04), WHITE)
        b.box((dx, H + d * 0.12, -d * 0.3 - 0.021), (0.026, 0.03, 0.003), GLASS)
        hip(b, dx, -d * 0.3, H + d * 0.12 + 0.025, 0.05, 0.045, 0.02, SLATE, overhang=0.006)
    for sx in (-1, 1):
        chimney(b, sx * w * 0.36, H + d * 0.1, 0, 0.05, d * 0.36, BRICK_PHOTO)
    b.chunk("Portico")
    portico(b, -d / 2, w * 0.22, min(H * 0.55, 0.18), 2, WHITE, depth=0.05)
    door(b, 0, -d / 2, 0.036, 0.075, frame=WHITE, leaf=C((0.1, 0.1, 0.12)))
    b.chunk("Garden")
    for sx in (-1, 1):
        hedge(b, sx * w * 0.3, -d / 2 - 0.06, w * 0.24, 0.035)
        b.box((sx * 0.06, 0.03, -D * 0.6), (0.02, 0.06, 0.02), BRICK_PHOTO)
        b.ball((sx * 0.06, 0.07, -D * 0.6), (0.018, 0.018, 0.018), STONE_TRIM, segs=8, rings=6)


def church(b, W, D, H):
    """St. James: a stone church with buttresses, a rose window, arched door and a bell tower with a slate spire."""
    nave, tower, tw = H * 0.7, H * 1.25, W * 0.28
    z = -D * 0.36
    stone = WIN("stone", (0.86, 0.84, 0.78))
    walls(b, 0, D * 0.1, W * 0.55, D * 0.8, nave, stone)
    for sx in (-1, 1):
        for k in range(4):
            bz = -D * 0.2 + k * D * 0.2
            b.prism([(sx * W * 0.275, bz - 0.012), (sx * (W * 0.275 + 0.03), bz - 0.012), (sx * (W * 0.275 + 0.03), bz + 0.012), (sx * W * 0.275, bz + 0.012)],
                    0, nave * 0.8, P("stone", (0.82, 0.8, 0.74)), top=SLATE)
    b.chunk("Roof")
    gable(b, 0, D * 0.1, nave, D * 0.8, W * 0.55, W * 0.32, SLATE, P("stone", (0.86, 0.84, 0.78)), along_z=True)
    b.chunk("Tower")
    walls(b, 0, z, tw, tw, tower, P("stone", (0.86, 0.84, 0.78)))
    for k in range(int(tower / 0.12)):
        b.box((0, 0.06 + k * 0.12, z - tw / 2 - 0.002), (0.02, 0.04, 0.004), GLASS)
    # Belfry with louvered openings, then the spire.
    by = tower - 0.07
    for side in range(4):
        prev = b.push((0, 0, z), side * 90)
        b.box((0, by + 0.03, -tw / 2 - 0.002), (tw * 0.45, 0.05, 0.004), DARK)
        b.ball((0, by + 0.055, -tw / 2 - 0.002), (tw * 0.45, tw * 0.3, 0.004), DARK, segs=12, rings=6, half=True)
        b.pop(prev)
    band(b, 0, z, tw, tw, tower, STONE_TRIM, out=0.008, h=0.014)
    for sx in (-1, 1):
        for sz in (-1, 1):
            spire(b, sx * tw * 0.42, tower + 0.007, z + sz * tw * 0.42, 0.02, 0.05, SLATE)
    spire(b, 0, tower + 0.007, z, tw * 0.95, tw * 2.0, SLATE, segs=8)
    b.box((0, tower + tw * 2.0 + 0.04, z), (0.008, 0.06, 0.008), GOLD)
    b.box((0, tower + tw * 2.0 + 0.05, z), (0.035, 0.008, 0.008), GOLD)
    b.chunk("Front")
    b.cyl((0, nave * 0.62, -D * 0.3 - 0.002), 0.07, 0.006, C((0.55, 0.25, 0.45), 0.3, 0.9), segs=16, r=rot(90, 0, 0), smooth=False)
    door(b, 0, z - tw / 2, 0.04, 0.07, frame=STONE_TRIM, leaf=DOOR)
    b.cyl((0, 0.07, z - tw / 2 - 0.004), 0.04, 0.003, DOOR, segs=12, r=rot(90, 0, 0), smooth=False)
    steps(b, 0, z - tw / 2, 0.08, n=2)


def music_hall(b, W, D, H):
    """Tennessee: a brick music hall with a gold marquee of bulbs, a lit blade sign and a guitar on the roof."""
    w, d = W * 0.9, D * 0.72
    walls(b, 0, 0, w, d, H, WIN("brick", (0.80, 0.62, 0.62)))
    cornice(b, 0, 0, w, d, H + 0.012, STONE_TRIM)
    flat_roof(b, 0, 0, w, d, H + 0.012, parapet=0.015)
    b.chunk("Marquee")
    m = min(0.16, H * 0.5)
    front = -d / 2
    b.box((0, m, front - 0.05), (w * 0.8, 0.07, 0.1), GOLD, bevel=0.004)
    b.box((0, m, front - 0.101), (w * 0.62, 0.035, 0.003), C((0.1, 0.1, 0.1)))
    for k in range(4):
        b.box((-w * 0.25 + k * w * 0.14, m, front - 0.1035), (0.04, 0.012, 0.002), LAMP)
    for k in range(12):
        b.ball((-w * 0.38 + k * w * 0.76 / 11, m + 0.038, front - 0.1), (0.012, 0.012, 0.012), LAMP, segs=6, rings=4)
        b.ball((-w * 0.38 + k * w * 0.76 / 11, m - 0.038, front - 0.1), (0.012, 0.012, 0.012), LAMP, segs=6, rings=4)
    shopfront(b, 0, front, w * 0.6, m - 0.04, frame=C((0.4, 0.1, 0.1)), door_x=0)
    b.chunk("Blade")
    bh = min(H - m - 0.05, 0.3)
    b.box((w * 0.38, m + 0.06 + bh / 2, front - 0.04), (0.012, bh, 0.06), RED)
    for k in range(5):
        b.box((w * 0.38, m + 0.08 + k * bh / 5.5, front - 0.04), (0.016, 0.022, 0.04), LAMP)
    b.chunk("Guitar")
    guitar = C((0.85, 0.45, 0.15), 0.1, 0.6)
    gy = H + 0.04
    prev = b.push((0, gy, d * 0.1), 0)
    b.ball((0, 0.1, 0), (0.17, 0.19, 0.035), guitar, segs=16, rings=8)
    b.ball((0, 0.22, 0), (0.13, 0.14, 0.035), guitar, segs=16, rings=8)
    b.cyl((0, 0.13, -0.019), 0.05, 0.004, DARK, segs=12, r=rot(90, 0, 0), smooth=False)
    b.box((0, 0.4, -0.004), (0.026, 0.28, 0.018), C((0.25, 0.15, 0.08)))
    b.box((0, 0.56, -0.004), (0.04, 0.06, 0.02), C((0.25, 0.15, 0.08)))
    b.pop(prev)
    b.box((0, H + 0.02, d * 0.1), (0.1, 0.03, 0.04), STEEL)


def art_deco(b, W, D, H):
    """New York: a stepped limestone Art Deco tower with fluted piers, gold bands and a stainless crown and spire."""
    tall = H * 1.35 + 0.2
    lime = (0.92, 0.86, 0.74)
    tiers = [(W * 0.85, D * 0.8, tall * 0.55), (W * 0.62, D * 0.6, tall * 0.3), (W * 0.4, D * 0.4, tall * 0.15)]
    y = 0.0
    for i, (w, d, h) in enumerate(tiers):
        b.chunk("Tier%d" % i)
        walls(b, 0, 0, w, d, h, WIN("stone", lime), y=y)
        # Piers running up each face.
        n = 3 if i < 2 else 2
        for side in range(4):
            span = w if side % 2 == 0 else d
            depth = d if side % 2 == 0 else w
            prev = b.push((0, 0, 0), side * 90)
            for k in range(n):
                px = -span / 2 + span * (k + 0.5) / n if n > 1 else 0
                b.box((px, y + h / 2, -depth / 2 - 0.004), (0.014, h, 0.008), P("stone", (0.98, 0.94, 0.86)))
            b.pop(prev)
        y += h
        b.box((0, y + 0.006, 0), (w + 0.012, 0.012, d + 0.012), GOLD)
        b.box((0, y + 0.004, 0), (w - 0.004, 0.008, d - 0.004), GRAVEL)
    b.chunk("Crown")
    w, d = tiers[-1][0], tiers[-1][1]
    for k in range(3):
        s = w * (0.8 - k * 0.2)
        b.box((0, y + 0.02 + k * 0.035, 0), (s, 0.035, s), C((0.80, 0.82, 0.85), 0.8, 0.7), bevel=0.003)
    b.cyl((0, y + 0.12, 0), 0.03, 0.06, C((0.80, 0.82, 0.85), 0.8, 0.7), segs=8)
    spire(b, 0, y + 0.18, 0, 0.026, 0.25, C((0.85, 0.87, 0.9), 0.8, 0.7), segs=8)
    b.chunk("Entrance")
    d0 = tiers[0][1]
    b.box((0, 0.06, -d0 / 2 - 0.004), (0.07, 0.12, 0.006), GOLD)
    b.box((0, 0.05, -d0 / 2 - 0.008), (0.05, 0.1, 0.004), GLASS)


def stable(b, W, D, H):
    """Kentucky: a plank horse stable with a green shingle roof, cupola with a weathervane, paddock fence and a horse."""
    h, z = H * 0.6, D * 0.15
    walls(b, 0, z, W * 0.9, D * 0.5, h, WIN("planks", (0.86, 0.66, 0.46)))
    b.chunk("Roof")
    gable(b, 0, z, h, W * 0.9, D * 0.5, D * 0.22, R("shingles", (0.42, 0.68, 0.48)), P("planks", (0.86, 0.66, 0.46)))
    b.box((0, h + D * 0.22 + 0.04, z), (0.05, 0.05, 0.05), WHITE)
    hip(b, 0, z, h + D * 0.22 + 0.065, 0.05, 0.05, 0.03, R("shingles", (0.42, 0.68, 0.48)), overhang=0.008)
    b.cyl((0, h + D * 0.22 + 0.095, z), 0.004, 0.04, BLACK, segs=6)
    b.box((0, h + D * 0.22 + 0.13, z), (0.04, 0.016, 0.003), BLACK)
    b.chunk("Stalls")
    for k in range(3):
        sx = -W * 0.3 + k * W * 0.3
        b.box((sx, 0.05, z - D * 0.25 - 0.003), (0.06, 0.1, 0.005), P("planks", (0.95, 0.95, 0.92)))
        b.box((sx, 0.05, z - D * 0.25 - 0.006), (0.055, 0.004, 0.003), DARK)
    b.chunk("Paddock")
    fence(b, 0, -D * 0.42, W * 0.9, h=0.04, mat=WHITE, posts=7)
    fence(b, -W * 0.45, -D * 0.25, D * 0.34, h=0.04, mat=WHITE, posts=3, along_x=False)
    fence(b, W * 0.45, -D * 0.25, D * 0.34, h=0.04, mat=WHITE, posts=3, along_x=False)
    b.chunk("Horse")
    horse = C((0.45, 0.28, 0.16), 0.0, 0.4)
    hx, hz = W * 0.1, -D * 0.22
    b.ball((hx, 0.075, hz), (0.1, 0.045, 0.035), horse, segs=10, rings=6)
    b.box((hx + 0.05, 0.1, hz), (0.02, 0.05, 0.022), horse, r=rot(0, 0, -30))
    b.ball((hx + 0.07, 0.125, hz), (0.045, 0.022, 0.02), horse, segs=8, rings=6)
    for lx in (-0.035, 0.035):
        for lz in (-0.01, 0.01):
            b.box((hx + lx, 0.03, hz + lz), (0.008, 0.06, 0.008), horse)
    b.box((hx - 0.055, 0.07, hz), (0.008, 0.04, 0.006), C((0.2, 0.12, 0.06)), r=rot(0, 0, 20))
    b.chunk("Hay")
    for k in range(2):
        b.box((-W * 0.3 + k * 0.05, 0.015, -D * 0.12), (0.045, 0.03, 0.03), C((0.88, 0.76, 0.4)), bevel=0.004)


def racing_garage(b, W, D, H):
    """Indiana: a metal racing garage with roll-up doors, a checkered band and flag, tires and a race car."""
    x0, z0, w, d = W * 0.12, D * 0.1, W * 0.65, D * 0.6
    walls(b, x0, z0, w, d, H, WIN("metal", (0.92, 0.92, 0.94)))
    flat_roof(b, x0, z0, w, d, H, parapet=0.01, wall=METAL)
    b.chunk("Doors")
    for k in range(2):
        dx = x0 - w * 0.22 + k * w * 0.44
        b.box((dx, 0.055, z0 - d / 2 - 0.003), (w * 0.36, 0.11, 0.005), P("metal", (0.7, 0.72, 0.75)))
        b.box((dx, 0.114, z0 - d / 2 - 0.006), (w * 0.38, 0.008, 0.008), RED)
    for a in range(12):
        for c2 in range(2):
            b.box((x0 - w / 2 + (a + 0.5) * w / 12, H - 0.025 - c2 * (w / 12), z0 - d / 2 - 0.004),
                  (w / 12, w / 12, 0.004), BLACK if (a + c2) % 2 == 0 else WHITE)
    b.chunk("Flag")
    fx, fz = x0 + w * 0.4, z0 - d * 0.2
    b.cyl((fx, H, fz), 0.008, 0.18, METAL, segs=8)
    for a in range(4):
        for c2 in range(3):
            b.box((fx + 0.012 + a * 0.016, H + 0.17 - c2 * 0.016, fz), (0.016, 0.016, 0.003), BLACK if (a + c2) % 2 == 0 else WHITE)
    b.chunk("Car")
    _race_car(b, -W * 0.3, -D * 0.25, 1.0)
    b.chunk("Tires")
    for k in range(3):
        b.cyl((-W * 0.38, k * 0.016, D * 0.25), 0.04, 0.015, BLACK, segs=12)


def _race_car(b, x, z, s):
    red = C((0.85, 0.1, 0.1), 0.3, 0.7)
    b.box((x, 0.022 * s, z), (0.04 * s, 0.018 * s, 0.15 * s), red, bevel=0.004)
    b.box((x, 0.034 * s, z + 0.01 * s), (0.026 * s, 0.014 * s, 0.03 * s), BLACK)
    b.box((x, 0.022 * s, z - 0.08 * s), (0.07 * s, 0.006 * s, 0.018 * s), red)
    b.box((x, 0.045 * s, z + 0.07 * s), (0.06 * s, 0.006 * s, 0.018 * s), red)
    for wx in (-1, 1):
        for wz in (-0.05, 0.05):
            b.cyl((x + wx * 0.03 * s - 0.006 * wx, 0.016 * s, z + wz * s), 0.03 * s, 0.014 * s, BLACK, segs=10, r=rot(0, 0, 90))


def chicago_towers(b, W, D, H):
    """Illinois: a bundled-tube black skyscraper of stepped heights with twin antennas."""
    base = [H * 1.3 + 0.15, H + 0.15, H * 0.8 + 0.15]
    cell = W * 0.27
    heights = {}
    for i in range(3):
        for j in range(3):
            k = (i * 3 + j * 5) % 3
            heights[(i, j)] = base[0] if (i, j) in ((0, 1), (1, 1)) else base[k]
    for (i, j), h in heights.items():
        x, z = (i - 1) * cell, (j - 1) * cell * 0.85
        b.chunk("Tube%d%d" % (i, j))
        walls(b, x, z, cell, cell * 0.85, h, mat_dark_glass())
        b.box((x, h + 0.006, z), (cell + 0.004, 0.012, cell * 0.85 + 0.004), BLACK)
        for k in range(1, int(h / 0.33) + 1):
            band(b, x, z, cell, cell * 0.85, k * 0.33, BLACK, out=0.003, h=0.012)
    b.chunk("Antennas")
    top = base[0]
    for ax in (-0.03, 0.03):
        b.cyl((ax - cell * 0.5 + cell * 0.5, top + 0.012, 0), 0.016, 0.06, METAL, segs=8)
        b.cyl((ax, top + 0.072, 0), 0.008, 0.26, C((0.92, 0.92, 0.92), 0.5, 0.5), segs=6)
        b.ball((ax, top + 0.34, 0), (0.014, 0.014, 0.014), BEACON, segs=6, rings=4)
    b.chunk("Lobby")
    b.box((0, 0.04, -cell * 1.3 - 0.004), (W * 0.5, 0.08, 0.006), GLASS_LIGHT)


def mat_dark_glass():
    from city_core import mat_name
    return mat_name("O", "office", (0.42, 0.44, 0.5))


def lighthouse(b, W, D, H):
    """Atlantic: a striped lighthouse with a gallery and lantern beside a clapboard keeper's cottage on the rocks."""
    b.chunk("Cottage")
    cx = W * 0.25
    walls(b, cx, D * 0.05, W * 0.4, D * 0.5, 0.2, WIN("clapboard", (0.97, 0.97, 0.95)))
    gable(b, cx, D * 0.05, 0.2, W * 0.4, D * 0.5, D * 0.2, R("shingles", (0.95, 0.42, 0.36)), P("clapboard", (0.97, 0.97, 0.95)))
    chimney(b, cx + W * 0.12, 0.25, D * 0.12, 0.03, 0.06)
    door(b, cx, -D * 0.2, 0.034, 0.07, frame=WHITE, leaf=C((0.15, 0.3, 0.55)))
    b.chunk("Tower")
    x, dia, top = -W * 0.2, W * 0.32, H * 1.3 + 0.2
    stripes = 6
    for k in range(stripes):
        y0, y1 = top * k / stripes, top * (k + 1) / stripes
        d0 = dia * (1 - 0.3 * k / stripes)
        d1 = dia * (1 - 0.3 * (k + 1) / stripes)
        b.cyl((x, y0, 0), d0, y1 - y0, P("stucco", (0.97, 0.97, 0.95)) if k % 2 == 0 else C((0.8, 0.14, 0.12)), segs=20, dia_top=d1, cap=k == stripes - 1)
    b.box((x, 0.04, -dia * 0.5), (0.035, 0.07, 0.01), DOOR)
    dt = dia * 0.7
    b.chunk("Lantern")
    b.cyl((x, top, 0), dt * 1.5, 0.014, DARK, segs=20)
    for k in range(12):
        a = k / 12 * math.tau
        b.box((x + math.cos(a) * dt * 0.72, top + 0.03, math.sin(a) * dt * 0.72), (0.004, 0.035, 0.004), BLACK)
    b.cyl((x, top + 0.045, 0), dt * 1.5, 0.004, BLACK, segs=20)
    b.cyl((x, top + 0.014, 0), dt * 0.8, 0.08, C((1.0, 0.95, 0.7), 0.0, 0.9), segs=12)
    b.ball((x, top + 0.05, 0), (dt * 0.5, 0.04, dt * 0.5), LAMP, segs=10, rings=6)
    b.ball((x, top + 0.094, 0), (dt * 0.95, dt * 0.7, dt * 0.95), RED, segs=16, rings=8, half=True)
    b.cyl((x, top + 0.094 + dt * 0.35, 0), 0.006, 0.04, BLACK, segs=6)
    b.chunk("Rocks")
    for i, (rx, rz, s) in enumerate(((-W * 0.42, -D * 0.3, 0.07), (-W * 0.05, -D * 0.38, 0.05), (W * 0.42, D * 0.35, 0.06), (-W * 0.38, D * 0.3, 0.05))):
        b.ball((rx, s * 0.25, rz), (s, s * 0.6, s * 0.8), C((0.52, 0.52, 0.5), 0, 0.2), segs=7, rings=5)


def cottage(b, W, D, H):
    """Ventnor: a pale blue clapboard beach cottage with a shake roof, a front porch, a picket fence and a beach umbrella."""
    h, z = H * 0.8, D * 0.15
    blue = (0.66, 0.84, 0.94)
    b.box((0, 0.006, -D * 0.2), (W * 0.95, 0.012, D * 0.5), C((0.93, 0.85, 0.62)))
    walls(b, 0, z, W * 0.7, D * 0.5, h, WIN("clapboard", blue))
    b.chunk("Roof")
    gable(b, 0, z, h, W * 0.7, D * 0.5, D * 0.24, R("shakes", (0.82, 0.62, 0.44)), P("clapboard", blue))
    chimney(b, W * 0.22, h + D * 0.1, z + D * 0.05, 0.035, D * 0.2)
    b.chunk("Porch")
    pz = z - D * 0.25
    b.box((0, 0.012, pz - 0.04), (W * 0.6, 0.024, 0.08), WOOD)
    for k in range(4):
        b.box((-W * 0.28 + k * W * 0.56 / 3, 0.06, pz - 0.075), (0.01, 0.1, 0.01), WHITE)
    b.box((0, 0.112, pz - 0.04), (W * 0.64, 0.008, 0.095), R("shakes", (0.82, 0.62, 0.44)), r=rot(-8, 0, 0))
    b.box((0, 0.035, pz - 0.078), (W * 0.56, 0.004, 0.003), WHITE)
    door(b, 0, pz, 0.034, 0.075, frame=WHITE, leaf=C((0.95, 0.85, 0.3)), y=0.024)
    b.chunk("Beach")
    ux, uz = W * 0.32, -D * 0.33
    b.cyl((ux, 0, uz), 0.006, 0.13, WHITE, segs=6)
    for k in range(8):
        a = k * 45
        prev = b.push((ux, 0.13, uz), a)
        b.poly([(0, 0.02, 0), (0.075 * math.cos(math.radians(22.5)), -0.01, 0.075 * math.sin(math.radians(22.5))), (0.075 * math.cos(math.radians(-22.5)), -0.01, 0.075 * math.sin(math.radians(-22.5)))],
               RED if k % 2 == 0 else WHITE)
        b.pop(prev)
    b.box((ux - 0.05, 0.012, uz + 0.01), (0.03, 0.004, 0.07), C((0.25, 0.5, 0.85)), r=rot(-20, 0, 0))
    fence(b, W * 0.1, -D * 0.47, W * 0.5, h=0.03, mat=WHITE, posts=8)


def gardens(b, W, D, H):
    """Marvin Gardens: a white-framed Victorian glasshouse with flower beds, hedges and a gazebo."""
    h, z = H * 0.7, D * 0.15
    w, d = W * 0.6, D * 0.45
    glass = mat_name_glass()
    walls(b, 0, z, w, d, h, glass)
    frame = WHITE
    for k in range(int(w / 0.05) + 1):
        x = -w / 2 + k * w / int(w / 0.05)
        for zz in (z - d / 2 - 0.002, z + d / 2 + 0.002):
            b.box((x, h / 2, zz), (0.005, h, 0.004), frame)
    for yy in [h * f for f in (0.33, 0.66, 1.0)]:
        band(b, 0, z, w, d, yy, frame, out=0.003, h=0.006)
    for sx in (-1, 1):
        b.box((sx * w / 2, h / 2, z), (0.006, h, d + 0.006), frame)
    b.chunk("Roof")
    gable(b, 0, z, h, w, d, d * 0.42, glass, glass, overhang=0.008, thick=0.006)
    for k in range(int(w / 0.05) + 1):
        x = -w / 2 + k * w / int(w / 0.05)
        b.box((x, h + d * 0.21 + 0.002, z), (0.005, 0.005, d * 0.02 + 0.004), frame)
    b.box((0, h + d * 0.42 + 0.01, z), (w + 0.02, 0.012, 0.012), frame)
    b.chunk("Beds")
    flowers = [(0.95, 0.35, 0.45), (0.98, 0.85, 0.25), (0.65, 0.40, 0.85), (0.95, 0.55, 0.2)]
    for n in range(4):
        bx = (n - 1.5) * W * 0.2
        b.box((bx, 0.012, -D * 0.32), (0.08, 0.024, 0.06), C((0.35, 0.24, 0.16)))
        for k in range(3):
            b.ball((bx - 0.025 + k * 0.025, 0.032, -D * 0.32), (0.026, 0.02, 0.04), C(flowers[(n + k) % 4]), segs=6, rings=4)
    hedge(b, 0, -D * 0.44, W * 0.9, 0.025, 0.025)
    b.chunk("Gazebo")
    gx, gz = W * 0.36, D * 0.3
    b.cyl((gx, 0, gz), 0.12, 0.014, WHITE, segs=8, smooth=False)
    for k in range(8):
        a = k / 8 * math.tau
        b.box((gx + math.cos(a) * 0.05, 0.06, gz + math.sin(a) * 0.05), (0.006, 0.1, 0.006), WHITE)
    b.cyl((gx, 0.11, gz), 0.14, 0.05, R("seam", (0.88, 0.98, 0.98)), segs=8, dia_top=0.004, smooth=False)


def mat_name_glass():
    from city_core import mat_name
    return mat_name("O", "office", (0.80, 0.96, 0.92))


def surf_motel(b, W, D, H):
    """Pacific: a two-tone stucco surf motel with an open walkway on each floor, palms, a pool and a neon sign."""
    z, w, d = D * 0.18, W * 0.85, D * 0.42
    teal = (0.45, 0.80, 0.80)
    walls(b, 0, z, w, d, H, WIN("stucco", teal))
    cornice(b, 0, z, w, d, H + 0.01, WHITE, out=0.01, h=0.02)
    flat_roof(b, 0, z, w, d, H + 0.01, parapet=0.01, wall=WHITE)
    b.chunk("Walkways")
    y = 0.11
    while y < H - 0.05:
        b.box((0, y, z - d / 2 - 0.025), (w + 0.01, 0.008, 0.05), WHITE)
        b.box((0, y + 0.03, z - d / 2 - 0.048), (w + 0.01, 0.004, 0.004), WHITE)
        for k in range(9):
            b.box((-w / 2 + k * w / 8, y + 0.015, z - d / 2 - 0.048), (0.003, 0.03, 0.003), WHITE)
        y += 0.11
    for k in range(5):
        b.box((-w * 0.4 + k * w * 0.2, 0.04, z - d / 2 - 0.003), (0.022, 0.07, 0.004), C((0.98, 0.55, 0.15)))
    b.chunk("Pool")
    b.box((W * 0.05, 0.006, -D * 0.28), (W * 0.5, 0.012, D * 0.2), WHITE)
    b.box((W * 0.05, 0.009, -D * 0.28), (W * 0.44, 0.012, D * 0.15), WATER)
    b.chunk("Palms")
    for px in (-W * 0.42, W * 0.42):
        _palm(b, px, -D * 0.34, 0.3)
    b.chunk("Sign")
    sx = W * 0.44
    b.cyl((sx, 0, D * 0.4), 0.012, H * 0.6 + 0.12, METAL, segs=8)
    b.box((sx, H * 0.6 + 0.1, D * 0.4), (0.012, 0.09, 0.1), C((0.95, 0.4, 0.55)))
    b.box((sx - 0.007, H * 0.6 + 0.1, D * 0.4), (0.002, 0.03, 0.08), LAMP)


def _palm(b, x, z, h):
    lean = 8
    segs = 5
    px, py = x, 0.0
    for k in range(segs):
        b.cyl((px, py, z), 0.022 - k * 0.002, h / segs + 0.004, C((0.55, 0.42, 0.28)), segs=8, r=rot(0, 0, lean))
        px -= math.sin(math.radians(lean)) * h / segs
        py += math.cos(math.radians(lean)) * h / segs
    for f in range(7):
        prev = b.push((px, py, z), f * 360 / 7)
        b.box((0.045, -0.012, 0), (0.1, 0.004, 0.035), LEAF, r=rot(0, 0, -22))
        b.pop(prev)
    b.ball((px, py - 0.01, z), (0.03, 0.025, 0.03), C((0.45, 0.32, 0.15)), segs=6, rings=4)


def mill(b, W, D, H):
    """North Carolina: a brick textile mill with a glazed sawtooth roof, a stair tower and a banded smokestack."""
    h, z = H * 0.7, D * 0.1
    w, d = W * 0.85, D * 0.6
    walls(b, 0, z, w, d, h, WIN("brick"))
    cornice(b, 0, z, w, d, h + 0.01, P("brick", (1, 1, 1)), out=0.008, h=0.018)
    b.chunk("Sawtooth")
    teeth = 4
    tw = w / teeth
    for k in range(teeth):
        x0 = -w / 2 + k * tw
        # Each tooth: a vertical glazed face on the left, a long slope down to the right.
        prof = [(x0, h + 0.01), (x0 + tw, h + 0.01), (x0, h + 0.01 + tw * 0.55)]
        _tooth(b, prof, z, d)
    b.chunk("StairTower")
    walls(b, -w * 0.3, z - d / 2 - 0.03, 0.08, 0.07, h + 0.08, WIN("brick"))
    hip(b, -w * 0.3, z - d / 2 - 0.03, h + 0.08, 0.08, 0.07, 0.04, SLATE, overhang=0.01)
    door(b, -w * 0.3, z - d / 2 - 0.065, 0.035, 0.07, frame=STONE_TRIM, leaf=C((0.2, 0.3, 0.25)))
    b.chunk("Stack")
    chimney_h = H * 1.4 + 0.2
    cx, cz = W * 0.34, -D * 0.25
    b.cyl((cx, 0, cz), 0.1, 0.05, BRICK_PHOTO, segs=12)
    b.cyl((cx, 0.05, cz), 0.075, chimney_h - 0.05, BRICK_PHOTO, segs=16, dia_top=0.055)
    for k in range(1, 4):
        y = chimney_h * k / 4
        b.cyl((cx, y, cz), 0.077 - 0.02 * y / chimney_h, 0.01, STONE_TRIM, segs=16)
    b.cyl((cx, chimney_h, cz), 0.065, 0.02, DARK, segs=16)
    b.chunk("Dock")
    b.box((W * 0.05, 0.02, z - d / 2 - 0.02), (w * 0.3, 0.04, 0.04), STONE_TRIM)
    b.box((W * 0.05, 0.08, z - d / 2 - 0.004), (w * 0.24, 0.08, 0.006), P("metal", (0.6, 0.62, 0.65)))


def _tooth(b, prof, z, d):
    from mathutils import Vector
    (xa, ya), (xb, yb), (xc, yc) = prof
    z0, z1 = z - d / 2, z + d / 2
    glass = GLASS
    slope = R("seam", (0.62, 0.64, 0.66))
    # vertical glazed face (x = xa), slope from (xc, yc) down to (xb, yb), and end triangles.
    f = b.poly([(xa, ya, z0), (xa, ya, z1), (xa, yc, z1), (xa, yc, z0)], glass)
    _face_out(b, f, ((xa + xb) / 2, (ya + yc) / 2, z))
    f = b.poly([(xc, yc, z0), (xc, yc, z1), (xb, yb, z1), (xb, yb, z0)], slope)
    _face_out(b, f, ((xa + xb) / 2, ya, z))
    for zz in (z0, z1):
        f = b.poly([(xa, ya, zz), (xb, yb, zz), (xc, yc, zz)], P("brick"))
        _face_out(b, f, ((xa + xb) / 2, (ya + yc) / 2, z))


def white_house(b, W, D, H):
    """Pennsylvania: a white stone mansion with wings, a portico, a balustraded roof and a flag."""
    h = H * 0.75
    w, d = W * 0.95, D * 0.6
    stone = WIN("stone", (0.97, 0.97, 0.95))
    walls(b, 0, 0, w * 0.5, d, h, stone)
    for sx in (-1, 1):
        walls(b, sx * w * 0.37, d * 0.08, w * 0.26, d * 0.8, h * 0.82, stone)
        cornice(b, sx * w * 0.37, d * 0.08, w * 0.26, d * 0.8, h * 0.82, WHITE, out=0.008, h=0.018)
        flat_roof(b, sx * w * 0.37, d * 0.08, w * 0.26, d * 0.8, h * 0.82, parapet=0.0, hatch=False)
    cornice(b, 0, 0, w * 0.5, d, h + 0.01, WHITE)
    flat_roof(b, 0, 0, w * 0.5, d, h + 0.01, parapet=0.0, hatch=False)
    b.chunk("Balustrade")
    for side in range(4):
        span = w * 0.5 if side % 2 == 0 else d
        depth = d if side % 2 == 0 else w * 0.5
        prev = b.push((0, 0, 0), side * 90)
        n = int(span / 0.02)
        for k in range(n + 1):
            b.box((-span / 2 + k * span / n, h + 0.022, -depth / 2 + 0.006), (0.005, 0.022, 0.005), WHITE)
        b.box((0, h + 0.035, -depth / 2 + 0.006), (span, 0.006, 0.01), WHITE)
        b.pop(prev)
    b.chunk("Portico")
    portico(b, -d / 2, w * 0.34, h * 0.8, 4, WHITE, depth=0.065)
    door(b, 0, -d / 2, 0.035, 0.075, frame=WHITE, leaf=DOOR)
    b.chunk("Flag")
    flagpole(b, 0, h + 0.01, d * 0.1, 0.2, RED, C((0.15, 0.25, 0.6)))
    b.chunk("Lawn")
    b.cyl((0, 0, -D * 0.48), 0.1, 0.02, WHITE, segs=16)
    b.cyl((0, 0.002, -D * 0.48), 0.085, 0.02, WATER, segs=16)
    b.cyl((0, 0.02, -D * 0.48), 0.012, 0.04, WHITE, segs=8)


def luxury_tower(b, W, D, H):
    """Park Place: a blue glass luxury tower with white balcony slabs, glass rails and a roof garden with a pool."""
    t = H * 1.3 + 0.25
    w, d = W * 0.7, D * 0.7
    walls(b, 0, 0, w, d, t, mat_name_grid((0.78, 0.88, 1.0)))
    b.chunk("Balconies")
    y = 0.15
    while y < t - 0.05:
        b.box((0, y, 0), (w + 0.04, 0.01, d + 0.04), WHITE, bevel=0.002)
        b.box((0, y + 0.018, 0), (w + 0.04, 0.026, d + 0.04), C((0.7, 0.85, 0.95), 0.2, 0.9), open_bottom=True)
        y += 0.11
    b.chunk("Crown")
    b.box((0, t + 0.006, 0), (w + 0.03, 0.012, d + 0.03), WHITE)
    b.box((0, t + 0.014, 0), (w, 0.006, d), C((0.32, 0.6, 0.3), 0, 0.2))
    b.box((w * 0.15, t + 0.018, -d * 0.1), (w * 0.4, 0.006, d * 0.35), WATER)
    for x, z in ((-w * 0.3, d * 0.3), (-w * 0.3, -d * 0.2), (w * 0.3, d * 0.3)):
        tree(b, x, z, 0.08, kind=0, y=t + 0.016)
    b.box((-w * 0.1, t + 0.05, d * 0.2), (w * 0.4, 0.07, d * 0.3), mat_name_grid((0.78, 0.88, 1.0)))
    b.box((-w * 0.1, t + 0.088, d * 0.2), (w * 0.44, 0.008, d * 0.34), WHITE)
    b.chunk("Lobby")
    b.box((0, 0.06, -d / 2 - 0.035), (w * 0.6, 0.008, 0.07), WHITE)
    b.box((0, 0.03, -d / 2 - 0.004), (w * 0.4, 0.06, 0.006), GLASS)
    tree(b, -W * 0.4, -D * 0.38, 0.09, kind=2)


def mat_name_grid(c):
    from city_core import mat_name
    return mat_name("G", "grid", c)


def casino(b, W, D, H):
    """Boardwalk: a cream stucco casino with a gilded dome on a drum, red marquee with bulbs, flags and a boardwalk."""
    h, w, d = H * 1.1, W * 0.9, D * 0.75
    cream = (0.98, 0.94, 0.84)
    walls(b, 0, 0, w, d, h, WIN("stucco", cream))
    cornice(b, 0, 0, w, d, h + 0.012, GOLD)
    flat_roof(b, 0, 0, w, d, h + 0.012, parapet=0.015, wall=P("stucco", cream), hatch=False)
    b.chunk("Dome")
    dome = W * 0.5
    b.cyl((0, h + 0.012, 0), dome * 0.8, 0.05, P("stucco", cream), segs=20)
    for k in range(10):
        a = k / 10 * math.tau
        b.box((math.cos(a) * dome * 0.4, h + 0.04, math.sin(a) * dome * 0.4), (0.008, 0.05, 0.008), GOLD)
    b.ball((0, h + 0.062, 0), (dome * 0.82, dome * 0.85, dome * 0.82), GOLD, segs=24, rings=12, half=True)
    b.cyl((0, h + 0.062 + dome * 0.42, 0), 0.02, 0.03, GOLD, segs=8)
    b.ball((0, h + 0.1 + dome * 0.42, 0), (0.025, 0.025, 0.025), GOLD, segs=8, rings=6)
    b.chunk("Marquee")
    m = min(0.16, h * 0.5)
    front = -d / 2
    b.box((0, m, front - 0.05), (w * 0.8, 0.06, 0.1), RED, bevel=0.004)
    for k in range(10):
        b.ball((-w * 0.38 + k * w * 0.76 / 9, m - 0.034, front - 0.098), (0.012, 0.012, 0.012), LAMP, segs=6, rings=4)
    b.box((0, m, front - 0.101), (w * 0.6, 0.03, 0.002), GOLD)
    columns(b, front - 0.09, w * 0.7, m - 0.03, 4, GOLD, entablature=False)
    shopfront(b, 0, front, w * 0.7, m - 0.04, frame=GOLD, door_x=0)
    b.chunk("Flags")
    for sx in (-1, 1):
        flagpole(b, sx * w * 0.42, h + 0.012, -d * 0.4, 0.12, RED if sx < 0 else C((0.15, 0.25, 0.6)))
    b.chunk("Boardwalk")
    b.box((0, 0.006, -D * 0.47), (W, 0.012, 0.1), P("planks", (0.55, 0.40, 0.26)))
    for k in range(5):
        lamp_post(b, -W * 0.45 + k * W * 0.225, -D * 0.53, 0.1)


BUILDERS = {
    1: diner, 3: row_houses, 6: pagoda, 8: barn, 9: colonial, 11: townhouse, 13: capitol, 14: manor,
    16: church, 18: music_hall, 19: art_deco, 21: stable, 23: racing_garage, 24: chicago_towers, 26: lighthouse,
    27: cottage, 29: gardens, 31: surf_motel, 32: mill, 34: white_house, 37: luxury_tower, 39: casino,
}


def build(index):
    """{"L0": Builder, ..., "L5": Builder} for one property."""
    groups = {}
    for level in range(6):
        W_, D_, H_ = size(index, level)
        b = Builder()
        BUILDERS[index](b, W_, D_, H_)
        groups["L%d" % level] = b
    return groups

"""
Downtown: a New York style skyline, plus the shops on the tiles that aren't properties.
One model per CityView.Tower call, in build order.

towers.json is dumped from CityView's seeded layout (position, footprint w, height h, facade texture, tint, spire,
beacon), so each model stands on its own lot. Heights are raised for a grander skyline: the skyscrapers (h > 1.3)
by GRAND, the mid-rises by MID. The tallest get signature forms (a tapering glass spire, a stainless steel arched
crown, Art Deco wedding cakes, a gothic copper top, a slab with setbacks, a slanted roof on stilts, a pencil tower,
a campanile with clocks). The main mass of each tower is the chunk "Shaft"; its roof is where the web-swinger
anchors. Fronts face out toward the nearest board edge.

The first eight entries are the lots in front of Community Chest (2, 17, 33), Income Tax (4), Chance (7, 22, 36)
and Luxury Tax (38), each themed for its tile.
"""
import json, math, os
from city_core import Builder, mat_name, rot
from city_parts import *
from city_parts import _extrude

HERE = os.path.dirname(os.path.abspath(__file__))
GRAND, MID = 1.45, 1.15
SHOP_TILES = [2, 4, 7, 17, 22, 33, 36, 38]


def load():
    with open(os.path.join(HERE, "towers.json")) as f:
        return json.load(f)


def facing(x, z):
    """Yaw that turns a model's front (-Z) toward the nearest board edge from (x, z)."""
    if abs(z) >= abs(x):
        return 0.0 if z < 0 else 180.0
    return 90.0 if x < 0 else -90.0


def tint(t):
    return (t["r"], t["g"], t["b"])


def walls(b, w, h, mat, y=0.0, d=None, x=0.0, z=0.0):
    d = d or w
    b.box((x, y + h / 2, z), (w, h, d), mat, top=GRAVEL, open_bottom=True)


def each_side(b, fn, w=None):
    for side in range(4):
        prev = b.push((0, 0, 0), side * 90)
        fn(side)
        b.pop(prev)


def piers(b, w, y0, y1, mat, n=0, size=0.016, out=0.004, d=None):
    """Vertical piers at the corners of a w x d shaft and n more along each face."""
    d = d or w
    h = y1 - y0
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * (w / 2 - size / 2 + out), y0 + h / 2, sz * (d / 2 - size / 2 + out)), (size, h, size), mat)
    for side in range(4):
        span, depth = (w, d) if side % 2 == 0 else (d, w)
        prev = b.push((0, 0, 0), side * 90)
        for k in range(n):
            x = -span / 2 + span * (k + 1) / (n + 1)
            b.box((x, y0 + h / 2, -depth / 2 - out / 2), (size * 0.6, h, out * 2), mat)
        b.pop(prev)


def ledges(b, w, y0, y1, every, mat, out=0.006, h=0.008):
    y = y0 + every
    while y < y1 - every * 0.4:
        band(b, 0, 0, w, w, y, mat, out=out, h=h)
        y += every


def stone_base(b, w, h, stone, glass=GLASS, canopy=True):
    """A two-storey stone base with tall arched shop windows on every side and a canopy over the front door."""
    walls(b, w, h, P("stone", stone))
    def side(s):
        n = max(2, int(w / 0.12))
        for k in range(n):
            x = -w / 2 + w * (k + 0.5) / n
            b.box((x, h * 0.42, -w / 2 - 0.002), (w / n * 0.6, h * 0.62, 0.004), glass)
            b.ball((x, h * 0.73, -w / 2 - 0.002), (w / n * 0.6, w / n * 0.4, 0.004), glass, segs=10, rings=6, half=True)
    each_side(b, side)
    band(b, 0, 0, w, w, h, C(stone), out=0.01, h=0.016)
    if canopy:
        b.box((0, h * 0.5, -w / 2 - 0.035), (w * 0.4, 0.01, 0.07), C((0.18, 0.18, 0.2), 0.5, 0.5))
        b.box((0, h * 0.5 + 0.01, -w / 2 - 0.068), (w * 0.4, 0.012, 0.004), GOLD)


def mast(b, y, h, light=True):
    """An antenna mast with rings."""
    b.cyl((0, y, 0), 0.035, h * 0.15, METAL, segs=12)
    b.cyl((0, y + h * 0.15, 0), 0.016, h * 0.85, METAL, segs=8, dia_top=0.005)
    for k in (0.3, 0.5, 0.7):
        b.cyl((0, y + h * k, 0), 0.03, 0.006, METAL, segs=8)


# ---- signature towers ----

def one_wtc(b, t, H):
    """A square glass tower whose corners chamfer into eight tall triangles, on a podium, with a long spire."""
    w = t["w"] * 0.92
    glass = mat_name("G", "grid", (0.80, 0.88, 0.98))
    pod = H * 0.08
    b.chunk("Base")
    walls(b, w, pod, P("metal", (0.85, 0.87, 0.9)))
    each_side(b, lambda s: [b.box((-w / 2 + w * (k + 0.5) / 14, pod / 2, -w / 2 - 0.003), (0.004, pod, 0.006), METAL) for k in range(14)])
    b.box((0, pod * 0.3, -w / 2 - 0.004), (w * 0.4, pod * 0.5, 0.004), GLASS)
    b.chunk("Shaft")
    top = H * 0.86
    s0, s1 = w, w * 0.56
    bottom, upper = [], []
    for k in range(8):
        a = math.radians(-135 + 45 * k)
        corner = k % 2 == 0
        rb = s0 / 2 * (math.sqrt(2) if corner else 1)
        rt = s1 / 2 * (1 if corner else math.sqrt(2))
        bottom.append((math.cos(a) * rb, math.sin(a) * rb))
        upper.append((math.cos(a) * rt, math.sin(a) * rt))
    b.loft(bottom, upper, pod, top, glass, cap=GRAVEL)
    for (x0, z0), (x1, z1) in zip(bottom, upper):
        if abs(abs(x0) - abs(z0)) < 1e-4:
            pass
    b.chunk("Crown")
    r = s1 / 2 * math.sqrt(2)
    pts = [(math.cos(math.radians(-135 + 45 * k)) * (s1 / 2 * (1 if k % 2 == 0 else math.sqrt(2))),
            math.sin(math.radians(-135 + 45 * k)) * (s1 / 2 * (1 if k % 2 == 0 else math.sqrt(2)))) for k in range(8)]
    b.loft(pts, [(x * 0.9, z * 0.9) for x, z in pts], top, top + 0.05, P("metal", (0.88, 0.9, 0.92)), cap=GRAVEL)
    b.cyl((0, top + 0.05, 0), s1 * 0.5, 0.04, METAL, segs=8, smooth=False)
    mast(b, top + 0.09, H - top - 0.09 + 0.25)


def chrysler(b, t, H):
    """White brick tower with dark window stripes, steel eagles at the setback and a stainless arched crown with a needle."""
    w = t["w"] * 0.9
    brick = WIN("stone", (0.93, 0.93, 0.92))
    steel = C((0.86, 0.88, 0.92), 0.85, 0.75)
    b.chunk("Base")
    stone_base(b, w, 0.13, (0.82, 0.8, 0.76))
    b.chunk("Shaft")
    y1 = H * 0.58
    walls(b, w, y1 - 0.13, brick, y=0.13)
    piers(b, w, 0.13, y1, P("stone", (0.6, 0.6, 0.62)), n=3, size=0.012, out=0.003)
    band(b, 0, 0, w, w, y1, steel, out=0.008, h=0.014)
    b.box((0, y1 + 0.002, 0), (w - 0.004, 0.006, w - 0.004), GRAVEL)
    b.chunk("Upper")
    w2 = w * 0.76
    y2 = H * 0.74
    walls(b, w2, y2 - y1, brick, y=y1)
    piers(b, w2, y1, y2, P("stone", (0.6, 0.6, 0.62)), n=1, size=0.012, out=0.003)
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * (w2 / 2 + 0.02), y2 - 0.02, sz * (w2 / 2 + 0.02)), (0.04, 0.016, 0.016), steel, r=rot(0, 45 * sx * sz, 0))
    b.chunk("Crown")
    y = y2
    s = w2 * 0.92
    tiers = 6
    th = (H * 0.9 - y2) / tiers
    for k in range(tiers):
        b.box((0, y + th / 2, 0), (s, th, s), steel)
        def arch(side, s=s, y=y):
            b.ball((0, y + th, -s / 2 - 0.002), (s * 0.85, th * 1.6, 0.006), steel, segs=16, rings=8, half=True)
            for j in range(5):
                a = math.radians(30 + j * 30)
                b.box((math.cos(a) * s * 0.3, y + th + math.sin(a) * th * 0.6, -s / 2 - 0.006), (0.012, 0.018, 0.003), BLACK, r=rot(0, 0, j * 30 - 60))
        each_side(b, arch)
        y += th
        s *= 0.8
    b.cyl((0, y + th * 0.6, 0), s * 0.9, H * 0.05, steel, segs=8, dia_top=s * 0.3, smooth=False)
    b.cyl((0, y + th * 0.6 + H * 0.05, 0), 0.012, H - y, steel, segs=6, dia_top=0.002, smooth=False)


def wedding_cake(b, t, H, crown_kind=0):
    """An Art Deco limestone tower with three setbacks, fluted piers, gold bands and a finned crown."""
    w = t["w"] * 0.95
    # Limestone warmed or cooled by the lot's palette color, so neighbouring deco towers differ.
    stone = WIN("stone", tuple(0.6 * a + 0.4 * b_ for a, b_ in zip((0.95, 0.9, 0.8), tint(t))))
    pier = P("stone", (0.98, 0.95, 0.88))
    b.chunk("Base")
    stone_base(b, w, 0.12, (0.8, 0.76, 0.68))
    tiers = [(w, 0.52), (w * 0.8, 0.7), (w * 0.62, 0.83), (w * 0.45, 0.9)]
    y = 0.12
    for i, (tw, frac) in enumerate(tiers):
        b.chunk("Shaft" if i == 0 else "Tier%d" % i)
        y1 = H * frac
        walls(b, tw, y1 - y, stone, y=y)
        piers(b, tw, y, y1, pier, n=3 if i < 2 else 1, size=0.014, out=0.004)
        b.box((0, y1 + 0.006, 0), (tw + 0.01, 0.012, tw + 0.01), GOLD if i == len(tiers) - 1 else C((0.8, 0.76, 0.66)))
        b.box((0, y1 + 0.004, 0), (tw - 0.004, 0.008, tw - 0.004), GRAVEL)
        for sx in (-1, 1):
            for sz in (-1, 1):
                b.box((sx * tw / 2, y1 - 0.03, sz * tw / 2), (0.022, 0.06, 0.022), pier)
        y = y1
    b.chunk("Crown")
    s = tiers[-1][0]
    if crown_kind == 0:
        # Mooring mast: a flared drum and a needle.
        b.cyl((0, y + 0.012, 0), s * 0.6, H * 0.03, P("metal", (0.85, 0.87, 0.9)), segs=12)
        b.cyl((0, y + 0.012 + H * 0.03, 0), s * 0.75, 0.012, METAL, segs=12)
        b.cyl((0, y + 0.024 + H * 0.03, 0), s * 0.4, H * 0.03, P("metal", (0.85, 0.87, 0.9)), segs=12, dia_top=s * 0.3)
        mast(b, y + 0.024 + H * 0.06, H - y - H * 0.06 + 0.2)
    elif crown_kind == 1:
        for k in range(4):
            fs = s * (0.85 - k * 0.18)
            b.box((0, y + 0.02 + k * 0.05, 0), (fs, 0.05, fs), GOLD if k % 2 else P("stone", (0.98, 0.95, 0.88)))
        b.cyl((0, y + 0.22, 0), s * 0.3, max(0.1, H - y - 0.2), GOLD, segs=4, dia_top=0.004, smooth=False, r=rot(0, 45, 0))
    else:
        # A gilded copper pyramid with a lantern, like New York Life's.
        hip(b, 0, 0, y + 0.012, s, s, s * 0.85, R("seam", (0.48, 0.74, 0.62)), overhang=0.01)
        b.cyl((0, y + s * 0.6, 0), 0.05, 0.06, GOLD, segs=8)
        spire(b, 0, y + s * 0.6 + 0.06, 0, 0.05, 0.12, GOLD, segs=8)


def gothic(b, t, H):
    """A cream terracotta gothic tower: turrets at the setback, a green copper pyramid roof with pinnacles and a lantern."""
    w = t["w"] * 0.92
    terra = WIN("stone", (0.97, 0.93, 0.84))
    trim = P("stone", (0.99, 0.97, 0.9))
    copper = R("seam", (0.48, 0.74, 0.62))
    b.chunk("Base")
    stone_base(b, w, 0.12, (0.88, 0.84, 0.74))
    b.chunk("Shaft")
    y1 = H * 0.6
    walls(b, w, y1 - 0.12, terra, y=0.12)
    piers(b, w, 0.12, y1, trim, n=4, size=0.012, out=0.004)
    cornice(b, 0, 0, w, w, y1 + 0.012, C((0.95, 0.9, 0.8)))
    b.box((0, y1 + 0.004, 0), (w - 0.004, 0.008, w - 0.004), copper)
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.cyl((sx * w * 0.42, y1, sz * w * 0.42), 0.05, 0.1, trim, segs=8)
            spire(b, sx * w * 0.42, y1 + 0.1, sz * w * 0.42, 0.06, 0.1, copper, segs=8)
    b.chunk("Upper")
    w2 = w * 0.66
    y2 = H * 0.8
    walls(b, w2, y2 - y1, terra, y=y1)
    piers(b, w2, y1, y2, trim, n=2, size=0.012, out=0.004)
    cornice(b, 0, 0, w2, w2, y2 + 0.012, C((0.95, 0.9, 0.8)))
    b.chunk("Roof")
    hip(b, 0, 0, y2 + 0.012, w2, w2, H * 0.12, copper, overhang=0.012, soffit=C((0.95, 0.9, 0.8)))
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.cyl((sx * w2 * 0.46, y2 + 0.012, sz * w2 * 0.46), 0.024, 0.04, trim, segs=6)
            spire(b, sx * w2 * 0.46, y2 + 0.052, sz * w2 * 0.46, 0.028, 0.08, copper, segs=6)
    ly = y2 + 0.012 + H * 0.12
    b.cyl((0, ly - 0.02, 0), 0.07, 0.06, trim, segs=8)
    spire(b, 0, ly + 0.04, 0, 0.08, H - ly - 0.04, copper, segs=8)
    b.ball((0, H + 0.005, 0), (0.016, 0.016, 0.016), GOLD, segs=8, rings=6)


def rock_slab(b, t, H):
    """A slender limestone slab, broad to the front, stepping back at the sides, with an observation deck on top."""
    w = t["w"] * 0.95
    d = w * 0.5
    lime = P("stone", (0.88, 0.85, 0.78))
    stripe = C((0.2, 0.22, 0.26), 0.3, 0.6)
    b.chunk("Base")
    walls(b, w, 0.11, P("stone", (0.8, 0.77, 0.7)), d=w * 0.8)
    b.box((0, 0.06, -w * 0.4 - 0.003), (w * 0.7, 0.08, 0.004), GLASS)
    b.box((0, 0.11, -w * 0.4 - 0.004), (w * 0.3, 0.012, 0.004), GOLD)
    steps_ = [(1.0, 0.45), (0.86, 0.68), (0.74, 0.86), (0.64, 1.0)]
    y = 0.11
    for i, (f, frac) in enumerate(steps_):
        b.chunk("Shaft" if i == 0 else "Step%d" % i)
        sw = w * f
        y1 = H * frac
        walls(b, sw, y1 - y, lime, y=y, d=d)
        n = max(3, int(sw / 0.035))
        for k in range(n):
            x = -sw / 2 + sw * (k + 0.5) / n
            for zz in (-d / 2 - 0.002, d / 2 + 0.002):
                b.box((x, (y + y1) / 2, zz), (sw / n * 0.45, y1 - y, 0.004), stripe)
        b.box((0, y1 + 0.004, 0), (sw - 0.004, 0.008, d - 0.004), GRAVEL)
        y = y1
    b.chunk("Deck")
    sw = w * steps_[-1][0]
    for zz in (-d / 2, d / 2):
        b.box((0, H + 0.02, zz), (sw, 0.03, 0.004), C((0.7, 0.85, 0.95), 0.2, 0.9))
    b.box((0, H + 0.04, 0), (sw * 0.4, 0.07, d * 0.6), lime)
    b.box((0, H + 0.08, 0), (sw * 0.44, 0.008, d * 0.64), GRAVEL)
    antenna(b, sw * 0.3, H + 0.008, 0, 0.12, light=False)


def citi(b, t, H):
    """A banded aluminum and glass tower raised on four stilts at mid-side, with a 45-degree slanted top."""
    w = t["w"] * 0.92
    glass = mat_name("O", "office", (0.7, 0.75, 0.82))
    alu = C((0.86, 0.87, 0.88), 0.6, 0.5)
    stilt = H * 0.08
    b.chunk("Base")
    for side in range(4):
        prev = b.push((0, 0, 0), side * 90)
        b.box((0, stilt / 2, -w / 2 + 0.06), (0.1, stilt, 0.12), P("stone", (0.85, 0.85, 0.85)))
        b.pop(prev)
    b.box((0, stilt / 2, 0), (w * 0.4, stilt, w * 0.4), GLASS)
    b.chunk("Shaft")
    rise = w * 0.95
    top = H - rise
    walls(b, w, top - stilt, glass, y=stilt)
    b.box((0, stilt - 0.004, 0), (w, 0.008, w), alu)
    y = stilt + 0.05
    while y < top:
        band(b, 0, 0, w, w, y, alu, out=0.002, h=0.022)
        y += 0.05
    b.chunk("Crown")
    _extrude(b, [(w / 2, 0), (-w / 2, 0), (-w / 2, rise)], w, glass, x=0, z=0, along_z=False)
    for side in (-1, 1):
        b.poly([(side * w / 2, top, -w / 2), (side * w / 2, top, w / 2), (side * w / 2, top + rise, w / 2)], alu)
    b.box((0, top + rise * 0.5, -0.002), (w + 0.004, 0.006, math.hypot(w, rise) + 0.004), alu, r=rot(-math.degrees(math.atan2(rise, w)), 0, 0))


def pencil(b, t, H):
    """A super-slender square tower: a white concrete grid of big square windows, open plant floors, a flat top."""
    w = t["w"] * 0.62
    glass = C((0.18, 0.24, 0.3), 0.4, 0.85)
    concrete = C((0.93, 0.93, 0.91), 0.0, 0.3)
    b.chunk("Base")
    walls(b, t["w"] * 0.85, 0.09, P("stone", (0.85, 0.84, 0.8)))
    b.box((0, 0.045, -t["w"] * 0.425 - 0.003), (t["w"] * 0.6, 0.06, 0.004), GLASS)
    b.chunk("Shaft")
    walls(b, w - 0.006, H - 0.09, glass, y=0.09)
    floor = 0.09
    y = 0.09
    k = 0
    while y < H - 0.01:
        mech = k % 12 == 11
        band(b, 0, 0, w - 0.006, w - 0.006, y + 0.004, DARK if mech else concrete, out=0.003, h=0.008 if not mech else floor)
        y += floor
        k += 1
    for side in range(4):
        prev = b.push((0, 0, 0), side * 90)
        for c in range(5):
            x = -w / 2 + w * c / 4
            b.box((x, (0.09 + H) / 2, -w / 2), (0.01, H - 0.09, 0.008), concrete)
        b.pop(prev)
    b.box((0, H + 0.006, 0), (w + 0.006, 0.012, w + 0.006), concrete)


def campanile(b, t, H):
    """A white marble campanile tower with clock faces near the top, an open loggia and a gold-tipped pyramid."""
    w = t["w"] * 0.85
    marble = WIN("stone", (0.97, 0.97, 0.95))
    b.chunk("Base")
    stone_base(b, t["w"] * 0.95, 0.12, (0.9, 0.9, 0.88))
    b.chunk("Shaft")
    y1 = H * 0.78
    walls(b, w, y1 - 0.12, marble, y=0.12)
    piers(b, w, 0.12, y1, P("stone", (1, 1, 0.97)), n=0, size=0.03, out=0.008)
    b.chunk("Clock")
    cy = y1 - w * 0.4
    def clock(side):
        b.cyl((0, cy, -w / 2 - 0.004), w * 0.55, 0.006, WHITE, segs=24, r=rot(90, 0, 0), smooth=False)
        b.cyl((0, cy, -w / 2 - 0.008), w * 0.6, 0.004, GOLD, segs=24, r=rot(90, 0, 0), smooth=False)
        b.box((0, cy + w * 0.09, -w / 2 - 0.012), (0.008, w * 0.18, 0.003), BLACK)
        b.box((w * 0.06, cy, -w / 2 - 0.012), (w * 0.13, 0.008, 0.003), BLACK)
    each_side(b, clock)
    cornice(b, 0, 0, w, w, y1 + 0.014, WHITE)
    b.chunk("Loggia")
    y2 = y1 + 0.014
    lh = H * 0.07
    b.box((0, y2 + lh / 2, 0), (w * 0.7, lh, w * 0.7), DARK)
    for sx in (-1, 1):
        for k in range(4):
            x = -w * 0.42 + k * w * 0.28
            b.cyl((x, y2, sx * w * 0.42), 0.018, lh, WHITE, segs=8)
            b.cyl((sx * w * 0.42, y2, x), 0.018, lh, WHITE, segs=8)
    b.box((0, y2 + lh + 0.008, 0), (w + 0.01, 0.016, w + 0.01), WHITE)
    b.chunk("Roof")
    ry = y2 + lh + 0.016
    hip(b, 0, 0, ry, w * 0.9, w * 0.9, H - ry - 0.12, GOLD, overhang=0.01)
    b.cyl((0, H - 0.13, 0), 0.06, 0.06, GOLD, segs=8)
    b.cyl((0, H - 0.07, 0), 0.02, 0.15, GOLD, segs=6, dia_top=0.002)


# ---- the rest of the skyline ----

def glass_tower(b, t, H, n):
    """A modern glass tower with metal piers and ledges, a terrace setback and a crown, sometimes with a spire."""
    w, tall = t["w"], H > 1.3
    glass = mat_name("G", "grid", tint(t))
    frame = C((0.82, 0.84, 0.86), 0.7, 0.6)
    lob = 0.1
    b.chunk("Base")
    walls(b, w - 0.024, lob, GLASS)
    each_side(b, lambda s: [b.box((-w / 2 + 0.012 + (w - 0.024) * k / 6, lob / 2, -w / 2 + 0.009), (0.008, lob, 0.008), frame) for k in range(7)])
    b.box((0, lob + 0.006, 0), (w, 0.012, w), frame)
    b.box((0, lob * 0.75, -w / 2 - 0.03), (w * 0.45, 0.008, 0.06), frame)
    b.chunk("Shaft")
    y1 = H * 0.7 if tall else H
    walls(b, w, y1 - lob - 0.012, glass, y=lob + 0.012)
    piers(b, w, lob, y1, frame, n=1 if w > 0.5 else 0, size=0.014)
    ledges(b, w, lob, y1, 0.33, frame, out=0.004, h=0.006)
    top_w, y = w, H
    if tall:
        band(b, 0, 0, w, w, y1 + 0.004, frame, out=0.006, h=0.012)
        b.box((0, y1 + 0.006, 0), (w - 0.004, 0.008, w - 0.004), GRAVEL)
        top_w = w * 0.72
        b.chunk("Upper")
        walls(b, top_w, H - y1, glass, y=y1)
        piers(b, top_w, y1, H, frame, n=0, size=0.012)
        each_side(b, lambda s: b.box((0, y1 + 0.022, -w / 2 + 0.006), (w - 0.012, 0.03, 0.003), C((0.7, 0.85, 0.95), 0.2, 0.9)))
    b.chunk("Crown")
    if tall and n % 2 == 0:
        for k in range(3):
            s = top_w * (0.86 - k * 0.2)
            b.box((0, y + 0.03 + k * 0.06, 0), (s, 0.06, s), P("metal", (0.85, 0.87, 0.9)))
            b.box((0, y + 0.062 + k * 0.06, 0), (s + 0.01, 0.006, s + 0.01), frame)
        y += 0.18
    elif tall:
        b.box((0, y + 0.01, 0), (top_w + 0.01, 0.02, top_w + 0.01), frame)
        b.cyl((0, y + 0.02, 0), top_w * 1.25, top_w * 0.5, P("metal", (0.85, 0.87, 0.9)), segs=4, dia_top=0.01, smooth=False, r=rot(0, 45, 0))
        y += top_w * 0.5
    else:
        flat_roof(b, 0, 0, top_w, top_w, y, parapet=0.02, wall=frame)
        penthouse(b, top_w, y, "plant")
    if t["spire"]:
        b.chunk("Spire")
        mast(b, y, 0.4)


def office_tower(b, t, H, n):
    """A stone-framed office tower: a columned base, piers up the glass, a heavy cornice and rooftop plant."""
    w, tall = t["w"], H > 1.3
    glass = mat_name("O", "office", tint(t))
    stone = P("stone", (0.9, 0.88, 0.84))
    lob = 0.12
    b.chunk("Base")
    stone_base(b, w, lob, (0.84, 0.82, 0.78))
    b.chunk("Shaft")
    y1 = H * 0.7 if tall else H
    walls(b, w, y1 - lob, glass, y=lob)
    piers(b, w, lob, y1, stone, n=2 if w > 0.5 else 1, size=0.02, out=0.006)
    top_w = w
    if tall:
        cornice(b, 0, 0, w, w, y1 + 0.012, stone, out=0.01, h=0.024)
        b.box((0, y1 + 0.004, 0), (w - 0.004, 0.008, w - 0.004), GRAVEL)
        top_w = w * 0.72
        b.chunk("Upper")
        walls(b, top_w, H - y1, glass, y=y1)
        piers(b, top_w, y1, H, stone, n=1, size=0.018, out=0.006)
    b.chunk("Roof")
    cornice(b, 0, 0, top_w, top_w, H + 0.014, stone, out=0.01, h=0.026)
    flat_roof(b, 0, 0, top_w, top_w, H + 0.014, parapet=0.015, wall=stone, hatch=False)
    penthouse(b, top_w, H + 0.014, "helipad" if tall and n % 2 == 0 else ("tank" if n % 3 == 0 else "plant"))
    if t["spire"]:
        antenna(b, top_w * 0.3, H + 0.014, top_w * 0.3, 0.3, light=False)


def penthouse(b, w, y, kind):
    """Rooftop machinery: louvered plant room and AC units, a water tank, or a helipad."""
    if kind == "tank":
        water_tank(b, w * 0.18, y, w * 0.12, dia=min(0.09, w * 0.3), h=min(0.08, w * 0.26))
        ac_unit(b, -w * 0.22, y, -w * 0.2, 0.045)
    elif kind == "helipad":
        # Its own chunk, so the helicopter can find the pad (CityModels.Helipads).
        b.chunk("Helipad")
        s = w * 0.78
        for sx in (-1, 1):
            for sz in (-1, 1):
                b.box((sx * s * 0.3, y + 0.02, sz * s * 0.3), (0.008, 0.04, 0.008), STEEL)
        b.box((0, y + 0.045, 0), (s, 0.01, s), C((0.36, 0.38, 0.4)))
        b.cyl((0, y + 0.05, 0), s * 0.8, 0.002, C((0.95, 0.8, 0.2)), segs=24, smooth=False)
        b.cyl((0, y + 0.051, 0), s * 0.74, 0.002, C((0.36, 0.38, 0.4)), segs=24, smooth=False)
        for sx in (-1, 1):
            b.box((sx * s * 0.12, y + 0.053, 0), (s * 0.05, 0.002, s * 0.36), WHITE)
        b.box((0, y + 0.053, 0), (s * 0.24, 0.002, s * 0.05), WHITE)
        b.chunk("Roof")
    else:
        pw = w * 0.5
        b.box((0, y + 0.04, w * 0.08), (pw, 0.08, pw * 0.8), P("metal", (0.78, 0.79, 0.8)))
        b.box((0, y + 0.084, w * 0.08), (pw + 0.01, 0.008, pw * 0.8 + 0.01), GRAVEL)
        for k in range(3):
            ac_unit(b, -w * 0.3 + k * w * 0.3, y, -w * 0.32, 0.04)


def prewar(b, t, H, n):
    """A prewar mid-rise in tiled cladding: shops with awnings, a bracketed cornice and a water tank on the roof."""
    w = t["w"]
    awn = [((0.75, 0.15, 0.13), WHITE), ((0.12, 0.42, 0.25), CREAM), ((0.15, 0.3, 0.6), WHITE), ((0.95, 0.65, 0.15), WHITE)][n % 4]
    ground = 0.1
    b.chunk("Base")
    walls(b, w, ground, P("stucco", (0.32, 0.3, 0.3)))
    each_side(b, lambda s: shopfront(b, 0, -w / 2, w * 0.8, ground - 0.01, frame=C((0.18, 0.18, 0.2)), door_x=w * 0.25))
    awning(b, 0, ground + 0.004, -w / 2, w * 0.8, 0.07, C(awn[0]), awn[1], stripes=7)
    b.chunk("Shaft")
    walls(b, w, H - ground, mat_name("T", "tiled", tint(t)), y=ground)
    band(b, 0, 0, w, w, ground + 0.004, STONE_TRIM, out=0.005, h=0.01)
    if H > 0.5:
        band(b, 0, 0, w, w, H * 0.75, STONE_TRIM, out=0.005, h=0.01)
    b.chunk("Roof")
    cornice(b, 0, 0, w, w, H + 0.016, STONE_TRIM, out=0.014, h=0.03)
    def brackets(side):
        k = int(w / 0.05)
        for i in range(k + 1):
            b.box((-w / 2 + i * w / k, H - 0.004, -w / 2 - 0.008), (0.008, 0.016, 0.014), STONE_TRIM)
    each_side(b, brackets)
    flat_roof(b, 0, 0, w, w, H + 0.016, parapet=0.012, hatch=True)
    water_tank(b, -w * 0.18, H + 0.016, w * 0.15, dia=min(0.1, w * 0.3), h=min(0.09, w * 0.26))
    chimney(b, w * 0.3, H + 0.016, -w * 0.25, 0.03, 0.05)


def brick_loft(b, t, H, n):
    """A brick loft with fire escapes on two faces, a corbelled cornice, a water tank and a stair hut."""
    w = t["w"]
    brick = WIN("brick", tint(t))
    b.chunk("Shaft")
    walls(b, w, H, brick)
    band(b, 0, 0, w, w, 0.11, STONE_TRIM, out=0.005, h=0.012)
    door(b, 0, -w / 2, 0.05, 0.085, frame=STONE_TRIM, leaf=C((0.15, 0.2, 0.18)))
    b.chunk("FireEscape")
    fire_escape(b, w * 0.18, -w / 2, w * 0.4, 0.0, H, floor=0.11)
    prev = b.push((0, 0, 0), 90)
    fire_escape(b, 0, -w / 2, w * 0.4, 0.0, H, floor=0.11)
    b.pop(prev)
    b.chunk("Roof")
    cornice(b, 0, 0, w, w, H + 0.018, P("brick"), out=0.01, h=0.026)
    flat_roof(b, 0, 0, w, w, H + 0.018, parapet=0.014, wall=P("brick"))
    water_tank(b, w * 0.18, H + 0.018, -w * 0.12, dia=min(0.1, w * 0.3), h=min(0.09, w * 0.26))
    b.box((-w * 0.2, H + 0.05, w * 0.18), (0.07, 0.065, 0.06), P("brick"))
    b.box((-w * 0.2, H + 0.087, w * 0.18), (0.076, 0.008, 0.066), GRAVEL)


# ---- the shops on the other tiles ----

def bank(b, t, H):
    """Community Chest: a little classical bank with a portico, and the treasure chest on its roof."""
    w = t["w"]
    d = w * 0.75
    b.chunk("Shaft")
    walls(b, w * 0.9, H, WIN("stone", (0.92, 0.9, 0.85)), d=d)
    cornice(b, 0, 0, w * 0.9, d, H + 0.014, WHITE)
    flat_roof(b, 0, 0, w * 0.9, d, H + 0.014, parapet=0.012, wall=WHITE, hatch=False)
    b.chunk("Portico")
    portico(b, -d / 2, w * 0.6, H * 0.75, 4, WHITE, depth=0.07)
    door(b, 0, -d / 2, 0.04, 0.08, frame=GOLD, leaf=C((0.15, 0.25, 0.45)))
    steps(b, 0, -d / 2 - 0.07, w * 0.6, n=2)
    b.chunk("Chest")
    y = H + 0.02
    wood = C((0.55, 0.32, 0.16))
    b.box((0, y + 0.04, 0), (0.16, 0.08, 0.1), wood, bevel=0.004)
    b.ball((0, y + 0.08, 0), (0.16, 0.08, 0.1), wood, segs=16, rings=8, half=True, r=rot(0, 0, 0))
    for x in (-0.05, 0.05):
        b.box((x, y + 0.06, 0), (0.014, 0.12, 0.104), GOLD)
    b.box((0, y + 0.07, -0.052), (0.03, 0.03, 0.006), GOLD)
    b.box((0, y + 0.05, -0.054), (0.05, 0.02, 0.004), C((0.55, 0.78, 0.95)))


def fortune(b, t, H):
    """Chance: an orange arcade and fortune parlor with a bulb-lit marquee and a giant question mark on the roof."""
    w = t["w"]
    d = w * 0.75
    orange = (0.96, 0.58, 0.18)
    b.chunk("Shaft")
    walls(b, w * 0.9, H, WIN("stucco", orange), d=d)
    cornice(b, 0, 0, w * 0.9, d, H + 0.012, C((0.85, 0.2, 0.15)))
    flat_roof(b, 0, 0, w * 0.9, d, H + 0.012, parapet=0.01, wall=C((0.85, 0.2, 0.15)), hatch=False)
    b.chunk("Marquee")
    m = 0.12
    b.box((0, m, -d / 2 - 0.04), (w * 0.8, 0.05, 0.08), C((0.85, 0.2, 0.15)), bevel=0.004)
    for k in range(10):
        b.ball((-w * 0.38 + k * w * 0.76 / 9, m + 0.03, -d / 2 - 0.078), (0.012, 0.012, 0.012), LAMP, segs=6, rings=4)
        b.ball((-w * 0.38 + k * w * 0.76 / 9, m - 0.03, -d / 2 - 0.078), (0.012, 0.012, 0.012), LAMP, segs=6, rings=4)
    shopfront(b, 0, -d / 2, w * 0.7, m - 0.04, frame=C((0.4, 0.1, 0.4)), door_x=0)
    b.chunk("Question")
    q = C((0.98, 0.42, 0.12), 0.1, 0.6)
    y = H + 0.03
    s = 0.065
    # The hook: a ring from the left round over the top and down the right, then the stem and the dot.
    for k in range(10):
        a = math.radians(200 - k * 26)
        b.box((math.cos(a) * s, y + 0.2 + math.sin(a) * s, 0), (0.035, 0.035, 0.03), q, r=rot(0, 0, math.degrees(a) + 90))
    b.box((s * 0.15, y + 0.11, 0), (0.035, 0.07, 0.03), q, r=rot(0, 0, 20))
    b.box((0, y + 0.06, 0), (0.035, 0.04, 0.03), q)
    b.ball((0, y + 0.015, 0), (0.04, 0.04, 0.032), q, segs=10, rings=8)
    b.box((0, y - 0.01, 0), (0.12, 0.02, 0.05), STEEL)


def tax_office(b, t, H):
    """Income Tax: a severe gray stone federal office with tall pilasters, a flag and a seal over the door."""
    w = t["w"]
    d = w * 0.75
    b.chunk("Shaft")
    walls(b, w * 0.92, H, WIN("stone", (0.74, 0.74, 0.74)), d=d)
    def pil(side):
        span = w * 0.92 if side % 2 == 0 else d
        depth = d if side % 2 == 0 else w * 0.92
        for k in range(7):
            b.box((-span / 2 + span * k / 6, H / 2, -depth / 2 - 0.006), (0.018, H, 0.012), P("stone", (0.82, 0.82, 0.82)))
    each_side(b, pil)
    cornice(b, 0, 0, w * 0.92, d, H + 0.016, C((0.8, 0.8, 0.8)), out=0.014, h=0.03)
    flat_roof(b, 0, 0, w * 0.92, d, H + 0.016, parapet=0.0, hatch=False)
    b.chunk("Front")
    door(b, 0, -d / 2 - 0.012, 0.06, 0.1, frame=C((0.3, 0.3, 0.32)), leaf=C((0.2, 0.2, 0.22)))
    b.cyl((0, 0.15, -d / 2 - 0.014), 0.06, 0.006, GOLD, segs=20, r=rot(90, 0, 0), smooth=False)
    b.cyl((0, 0.15, -d / 2 - 0.018), 0.045, 0.004, C((0.15, 0.25, 0.55)), segs=20, r=rot(90, 0, 0), smooth=False)
    steps(b, 0, -d / 2 - 0.012, w * 0.5, n=3)
    b.chunk("Flag")
    flagpole(b, w * 0.3, H + 0.016, 0, 0.22, RED, C((0.15, 0.25, 0.6)))


def jeweler(b, t, H):
    """Luxury Tax: a black and gold jewelry boutique with a diamond ring on the roof."""
    w = t["w"]
    d = w * 0.75
    black = C((0.08, 0.08, 0.09), 0.3, 0.7)
    b.chunk("Shaft")
    walls(b, w * 0.88, H, WIN("stone", (0.2, 0.2, 0.22)), d=d)
    cornice(b, 0, 0, w * 0.88, d, H + 0.012, GOLD)
    flat_roof(b, 0, 0, w * 0.88, d, H + 0.012, parapet=0.01, wall=black, hatch=False)
    b.chunk("Front")
    b.box((0, 0.07, -d / 2 - 0.006), (w * 0.8, 0.14, 0.01), black)
    for sx in (-1, 1):
        b.box((sx * w * 0.22, 0.065, -d / 2 - 0.012), (w * 0.26, 0.09, 0.004), C((0.9, 0.85, 0.7), 0.0, 0.9))
        b.ball((sx * w * 0.22, 0.06, -d / 2 - 0.016), (0.02, 0.02, 0.01), C((0.85, 0.92, 1.0), 0.2, 1.0), segs=8, rings=6)
    b.box((0, 0.06, -d / 2 - 0.012), (0.04, 0.1, 0.004), GOLD)
    b.box((0, 0.155, -d / 2 - 0.016), (w * 0.5, 0.025, 0.004), GOLD)
    awning(b, 0, 0.14, -d / 2 - 0.01, w * 0.8, 0.05, black, GOLD, stripes=8, drop=0.25)
    b.chunk("Ring")
    y = H + 0.02
    b.box((0, y + 0.005, 0), (0.08, 0.01, 0.05), black)
    b.torus((0, y + 0.075, 0), 0.06, 0.018, GOLD, segs=24, tube_segs=8, r=rot(90, 0, 0))
    gem = C((0.82, 0.93, 1.0), 0.3, 1.0)
    b.cyl((0, y + 0.135, 0), 0.016, 0.012, GOLD, segs=8)
    b.cyl((0, y + 0.147, 0), 0.03, 0.02, gem, segs=8, dia_top=0.06, smooth=False)
    b.cyl((0, y + 0.167, 0), 0.06, 0.014, gem, segs=8, dia_top=0.035, smooth=False)


SHOPS = {2: bank, 17: bank, 33: bank, 7: fortune, 22: fortune, 36: fortune, 4: tax_office, 38: jeweler}
SIGNATURE = [one_wtc, chrysler, lambda b, t, H: wedding_cake(b, t, H, 1), gothic, pencil, rock_slab, citi, campanile,
             lambda b, t, H: wedding_cake(b, t, H, 2)]
# The rest of the skyscrapers cycle through these, so the skyline is mostly setbacks and crowns, not plain boxes.
SKYLINE = [lambda b, t, H: wedding_cake(b, t, H, 2), "glass", gothic, lambda b, t, H: wedding_cake(b, t, H, 1), "office",
           rock_slab, lambda b, t, H: wedding_cake(b, t, H, 2), "glass", campanile, "office"]


def build():
    towers = load()
    # The tallest skyscrapers get the signature forms, tallest first.
    tall = sorted((n for n, t in enumerate(towers) if n >= len(SHOP_TILES) and t["h"] > 1.3), key=lambda n: -towers[n]["h"])
    signature = {n: SIGNATURE[i] for i, n in enumerate(tall[:len(SIGNATURE)])}
    for i, n in enumerate(tall[len(SIGNATURE):]):
        if not isinstance(SKYLINE[i % len(SKYLINE)], str):
            signature[n] = SKYLINE[i % len(SKYLINE)]
    groups = {}
    for n, t in enumerate(towers):
        b = Builder()
        prev = b.push((0, 0, 0), facing(t["x"], t["z"]))
        if n < len(SHOP_TILES):
            SHOPS[SHOP_TILES[n]](b, t, t["h"])
        else:
            H = t["h"] * (GRAND if t["h"] > 1.3 else MID)
            tex = t["tex"]
            if n in signature:
                signature[n](b, t, H)
            elif tex == "skyscraper_a":
                glass_tower(b, t, H, n)
            elif tex == "glass_office":
                office_tower(b, t, H, n)
            elif tex == "tiled_facade":
                prewar(b, t, H, n)
            else:
                brick_loft(b, t, H, n)
        b.pop(prev)
        groups["Tower_%02d" % n] = b
    return groups

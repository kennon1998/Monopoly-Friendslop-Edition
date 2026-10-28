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
        ornate_clock(b, (0, cy, -w / 2), w * 0.3, side)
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


def ornate_clock(b, center, r, side=0):
    """
    A detailed clock face on a wall (facing -Z): a stone surround with a small pediment and scrolls, a gold bezel
    with a beaded ring, a glowing ivory dial with twelve hour marks (longer at 12, 3, 6 and 9) and minute ticks,
    and black hands with a gold boss, each face showing a slightly different time.
    """
    x, y, z = center
    stone = C((0.78, 0.74, 0.66), 0.0, 0.3)
    dial = E((1.0, 0.96, 0.86))
    b.box((x, y, z - 0.004), (r * 2.5, r * 2.5, 0.008), stone, bevel=0.003)
    b.box((x, y, z - 0.0015), (r * 2.6, r * 2.6, 0.004), GOLD)
    b.box((x, y - r * 1.3, z - 0.009), (r * 2.7, 0.012, 0.012), stone)
    pediment(b, x, z - 0.006, y + r * 1.25, r * 2.6, r * 0.45, 0.012, stone)
    for sx in (-1, 1):
        b.ball((x + sx * r * 1.3, y - r * 1.05, z - 0.01), (0.014, 0.022, 0.01), stone, segs=8, rings=6)
    b.torus((x, y, z - 0.012), r * 1.04, r * 0.08, GOLD, segs=32, tube_segs=6, r=rot(90, 0, 0))
    b.cyl((x, y, z - 0.012), r * 2.0, 0.004, dial, segs=32, r=rot(90, 0, 0), smooth=False)
    for k in range(24):
        a = math.radians(k * 15)
        b.ball((x + math.sin(a) * r * 1.16, y + math.cos(a) * r * 1.16, z - 0.014), (0.006, 0.006, 0.004), GOLD, segs=6, rings=4)
    for k in range(60):
        a = math.radians(k * 6)
        quarter, hour = k % 15 == 0, k % 5 == 0
        length = r * (0.22 if quarter else 0.14 if hour else 0.05)
        width = 0.009 if quarter else 0.006 if hour else 0.0025
        rr = r * 0.88 - length / 2
        b.box((x + math.sin(a) * rr, y + math.cos(a) * rr, z - 0.0165), (width, length, 0.002), BLACK, r=rot(0, 0, -math.degrees(a)))
    # Gold plaques at the hours just inside the bezel, and a thin chapter ring inside the ticks.
    for k in range(12):
        a = math.radians(k * 30)
        b.box((x + math.sin(a) * r * 0.66, y + math.cos(a) * r * 0.66, z - 0.0168), (r * 0.09, r * 0.13, 0.002), GOLD, r=rot(0, 0, -math.degrees(a)))
    b.torus((x, y, z - 0.0165), r * 0.55, 0.0018, BLACK, segs=32, tube_segs=4, r=rot(90, 0, 0))
    # Hands: a slightly different time on each face (the city's clocks never quite agree).
    hours = math.radians(-(side * 95 + 70))
    minutes = math.radians(-(side * 140 + 30))
    for ang, length, width in ((hours, r * 0.5, 0.012), (minutes, r * 0.78, 0.008)):
        b.box((x - math.sin(ang) * length / 2, y + math.cos(ang) * length / 2, z - 0.019), (width, length, 0.003), BLACK, r=rot(0, 0, math.degrees(ang)))
    b.cyl((x, y, z - 0.021), 0.016, 0.004, GOLD, segs=12, r=rot(90, 0, 0))


def oval_tower(b, t, H):
    """
    An oblong skyscraper, unlike anything else on the skyline: an elliptical glass shaft about twice as long as it
    is deep, wrapped in white bands every few floors, with vertical fins up both long faces, a two-stage elliptical
    setback crown with a glowing ring, and a slender leaning mast.
    """
    w = t["w"] * 1.05
    rx, rz = w / 2, w * 0.28
    glass = mat_name("G", "grid", (0.72, 0.84, 0.95), 0.2, 0.8)
    white = C((0.95, 0.96, 0.97), 0.2, 0.5)
    segs = 28

    def ellipse(sx, sz):
        return [(math.cos(i / segs * math.tau) * sx, math.sin(i / segs * math.tau) * sz) for i in range(segs)]

    b.chunk("Base")
    b.prism(ellipse(rx * 1.12, rz * 1.25), 0.0, 0.1, P("stone", (0.88, 0.86, 0.82)), top=GRAVEL)
    b.box((0, 0.05, -rz * 1.25 - 0.004), (w * 0.4, 0.07, 0.01), C((0.3, 0.4, 0.5), 0.3, 0.8))
    b.chunk("Shaft")
    y1 = H * 0.82
    b.prism(ellipse(rx, rz), 0.1, y1, glass, top=GRAVEL)
    y = 0.1
    while y < y1 - 0.02:
        b.loft(ellipse(rx + 0.006, rz + 0.006), ellipse(rx + 0.006, rz + 0.006), y, y + 0.012, white)
        y += 0.12
    for sz in (-1, 1):
        for k in (-1, 0, 1):
            b.box((k * rx * 0.3, (0.1 + y1) / 2, sz * (rz * math.sqrt(1 - (k * 0.3) ** 2) + 0.006)), (0.012, y1 - 0.1, 0.014), white)
    b.chunk("Crown")
    y2 = y1 + H * 0.08
    b.prism(ellipse(rx * 0.78, rz * 0.8), y1, y2, glass, top=GRAVEL)
    b.loft(ellipse(rx * 0.8, rz * 0.82), ellipse(rx * 0.8, rz * 0.82), y2 - 0.012, y2, E((0.85, 0.95, 1.0)))
    y3 = y2 + H * 0.06
    b.prism(ellipse(rx * 0.52, rz * 0.56), y2, y3, glass, top=GRAVEL)
    b.loft(ellipse(rx * 0.54, rz * 0.58), ellipse(rx * 0.3, rz * 0.32), y3, y3 + H * 0.025, white)
    b.cyl((rx * 0.1, y3 + H * 0.02, 0), 0.016, H * 0.12, METAL, segs=8, dia_top=0.004, r=rot(0, 0, -6))
    b.ball((rx * 0.1 + H * 0.012, y3 + H * 0.14, 0), (0.014, 0.014, 0.014), BEACON, segs=8, rings=6)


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
    community_chest(b, H + 0.024, 0.2)


def community_chest(b, y, w):
    """
    The Community Chest from the board and cards: a blue chest with a domed lid, gold bands, corner caps, studs and a
    lock plate, its lid thrown open over a heap of gold coins and green bills, on a low gold-trimmed plinth.
    """
    d, h = w * 0.62, w * 0.42
    blue = C((0.16, 0.42, 0.86), 0.15, 0.55)
    blue_dark = C((0.10, 0.28, 0.64), 0.15, 0.5)
    gold = C((0.98, 0.78, 0.26), 0.85, 0.7)
    bill = C((0.45, 0.72, 0.42), 0.0, 0.35)
    b.box((0, y + 0.008, 0), (w * 1.12, 0.016, d * 1.2), blue_dark, bevel=0.003)
    b.box((0, y + 0.016, 0), (w * 1.13, 0.003, d * 1.21), gold)
    y += 0.017
    # The body, with a darker inset panel on each face.
    b.box((0, y + h / 2, 0), (w, h, d), blue, bevel=0.004)
    for z in (-1, 1):
        b.box((0, y + h / 2, z * (d / 2 + 0.0015)), (w * 0.78, h * 0.62, 0.003), blue_dark)
    for x in (-1, 1):
        b.box((x * (w / 2 + 0.0015), y + h / 2, 0), (0.003, h * 0.62, d * 0.7), blue_dark)
    # Gold bands round the body, caps on every corner, studs along the front.
    for x in (-0.3, 0.3):
        b.box((x * w, y + h / 2, 0), (w * 0.05, h + 0.004, d + 0.006), gold)
    b.box((0, y + 0.006, 0), (w + 0.006, 0.012, d + 0.006), gold)
    b.box((0, y + h - 0.004, 0), (w + 0.006, 0.008, d + 0.006), gold)
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * w / 2, y + h / 2, sz * d / 2), (0.014, h + 0.006, 0.014), gold, bevel=0.002)
            b.ball((sx * w / 2, y + h + 0.002, sz * d / 2), (0.016, 0.012, 0.016), gold, segs=8, rings=6)
    for k in range(9):
        b.ball((-w * 0.42 + k * w * 0.105, y + h - 0.004, -d / 2 - 0.003), (0.008, 0.008, 0.004), gold, segs=6, rings=4)
    # The lock: a gold plate with a dark keyhole.
    b.box((0, y + h * 0.62, -d / 2 - 0.004), (w * 0.16, h * 0.42, 0.006), gold, bevel=0.002)
    b.cyl((0, y + h * 0.62, -d / 2 - 0.0075), 0.012, 0.002, BLACK, segs=10, r=rot(90, 0, 0))
    b.box((0, y + h * 0.55, -d / 2 - 0.0075), (0.005, 0.014, 0.002), BLACK)
    # Treasure heaped inside: gold coins and bundles of bills spilling over the rim.
    top = y + h
    b.ball((0, top - 0.004, 0.004), (w * 0.86, 0.05, d * 0.8), gold, segs=16, rings=8, half=True)
    for k, (x, z, a) in enumerate(((-0.25, -0.1, 20), (0.2, 0.1, -30), (0.0, -0.15, 70), (0.33, -0.08, 5), (-0.36, 0.12, -50))):
        b.box((x * w, top + 0.016 + k * 0.002, z * d), (w * 0.3, 0.006, w * 0.15), bill, r=rot(8 if k % 2 else -6, a, 0))
    for k in range(12):
        ang = k * 0.52
        rr = 0.15 + (k % 3) * 0.06
        b.cyl((math.cos(ang) * rr * w, top + 0.018 + (k % 4) * 0.004, math.sin(ang) * rr * 0.55 * d), 0.016, 0.003, gold, segs=10,
              r=rot(15 * ((k % 3) - 1), k * 40, 20 * ((k % 2) - 0.5)))
    # The domed lid, hinged along the back edge and swung open (front up) so its curve and the treasure show.
    prev = b.push((0, top, d / 2), 0)
    b.offset = b.offset @ rot(58, 0, 0)
    b.ball((0, 0, -d / 2), (w, d * 0.75, d), blue, segs=24, rings=12, half=True)
    b.box((0, 0.003, -d / 2), (w, 0.006, d), blue_dark)
    for x in (-0.3, 0.3):
        b.ball((x * w, 0, -d / 2), (w * 0.05, d * 0.77, d * 1.02), gold, segs=16, rings=10, half=True)
    b.box((0, 0.004, -d + 0.003), (w + 0.004, 0.008, 0.008), gold)
    b.box((0, 0.014, -d - 0.002), (w * 0.12, 0.022, 0.006), gold, bevel=0.002)
    b.pop(prev)

def sweep(b, pts, radius, mat, segs=10):
    """A smooth round tube along a polyline of Unity points (the question mark's curl and stem)."""
    from mathutils import Vector
    bm = b.bm
    pts = [Vector(p) for p in pts]
    rings = []
    for i, p in enumerate(pts):
        tangent = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        side = tangent.cross(Vector((0, 0, 1)))
        if side.length < 1e-6:
            side = tangent.cross(Vector((1, 0, 0)))
        side.normalize()
        up = side.cross(tangent).normalized()
        ring = []
        for k in range(segs):
            a = k / segs * math.tau
            ring.append(bm.verts.new(b.offset @ (p + (side * math.cos(a) + up * math.sin(a)) * radius)))
        rings.append(ring)
    faces = []
    for i in range(len(rings) - 1):
        for k in range(segs):
            j = (k + 1) % segs
            faces.append(bm.faces.new((rings[i][k], rings[i][j], rings[i + 1][j], rings[i + 1][k])))
    faces.append(bm.faces.new(list(reversed(rings[0]))))
    faces.append(bm.faces.new(rings[-1]))
    bm.normal_update()
    for i in range(len(rings) - 1):
        for k in range(segs):
            f = faces[i * segs + k]
            axis = b.offset @ ((pts[i] + pts[i + 1]) / 2)
            if (f.calc_center_median() - axis).dot(f.normal) < 0:
                f.normal_flip()
    b._assign(set(faces), mat)
    b.current.smooth.update(faces[:-2])
    return faces


def onion_dome(b, x, y, z, dia, c1, c2):
    """A striped onion dome (alternating gores) with a gold finial and a little pennant."""
    h = dia * 1.25
    b.ball((x, y + h * 0.45, z), (dia, h, dia), c1, segs=16, rings=12)
    for k in range(4):
        b.ball((x, y + h * 0.45, z), (dia * 1.015, h * 1.01, dia * 0.2), c2, segs=12, rings=10, r=rot(0, k * 45, 0))
    b.cyl((x, y + h * 0.9, z), dia * 0.22, dia * 0.5, GOLD, segs=8, dia_top=0.002)
    b.ball((x, y + h * 0.96, z), (dia * 0.18, dia * 0.18, dia * 0.18), GOLD, segs=8, rings=6)


def fortune(b, t, H):
    """
    Chance: a carnival fortune palace. An orange stucco hall with arched windows under striped awnings; a tall curved
    showfront in magenta framing a round sign with a glowing ? ringed in bulbs; a bulb-lit marquee over the arched
    entrance with a crystal ball beside it; corner turrets with striped onion domes; and on the roof a giant glossy
    orange question mark, lined with lights, on a gold star-studded drum.
    """
    w = t["w"]
    d = w * 0.75
    hh = max(H, 0.3)
    orange = (0.97, 0.56, 0.16)
    red = C((0.86, 0.16, 0.14), 0.0, 0.45)
    magenta = C((0.78, 0.16, 0.52), 0.1, 0.5)
    purple = C((0.42, 0.16, 0.55), 0.1, 0.5)
    yellow = C((1.0, 0.82, 0.2), 0.1, 0.5)
    glow = E((1.0, 0.62, 0.15))
    b.chunk("Shaft")
    walls(b, w * 0.86, hh, WIN("stucco", orange), d=d)
    cornice(b, 0, 0, w * 0.86, d, hh + 0.012, red)
    flat_roof(b, 0, 0, w * 0.86, d, hh + 0.012, parapet=0.012, wall=red, hatch=False)
    # Striped awnings over the side windows and a band of purple at the base.
    for s in (-1, 1):
        prev = b.push((s * w * 0.43, 0, 0), s * 90)
        awning(b, 0, hh * 0.62, 0, d * 0.7, 0.05, red, yellow, stripes=7)
        b.pop(prev)
    b.box((0, 0.012, 0), (w * 0.88, 0.024, d + 0.004), purple)

    b.chunk("Front")
    fz = -d / 2 - 0.012
    # The showfront: a tall panel rising above the roof, its top a semicircle, in magenta with a gold rim.
    top = hh + w * 0.18
    b.box((0, top / 2, fz), (w * 0.62, top, 0.02), magenta)
    for k in range(13):
        a = math.pi * k / 12
        b.box((math.cos(a) * w * 0.31, top + math.sin(a) * w * 0.31 - 0.002, fz), (w * 0.09, 0.03, 0.02), magenta, r=rot(0, 0, math.degrees(a) - 90))
        b.ball((math.cos(a) * w * 0.33, top + math.sin(a) * w * 0.33, fz - 0.006), (0.014, 0.014, 0.014), LAMP, segs=6, rings=4)
    # The round sign: a gold ring of bulbs around a glowing ? on purple.
    sy = top + w * 0.02
    b.cyl((0, sy, fz - 0.011), w * 0.38, 0.004, purple, segs=28, r=rot(90, 0, 0), smooth=False)
    b.torus((0, sy, fz - 0.014), w * 0.19, 0.008, GOLD, segs=28, tube_segs=6, r=rot(90, 0, 0))
    for k in range(16):
        a = k * math.tau / 16
        b.ball((math.cos(a) * w * 0.19, sy + math.sin(a) * w * 0.19, fz - 0.022), (0.012, 0.012, 0.012), LAMP, segs=6, rings=4)
    qs = w * 0.07
    hook = [(math.cos(math.radians(a)) * qs, sy + qs * 0.5 + math.sin(math.radians(a)) * qs, fz - 0.018) for a in range(200, -80, -20)]
    end = hook[-1]
    stem = [end, (end[0] * 0.3, end[1] - qs * 0.35, fz - 0.018), (0, sy - qs * 0.55, fz - 0.018)]
    sweep(b, hook + stem[1:], 0.011, glow)
    b.ball((0, sy - qs * 0.95, fz - 0.018), (0.024, 0.024, 0.014), glow, segs=8, rings=6)
    # Pilasters with gold globes either side of the showfront.
    for s in (-1, 1):
        b.box((s * w * 0.33, hh * 0.5, fz - 0.006), (0.024, hh, 0.024), yellow)
        b.ball((s * w * 0.33, hh + 0.02, fz - 0.006), (0.03, 0.03, 0.03), GOLD, segs=10, rings=8)

    b.chunk("Entrance")
    # An arched doorway under a marquee lined with two rows of bulbs, a red carpet and a crystal ball on a stand.
    m = hh * 0.36
    b.box((0, m * 0.45, fz - 0.002), (w * 0.2, m * 0.9, 0.006), C((0.2, 0.08, 0.25)))
    for k in range(9):
        a = math.pi * k / 8
        b.box((math.cos(a) * w * 0.11, m * 0.9 + math.sin(a) * w * 0.11, fz - 0.006), (0.014, 0.016, 0.01), GOLD, r=rot(0, 0, math.degrees(a) - 90))
    b.box((0, m * 1.45, fz - 0.05), (w * 0.62, 0.035, 0.09), red, bevel=0.004)
    for k in range(13):
        x = -w * 0.29 + k * w * 0.58 / 12
        for yy in (m * 1.45 + 0.022, m * 1.45 - 0.022):
            b.ball((x, yy, fz - 0.096), (0.011, 0.011, 0.011), LAMP, segs=6, rings=4)
    b.box((0, 0.003, fz - 0.07), (w * 0.14, 0.004, 0.14), red)
    b.cyl((w * 0.2, 0, fz - 0.06), 0.02, 0.07, GOLD, segs=10)
    b.ball((w * 0.2, 0.09, fz - 0.06), (0.04, 0.04, 0.04), E((0.72, 0.5, 1.0)), segs=12, rings=8)

    b.chunk("Turrets")
    for s in (-1, 1):
        tx, tz = s * w * 0.4, -d * 0.36
        b.cyl((tx, 0, tz), w * 0.17, hh + 0.05, WIN("stucco", orange), segs=16)
        b.torus((tx, hh + 0.05, tz), w * 0.088, 0.008, red, segs=16, tube_segs=6)
        onion_dome(b, tx, hh + 0.05, tz, w * 0.17, red, yellow)

    b.chunk("Question")
    # On the roof, a giant glossy question mark lined with lights on a gold drum studded with stars.
    q = C((0.98, 0.42, 0.12), 0.25, 0.75)
    y = hh + 0.03
    b.cyl((0, hh + 0.012, d * 0.1), w * 0.36, 0.035, GOLD, segs=24)
    for k in range(8):
        a = k * math.tau / 8
        b.ball((math.cos(a) * w * 0.18, hh + 0.03, d * 0.1 + math.sin(a) * w * 0.18), (0.016, 0.016, 0.008), yellow, segs=6, rings=4, r=rot(0, -math.degrees(a) + 90, 0))
    s2 = w * 0.17
    yc = y + s2 * 2.3
    hook = [(math.cos(math.radians(a)) * s2, yc + math.sin(math.radians(a)) * s2, d * 0.1) for a in range(205, -80, -15)]
    end = hook[-1]
    stem = [(end[0] * 0.4, end[1] - s2 * 0.45, d * 0.1), (0, end[1] - s2 * 0.9, d * 0.1), (0, end[1] - s2 * 1.25, d * 0.1)]
    curve = hook + stem
    sweep(b, curve, s2 * 0.24, q, segs=14)
    for p in curve[::2]:
        b.ball((p[0], p[1], p[2] - s2 * 0.25), (0.012, 0.012, 0.012), LAMP, segs=6, rings=4)
    b.ball((0, y + s2 * 0.3, d * 0.1), (s2 * 0.55, s2 * 0.55, s2 * 0.55), q, segs=14, rings=10)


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
           rock_slab, lambda b, t, H: wedding_cake(b, t, H, 2), "glass", oval_tower, "office"]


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

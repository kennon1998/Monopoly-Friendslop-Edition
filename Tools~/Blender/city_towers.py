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
from mathutils import Matrix, Vector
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


GRANITE = C((0.3, 0.3, 0.32), 0.1, 0.5)
BRONZE = C((0.36, 0.26, 0.16), 0.6, 0.5)
WARM_GLOW = E((1.0, 0.86, 0.55))


def arch_head(b, x, y, z, w, h, mat, segs=8):
    """A flat half-ellipse w wide and h/2 tall on a wall at depth z, facing -Z (a window's arched head)."""
    pts = [(x + math.cos(math.pi * k / segs) * w / 2, y + math.sin(math.pi * k / segs) * h / 2, z) for k in range(segs + 1)]
    f = b.poly(pts, mat)
    if f.normal.dot(b.offset.to_3x3() @ Vector((0, 0, -1))) < 0:
        f.normal_flip()


def stone_base(b, w, h, stone, glass=GLASS, canopy=True):
    """
    A two-storey stone base on a granite plinth: tall arched shop windows with bronze sills on every side, and on
    the front bronze doors in a gold frame under a canopy with a gold fascia.
    """
    walls(b, w, h, P("stone", stone))
    band(b, 0, 0, w, w, 0.008, GRANITE, out=0.004, h=0.016)
    n = max(2, int(w / 0.12))
    def side(s):
        for k in range(n):
            x = -w / 2 + w * (k + 0.5) / n
            b.box((x, h * 0.42, -w / 2 - 0.002), (w / n * 0.6, h * 0.62, 0.004), glass)
            arch_head(b, x, h * 0.73, -w / 2 - 0.004, w / n * 0.6, w / n * 0.4, glass)
            b.box((x, h * 0.11, -w / 2 - 0.004), (w / n * 0.68, 0.006, 0.008), BRONZE)
    each_side(b, side)
    band(b, 0, 0, w, w, h, C(stone), out=0.01, h=0.016)
    if canopy:
        # The doors sit between the two middle windows (an even count leaves the center wall free).
        dw = min(0.05, w / n * 0.36) if n % 2 == 0 else w / n * 0.5
        b.box((0, h * 0.24 + 0.003, -w / 2 - 0.003), (dw + 0.01, h * 0.48 + 0.006, 0.006), GOLD)
        b.box((0, h * 0.22, -w / 2 - 0.0065), (dw, h * 0.44, 0.003), BRONZE)
        b.box((0, h * 0.5, -w / 2 - 0.035), (w * 0.4, 0.01, 0.07), C((0.18, 0.18, 0.2), 0.5, 0.5))
        b.box((0, h * 0.5 + 0.01, -w / 2 - 0.068), (w * 0.4, 0.012, 0.004), GOLD)


def _rod(b, p0, p1, dia, mat, segs=4):
    """A thin straight rod between two points of the current frame (edge trims, struts)."""
    a, d = Vector(p0), Vector(p1) - Vector(p0)
    up = Vector((0, 1, 0))
    axis = up.cross(d)
    r = Matrix.Rotation(up.angle(d), 4, axis.normalized()) if axis.length > 1e-9 else None
    b.cyl(tuple(a), dia, d.length, mat, segs=segs, smooth=False, r=r)


def _lights(b, pts, mat=BEACON, s=0.012):
    """Small aviation / marker lamps."""
    for p in pts:
        b.ball(p, (s, s, s), mat, segs=6, rings=4)


def _finials(b, w, y, mat=GOLD, d=None, base=0.016, h=0.04, inset=0.0):
    """Pointed finials on the four corners of a w x d roof edge at height y."""
    d = d or w
    for sx in (-1, 1):
        for sz in (-1, 1):
            spire(b, sx * (w / 2 - inset), y, sz * (d / 2 - inset), base, h, mat)


def _plant(b, w, y, n, light=True):
    """
    Rooftop machinery: a louvered penthouse (dark louver bands round it) with red aviation lamps on its corners and
    a pair of cooling towers, kept low so the roof line stays where it was.
    """
    pw, pd = w * 0.46, w * 0.36
    x0 = w * 0.1 * (1 if n % 2 else -1)
    plant = P("metal", (0.78, 0.79, 0.8))
    b.box((x0, y + 0.04, w * 0.1), (pw, 0.08, pd), plant)
    for k in range(3):
        band(b, x0, w * 0.1, pw, pd, y + 0.018 + k * 0.02, DARK, out=0.002, h=0.008)
    b.box((x0, y + 0.084, w * 0.1), (pw + 0.01, 0.008, pd + 0.01), GRAVEL)
    for k in (-1, 1):
        cx, cz = -x0 + k * w * 0.11, -w * 0.26
        b.cyl((cx, y, cz), 0.06, 0.05, C((0.72, 0.74, 0.76), 0.3, 0.4), segs=10)
        b.cyl((cx, y + 0.05, cz), 0.05, 0.006, DARK, segs=10, smooth=False)
    if light:
        _lights(b, [(x0 + sx * pw * 0.45, y + 0.094, w * 0.1 - pd * 0.4) for sx in (-1, 1)], s=0.01)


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
    b.box((0, pod * 0.3, -w / 2 - 0.0035), (w * 0.4, pod * 0.5, 0.003), GLASS)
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
    # Bright steel trims up the eight folded edges, so the twisting facets read from a distance.
    for (x0, z0), (x1, z1) in zip(bottom, upper):
        _rod(b, (x0, pod, z0), (x1, top, z1), 0.008, METAL)
    b.chunk("Crown")
    pts = [(math.cos(math.radians(-135 + 45 * k)) * (s1 / 2 * (1 if k % 2 == 0 else math.sqrt(2))),
            math.sin(math.radians(-135 + 45 * k)) * (s1 / 2 * (1 if k % 2 == 0 else math.sqrt(2)))) for k in range(8)]
    # A glass parapet lit from inside, then the steel ring that carries the spire.
    b.loft(pts, [(x * 0.97, z * 0.97) for x, z in pts], top, top + 0.03, E((0.85, 0.93, 1.0)))
    b.loft([(x * 0.97, z * 0.97) for x, z in pts], [(x * 0.9, z * 0.9) for x, z in pts], top + 0.03, top + 0.05,
           P("metal", (0.88, 0.9, 0.92)), cap=GRAVEL)
    b.cyl((0, top + 0.05, 0), s1 * 0.5, 0.04, METAL, segs=8, smooth=False)
    b.cyl((0, top + 0.05, 0), s1 * 0.56, 0.008, WHITE, segs=8, smooth=False)
    ms = H - top - 0.09 + 0.25
    mast(b, top + 0.09, ms)
    # Red aviation lamps up the spire, on its rings.
    _lights(b, [(0.017, top + 0.09 + ms * k, 0) for k in (0.3, 0.5, 0.7)] + [(-0.017, top + 0.09 + ms * 0.5, 0)], s=0.01)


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
    lit = E((1.0, 0.97, 0.88))
    for k in range(tiers):
        b.box((0, y + th / 2, 0), (s, th, s), steel)
        def arch(side, s=s, y=y):
            b.ball((0, y + th, -s / 2 - 0.002), (s * 0.85, th * 1.6, 0.006), steel, segs=16, rings=8, half=True)
            # The famous lit triangular windows in each sunburst arch.
            for j in range(5):
                a = math.radians(30 + j * 30)
                b.box((math.cos(a) * s * 0.3, y + th + math.sin(a) * th * 0.6, -s / 2 - 0.006), (0.012, 0.018, 0.003), lit, r=rot(0, 0, j * 30 - 60))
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
    trim = C((0.8, 0.76, 0.66))
    y = 0.12
    for i, (tw, frac) in enumerate(tiers):
        last = i == len(tiers) - 1
        b.chunk("Shaft" if i == 0 else "Tier%d" % i)
        y1 = H * frac
        walls(b, tw, y1 - y, stone, y=y)
        piers(b, tw, y, y1, pier, n=3 if i < 2 else 1, size=0.014, out=0.004)
        # A sculpted spandrel band a storey under each setback, and the setback's coping above it.
        band(b, 0, 0, tw, tw, y1 - 0.05, trim, out=0.003, h=0.01)
        b.box((0, y1 + 0.006, 0), (tw + 0.01, 0.012, tw + 0.01), GOLD if last else trim)
        if last:
            # The top storeys are floodlit: tall glowing slots either side of the middle pier.
            def slots(side, tw=tw, y1=y1):
                for x in (-tw * 0.25, tw * 0.25):
                    b.box((x, y1 - 0.1, -tw / 2 - 0.002), (tw * 0.14, 0.09, 0.004), WARM_GLOW)
            each_side(b, slots)
        for sx in (-1, 1):
            for sz in (-1, 1):
                b.box((sx * tw / 2, y1 - 0.03, sz * tw / 2), (0.022, 0.06, 0.022), pier)
        if not last:
            # Gilded finials on the buttresses at each setback corner.
            _finials(b, tw, y1 + 0.012, GOLD, base=0.018, h=0.05)
        y = y1
    b.chunk("Crown")
    s = tiers[-1][0]
    metal = P("metal", (0.85, 0.87, 0.9))
    if crown_kind == 0:
        # Empire State: a stepped crown of aluminum fins round a floodlit core, then the mooring mast.
        y0 = y + 0.012
        b.box((0, y0 + 0.03, 0), (s * 0.8, 0.06, s * 0.8), P("stone", (0.98, 0.95, 0.88)))
        b.box((0, y0 + 0.08, 0), (s * 0.58, 0.04, s * 0.58), WARM_GLOW)
        def fins(side):
            for k in range(-2, 3):
                b.box((k * s * 0.16, y0 + 0.07 - abs(k) * 0.012, -s * 0.4 - 0.004), (0.012, 0.14 - abs(k) * 0.024, 0.012), METAL)
            for k in (-1, 0, 1):
                b.box((k * s * 0.16, y0 + 0.11, -s * 0.29 - 0.004), (0.01, 0.07, 0.01), METAL)
        each_side(b, fins)
        y0 += 0.1
        b.cyl((0, y0, 0), s * 0.6, H * 0.03, metal, segs=12)
        b.cyl((0, y0 + H * 0.03, 0), s * 0.75, 0.012, METAL, segs=12)
        b.cyl((0, y0 + 0.012 + H * 0.03, 0), s * 0.4, H * 0.03, metal, segs=12, dia_top=s * 0.3)
        mb = y0 + 0.012 + H * 0.06
        mast(b, mb, H + 0.2 - mb)
    elif crown_kind == 1:
        for k in range(4):
            fs = s * (0.85 - k * 0.18)
            b.box((0, y + 0.02 + k * 0.05, 0), (fs, 0.05, fs), GOLD if k % 2 else P("stone", (0.98, 0.95, 0.88)))
            if k % 2 == 0:
                # Glowing slots in the stone steps between the gold ones.
                b.box((0, y + 0.02 + k * 0.05, 0), (fs * 0.6, 0.026, fs + 0.004), WARM_GLOW)
                b.box((0, y + 0.02 + k * 0.05, 0), (fs + 0.004, 0.026, fs * 0.6), WARM_GLOW)
            _finials(b, fs, y + 0.045 + k * 0.05, GOLD, base=0.012, h=0.03)
        b.cyl((0, y + 0.195, 0), s * 0.3, max(0.1, H - y - 0.2) + 0.025, GOLD, segs=4, dia_top=0.004, smooth=False, r=rot(0, 45, 0))
    elif crown_kind == 3:
        # An Art Deco lantern: an octagonal drum glowing between gold fins, a gold dome and a needle.
        y0 = y + 0.012
        b.cyl((0, y0, 0), s * 0.78, 0.03, P("stone", (0.98, 0.95, 0.88)), segs=8, smooth=False)
        b.cyl((0, y0 + 0.03, 0), s * 0.56, 0.11, WARM_GLOW, segs=8, smooth=False)
        for k in range(8):
            prev = b.push((0, 0, 0), k * 45 + 22.5)
            b.box((0, y0 + 0.085, -s * 0.28), (0.012, 0.11, s * 0.1), GOLD)
            b.pop(prev)
        b.cyl((0, y0 + 0.14, 0), s * 0.66, 0.012, GOLD, segs=8, smooth=False)
        b.ball((0, y0 + 0.152, 0), (s * 0.54, s * 0.44, s * 0.54), GOLD, segs=12, rings=8, half=True)
        ny = y0 + 0.152 + s * 0.22
        spire(b, 0, ny, 0, 0.03, max(0.06, H * 1.045 - ny), GOLD, segs=6)
    else:
        # A gilded copper pyramid with a glowing lantern, like New York Life's.
        hip(b, 0, 0, y + 0.012, s, s, s * 0.85, R("seam", (0.48, 0.74, 0.62)), overhang=0.01)
        b.cyl((0, y + s * 0.6, 0), 0.05, 0.05, WARM_GLOW, segs=8)
        b.cyl((0, y + s * 0.6 + 0.05, 0), 0.058, 0.01, GOLD, segs=8)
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
            b.cyl((sx * w * 0.42, y1 + 0.1, sz * w * 0.42), 0.058, 0.008, trim, segs=8)
            spire(b, sx * w * 0.42, y1 + 0.108, sz * w * 0.42, 0.06, 0.1, copper, segs=8)
    _gothic_pinnacles(b, w, y1 + 0.012, 4, trim)
    b.chunk("Upper")
    w2 = w * 0.66
    y2 = H * 0.8
    walls(b, w2, y2 - y1, terra, y=y1)
    piers(b, w2, y1, y2, trim, n=2, size=0.012, out=0.004)
    cornice(b, 0, 0, w2, w2, y2 + 0.012, C((0.95, 0.9, 0.8)))
    _gothic_pinnacles(b, w2, y2 + 0.012, 2, trim)
    b.chunk("Roof")
    rise = H * 0.12
    hip(b, 0, 0, y2 + 0.012, w2, w2, rise, copper, overhang=0.012, soffit=C((0.95, 0.9, 0.8)))
    # A gabled dormer with a lit window on each face of the copper roof.
    def dormer(side):
        f = 0.28
        zf = -(w2 / 2) * (1 - f) - 0.012
        dy = y2 + 0.012 + rise * f
        b.box((0, dy + 0.022, zf + 0.022), (0.05, 0.044, 0.044), trim)
        b.box((0, dy + 0.02, zf - 0.001), (0.026, 0.03, 0.002), WARM_GLOW)
        _extrude(b, [(-0.032, dy + 0.044), (0.032, dy + 0.044), (0, dy + 0.074)], 0.05, copper, x=0, z=zf + 0.022, along_z=True)
    each_side(b, dormer)
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.cyl((sx * w2 * 0.46, y2 + 0.012, sz * w2 * 0.46), 0.024, 0.04, trim, segs=6)
            spire(b, sx * w2 * 0.46, y2 + 0.052, sz * w2 * 0.46, 0.028, 0.08, copper, segs=6)
    ly = y2 + 0.012 + rise
    # The lantern: glowing windows between stone posts under a gold ring.
    b.cyl((0, ly - 0.02, 0), 0.07, 0.012, trim, segs=8, smooth=False)
    b.cyl((0, ly - 0.008, 0), 0.062, 0.04, WARM_GLOW, segs=8, smooth=False)
    for k in range(4):
        prev = b.push((0, 0, 0), k * 90 + 22.5)
        b.box((0, ly + 0.012, -0.031), (0.01, 0.04, 0.01), trim)
        b.pop(prev)
    b.cyl((0, ly + 0.032, 0), 0.074, 0.008, GOLD, segs=8, smooth=False)
    spire(b, 0, ly + 0.04, 0, 0.08, H - ly - 0.04, copper, segs=8)
    b.ball((0, H + 0.005, 0), (0.016, 0.016, 0.016), GOLD, segs=8, rings=6)


def _gothic_pinnacles(b, w, y, n, mat):
    """Small stone pinnacles over each pier along a gothic cornice (n per face, as piers() spaces them)."""
    def side(s):
        for k in range(n):
            x = -w / 2 + w * (k + 1) / (n + 1)
            b.box((x, y + 0.012, -w / 2 - 0.002), (0.016, 0.024, 0.016), mat)
            spire(b, x, y + 0.024, -w / 2 - 0.002, 0.018, 0.045, mat)
    each_side(b, side)


def rock_slab(b, t, H):
    """A slender limestone slab, broad to the front, stepping back at the sides, with an observation deck on top."""
    w = t["w"] * 0.95
    d = w * 0.5
    lime = P("stone", (0.88, 0.85, 0.78))
    stripe = C((0.2, 0.22, 0.26), 0.3, 0.6)
    b.chunk("Base")
    walls(b, w, 0.11, P("stone", (0.8, 0.77, 0.7)), d=w * 0.8)
    b.box((0, 0.06, -w * 0.4 - 0.003), (w * 0.7, 0.08, 0.004), GLASS)
    b.box((0, 0.11, -w * 0.4 - 0.002), (w * 0.3, 0.012, 0.004), GOLD)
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
    # The glowing red logo high on the broad faces, under the deck.
    for zz in (-1, 1):
        b.box((0, H - 0.07, zz * (d / 2 + 0.004)), (sw * 0.36, 0.05, 0.004), E((0.95, 0.18, 0.15)))
        b.box((0, H - 0.07, zz * (d / 2 + 0.0025)), (sw * 0.42, 0.064, 0.005), DARK)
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
    # _extrude builds its profile from y = 0, so lift the frame onto the shaft top (it used to sit buried at the base).
    prev = b.push((0, top, 0))
    _extrude(b, [(w / 2, 0), (-w / 2, 0), (-w / 2, rise)], w, glass, x=0, z=0, along_z=False)
    b.pop(prev)
    for side in (-1, 1):
        sx = side * (w / 2 + 0.0015)
        b.poly([(sx, top, -w / 2), (sx, top, w / 2), (sx, top + rise, w / 2)], alu)
    b.box((0, top + rise * 0.5, -0.002), (w + 0.004, 0.006, math.hypot(w, rise) + 0.004), alu, r=rot(-math.degrees(math.atan2(rise, w)), 0, 0))
    # Red aviation lamps on the two corners of the slanted top's peak.
    _lights(b, [(sx * w * 0.46, top + rise - 0.006, w / 2 - 0.01) for sx in (-1, 1)], s=0.012)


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
    b.chunk("Crown")
    # Red aviation lamps on the four corners of the flat top.
    _lights(b, [(sx * w * 0.44, H + 0.018, sz * w * 0.44) for sx in (-1, 1) for sz in (-1, 1)], s=0.012)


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
    _pediment(b, x, z - 0.006, y + r * 1.25, r * 2.6, r * 0.45, 0.012, stone)
    for sx in (-1, 1):
        b.ball((x + sx * r * 1.3, y - r * 1.05, z - 0.01), (0.014, 0.022, 0.01), stone, segs=8, rings=6)
    b.torus((x, y, z - 0.012), r * 1.04, r * 0.08, GOLD, segs=24, tube_segs=6, r=rot(90, 0, 0))
    b.cyl((x, y, z - 0.012), r * 2.0, 0.004, dial, segs=32, r=rot(90, 0, 0), smooth=False)
    for k in range(24):
        a = math.radians(k * 15)
        b.ball((x + math.sin(a) * r * 1.16, y + math.cos(a) * r * 1.16, z - 0.0095), (0.006, 0.006, 0.004), GOLD, segs=4, rings=3)
    for k in range(0, 60, 5):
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
    b.torus((x, y, z - 0.0165), r * 0.55, 0.0018, BLACK, segs=24, tube_segs=3, r=rot(90, 0, 0))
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
    b.loft(ellipse(rx * 0.8, rz * 0.82), ellipse(rx * 0.8, rz * 0.82), y2 - 0.012, y2 + 0.002, E((0.85, 0.95, 1.0)))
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
    b.box((0, lob * 0.75, -w / 2 - 0.024), (w * 0.45, 0.008, 0.072), frame)
    b.chunk("Shaft")
    y1 = H * 0.7 if tall else H
    walls(b, w, y1 - lob - 0.012, glass, y=lob + 0.012)
    piers(b, w, lob, y1, frame, n=1 if w > 0.5 else 0, size=0.014)
    ledges(b, w, lob, y1, 0.33, frame, out=0.004, h=0.006)
    top_w, y = w, H
    if tall:
        band(b, 0, 0, w, w, y1 + 0.004, frame, out=0.006, h=0.012)
        b.box((0, y1 + 0.007, 0), (w - 0.004, 0.008, w - 0.004), GRAVEL)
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
    # Stone spandrel bands every few floors tie the piers together.
    ledges(b, w, lob, y1 - 0.06, 0.22, stone, out=0.005, h=0.008)
    top_w = w
    if tall:
        cornice(b, 0, 0, w, w, y1 + 0.012, stone, out=0.01, h=0.024)
        b.box((0, y1 + 0.004, 0), (w - 0.004, 0.008, w - 0.004), GRAVEL)
        _finials(b, w + 0.01, y1 + 0.012, stone, base=0.022, h=0.04, inset=0.012)
        top_w = w * 0.72
        b.chunk("Upper")
        walls(b, top_w, H - y1, glass, y=y1)
        piers(b, top_w, y1, H, stone, n=1, size=0.018, out=0.006)
        ledges(b, top_w, y1, H - 0.06, 0.22, stone, out=0.005, h=0.008)
    b.chunk("Roof")
    cornice(b, 0, 0, top_w, top_w, H + 0.014, stone, out=0.01, h=0.026)
    flat_roof(b, 0, 0, top_w, top_w, H + 0.014, parapet=0.015, wall=stone, hatch=False)
    kind = "helipad" if tall and n % 2 == 0 else ("tank" if n % 3 == 0 else "crown" if n % 3 == 1 else "plant")
    if kind == "crown":
        # A lit glass crown: a narrower glass storey in metal fins, glowing under its coping.
        cw = top_w * 0.7
        y = H + 0.022
        walls(b, cw, 0.06, mat_name("G", "grid", tint(t)), y=y)
        piers(b, cw, y, y + 0.06, METAL, n=2, size=0.01, out=0.004)
        band(b, 0, 0, cw, cw, y + 0.05, E((0.8, 0.92, 1.0)), out=0.003, h=0.012)
        b.box((0, y + 0.064, 0), (cw + 0.014, 0.008, cw + 0.014), METAL)
        ac_unit(b, top_w * 0.36, H + 0.022, -top_w * 0.36, 0.04)
    else:
        penthouse(b, top_w, H + 0.014, kind, n)
    if t["spire"]:
        antenna(b, top_w * 0.3, H + 0.014, top_w * 0.3, 0.3, light=False)
        _lights(b, [(top_w * 0.3, H + 0.014 + 0.42, top_w * 0.3)], s=0.014)


def penthouse(b, w, y, kind, n=0):
    """Rooftop machinery: louvered plant room and cooling towers, a water tank, or a helipad."""
    if kind == "tank":
        water_tank(b, w * 0.18, y, w * 0.12, dia=min(0.09, w * 0.3), h=min(0.08, w * 0.26))
        ac_unit(b, -w * 0.22, y, -w * 0.2, 0.045)
        ac_unit(b, -w * 0.22, y, w * 0.05, 0.045)
        b.box((-w * 0.2, y + 0.03, w * 0.3), (0.07, 0.06, 0.05), P("brick"))
        b.box((-w * 0.2, y + 0.063, w * 0.3), (0.076, 0.006, 0.056), GRAVEL)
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
        # Landing lights round the pad's rim (outside the Helipad chunk, so its top stays the deck).
        _lights(b, [(sx * s * 0.47, y + 0.052, sz * s * 0.47) for sx in (-1, 0, 1) for sz in (-1, 0, 1) if sx or sz],
                E((0.3, 1.0, 0.45)), s=0.01)
        b.box((s * 0.5 + 0.012, y + 0.025, 0), (0.024, 0.05, 0.06), STEEL)
    else:
        _plant(b, w, y, n)


def prewar(b, t, H, n):
    """A prewar mid-rise in tiled cladding: shops with awnings, a bracketed cornice and a water tank on the roof."""
    w = t["w"]
    awn = [((0.75, 0.15, 0.13), WHITE), ((0.12, 0.42, 0.25), CREAM), ((0.15, 0.3, 0.6), WHITE), ((0.95, 0.65, 0.15), WHITE)][n % 4]
    ground = 0.1
    b.chunk("Base")
    walls(b, w, ground, P("stucco", (0.32, 0.3, 0.3)))
    def shop(s):
        shopfront(b, 0, -w / 2, w * 0.8, ground - 0.01, frame=C((0.18, 0.18, 0.2)))
        b.box((w * 0.25, (ground - 0.01) * 0.42, -w / 2 - 0.0085), (0.035, (ground - 0.01) * 0.84, 0.003), DOOR)
    each_side(b, shop)
    awning(b, 0, ground + 0.004, -w / 2, w * 0.8, 0.07, C(awn[0]), awn[1], stripes=7)
    b.chunk("Shaft")
    walls(b, w, H - ground, mat_name("T", "tiled", tint(t)), y=ground)
    band(b, 0, 0, w, w, ground + 0.004, STONE_TRIM, out=0.005, h=0.01)
    if H > 0.5:
        band(b, 0, 0, w, w, H * 0.75, STONE_TRIM, out=0.005, h=0.01)
    # Stone quoins up the corners: alternating long and short blocks.
    qn = max(4, int((H - ground) / 0.05))
    qh = (H - ground) / qn
    for sx in (-1, 1):
        for sz in (-1, 1):
            for k in range(qn):
                long_ = k % 2 == 0
                b.box((sx * (w / 2 - 0.006), ground + qh * (k + 0.5), sz * (w / 2 - 0.006)),
                      (0.02 if long_ else 0.016, qh * 0.86, 0.016 if long_ else 0.02), STONE_TRIM)
    if n % 2:
        # A vertical blade sign over the shop on the front corner, glowing letters down its face.
        sx = w * 0.36
        b.box((sx, ground + 0.11, -w / 2 - 0.022), (0.01, 0.16, 0.04), C(awn[0]))
        for k in range(5):
            b.box((sx - 0.006, ground + 0.05 + k * 0.03, -w / 2 - 0.022), (0.003, 0.018, 0.024), LAMP)
            b.box((sx + 0.006, ground + 0.05 + k * 0.03, -w / 2 - 0.022), (0.003, 0.018, 0.024), LAMP)
    b.chunk("Roof")
    cornice(b, 0, 0, w, w, H + 0.016, STONE_TRIM, out=0.014, h=0.03)
    def brackets(side):
        k = int(w / 0.05)
        for i in range(k + 1):
            b.box((-w / 2 + i * w / k, H - 0.004, -w / 2 - 0.008), (0.008, 0.016, 0.014), STONE_TRIM)
    each_side(b, brackets)
    flat_roof(b, 0, 0, w, w, H + 0.016, parapet=0.012, hatch=True)
    if n % 3 != 1:
        # A stepped stone parapet over the front with the building's name panel and a little urn.
        y = H + 0.016
        b.box((0, y + 0.028, -w / 2 + 0.006), (w * 0.36, 0.056, 0.012), STONE_TRIM)
        b.box((0, y + 0.05, -w / 2 + 0.006), (w * 0.2, 0.1, 0.012), STONE_TRIM)
        b.box((0, y + 0.036, -w / 2 - 0.0005), (w * 0.26, 0.022, 0.002), C(awn[0]))
        b.box((0, y + 0.104, -w / 2 + 0.006), (w * 0.22, 0.008, 0.02), WHITE)
        b.ball((0, y + 0.118, -w / 2 + 0.006), (0.02, 0.022, 0.02), STONE_TRIM, segs=8, rings=6)
    water_tank(b, -w * 0.18, H + 0.016, w * 0.15, dia=min(0.1, w * 0.3), h=min(0.09, w * 0.26))
    chimney(b, w * 0.3, H + 0.016, -w * 0.25, 0.03, 0.05)
    # Stair bulkhead and a TV aerial.
    b.box((w * 0.05, H + 0.046, w * 0.3), (0.07, 0.06, 0.06), P("brick"))
    b.box((w * 0.05, H + 0.08, w * 0.3), (0.076, 0.008, 0.066), GRAVEL)
    b.cyl((w * 0.3, H + 0.024, w * 0.3), 0.004, 0.07, METAL, segs=4, smooth=False)
    for k in (0.04, 0.06):
        b.box((w * 0.3, H + 0.024 + k, w * 0.3), (0.05, 0.003, 0.003), METAL)


def brick_loft(b, t, H, n):
    """A brick loft with fire escapes on two faces, a corbelled cornice, a water tank and a stair hut."""
    w = t["w"]
    brick = WIN("brick", tint(t))
    b.chunk("Shaft")
    walls(b, w, H, brick)
    band(b, 0, 0, w, w, 0.11, STONE_TRIM, out=0.005, h=0.012)
    iron = C((0.16, 0.24, 0.2), 0.3, 0.45)
    door(b, 0, -w / 2, 0.05, 0.085, frame=STONE_TRIM, leaf=iron)
    # Cast-iron shopfronts either side of the door, and corner piers of darker brick.
    for sx in (-1, 1):
        shopfront(b, sx * w * 0.27, -w / 2, w * 0.34, 0.095, frame=iron)
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * (w / 2 - 0.008), H / 2, sz * (w / 2 - 0.008)), (0.022, H, 0.022), P("brick", (0.8, 0.8, 0.8)))
    b.chunk("FireEscape")
    fire_escape(b, w * 0.18, -w / 2, w * 0.4, 0.0, H, floor=0.11)
    prev = b.push((0, 0, 0), 90)
    fire_escape(b, 0, -w / 2, w * 0.4, 0.0, H, floor=0.11)
    b.pop(prev)
    b.chunk("Roof")
    cornice(b, 0, 0, w, w, H + 0.018, P("brick"), out=0.01, h=0.026)
    def corbels(side):
        k = int(w / 0.04)
        for i in range(1, k):
            b.box((-w / 2 + i * w / k, H - 0.006, -w / 2 - 0.004), (0.012, 0.014, 0.008), P("brick"))
    each_side(b, corbels)
    flat_roof(b, 0, 0, w, w, H + 0.018, parapet=0.014, wall=P("brick"))
    water_tank(b, w * 0.18, H + 0.018, -w * 0.12, dia=min(0.1, w * 0.3), h=min(0.09, w * 0.26))
    billboard = n % 3 == 1
    hz = -w * 0.2 if billboard else w * 0.18
    b.box((-w * 0.2, H + 0.05, hz), (0.07, 0.065, 0.06), P("brick"))
    b.box((-w * 0.2, H + 0.087, hz), (0.076, 0.008, 0.066), GRAVEL)
    if billboard:
        _billboard(b, w * 0.64, H + 0.018, w * 0.26, n)


def _billboard(b, bw, y, z, n):
    """A classic rooftop billboard on a steel frame facing the front: a bold two-color ad lit by lamps on arms."""
    colors = [((0.95, 0.75, 0.15), (0.8, 0.12, 0.12)), ((0.15, 0.4, 0.8), (0.98, 0.98, 0.95)),
              ((0.2, 0.6, 0.3), (0.98, 0.9, 0.3)), ((0.85, 0.2, 0.45), (0.98, 0.98, 0.95))][n % 4]
    y0, ph = y + 0.06, 0.085
    for sx in (-1, 1):
        x = sx * bw * 0.32
        b.box((x, (y + y0 + ph) / 2, z + 0.006), (0.008, y0 + ph - y, 0.008), STEEL)
        _rod(b, (x, y, z + 0.05), (x, y0 + ph * 0.7, z + 0.008), 0.006, STEEL)
    b.box((0, y0 - 0.004, z - 0.012), (bw, 0.004, 0.026), STEEL)
    b.box((0, y0 + ph / 2, z), (bw, ph, 0.006), C(colors[0], 0.0, 0.4))
    b.cyl((-bw * 0.28, y0 + ph / 2, z - 0.0035), ph * 0.7, 0.002, C(colors[1], 0.0, 0.4), segs=16, r=rot(90, 0, 0), smooth=False)
    b.box((bw * 0.14, y0 + ph * 0.72, z - 0.0035), (bw * 0.5, ph * 0.18, 0.002), C(colors[1], 0.0, 0.4))
    b.box((bw * 0.14, y0 + ph * 0.28, z - 0.0035), (bw * 0.42, ph * 0.12, 0.002), C(colors[1], 0.0, 0.4))
    b.box((0, y0 + ph + 0.003, z), (bw + 0.006, 0.006, 0.01), STEEL)
    for k in (-1, 0, 1):
        x = k * bw * 0.33
        b.box((x, y0 + ph + 0.008, z - 0.012), (0.003, 0.003, 0.026), STEEL)
        b.ball((x, y0 + ph + 0.006, z - 0.026), (0.012, 0.01, 0.012), LAMP, segs=6, rings=4)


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
    _portico(b, -d / 2, w * 0.6, H * 0.75, 4, WHITE, depth=0.07)
    door(b, 0, -d / 2, 0.04, 0.08, frame=GOLD, leaf=C((0.15, 0.25, 0.45)))
    steps(b, 0, -d / 2 - 0.07, w * 0.6, n=2)
    b.chunk("Chest")
    community_chest(b, H + 0.024, 0.2)


def _portico(b, z, span, h, n, mat=WHITE, depth=0.07):
    """city_parts.portico with a pediment that faces the front and stands on the entablature."""
    zc = z - depth / 2
    columns(b, zc - depth * 0.25, span, h, n, mat)
    b.box((0, h + 0.012, zc), (span + 0.05, 0.024, depth), mat)
    _pediment(b, 0, zc, h + 0.024, span + 0.05, span * 0.22, depth, mat)
    b.box((0, 0.006, zc), (span + 0.04, 0.012, depth + 0.02), STONE_TRIM)


def _pediment(b, x, z, y, w, rise, depth, mat):
    """A triangular pediment facing the front (-Z) standing on height y at depth z (city_parts.pediment lies on its
    side at y = 0)."""
    _extrude(b, [(x - w / 2, y), (x + w / 2, y), (x, y + rise)], depth, mat, x=0, z=z, along_z=True)


def community_chest(b, y, w):
    """
    The Community Chest from the board and cards: a blue chest with gold bands, corner caps, studs and a lock
    plate, open. It is a real box: walls round a dark lining, filled nearly to the rim with gold coins under neat
    bundles of bills, coin stacks and a few jewels; the domed lid stands open on its hinges, dark inside.
    """
    d, h = w * 0.62, w * 0.42
    t = 0.012  # wall thickness
    blue = C((0.16, 0.42, 0.86), 0.15, 0.55)
    blue_dark = C((0.10, 0.28, 0.64), 0.15, 0.5)
    lining = C((0.08, 0.10, 0.22), 0.0, 0.2)
    gold = C((0.98, 0.78, 0.26), 0.85, 0.7)
    bill = C((0.45, 0.72, 0.42), 0.0, 0.35)
    band = C((0.96, 0.95, 0.9), 0.0, 0.3)
    b.box((0, y + 0.008, 0), (w * 1.12, 0.016, d * 1.2), blue_dark, bevel=0.003)
    b.box((0, y + 0.016, 0), (w * 1.13, 0.003, d * 1.21), gold)
    y += 0.017
    # The box: a floor and four walls, lined dark inside.
    b.box((0, y + t / 2, 0), (w, t, d), blue)
    for z in (-1, 1):
        b.box((0, y + h / 2, z * (d / 2 - t / 2)), (w, h, t), blue, bevel=0.002)
        b.box((0, y + h / 2, z * (d / 2 - t - 0.001)), (w - 2 * t, h - 0.004, 0.002), lining)
    for x in (-1, 1):
        b.box((x * (w / 2 - t / 2), y + h / 2, 0), (t, h, d - 2 * t), blue, bevel=0.002)
        b.box((x * (w / 2 - t - 0.001), y + h / 2, 0), (0.002, h - 0.004, d - 2 * t), lining)
    # Darker inset panels on the outside faces.
    for z in (-1, 1):
        b.box((0, y + h / 2, z * (d / 2 + 0.0015)), (w * 0.78, h * 0.62, 0.003), blue_dark)
    for x in (-1, 1):
        b.box((x * (w / 2 + 0.0015), y + h / 2, 0), (0.003, h * 0.62, d * 0.7), blue_dark)
    # Gold: two bands round the body, a rim along the top edge, caps on the corners, studs along the front.
    for x in (-0.3, 0.3):
        b.box((x * w, y + h / 2, 0), (w * 0.05, h + 0.004, d + 0.008), gold)  # proud of the inset panels
    b.box((0, y + 0.006, 0), (w + 0.006, 0.012, d + 0.006), gold)
    for z in (-1, 1):
        b.box((0, y + h - 0.002, z * (d / 2 - t / 2)), (w + 0.006, 0.006, t + 0.006), gold)
    for x in (-1, 1):
        b.box((x * (w / 2 - t / 2), y + h - 0.002, 0), (t + 0.006, 0.006, d), gold)
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * w / 2, y + h / 2, sz * d / 2), (0.014, h + 0.006, 0.014), gold, bevel=0.002)
            b.ball((sx * w / 2, y + h + 0.002, sz * d / 2), (0.016, 0.012, 0.016), gold, segs=8, rings=6)
    for k in range(9):
        b.ball((-w * 0.42 + k * w * 0.105, y + h - 0.012, -d / 2 - 0.003), (0.008, 0.008, 0.004), gold, segs=6, rings=4)
    b.box((0, y + h * 0.55, -d / 2 - 0.004), (w * 0.16, h * 0.42, 0.006), gold, bevel=0.002)
    b.cyl((0, y + h * 0.55, -d / 2 - 0.0075), 0.012, 0.002, BLACK, segs=10, r=rot(90, 0, 0))
    b.box((0, y + h * 0.48, -d / 2 - 0.0075), (0.005, 0.014, 0.002), BLACK)

    # The treasure, inside the walls and just below the rim: a bed of gold coins with a low rise in the middle,
    # bundles of bills (white paper bands) lying on it and propped against the back wall, coin stacks, jewels.
    iw, idp = w - 2 * t - 0.002, d - 2 * t - 0.002
    fill = y + h * 0.78
    b.box((0, fill - 0.01, 0), (iw, 0.02, idp), gold)
    b.ball((0, fill, 0.004), (iw * 0.7, 0.018, idp * 0.6), gold, segs=16, rings=6, half=True)
    for x, z, yaw in ((-0.24, -0.12, 12), (0.06, -0.2, -8), (0.28, 0.02, 25)):
        p = (x * w, fill + 0.004, z * d)
        b.box(p, (w * 0.22, 0.008, w * 0.11), bill, r=rot(0, yaw, 0))
        b.box((p[0], p[1] + 0.0005, p[2]), (w * 0.035, 0.0085, w * 0.112), band, r=rot(0, yaw, 0))
    for x in (-0.18, 0.02, 0.2):
        # Bundles standing up against the back wall, leaning out.
        b.box((x * w, fill + w * 0.06, idp / 2 - 0.012), (w * 0.17, w * 0.13, 0.008), bill, r=rot(-14, 0, 0))
    for x, z, n in ((-0.08, 0.08, 4), (0.14, 0.12, 3), (-0.32, 0.1, 2)):
        for k in range(n):
            b.cyl((x * w + k * 0.0015, fill + k * 0.0045, z * d), 0.022, 0.0042, gold, segs=12)
    for (x, z, col) in ((-0.1, -0.05, (0.9, 0.1, 0.2)), (0.18, -0.08, (0.15, 0.75, 0.35)), (0.34, 0.16, (0.3, 0.45, 0.95))):
        b.ball((x * w, fill + 0.008, z * d), (0.016, 0.014, 0.016), C(col, 0.3, 0.9), segs=8, rings=6)

    # The lid: a dome hinged along the back edge, standing open; dark inside, gold bands and a hasp.
    top = y + h
    prev = b.push((0, top, d / 2), 0)
    b.offset = b.offset @ rot(70, 0, 0)
    b.ball((0, 0, -d / 2), (w, d * 0.75, d), blue, segs=24, rings=12, half=True)
    b.box((0, 0.0025, -d / 2), (w - 0.004, 0.003, d - 0.004), lining)  # recessed behind the gold rim
    for x in (-0.3, 0.3):
        b.ball((x * w, 0, -d / 2), (w * 0.05, d * 0.77, d * 1.02), gold, segs=16, rings=10, half=True)
    # A thin gold rim round the open edge (the inside stays dark).
    for z in (-0.003, -d + 0.003):
        b.box((0, 0.004, z), (w + 0.004, 0.008, 0.006), gold)
    for x in (-1, 1):
        b.box((x * (w / 2 - 0.003), 0.004, -d / 2), (0.006, 0.008, d), gold)
    b.box((0, 0.02, -d - 0.004), (w * 0.1, 0.03, 0.006), gold, bevel=0.002)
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
    b.ball((x, y + h * 0.45, z), (dia, h, dia), c1, segs=12, rings=8)
    for k in range(4):
        b.ball((x, y + h * 0.45, z), (dia * 1.015, h * 1.01, dia * 0.2), c2, segs=8, rings=8, r=rot(0, k * 45, 0))
    b.cyl((x, y + h * 0.9, z), dia * 0.22, dia * 0.5, GOLD, segs=8, dia_top=0.002)
    b.ball((x, y + h * 0.96, z), (dia * 0.18, dia * 0.18, dia * 0.18), GOLD, segs=8, rings=6)


def fortune(b, t, H):
    """
    Chance: a carnival fortune palace, designed as one building. A hall of orange stucco on a purple plinth, with
    arched windows under striped awnings down both sides and gold-capped pilasters at the corners; a red and yellow
    striped big-top roof. The front is a tall magenta tower bay, part of the hall, rising above the roof to an arched
    crown lined with bulbs that holds a round sign with a glowing ?; at its foot an arched doorway under a bulb-lit
    marquee on gold posts. Round turrets are built into both front corners, with striped onion domes; and the giant
    glossy ? stands on the tower's crown.
    """
    w0 = t["w"]
    w, d = w0 * 0.84, w0 * 0.62
    hh = max(H, 0.3)
    stucco = WIN("stucco", (0.97, 0.56, 0.16))
    red = C((0.86, 0.16, 0.14), 0.0, 0.45)
    yellow = C((1.0, 0.82, 0.2), 0.1, 0.5)
    magenta = C((0.78, 0.16, 0.52), 0.1, 0.5)
    purple = C((0.42, 0.16, 0.55), 0.1, 0.5)
    gold = GOLD
    glow = E((1.0, 0.62, 0.15))
    front = -d / 2

    b.chunk("Shaft")
    # Plinth and hall.
    b.box((0, 0.015, 0), (w + 0.03, 0.03, d + 0.03), purple)
    walls(b, w, hh - 0.03, stucco, y=0.03, d=d)
    # Corner pilasters on the back corners (the front ones are the turrets), with gold balls on top.
    for sx in (-1, 1):
        b.box((sx * (w / 2 - 0.008), hh / 2, d / 2 - 0.008), (0.024, hh, 0.024), yellow)
        b.ball((sx * (w / 2 - 0.008), hh + 0.03, d / 2 - 0.008), (0.026, 0.026, 0.026), gold, segs=8, rings=6)
    # A red cornice with a scalloped yellow trim round the top.
    cornice(b, 0, 0, w, d, hh, red)
    for side in range(4):
        prev = b.push((0, 0, 0), side * 90)
        span = w if side % 2 == 0 else d
        depth = d if side % 2 == 0 else w
        n = max(3, int(span / 0.05))
        for k in range(n):
            x = -span / 2 + (k + 0.5) * span / n
            b.ball((x, hh - 0.012, -depth / 2 - 0.016), (span / n * 0.9, 0.022, 0.008), yellow, segs=8, rings=6, half=True, r=rot(180, 0, 0))
        b.pop(prev)
    # Side windows: three arched windows a side, each under a striped awning.
    for s in (-1, 1):
        prev = b.push((s * w / 2, 0, 0), -s * 90)  # local -Z points out of this side wall
        for k in (-1, 0, 1):
            z = 0.0
            x = k * d * 0.28
            b.box((x, hh * 0.45, z - 0.002), (d * 0.14, hh * 0.38, 0.004), C((0.25, 0.15, 0.35), 0.2, 0.7))
            arch_head(b, x, hh * 0.64, z - 0.004, d * 0.14, d * 0.14, C((0.25, 0.15, 0.35), 0.2, 0.7), segs=10)
            awning(b, x, hh * 0.78, z, d * 0.2, 0.04, red, yellow, stripes=4)
        b.pop(prev)

    b.chunk("Roof")
    # The big top: a striped pyramid over the hall with a gold finial and a pennant.
    rise = w * 0.32
    hip(b, 0, 0, hh + 0.012, w + 0.02, d + 0.02, rise, red, overhang=0.012)
    # Yellow ridges down the hips and a yellow band round the eaves, like a big top.
    for sx in (-1, 1):
        for sz in (-1, 1):
            foot = (sx * (w / 2 + 0.01), hh + 0.014, sz * (d / 2 + 0.01))
            peak = (0.0, hh + 0.012 + rise, 0.0)
            b.cyl(foot, 0.012, math.dist(foot, peak), yellow, segs=6,
                  r=Matrix.Rotation(Vector((0, 1, 0)).angle(Vector(peak) - Vector(foot)), 4, Vector((0, 1, 0)).cross(Vector(peak) - Vector(foot)).normalized()))
    b.loft([(-w / 2 - 0.012, -d / 2 - 0.012), (w / 2 + 0.012, -d / 2 - 0.012), (w / 2 + 0.012, d / 2 + 0.012), (-w / 2 - 0.012, d / 2 + 0.012)],
           [(-w / 2 - 0.012, -d / 2 - 0.012), (w / 2 + 0.012, -d / 2 - 0.012), (w / 2 + 0.012, d / 2 + 0.012), (-w / 2 - 0.012, d / 2 + 0.012)], hh + 0.008, hh + 0.024, yellow)
    b.cyl((0, hh + rise, 0), 0.016, 0.05, gold, segs=8, dia_top=0.004)
    b.box((0.022, hh + rise + 0.04, 0), (0.04, 0.022, 0.002), yellow)

    b.chunk("Tower")
    # The front tower bay: part of the hall, stepped out a little, rising above the roof to an arched crown.
    bw = w * 0.46
    fz = front - 0.025
    top = hh + w * 0.22
    b.box((0, top / 2, front - 0.0125), (bw, top, 0.025), magenta)  # front at fz (it buried the door and arch)
    for sx in (-1, 1):
        b.box((sx * (bw / 2 + 0.006), top / 2, fz + 0.012), (0.014, top, 0.06), gold)
    b.box((0, top, fz + 0.012), (bw + 0.03, 0.016, 0.07), gold)
    # The crown: a half-round panel over the bay, rimmed in gold and lined with bulbs.
    r = bw / 2
    b.cyl((0, top, fz), bw, 0.05, magenta, segs=24, r=rot(90, 0, 0), smooth=False)
    b.torus((0, top, fz - 0.002), r, 0.008, gold, segs=24, tube_segs=6, r=rot(90, 0, 0))
    for k in range(13):
        a = math.pi * k / 12
        b.ball((math.cos(a) * (r + 0.004), top + math.sin(a) * (r + 0.004), fz - 0.01), (0.012, 0.012, 0.012), LAMP, segs=6, rings=4)
    # The round sign with a glowing ? set into the bay.
    sy = top - r * 0.15
    b.cyl((0, sy, fz - 0.004), r * 1.2, 0.006, purple, segs=24, r=rot(90, 0, 0), smooth=False)
    b.torus((0, sy, fz - 0.007), r * 0.6, 0.006, gold, segs=24, tube_segs=6, r=rot(90, 0, 0))
    qs = r * 0.22
    hook = [(math.cos(math.radians(a)) * qs, sy + qs * 0.55 + math.sin(math.radians(a)) * qs, fz - 0.01) for a in range(200, -80, -20)]
    stem = [(hook[-1][0] * 0.3, hook[-1][1] - qs * 0.35, fz - 0.01), (0, sy - qs * 0.55, fz - 0.01)]
    sweep(b, hook + stem, 0.008, glow)
    b.ball((0, sy - qs * 1.0, fz - 0.01), (0.018, 0.018, 0.01), glow, segs=8, rings=6)
    # The doorway: an arch in the bay with a dark door, under a marquee carried on two gold posts.
    dh = hh * 0.42
    b.box((0, dh / 2, fz - 0.001), (bw * 0.42, dh, 0.004), C((0.2, 0.08, 0.25)))
    arch_head(b, 0, dh, fz - 0.003, bw * 0.42, bw * 0.42, C((0.2, 0.08, 0.25)), segs=10)
    for k in range(9):
        a = math.pi * k / 8
        b.box((math.cos(a) * bw * 0.23, dh + math.sin(a) * bw * 0.23, fz - 0.004), (0.012, 0.014, 0.008), gold, r=rot(0, 0, math.degrees(a) - 90))
    my = dh + bw * 0.3
    b.box((0, my, fz - 0.05), (bw * 1.2, 0.03, 0.1), red, bevel=0.004)
    for sx in (-1, 1):
        b.cyl((sx * bw * 0.55, 0.03, fz - 0.09), 0.012, my - 0.045, gold, segs=8)
    for k in range(11):
        x = -bw * 0.56 + k * bw * 1.12 / 10
        b.ball((x, my - 0.018, fz - 0.1), (0.01, 0.01, 0.01), LAMP, segs=6, rings=4)
        b.ball((x, my + 0.018, fz - 0.1), (0.01, 0.01, 0.01), LAMP, segs=6, rings=4)
    for k in range(2):
        b.box((0, 0.03 - 0.012 - k * 0.012, fz - 0.03 - k * 0.025), (bw * 0.6 + k * 0.03, 0.012, 0.03), purple)
        # The red carpet lies on each step (it used to float over them).
        b.box((0, 0.0255 - k * 0.012, fz - 0.03 - k * 0.025), (bw * 0.3, 0.003, 0.03), red)

    b.chunk("Turrets")
    # Round turrets built into the front corners, rising a little above the cornice, with onion domes.
    tr = w0 * 0.085
    for sx in (-1, 1):
        x, z = sx * (w / 2 - tr * 0.35), front + tr * 0.35
        # Plain stucco: on 16 narrow facets the window texture became thin dark slits.
        b.cyl((x, 0, z), tr * 2, hh + 0.04, P("stucco", (0.97, 0.56, 0.16)), segs=16)
        b.torus((x, hh + 0.04, z), tr * 1.05, 0.008, red, segs=16, tube_segs=6)
        b.torus((x, hh * 0.5, z), tr * 1.02, 0.005, yellow, segs=16, tube_segs=4)
        onion_dome(b, x, hh + 0.04, z, tr * 2, red, yellow)

    b.chunk("Question")
    # The giant glossy ?, lined with lights, standing on the tower's crown.
    q = C((0.98, 0.42, 0.12), 0.25, 0.75)
    base = top + r
    b.cyl((0, base - 0.01, front - 0.0125), 0.06, 0.02, gold, segs=12)
    s2 = bw * 0.26
    yc = base + s2 * 2.15
    zq = front - 0.0125
    hook = [(math.cos(math.radians(a)) * s2, yc + math.sin(math.radians(a)) * s2, zq) for a in range(205, -80, -15)]
    end = hook[-1]
    stem = [(end[0] * 0.4, end[1] - s2 * 0.45, zq), (0, end[1] - s2 * 0.9, zq), (0, end[1] - s2 * 1.2, zq)]
    curve = hook + stem
    sweep(b, curve, s2 * 0.22, q, segs=14)
    for p in curve[::2]:
        b.ball((p[0], p[1], p[2] - s2 * 0.23), (0.01, 0.01, 0.01), LAMP, segs=6, rings=4)
    b.ball((0, base + s2 * 0.32, zq), (s2 * 0.5, s2 * 0.5, s2 * 0.5), q, segs=14, rings=10)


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
# The deco towers get different crowns (Empire mooring mast, gold ziggurat, glowing lantern, copper pyramid).
SKYLINE = [lambda b, t, H: wedding_cake(b, t, H, 0 if t["h"] > 1.6 else 2), "glass", gothic, lambda b, t, H: wedding_cake(b, t, H, 1), "office",
           rock_slab, lambda b, t, H: wedding_cake(b, t, H, 3), "glass", oval_tower, "office"]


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

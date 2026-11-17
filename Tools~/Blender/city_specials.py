"""
One-off city models: the center landmark, the railroad station, the two utilities, the fountain park and trees.
Sizes follow CityView: the landmark's lot is 0.88 units, a station 0.87 wide, the power plant 0.81, the water tower
0.7. Lot models face -Z (their tile). CityView reads two chunks by name: the landmark's "Shaft" (its roof is the
web-swinger's anchor) and the fountain's "Tiers" (the spray starts 0.03 under its top).
"""
import math
from mathutils import Vector
from city_core import Builder, mat_name, rot
from city_parts import *

LOT = 0.8815
LIT = C((1.0, 0.9, 0.6), 0.0, 0.9)          # warm lit windows
IRON = C((0.13, 0.16, 0.15), 0.5, 0.45)     # painted cast iron (lamps, benches, railings)


# ---- private helpers (the tower ones are copied here so this file doesn't move when city_towers changes) ----

def _walls(b, w, h, mat, y=0.0, d=None, x=0.0, z=0.0):
    d = d or w
    b.box((x, y + h / 2, z), (w, h, d), mat, top=GRAVEL, open_bottom=True)


def _each_side(b, fn):
    for side in range(4):
        prev = b.push((0, 0, 0), side * 90)
        fn(side)
        b.pop(prev)


def _coping(b, w, y, mat, d=None, rim=0.018, h=0.014, out=0.006):
    """A raised coping round the edge of a w x d roof at height y, leaving the roof inside it visible."""
    d = d or w
    W, D = w + out * 2, d + out * 2
    for sz in (-1, 1):
        b.box((0, y + h / 2 - 0.002, sz * (D - rim) / 2), (W, h, rim), mat)
    for sx in (-1, 1):
        b.box((sx * (W - rim) / 2, y + h / 2 - 0.002, 0), (rim, h, D - rim * 2), mat)


def _xcyl(b, x0, x1, y, z, dia, mat, segs=12, smooth=True):
    """A cylinder lying along X from x0 to x1."""
    b.cyl((x1, y, z), dia, x1 - x0, mat, segs=segs, r=rot(0, 0, 90), smooth=smooth)


def _disc(b, x, y, z, dia, thick, mat, segs=16):
    """A disc on a wall facing -Z, its front face at depth z."""
    b.cyl((x, y, z), dia, thick, mat, segs=segs, r=rot(90, 0, 0), smooth=False)


def _face(b, pts, mat, outward):
    """One polygon (Unity coordinates), turned to face outward."""
    f = b.poly(pts, mat)
    if f.normal.dot(b.offset.to_3x3() @ Vector(outward)) < 0:
        f.normal_flip()
    return f


def strand(b, pts, radii, mat, segs=6, caps=True, smooth=True):
    """A tube swept through pts (Unity coordinates) with a radius per point (or one for all): ribs, pipes, wires."""
    pts = [Vector(p) for p in pts]
    if not isinstance(radii, (list, tuple)):
        radii = [radii] * len(pts)
    bm = b.bm
    t = (pts[1] - pts[0]).normalized()
    n = t.cross(Vector((0, 1, 0)) if abs(t.y) < 0.9 else Vector((1, 0, 0))).normalized()
    rings = []
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        n = (n - t * n.dot(t)).normalized()  # carried along the path so the tube doesn't twist
        s = t.cross(n)
        rings.append([bm.verts.new(b.offset @ (p + (n * math.cos(a) + s * math.sin(a)) * radii[i]))
                      for a in (k / segs * math.tau for k in range(segs))])
    side = []
    for i in range(len(rings) - 1):
        r0, r1 = rings[i], rings[i + 1]
        for k in range(segs):
            j = (k + 1) % segs
            side.append(bm.faces.new((r0[k], r0[j], r1[j], r1[k])))
    caps_f = [bm.faces.new(rings[0]), bm.faces.new(list(reversed(rings[-1])))] if caps else []
    bm.normal_update()
    for i in range(len(rings) - 1):
        axis = b.offset @ ((pts[i] + pts[i + 1]) / 2)
        for f in side[i * segs:(i + 1) * segs]:
            if (f.calc_center_median() - axis).dot(f.normal) < 0:
                f.normal_flip()
    for f, end, nxt in zip(caps_f, (0, -1), (1, -2)):
        if f.normal.dot(b.offset.to_3x3() @ (pts[end] - pts[nxt])) < 0:
            f.normal_flip()
    b._assign(set(side) | set(caps_f), mat)
    if smooth:
        b.current.smooth.update(side)
    return side


def _bar(b, a, c, thick, mat):
    """A thin square strut from point a to point c."""
    strand(b, [a, c], thick * 0.707, mat, segs=4, smooth=False)


def _arc_panel(b, cx, cz, radius, a0, a1, y0, y1, mat, segs=8):
    """A curved panel hugging a round wall (centered on cx, cz) between angles a0..a1 (0 = facing -Z)."""
    bm = b.bm
    lo, hi = [], []
    for k in range(segs + 1):
        a = math.radians(a0 + (a1 - a0) * k / segs)
        x, z = cx + math.sin(a) * radius, cz - math.cos(a) * radius
        lo.append(bm.verts.new(b.offset @ Vector((x, y0, z))))
        hi.append(bm.verts.new(b.offset @ Vector((x, y1, z))))
    faces = [bm.faces.new((lo[k], lo[k + 1], hi[k + 1], hi[k])) for k in range(segs)]
    bm.normal_update()
    center = b.offset @ Vector((cx, (y0 + y1) / 2, cz))
    for f in faces:
        if (f.calc_center_median() - center).dot(f.normal) < 0:
            f.normal_flip()
    b._assign(set(faces), mat)
    b.current.smooth.update(faces)


def _stone_base(b, w, h, stone):
    """A stone base with tall arched shop windows on every side and a bronze entrance portal on the front."""
    _walls(b, w, h, P("stone", stone))
    n = max(2, int(w / 0.12))

    def side(s):
        for k in range(n):
            x = -w / 2 + w * (k + 0.5) / n
            if s == 0 and abs(x) < w / n:
                continue  # the portal
            ww = w / n * 0.6
            b.box((x, h * 0.42, -w / 2 - 0.002), (ww, h * 0.62, 0.004), GLASS)
            b.ball((x, h * 0.73, -w / 2 - 0.002), (ww, ww * 0.7, 0.004), GLASS, segs=8, rings=4, half=True)
            b.box((x, h * 0.11, -w / 2 - 0.005), (ww + 0.01, 0.008, 0.01), C(stone))
    _each_side(b, side)
    band(b, 0, 0, w, w, h, C(stone), out=0.01, h=0.016)
    # The entrance: a tall stone portal with a bronze frame, revolving-door glass and a transom over a canopy.
    f = -w / 2
    pw = w / n * 1.5
    b.box((0, h * 0.5, f - 0.006), (pw + 0.03, h, 0.012), C(stone))
    b.box((0, h * 0.42, f - 0.013), (pw, h * 0.8, 0.004), C((0.45, 0.33, 0.16), 0.7, 0.55))
    b.box((0, h * 0.25, f - 0.016), (pw * 0.8, h * 0.46, 0.003), GLASS)
    b.box((0, h * 0.68, f - 0.016), (pw * 0.8, h * 0.18, 0.003), GLASS_LIGHT)
    for k in (-1, 0, 1):
        b.box((k * pw * 0.27, h * 0.25, f - 0.018), (0.004, h * 0.46, 0.002), GOLD)
    b.box((0, h * 0.53, f - 0.035), (pw + 0.04, 0.01, 0.055), C((0.18, 0.18, 0.2), 0.5, 0.5))
    b.box((0, h * 0.53 + 0.01, f - 0.062), (pw + 0.04, 0.012, 0.004), GOLD)
    for sx in (-1, 1):
        b.cyl((sx * (pw / 2 + 0.03), 0, f - 0.04), 0.006, h * 0.95, METAL, segs=6)
        b.box((sx * (pw / 2 + 0.03) + 0.022, h * 0.85, f - 0.04), (0.04, 0.026, 0.002), C((0.75, 0.15, 0.13)))


def _bench(b, x, z, yaw=0.0, w=0.09):
    """A park bench facing -Z (turned yaw): cast iron ends, wooden slats, a slatted back."""
    prev = b.push((x, 0, z), yaw)
    for sx in (-1, 1):
        b.box((sx * (w / 2 - 0.005), 0.012, 0.0), (0.005, 0.024, 0.028), IRON)
        b.box((sx * (w / 2 - 0.005), 0.034, 0.002), (0.005, 0.006, 0.024), IRON)
        b.box((sx * (w / 2 - 0.005), 0.04, 0.014), (0.005, 0.04, 0.005), IRON, r=rot(-10, 0, 0))
    for k in range(3):
        b.box((0, 0.026, -0.009 + k * 0.009), (w, 0.004, 0.007), WOOD)
    for k in range(2):
        b.box((0, 0.042 + k * 0.012, 0.016 + k * 0.002), (w, 0.008, 0.004), WOOD, r=rot(-10, 0, 0))
    b.pop(prev)


def _street_lamp(b, x, z, h=0.13):
    """A Victorian lamp standard: a fluted base, slim post and a glass lantern under a little cap."""
    b.cyl((x, 0, z), 0.018, 0.02, IRON, segs=8)
    b.cyl((x, 0.02, z), 0.014, 0.01, IRON, segs=8, dia_top=0.009)
    b.cyl((x, 0.03, z), 0.008, h - 0.03, IRON, segs=6)
    b.cyl((x, h, z), 0.012, 0.026, LAMP, segs=6, dia_top=0.02)
    b.cyl((x, h + 0.026, z), 0.026, 0.008, IRON, segs=6, dia_top=0.004)


# ---- the center landmark ----

def landmark():
    """The center landmark: an Empire State style Art Deco tower: a stone base with a bronze entrance, setbacks,
    a main shaft with projecting center bays, stepped upper tiers, a lit crown, the mooring mast and an antenna."""
    b = Builder()
    w = LOT * 0.9
    lime = WIN("stone", (0.93, 0.89, 0.8))
    pier = P("stone", (0.99, 0.96, 0.9))
    trim = C((0.86, 0.82, 0.72))
    alu = C((0.86, 0.88, 0.92), 0.8, 0.7)
    b.chunk("Base")
    _stone_base(b, w, 0.14, (0.82, 0.78, 0.7))
    _walls(b, w, 0.26, lime, y=0.14)
    _each_side(b, lambda s: [b.box((-w / 2 + w * (k + 1) / 5, 0.27, -w / 2 - 0.004), (0.012, 0.26, 0.008), pier)
                             for k in range(4)])
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * (w / 2 - 0.004), 0.27, sz * (w / 2 - 0.004)), (0.02, 0.26, 0.02), pier)
    _coping(b, w, 0.4, trim)
    # The sixth-floor setback, a step between the base and the tower.
    sw = w * 0.84
    _walls(b, sw, 0.14, lime, y=0.4)
    _each_side(b, lambda s: [b.box((sx * (sw / 2 - 0.006), 0.47, -sw / 2 - 0.002), (0.014, 0.14, 0.012), pier) for sx in (-1, 1)])
    _coping(b, sw, 0.54, trim, rim=0.014, h=0.012)

    tiers = [(0.72, 0.54, 3.35), (0.6, 3.35, 3.62), (0.48, 3.62, 3.86)]
    for i, (f, y0, y1) in enumerate(tiers):
        b.chunk("Shaft" if i == 0 else "Tier%d" % i)
        tw = w * f
        h = y1 - y0
        _walls(b, tw, h, lime, y=y0)

        def face(s, tw=tw, y0=y0, h=h, i=i):
            # Slender piers up the face; the main shaft also gets a projecting center bay, like the real one.
            n = 5 if i == 0 else 3
            for k in range(n):
                x = -tw / 2 + tw * (k + 1) / (n + 1)
                b.box((x, y0 + h / 2, -tw / 2 - 0.004), (0.01, h, 0.008), pier)
            if i == 0:
                cw = tw / 3
                # The bay's narrow sides are plain stone (a full window squeezed onto them read as a dark stripe).
                side = b.offset.to_3x3() @ Vector((1, 0, 0))
                for f in b.box((0, y0 + (h - 0.06) / 2, -tw / 2 - 0.006), (cw, h - 0.06, 0.012), lime, top=pier):
                    if abs(f.normal.dot(side)) > 0.9:
                        f.material_index = b.current.slot(pier)
                for sx in (-1, 0, 1):
                    b.box((sx * cw / 2, y0 + (h - 0.06) / 2, -tw / 2 - 0.014), (0.012, h - 0.06, 0.008), pier)
                # Aluminium spandrel strips at every few floors, catching the light.
                for k in range(1, 9):
                    b.box((0, y0 + k * (h - 0.06) / 9, -tw / 2 - 0.0125), (cw - 0.014, 0.005, 0.002), alu)
        _each_side(b, face)
        for sx in (-1, 1):
            for sz in (-1, 1):
                b.box((sx * (tw / 2 - 0.002), (y0 + y1) / 2, sz * (tw / 2 - 0.002)), (0.022, h, 0.022), pier)
        _coping(b, tw, y1, trim, rim=0.016, h=0.014)

    b.chunk("Crown")
    y = 3.86
    s = w * 0.4
    for k in range(3):
        b.box((0, y + 0.05, 0), (s, 0.1, s), lime, top=GRAVEL)
        for sx in (-1, 1):
            for sz in (-1, 1):
                b.box((sx * s / 2, y + 0.05, sz * s / 2), (0.016, 0.1, 0.016), pier)

        def fins(side, s=s, y=y, k=k):
            for j in range(3):
                x = -s * 0.3 + j * s * 0.3
                b.box((x, y + 0.055, -s / 2 - 0.006), (0.01, 0.11, 0.012), alu)
            # The crown is floodlit: a warm glow behind the fins.
            b.box((0, y + 0.05, -s / 2 - 0.002), (s * 0.84, 0.07, 0.004), LIT if k == 0 else E((1.0, 0.95, 0.8)))
        _each_side(b, fins)
        b.box((0, y + 0.104, 0), (s + 0.012, 0.008, s + 0.012), trim)
        if k == 0:
            # Observation deck railing round the first step.
            for sx, sz, lw, ld in ((0, -1, s + 0.01, 0.003), (0, 1, s + 0.01, 0.003), (-1, 0, 0.003, s + 0.01), (1, 0, 0.003, s + 0.01)):
                b.box((sx * (s / 2 + 0.004), y + 0.125, sz * (s / 2 + 0.004)), (lw, 0.003, ld), METAL)
        y += 0.1
        s *= 0.78
    b.chunk("Mast")
    b.cyl((0, y, 0), s * 1.1, 0.06, alu, segs=12)
    b.cyl((0, y + 0.06, 0), s * 1.25, 0.012, METAL, segs=12)
    b.cyl((0, y + 0.072, 0), s * 0.9, 0.18, alu, segs=12, dia_top=s * 0.55)
    for k in range(4):
        # Four Art Deco buttress fins up the mast.
        a = k / 4 * math.tau + math.pi / 4
        b.box((math.cos(a) * s * 0.42, y + 0.12, math.sin(a) * s * 0.42), (0.012, 0.16, 0.012), alu, r=rot(0, -math.degrees(a), 0))
    for k in range(8):
        a = k / 8 * math.tau
        b.box((math.cos(a) * s * 0.38, y + 0.16, math.sin(a) * s * 0.38), (0.008, 0.17, 0.008), METAL, r=rot(0, -math.degrees(a), 0))
    b.cyl((0, y + 0.252, 0), s * 0.6, 0.04, GLASS, segs=12)
    b.cyl((0, y + 0.292, 0), s * 0.55, 0.06, METAL, segs=12, dia_top=0.02)
    # The antenna: a stepped mast with rings.
    y += 0.35
    b.cyl((0, y, 0), 0.035, 0.11, METAL, segs=12)
    b.cyl((0, y + 0.11, 0), 0.016, 0.64, METAL, segs=8, dia_top=0.005)
    for k in (0.3, 0.5, 0.7):
        b.cyl((0, y + 0.75 * k, 0), 0.03, 0.006, METAL, segs=8)
    return b


# ---- railroad station ----

def station():
    """A railroad station: a brick hall with arched windows, stone trim and a cross-gabled slate roof, a clock
    tower with a belfry, a platform under a valanced canopy, and a steam train with two coaches on ballasted track."""
    b = Builder()
    w = 0.87
    hall_w, hall_d, hall_h = w * 0.62, w * 0.34, 0.24
    hz = w * 0.08
    brick = P("brick")
    b.chunk("Hall")
    b.box((0, 0.015, hz), (hall_w + 0.012, 0.03, hall_d + 0.012), STONE_TRIM)
    _walls(b, hall_w, hall_h, brick, d=hall_d, z=hz)

    def arches(side):
        span = hall_w if side % 2 == 0 else hall_d
        depth = hall_d if side % 2 == 0 else hall_w
        n = 5 if side % 2 == 0 else 2
        f = -depth / 2
        for k in range(n):
            x = -span / 2 + span * (k + 0.5) / n
            ww = span / n * 0.5
            entrance = side == 0 and k == n // 2
            top = 0.17 if not entrance else 0.15
            sr = ww + 0.016
            b.box((x, (top + 0.04) / 2 if not entrance else top / 2, f - 0.001), (sr, top - 0.04 if not entrance else top, 0.002), STONE_TRIM)
            b.ball((x, top, f - 0.001), (sr, sr, 0.002), STONE_TRIM, segs=8, rings=4, half=True)
            b.box((x, top + sr / 2 - 0.002, f - 0.004), (0.012, 0.018, 0.006), STONE_TRIM)
            if entrance:
                # Double doors under a fanlight, with a station sign over the arch.
                b.box((x, 0.05, f - 0.003), (ww, 0.1, 0.002), DOOR)
                b.box((x, 0.05, f - 0.0045), (0.003, 0.1, 0.001), C((0.2, 0.13, 0.09)))
                b.box((x, 0.125, f - 0.003), (ww, 0.05, 0.002), GLASS_LIGHT)
                b.ball((x, top, f - 0.003), (ww, ww, 0.002), GLASS_LIGHT, segs=8, rings=4, half=True)
                b.box((x, 0.1, f - 0.0045), (ww, 0.004, 0.001), WHITE)
                continue
            b.box((x, (top + 0.05) / 2, f - 0.003), (ww, top - 0.05, 0.002), GLASS_LIGHT)
            b.ball((x, top, f - 0.003), (ww, ww, 0.002), GLASS_LIGHT, segs=8, rings=4, half=True)
            b.box((x, (top + 0.05) / 2 + 0.01, f - 0.0045), (0.003, top - 0.05 + 0.02, 0.001), WHITE)
            b.box((x, 0.12, f - 0.0045), (ww, 0.003, 0.001), WHITE)
            b.box((x, 0.046, f - 0.006), (ww + 0.016, 0.008, 0.012), STONE_TRIM)
    prev = b.push((0, 0, hz))
    _each_side(b, arches)
    b.pop(prev)
    band(b, 0, hz, hall_w, hall_d, 0.035, STONE_TRIM, out=0.004, h=0.012)
    band(b, 0, hz, hall_w, hall_d, 0.205, STONE_TRIM, out=0.003, h=0.008)
    cornice(b, 0, hz, hall_w, hall_d, hall_h + 0.01, STONE_TRIM, out=0.008, h=0.02)

    b.chunk("Roof")
    ry = hall_h + 0.01
    hip(b, 0, hz, ry, hall_w + 0.01, hall_d + 0.01, 0.1, SLATE, overhang=0.02)
    # A cross gable over the entrance with a round window, its back buried in the hip.
    front = hz - hall_d / 2 - 0.004
    back = hz + 0.0
    gable(b, 0, (front + back) / 2, ry, back - front, 0.15, 0.085, SLATE, brick, overhang=0.016, along_z=True)
    _disc(b, 0, ry + 0.032, front - 0.002, 0.034, 0.002, GLASS_LIGHT, segs=14)
    b.torus((0, ry + 0.032, front - 0.002), 0.018, 0.006, STONE_TRIM, segs=14, tube_segs=4, r=rot(90, 0, 0))
    b.box((0, ry + 0.032, front - 0.004), (0.03, 0.003, 0.002), WHITE)
    b.box((0, ry + 0.032, front - 0.004), (0.003, 0.03, 0.002), WHITE)
    # Ridge cresting with finials, and two chimneys.
    rr = (hall_w - hall_d) / 2
    b.box((0, ry + 0.104, hz), (rr * 2, 0.006, 0.004), IRON)
    for k in range(7):
        b.cyl((-rr + k * rr / 3, ry + 0.1, hz), 0.004, 0.022 if k % 3 == 0 else 0.014, IRON, segs=4, dia_top=0.001)
    for sx in (-1, 1):
        chimney(b, sx * hall_w * 0.32, ry + 0.02, hz + 0.06, w=0.035, h=0.1)

    b.chunk("ClockTower")
    tx, tw, th = hall_w * 0.5 + 0.03, 0.12, 0.62
    b.box((tx, 0.02, hz), (tw + 0.014, 0.04, tw + 0.014), STONE_TRIM)
    _walls(b, tw, th, brick, x=tx, z=hz)
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((tx + sx * tw / 2, th / 2, hz + sz * tw / 2), (0.014, th, 0.014), STONE_TRIM)
    for y in (0.24, 0.44):
        band(b, tx, hz, tw, tw, y, STONE_TRIM, out=0.004, h=0.01)
    prev = b.push((tx, 0, hz))

    def tower_face(side):
        f = -tw / 2
        # Tall arched slit windows, then a louvered belfry opening, then the clock.
        for y0 in (0.27, 0.12) if side != 0 else (0.27,):
            b.box((0, y0 + 0.04, f - 0.002), (0.022, 0.08, 0.002), GLASS)
            b.ball((0, y0 + 0.08, f - 0.002), (0.022, 0.022, 0.002), GLASS, segs=8, rings=4, half=True)
        b.box((0, 0.46 + 0.016, f - 0.002), (0.05, 0.032, 0.002), DARK)
        for k in range(4):
            b.box((0, 0.462 + k * 0.008, f - 0.004), (0.05, 0.003, 0.004), STONE_TRIM, r=rot(-30, 0, 0))
        cy = th - 0.07
        b.box((0, cy, f - 0.0015), (tw * 0.84, tw * 0.84, 0.003), STONE_TRIM)
        _disc(b, 0, cy, f - 0.004, tw * 0.76, 0.0025, BLACK, segs=16)
        _disc(b, 0, cy, f - 0.0055, tw * 0.66, 0.0015, WHITE, segs=16)
        for k in range(4):
            a = k * math.pi / 2
            b.box((math.cos(a) * tw * 0.27, cy + math.sin(a) * tw * 0.27, f - 0.006), (0.006, 0.006, 0.001), BLACK)
        b.box((0, cy + 0.012, f - 0.0065), (0.004, 0.026, 0.001), BLACK)
        b.box((0.009, cy, f - 0.0065), (0.02, 0.004, 0.001), BLACK)
        if side == 0:
            door(b, 0, f, 0.034, 0.065, frame=STONE_TRIM, leaf=DOOR, y=0.04)
    _each_side(b, tower_face)
    b.pop(prev)
    cornice(b, tx, hz, tw, tw, th + 0.012, STONE_TRIM, out=0.01, h=0.02)
    hip(b, tx, hz, th + 0.012, tw + 0.01, tw + 0.01, 0.12, SLATE, overhang=0.012)
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.cyl((tx + sx * (tw / 2 + 0.008), th + 0.012, hz + sz * (tw / 2 + 0.008)), 0.014, 0.05, STONE_TRIM, segs=4, dia_top=0.001, smooth=False)
    b.cyl((tx, th + 0.12, hz), 0.006, 0.07, GOLD, segs=6)
    b.ball((tx, th + 0.15, hz), (0.012, 0.012, 0.012), GOLD, segs=6, rings=4)

    b.chunk("Platform")
    pz = -w * 0.2
    b.box((0, 0.012, pz), (w, 0.024, 0.12), STONE_TRIM)
    b.box((0, 0.025, pz - 0.054), (w, 0.004, 0.012), C((0.95, 0.85, 0.2)))
    green = C((0.2, 0.32, 0.25), 0.4, 0.5)
    cream = C((0.93, 0.86, 0.66))
    # A gabled canopy on iron posts with brackets, edged by a sawtooth valance.
    ridge_y, eave_y, half = 0.172, 0.148, 0.085
    for k in range(6):
        x = -w * 0.45 + k * w * 0.18
        b.cyl((x, 0.024, pz), 0.012, ridge_y - 0.03, green, segs=8)
        b.box((x, 0.03, pz), (0.02, 0.012, 0.02), green)
        for sz in (-1, 1):
            _bar(b, (x, 0.11, pz), (x, eave_y - 0.004, pz + sz * half * 0.7), 0.005, green)
    L = w * 0.51
    for sz in (-1, 1):
        b.quad_solid([(-L, ridge_y, pz), (L, ridge_y, pz), (L, eave_y, pz + sz * half), (-L, eave_y, pz + sz * half)],
                     0.006, R("seam", (0.42, 0.58, 0.48)), outward=(0, 1, 0))
        ez = pz + sz * (half + 0.002)
        b.box((0, eave_y - 0.01, ez), (L * 2, 0.012, 0.003), cream)
        teeth = 36
        for k in range(teeth):
            x0 = -L + k * L * 2 / teeth
            x1 = x0 + L * 2 / teeth
            tri = [(x0, eave_y - 0.016, ez), (x1, eave_y - 0.016, ez), ((x0 + x1) / 2, eave_y - 0.03, ez)]
            _face(b, tri, cream, (0, 0, sz))
            _face(b, tri, cream, (0, 0, -sz))
    b.box((0, ridge_y + 0.004, pz), (L * 2 + 0.01, 0.008, 0.012), green)
    # A hanging station sign, benches, a luggage cart and lamps.
    for sx in (-1, 1):
        b.box((sx * 0.05, 0.135, pz), (0.003, 0.03, 0.003), IRON)
    b.box((0, 0.11, pz), (0.13, 0.03, 0.006), cream)
    for sz in (-1, 1):
        b.box((0, 0.11, pz + sz * 0.0035), (0.1, 0.012, 0.002), green)
    for sx in (-1, 1):
        _bench(b, sx * 0.13, pz + 0.035, 0, w=0.08)
        lamp_post(b, sx * w * 0.36, pz - 0.035, 0.09)
    cx = 0.3
    b.box((cx, 0.034, pz + 0.02), (0.07, 0.006, 0.04), WOOD)
    for sx in (-1, 1):
        b.cyl((cx + sx * 0.025, 0.033, pz + 0.002), 0.016, 0.004, IRON, segs=8, r=rot(90, 0, 0))
        b.cyl((cx + sx * 0.025, 0.033, pz + 0.034), 0.016, 0.004, IRON, segs=8, r=rot(90, 0, 0))
    b.box((cx - 0.012, 0.05, pz + 0.02), (0.035, 0.026, 0.026), C((0.45, 0.28, 0.16)))
    b.box((cx + 0.018, 0.046, pz + 0.022), (0.026, 0.018, 0.022), C((0.2, 0.3, 0.45)))
    b.box((cx + 0.016, 0.062, pz + 0.02), (0.02, 0.014, 0.018), C((0.6, 0.2, 0.15)))

    b.chunk("Track")
    tz = -w * 0.38
    tl = w * 1.22 / 2
    b.loft([(-tl, tz - 0.0375), (tl, tz - 0.0375), (tl, tz + 0.0375), (-tl, tz + 0.0375)],
           [(-tl, tz - 0.029), (tl, tz - 0.029), (tl, tz + 0.029), (-tl, tz + 0.029)], 0.0, 0.007, R("gravel", (0.62, 0.58, 0.52)))
    ties = 22
    for k in range(ties):
        b.box((-tl + 0.012 + k * (tl * 2 - 0.024) / (ties - 1), 0.0095, tz), (0.013, 0.006, 0.066), C((0.36, 0.26, 0.18)))
    for dz in (-0.022, 0.022):
        b.box((0, 0.0145, tz + dz), (tl * 2, 0.004, 0.008), STEEL)
        b.box((0, 0.0185, tz + dz), (tl * 2, 0.004, 0.005), METAL)
    b.chunk("Train")
    _train(b, tz, 0.0205)
    return b


def _train(b, tz, rt):
    """A steam locomotive (chimney toward -X) with its tender and two coaches, wheels standing on the rails at rt."""
    loco = C((0.12, 0.12, 0.13), 0.4, 0.5)
    red = C((0.62, 0.12, 0.12), 0.3, 0.55)
    green = C((0.2, 0.32, 0.25), 0.3, 0.55)
    cream = C((0.93, 0.86, 0.66))
    roof = C((0.25, 0.25, 0.27))

    def wheels(x, r, mat, hub=None):
        for s in (-1, 1):
            z = tz + s * 0.022
            b.cyl((x, rt + r, z - 0.003), r * 2, 0.006, mat, segs=10, r=rot(90, 0, 0))
            if hub:
                b.cyl((x, rt + r, z + (0.003 if s > 0 else -0.005)), r * 0.8, 0.002, hub, segs=6, r=rot(90, 0, 0), smooth=False)

    # Locomotive: frame and running boards, drivers with rods, cylinders, boiler with brass bands, smokebox,
    # headlamp, flared stack, domes, cab and a cowcatcher.
    b.box((-0.285, rt + 0.021, tz), (0.21, 0.02, 0.03), red)
    b.box((-0.285, rt + 0.0335, tz), (0.22, 0.005, 0.07), loco)
    b.box((-0.285, rt + 0.031, tz), (0.22, 0.003, 0.072), red)
    for x in (-0.29, -0.255, -0.22):
        wheels(x, 0.014, red, GOLD)
    wheels(-0.372, 0.009, red, GOLD)
    for s in (-1, 1):
        z = tz + s * 0.03
        _xcyl(b, -0.355, -0.315, rt + 0.02, z, 0.018, loco, segs=10)
        b.box((-0.255, rt + 0.01, tz + s * 0.029), (0.076, 0.004, 0.003), METAL)
        b.box((-0.29, rt + 0.017, tz + s * 0.032), (0.07, 0.004, 0.003), METAL, r=rot(0, 0, 5))
    _xcyl(b, -0.365, -0.2, rt + 0.06, tz, 0.05, loco, segs=14)
    for x in (-0.33, -0.27, -0.215):
        _xcyl(b, x - 0.002, x + 0.002, rt + 0.06, tz, 0.053, GOLD, segs=14)
    _xcyl(b, -0.39, -0.362, rt + 0.06, tz, 0.052, DARK, segs=14)
    _xcyl(b, -0.393, -0.39, rt + 0.06, tz, 0.038, METAL, segs=14)
    b.box((-0.384, rt + 0.093, tz), (0.014, 0.014, 0.014), loco)
    _xcyl(b, -0.393, -0.39, rt + 0.093, tz, 0.01, LAMP, segs=8)
    b.cyl((-0.362, rt + 0.08, tz), 0.014, 0.032, loco, segs=10, dia_top=0.026)
    b.cyl((-0.362, rt + 0.112, tz), 0.029, 0.005, loco, segs=10)
    b.ball((-0.3, rt + 0.083, tz), (0.022, 0.03, 0.022), GOLD, segs=10, rings=6)
    b.ball((-0.248, rt + 0.083, tz), (0.018, 0.024, 0.018), loco, segs=8, rings=6)
    b.cyl((-0.212, rt + 0.08, tz), 0.005, 0.016, GOLD, segs=6)
    b.box((-0.175, rt + 0.0705, tz), (0.05, 0.074, 0.066), loco)
    for s in (-1, 1):
        b.box((-0.175, rt + 0.087, tz + s * 0.0335), (0.028, 0.022, 0.002), GLASS_LIGHT)
        b.box((-0.2005, rt + 0.094, tz + s * 0.02), (0.002, 0.016, 0.014), GLASS_LIGHT)
        b.box((-0.175, rt + 0.04, tz + s * 0.0335), (0.05, 0.004, 0.002), red)
    b.box((-0.173, rt + 0.111, tz), (0.068, 0.008, 0.078), red)
    b.prism([(-0.425, tz), (-0.392, tz - 0.032), (-0.392, tz + 0.032)], rt - 0.004, rt + 0.018, red)
    b.box((-0.393, rt + 0.024, tz), (0.006, 0.012, 0.072), red)

    # Tender: frame, wheels, a red-lined body heaped with coal.
    b.box((-0.11, rt + 0.02, tz), (0.066, 0.02, 0.03), red)
    for x in (-0.132, -0.088):
        wheels(x, 0.01, BLACK)
    b.box((-0.11, rt + 0.052, tz), (0.07, 0.044, 0.064), loco)
    b.box((-0.11, rt + 0.066, tz), (0.072, 0.005, 0.066), red)
    b.ball((-0.112, rt + 0.072, tz), (0.062, 0.034, 0.056), BLACK, segs=8, rings=6, half=True)
    b.box((-0.1475, rt + 0.03, tz), (0.012, 0.006, 0.01), IRON)

    # Two coaches: bogies, underframe, green body with a cream band, lit windows, doors, clerestory roof.
    def coach(cx):
        L = 0.19
        for k in (-1, 1):
            bx = cx + k * 0.062
            b.box((bx, rt + 0.017, tz), (0.05, 0.012, 0.034), BLACK)
            for dx in (-0.015, 0.015):
                wheels(bx + dx, 0.009, BLACK)
        b.box((cx, rt + 0.026, tz), (L - 0.01, 0.006, 0.05), BLACK)
        b.box((cx, rt + 0.059, tz), (L, 0.06, 0.06), green)
        b.box((cx, rt + 0.05, tz), (L + 0.002, 0.005, 0.062), cream)
        for s in (-1, 1):
            for k in range(7):
                b.box((cx - 0.072 + k * 0.024, rt + 0.069, tz + s * 0.0305), (0.016, 0.018, 0.002), LIT)
            for k in (-1, 1):
                b.box((cx + k * 0.088, rt + 0.06, tz + s * 0.0305), (0.01, 0.046, 0.002), C((0.14, 0.22, 0.17)))
        b.box((cx, rt + 0.093, tz), (L + 0.006, 0.008, 0.068), roof)
        b.box((cx, rt + 0.101, tz), (L - 0.04, 0.009, 0.03), roof)
        for s in (-1, 1):
            b.box((cx + s * (L / 2 + 0.004), rt + 0.058, tz), (0.008, 0.044, 0.04), BLACK)

    coach(0.032)
    coach(0.234)
    for x in (-0.069, 0.133):
        b.box((x, rt + 0.03, tz), (0.012, 0.006, 0.01), IRON)


# ---- utilities ----

def power_plant():
    """The Electric Company: a buttressed brick turbine hall with arched windows, a roof monitor and a lightning
    badge over the loading door, two striped smokestacks with service rings, and a fenced transformer yard with
    a lattice pylon carrying the lines away."""
    b = Builder()
    w = 0.81
    hw, hd, hh = w * 0.62, w * 0.42, 0.28
    hx, hz = -w * 0.12, w * 0.1
    brick = P("brick")
    seam = R("seam", (0.55, 0.57, 0.6))
    b.chunk("Hall")
    b.box((hx, 0.015, hz), (hw + 0.012, 0.03, hd + 0.012), STONE_TRIM)
    _walls(b, hw, hh, brick, d=hd, x=hx, z=hz)
    prev = b.push((hx, 0, hz))

    def bays(side):
        span = hw if side % 2 == 0 else hd
        depth = hd if side % 2 == 0 else hw
        n = 5 if side % 2 == 0 else 3
        f = -depth / 2
        for k in range(1, n):
            x = -span / 2 + span * k / n
            b.box((x, hh / 2, f - 0.006), (0.022, hh, 0.012), brick)
            b.box((x, 0.05, f - 0.008), (0.026, 0.1, 0.016), STONE_TRIM)
        for k in range(n):
            x = -span / 2 + span * (k + 0.5) / n
            ww = span / n * 0.5
            if side == 0 and k == n // 2:
                # A roller-shutter loading door with the company badge over it.
                dw = span / n * 0.66
                b.box((x, 0.085, f - 0.002), (dw + 0.016, 0.17, 0.004), STONE_TRIM)
                b.box((x, 0.08, f - 0.0045), (dw, 0.16, 0.002), METAL)
                for j in range(10):
                    b.box((x, 0.01 + j * 0.016, f - 0.006), (dw, 0.002, 0.002), STEEL)
                _disc(b, x, 0.222, f - 0.004, 0.076, 0.003, STONE_TRIM, segs=20)
                _disc(b, x, 0.222, f - 0.006, 0.064, 0.002, C((0.98, 0.85, 0.2)), segs=20)
                bolt = (((-0.002, 0.026), (0.014, 0.026), (0.004, 0.004), (-0.012, 0.004)),
                        ((-0.006, 0.008), (0.012, 0.008), (-0.008, -0.028)))
                for part in bolt:
                    _face(b, [(x + px, 0.222 + py, f - 0.0062) for px, py in part], BLACK, (0, 0, -1))
                continue
            b.box((x, hh * 0.44, f - 0.002), (ww, hh * 0.56, 0.004), GLASS)
            b.ball((x, hh * 0.72, f - 0.002), (ww, ww, 0.004), GLASS, segs=8, rings=4, half=True)
            b.ball((x, hh * 0.72, f - 0.001), (ww + 0.014, ww + 0.014, 0.002), STONE_TRIM, segs=8, rings=4, half=True)
            for j in range(2):
                b.box((x, hh * 0.3 + j * hh * 0.2, f - 0.0045), (ww, 0.004, 0.002), WHITE)
            b.box((x, hh * 0.16 - 0.004, f - 0.006), (ww + 0.014, 0.008, 0.012), STONE_TRIM)
    _each_side(b, bays)
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * (hw / 2 + 0.002), hh / 2, sz * (hd / 2 + 0.002)), (0.026, hh, 0.026), brick)
    b.pop(prev)
    band(b, hx, hz, hw, hd, hh * 0.86, STONE_TRIM, out=0.008, h=0.01)
    cornice(b, hx, hz, hw, hd, hh + 0.01, STONE_TRIM, out=0.01, h=0.02)
    b.chunk("Roof")
    gable(b, hx, hz, hh + 0.01, hw, hd, 0.07, seam, brick)
    # A glazed monitor along the ridge to light the turbine floor.
    my = hh + 0.01 + 0.07 + 0.006
    b.box((hx, my + 0.012, hz), (hw * 0.6, 0.04, 0.06), STEEL)
    for sz in (-1, 1):
        b.box((hx, my + 0.018, hz + sz * 0.031), (hw * 0.58, 0.02, 0.002), GLASS_LIGHT)
        for k in range(9):
            b.box((hx - hw * 0.29 + k * hw * 0.58 / 8, my + 0.018, hz + sz * 0.0325), (0.003, 0.022, 0.002), WHITE)
    gable(b, hx, hz, my + 0.032, hw * 0.6, 0.06, 0.022, seam, STEEL, overhang=0.012, thick=0.008)

    b.chunk("Stacks")
    for k in range(2):
        sx, sz = hx - hw * 0.25 + k * hw * 0.5, hz + hd * 0.5 + 0.06
        b.cyl((sx, 0, sz), 0.1, 0.05, STONE_TRIM, segs=8, smooth=False)
        b.cyl((sx, 0.05, sz), 0.1, 0.012, STONE_TRIM, segs=8, dia_top=0.088, smooth=False)
        bands = 7
        height = 0.95
        for j in range(bands):
            y0 = 0.06 + j * height / bands
            d0 = 0.085 - 0.025 * j / bands
            d1 = 0.085 - 0.025 * (j + 1) / bands
            b.cyl((sx, y0, sz), d0, height / bands, C((0.95, 0.95, 0.93)) if j % 2 == 0 else C((0.82, 0.15, 0.12)), segs=12, dia_top=d1, cap=j == bands - 1)
        top = 0.06 + height
        b.cyl((sx, top - 0.03, sz), 0.068, 0.03, DARK, segs=16, dia_top=0.07)
        b.cyl((sx, top, sz), 0.07, 0.02, DARK, segs=16)
        b.ball((sx, top + 0.012, sz), (0.016, 0.016, 0.016), BEACON, segs=6, rings=4)
        # A service ring two-thirds up, and a ladder up the back.
        ry = 0.06 + height * 0.66
        rd = 0.085 - 0.025 * 0.66
        b.cyl((sx, ry, sz), rd + 0.03, 0.004, STEEL, segs=16, smooth=False)
        b.torus((sx, ry + 0.022, sz), rd / 2 + 0.014, 0.003, STEEL, segs=16, tube_segs=4)
        for j in range(8):
            a = j / 8 * math.tau
            b.box((sx + math.cos(a) * (rd / 2 + 0.014), ry + 0.011, sz + math.sin(a) * (rd / 2 + 0.014)), (0.002, 0.022, 0.002), STEEL)
        for lx in (-0.006, 0.006):
            _bar(b, (sx + lx, 0.06, sz + 0.044), (sx + lx, top - 0.01, sz + 0.032), 0.002, STEEL)
        # The flue from the hall into the stack.
        b.box((sx, 0.2, hz + hd / 2 + 0.008), (0.04, 0.04, 0.03), METAL)

    b.chunk("Yard")
    yx, yz = w * 0.36, -w * 0.15
    b.box((yx, 0.004, yz), (0.22, 0.008, 0.3), R("gravel", (0.7, 0.7, 0.68)))
    for k in range(3):
        bx = yx - 0.06 + (k % 2) * 0.12
        bz = yz - 0.08 + k * 0.08
        b.box((bx, 0.012, bz), (0.07, 0.008, 0.05), STONE_TRIM)
        b.box((bx, 0.04, bz), (0.05, 0.05, 0.034), C((0.55, 0.6, 0.55), 0.3, 0.5))
        for sx in (-1, 1):
            # Radiator fins on the ends.
            for j in range(3):
                b.box((bx + sx * 0.03, 0.038, bz - 0.01 + j * 0.01), (0.012, 0.04, 0.003), C((0.5, 0.55, 0.5), 0.3, 0.5))
        for j in range(2):
            ix = bx - 0.012 + j * 0.024
            b.cyl((ix, 0.065, bz), 0.008, 0.008, C((0.85, 0.8, 0.7)), segs=6)
            b.cyl((ix, 0.073, bz), 0.011, 0.003, C((0.55, 0.32, 0.2)), segs=6)
            b.cyl((ix, 0.076, bz), 0.007, 0.021, C((0.85, 0.8, 0.7)), segs=6, dia_top=0.004)
    fence(b, yx, yz - 0.15, 0.22, h=0.05, mat=METAL, posts=6)
    fence(b, yx - 0.11, yz, 0.3, h=0.05, mat=METAL, posts=7, along_x=False)
    fence(b, yx + 0.11, yz, 0.3, h=0.05, mat=METAL, posts=7, along_x=False)
    for sx in (-1, 1):
        b.box((yx + sx * 0.045, 0.05, yz - 0.15), (0.004, 0.012, 0.004), BEACON if sx < 0 else METAL)
    b.box((yx, 0.03, yz - 0.1525), (0.04, 0.026, 0.002), C((0.98, 0.85, 0.2)))
    # A lattice pylon: four splayed legs, X bracing, two cross arms with insulators.
    px, pz = yx, yz + 0.12
    base, top, peak = 0.034, 0.012, 0.36

    def leg(sx, sz, y):
        t = y / 0.3
        hw_ = base + (top - base) * t
        return (px + sx * hw_, y, pz + sz * hw_)
    for sx in (-1, 1):
        for sz in (-1, 1):
            _bar(b, leg(sx, sz, 0), leg(sx, sz, 0.3), 0.005, STEEL)
            _bar(b, leg(sx, sz, 0.3), (px, peak, pz), 0.004, STEEL)
    levels = (0.0, 0.08, 0.16, 0.235, 0.3)
    for i in range(len(levels) - 1):
        y0, y1 = levels[i], levels[i + 1]
        for (ax, az), (cx_, cz_) in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
            _bar(b, leg(ax, az, y0), leg(cx_, cz_, y1), 0.0025, STEEL)
            _bar(b, leg(cx_, cz_, y0), leg(ax, az, y1), 0.0025, STEEL)
    for ay, aw in ((0.3, 0.14), (0.25, 0.11)):
        _bar(b, (px - aw / 2, ay, pz), (px + aw / 2, ay, pz), 0.006, STEEL)
        for sx in (-1, 1):
            b.cyl((px + sx * aw / 2, ay - 0.024, pz), 0.008, 0.024, C((0.85, 0.8, 0.7)), segs=6)
    # Lines from the arms down to the transformer bushings.
    for sx, ay, aw, c in ((-1, 0.25, 0.11, (yx - 0.072, 0.097, yz + 0.08)), (1, 0.25, 0.11, (yx + 0.048, 0.097, yz)),
                          (-1, 0.3, 0.14, (yx - 0.072, 0.097, yz - 0.08))):
        a = (px + sx * aw / 2, ay - 0.024, pz)
        mid = ((a[0] + c[0]) / 2, (a[1] + c[1]) / 2 - 0.02, (a[2] + c[2]) / 2)
        strand(b, [a, mid, c], 0.0015, BLACK, segs=3, caps=False, smooth=False)
    return b


def water_tower():
    """Water Works: a riveted steel water tower on splayed, braced legs with a railed catwalk, a ladder and a
    painted band, beside a brick pump house whose main runs into the riser."""
    b = Builder()
    w = 0.696
    legs_h, tank_d, tank_h = 0.48, w * 0.56, 0.24
    tx = w * 0.08
    blue = C((0.36, 0.62, 0.84), 0.4, 0.55)
    b.chunk("Legs")
    r = tank_d * 0.38
    rb = r * 1.22

    def leg(k, y):
        a = math.radians(45 + 90 * k)
        rr = rb + (r - rb) * y / legs_h
        return (tx + math.cos(a) * rr, y, math.sin(a) * rr)
    for k in range(4):
        _bar(b, leg(k, 0.0), leg(k, legs_h + 0.01), 0.016, STEEL)
        lx, _, lz = leg(k, 0.0)
        b.box((lx, 0.012, lz), (0.04, 0.024, 0.04), STONE_TRIM)
        b.box((lx, 0.026, lz), (0.026, 0.004, 0.026), STEEL)
    levels = (0.02, 0.17, 0.33, legs_h - 0.01)
    for k in range(4):
        for i in range(len(levels) - 1):
            y0, y1 = levels[i], levels[i + 1]
            if i > 0:
                _bar(b, leg(k, y0), leg((k + 1) % 4, y0), 0.007, STEEL)
            _bar(b, leg(k, y0), leg((k + 1) % 4, y1), 0.0035, STEEL)
            _bar(b, leg((k + 1) % 4, y0), leg(k, y1), 0.0035, STEEL)
    # The riser pipe, ladder up the front leg line.
    b.cyl((tx, 0.0, 0), 0.03, legs_h + 0.02, METAL, segs=10)
    b.cyl((tx, 0.0, 0), 0.05, 0.03, STONE_TRIM, segs=10)
    lz = -r - 0.02
    for sx in (-1, 1):
        b.box((tx + sx * 0.012, legs_h / 2 + 0.01, lz), (0.003, legs_h + 0.02, 0.003), STEEL)
    for k in range(12):
        b.box((tx, 0.03 + k * legs_h / 12, lz), (0.024, 0.003, 0.003), STEEL)

    b.chunk("Tank")
    ty = legs_h + 0.02
    b.ball((tx, ty, 0), (tank_d, 0.1, tank_d), blue, segs=16, rings=6)
    b.cyl((tx, ty, 0), tank_d, tank_h, blue, segs=24)
    for k in range(1, 4):
        b.cyl((tx, ty + k * tank_h / 4, 0), tank_d + 0.004, 0.004, C((0.3, 0.52, 0.72), 0.4, 0.5), segs=24)
    for k in range(8):
        a = k / 8 * math.tau + 0.13
        b.box((tx + math.cos(a) * tank_d / 2, ty + tank_h / 2, math.sin(a) * tank_d / 2), (0.004, tank_h, 0.004),
              C((0.3, 0.52, 0.72), 0.4, 0.5), r=rot(0, -math.degrees(a), 0))
    b.torus((tx, ty + tank_h, 0), tank_d / 2 + 0.006, 0.01, blue, segs=24, tube_segs=4)
    b.cyl((tx, ty + tank_h, 0), tank_d * 1.06, 0.1, blue, segs=24, dia_top=0.02)
    b.ball((tx, ty + 0.1 + tank_h, 0), (0.025, 0.025, 0.025), blue, segs=8, rings=6)
    b.cyl((tx, ty + 0.1 + tank_h + 0.012, 0), 0.004, 0.03, METAL, segs=4)
    # Roof hatch, and the painted band hugging the tank.
    b.box((tx + 0.05, ty + tank_h + 0.05, -0.04), (0.036, 0.012, 0.03), blue, r=rot(-25, 35, 0))
    R_ = tank_d / 2
    _arc_panel(b, tx, 0, R_ + 0.003, -42, 42, ty + tank_h * 0.42, ty + tank_h * 0.7, WHITE, segs=10)
    _arc_panel(b, tx, 0, R_ + 0.005, -34, 34, ty + tank_h * 0.5, ty + tank_h * 0.62, C((0.2, 0.4, 0.7)), segs=8)
    _arc_panel(b, tx, 0, R_ + 0.005, -42, 42, ty + tank_h * 0.40, ty + tank_h * 0.42, C((0.2, 0.4, 0.7)), segs=10)
    _arc_panel(b, tx, 0, R_ + 0.005, -42, 42, ty + tank_h * 0.70, ty + tank_h * 0.72, C((0.2, 0.4, 0.7)), segs=10)
    # A ladder from the catwalk up the tank side.
    for sx in (-1, 1):
        b.box((tx + sx * 0.01, ty + tank_h / 2 + 0.02, -R_ - 0.008), (0.003, tank_h + 0.04, 0.003), STEEL)
    for k in range(9):
        b.box((tx, ty + 0.03 + k * tank_h / 8, -R_ - 0.008), (0.02, 0.003, 0.003), STEEL)

    b.chunk("Catwalk")
    b.cyl((tx, legs_h + 0.015, 0), tank_d * 1.25, 0.006, STEEL, segs=24)
    for k in range(16):
        a = k / 16 * math.tau
        b.box((tx + math.cos(a) * tank_d * 0.62, legs_h + 0.04, math.sin(a) * tank_d * 0.62), (0.003, 0.05, 0.003), STEEL)
    for y in (0.065, 0.042):
        b.torus((tx, legs_h + y, 0), tank_d * 0.62, 0.004, STEEL, segs=16, tube_segs=4)
    for k in range(8):
        a = k / 8 * math.tau + math.pi / 8
        _bar(b, (tx + math.cos(a) * r, legs_h - 0.04, math.sin(a) * r),
             (tx + math.cos(a) * tank_d * 0.6, legs_h + 0.014, math.sin(a) * tank_d * 0.6), 0.004, STEEL)

    b.chunk("PumpHouse")
    px, pz = -w * 0.32, -w * 0.12
    brick = P("brick")
    b.box((px, 0.01, pz), (0.17, 0.02, 0.15), STONE_TRIM)
    _walls(b, 0.16, 0.12, brick, d=0.14, x=px, z=pz)
    band(b, px, pz, 0.16, 0.14, 0.115, STONE_TRIM, out=0.004, h=0.01)
    gable(b, px, pz, 0.12, 0.16, 0.14, 0.06, SLATE, brick)
    door(b, px, pz - 0.07, 0.035, 0.07, frame=STONE_TRIM, leaf=C((0.2, 0.3, 0.45)), y=0.02, canopy=STONE_TRIM)
    for sz in (-1, 1):
        # Arched windows down both sides.
        b.box((px - 0.0815, 0.07, pz + sz * 0.035), (0.004, 0.04, 0.026), GLASS_LIGHT)
        b.box((px - 0.083, 0.068, pz + sz * 0.035), (0.002, 0.003, 0.026), WHITE)
        b.box((px - 0.085, 0.048, pz + sz * 0.035), (0.01, 0.005, 0.034), STONE_TRIM)
    chimney(b, px - 0.04, 0.15, pz + 0.035, w=0.026, h=0.07)
    b.box((px, 0.165, pz - 0.0715), (0.07, 0.02, 0.004), C((0.2, 0.4, 0.7)))
    b.box((px, 0.165, pz - 0.074), (0.054, 0.006, 0.002), WHITE)
    # The main: out of the pump house, along to the tower and up into the riser, with a valve wheel.
    my = 0.035
    _xcyl(b, px + 0.08, tx, my, pz, 0.024, METAL, segs=10)
    b.ball((tx, my, pz), (0.03, 0.03, 0.03), METAL, segs=10, rings=6)
    b.cyl((tx, my, pz), 0.024, -pz, METAL, segs=10, r=rot(90, 0, 0))
    vx = (px + 0.08 + tx) / 2
    b.cyl((vx, my, pz), 0.032, 0.02, STEEL, segs=10, r=rot(0, 0, 90))
    b.cyl((vx - 0.004, my, pz), 0.006, 0.035, STEEL, segs=6)
    b.torus((vx - 0.004, my + 0.035, pz), 0.012, 0.004, RED, segs=12, tube_segs=4)
    return b


# ---- fountain park ----

def fountain():
    """The fountain park's centerpiece: a three-tier fountain with balustered stems, rimmed bowls spilling
    streams of water over a wide basin with arching jets, on a paved plaza with benches, lamps and planted hedges."""
    b = Builder()
    size = LOT
    pave = P("stone", (0.85, 0.82, 0.76))
    stone = P("stone", (0.92, 0.9, 0.86))
    b.chunk("Paths")
    for along in (True, False):
        b.box((0, 0.003, 0), (size * 0.98, 0.006, 0.08) if along else (0.08, 0.006, size * 0.98), pave)
    for along in (True, False):
        for s in (-1, 1):
            # Low curbs along both sides of each path.
            b.box((0, 0.004, s * 0.042) if along else (s * 0.042, 0.004, 0), (size * 0.98, 0.008, 0.005) if along else (0.005, 0.008, size * 0.98), STONE_TRIM)
    b.cyl((0, 0, 0), size * 0.55, 0.008, pave, segs=32, smooth=False)
    b.torus((0, 0.008, 0), size * 0.275, 0.008, STONE_TRIM, segs=24, tube_segs=3)
    # Hedge arcs in the four quadrants, with flowers along their inner side.
    hr = 0.35
    flowers = [C((0.92, 0.3, 0.35)), C((0.98, 0.85, 0.3)), C((0.95, 0.95, 0.95)), C((0.7, 0.4, 0.85))]
    for q in range(4):
        a0, a1 = q * 90 + 12, q * 90 + 78
        n = 7
        for k in range(n):
            a = math.radians(a0 + (a1 - a0) * (k + 0.5) / n)
            seg = math.radians(a1 - a0) / n * hr + 0.004
            b.box((math.cos(a) * hr, 0.017, math.sin(a) * hr), (0.03, 0.034, seg), LEAF_DARK, r=rot(0, -math.degrees(a), 0))
        for k in range(4):
            a = math.radians(a0 + 8 + (a1 - a0 - 16) * k / 3)
            fr = hr - 0.03
            b.ball((math.cos(a) * fr, 0.012, math.sin(a) * fr), (0.018, 0.016, 0.018), LEAF, segs=6, rings=3)
            b.ball((math.cos(a) * fr, 0.021, math.sin(a) * fr), (0.01, 0.008, 0.01), flowers[(q + k) % 4], segs=5, rings=3)

    b.chunk("Basin")
    d = size * 0.42
    b.cyl((0, 0, 0), d + 0.05, 0.014, STONE_TRIM, segs=32, smooth=False)
    b.torus((0, 0.03, 0), d / 2, 0.035, WHITE, segs=32, tube_segs=6)
    b.cyl((0, 0.0, 0), d - 0.02, 0.03, stone, segs=32, smooth=False)
    b.cyl((0, 0.03, 0), d - 0.03, 0.006, WATER, segs=32, smooth=False)
    # Four bronze fish on the rim spouting arcs of water toward the center.
    for k in range(4):
        a = k * math.pi / 2 + math.pi / 4
        ca, sa = math.cos(a), math.sin(a)
        rr = d / 2
        b.ball((ca * rr, 0.056, sa * rr), (0.02, 0.016, 0.02), COPPER, segs=8, rings=5)
        b.cyl((ca * (rr - 0.008), 0.058, sa * (rr - 0.008)), 0.012, 0.012, COPPER, segs=6, dia_top=0.004,
              r=rot(0, -math.degrees(a) + 90, 0) @ rot(-70, 0, 0))
        jet = []
        for j in range(6):
            t = j / 5
            rj = rr - 0.014 - t * 0.09
            jet.append((ca * rj, 0.06 + 0.07 * math.sin(t * math.pi * 0.85) - 0.03 * t, sa * rj))
        strand(b, jet, [0.005 - 0.0015 * j / 5 for j in range(6)], C((0.75, 0.88, 1.0), 0.0, 0.95), segs=5)

    b.chunk("Tiers")
    y = 0.03
    tiers = ((0.2, 0.09), (0.13, 0.07), (0.07, 0.05))
    rims = []
    for k, (bowl, stem) in enumerate(tiers):
        sd = 0.034 - k * 0.006
        # A balustered stem: a foot, a swelling body and a neck.
        b.cyl((0, y, 0), sd * 1.5, 0.012, WHITE, segs=12)
        b.cyl((0, y + 0.012, 0), sd, stem * 0.35, WHITE, segs=12, dia_top=sd * 1.35)
        b.cyl((0, y + 0.012 + stem * 0.35, 0), sd * 1.35, stem * 0.65 - 0.012, WHITE, segs=12, dia_top=sd * 0.8)
        y += stem
        by = y - 0.012
        b.cyl((0, by, 0), 0.03, bowl * 0.5, WHITE, segs=16, dia_top=bowl)
        rim_y = by + bowl * 0.5
        b.torus((0, rim_y, 0), bowl / 2, 0.008, WHITE, segs=16, tube_segs=4)
        b.cyl((0, rim_y - 0.004, 0), bowl * 0.94, 0.005, WATER, segs=16, smooth=False)
        rims.append((bowl, rim_y))
        y += bowl * 0.5 - 0.012
    # Water spills over each rim in thin streams curling down into the bowl (or basin) below.
    spray = C((0.75, 0.88, 1.0), 0.0, 0.95)
    lows = [0.036] + [r[1] for r in rims[:-1]]
    for (bowl, rim_y), low in zip(rims, lows):
        n = 6 + int(bowl * 30)
        for k in range(n):
            a = (k + 0.5) / n * math.tau
            pts = []
            for j in range(4):
                t = j / 3
                rr = bowl / 2 + 0.004 + 0.016 * math.sin(t * math.pi / 2)
                pts.append((math.cos(a) * rr, rim_y + 0.002 - (rim_y + 0.002 - low) * t ** 1.6, math.sin(a) * rr))
            strand(b, pts, [0.0035, 0.003, 0.0026, 0.0022], spray, segs=4, caps=False)
    b.ball((0, y + 0.022, 0), (0.032, 0.05, 0.032), COPPER, segs=8, rings=6)
    b.cyl((0, y + 0.044, 0), 0.008, 0.514 - (y + 0.044), C((0.75, 0.88, 1.0), 0.0, 0.95), segs=6, dia_top=0.002)

    b.chunk("Benches")
    for k in range(4):
        a = k * 90 + 45
        prev = b.push((0, 0, 0), a)
        _bench(b, 0, -size * 0.31, 180)
        b.pop(prev)
    for k in range(4):
        prev = b.push((0, 0, 0), k * 90)
        _street_lamp(b, 0.07, -size * 0.32, 0.12)
        b.pop(prev)
    return b


# ---- trees ----

def tree_model(kind):
    """Three cheap stylised trees: 0 a broad leafy tree of clustered blobs, 1 a layered conifer, 2 a poplar."""
    b = Builder()
    s = 0.2
    if kind == 1:
        b.cyl((0, 0, 0), s * 0.11, s * 0.3, TRUNK, segs=6)
        for i, (dia, y0, hh) in enumerate(((0.9, 0.14, 0.34), (0.74, 0.3, 0.3), (0.56, 0.45, 0.28), (0.36, 0.6, 0.47))):
            b.cyl((0, s * y0, 0), s * dia, s * hh, LEAF_DARK if i % 2 == 0 else LEAF, segs=8, dia_top=0.002, smooth=False, cap=False)
            b.cyl((0, s * y0, 0), s * dia, 0.001, LEAF_DARK, segs=8, dia_top=s * dia * 0.6, smooth=False, cap=False)
        return b
    if kind == 2:
        b.cyl((0, 0, 0), s * 0.1, s * 0.45, TRUNK, segs=6, dia_top=s * 0.07)
        b.ball((0, s * 0.72, 0), (s * 0.42, s * 0.6, s * 0.42), LEAF_DARK, segs=8, rings=6)
        b.ball((0.004, s * 0.9, -0.004), (s * 0.36, s * 0.55, s * 0.36), LEAF, segs=8, rings=6)
        b.ball((0, s * 1.12, 0), (s * 0.2, s * 0.26, s * 0.2), LEAF, segs=6, rings=4)
        return b
    b.cyl((0, 0, 0), s * 0.13, s * 0.48, TRUNK, segs=6, dia_top=s * 0.08)
    _bar(b, (0, s * 0.36, 0), (s * 0.16, s * 0.55, -s * 0.04), s * 0.04, TRUNK)
    _bar(b, (0, s * 0.4, 0), (-s * 0.14, s * 0.58, s * 0.06), s * 0.04, TRUNK)
    for dx, dy, dz, sz, mat in ((0, 0.74, 0, 0.66, LEAF), (0.17, 0.62, -0.08, 0.46, LEAF_DARK), (-0.16, 0.64, 0.1, 0.46, LEAF),
                                (0.06, 0.62, 0.17, 0.42, LEAF_DARK), (-0.07, 0.62, -0.17, 0.4, LEAF_DARK), (0.03, 0.88, 0.02, 0.4, LEAF)):
        b.ball((s * dx, s * dy, s * dz), (s * sz, s * sz * 0.86, s * sz), mat, segs=8, rings=6)
    return b


def build():
    groups = {"Landmark": landmark(), "Station": station(), "PowerPlant": power_plant(), "WaterTower": water_tower(),
              "Fountain": fountain()}
    for k in range(3):
        groups["Tree%d" % k] = tree_model(k)
    return groups

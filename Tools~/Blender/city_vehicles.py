"""
Things that move: cars, the airliner, the helicopter, the construction crane and the web-swinger's body parts.
Vehicles face +Z (Unity's forward) with their wheels or skids on y = 0.

- Car0..Car5: sedan, taxi, van, sports car, pickup, city bus. "paint" is the caller's color (fixed on the taxi and bus).
  Bodies are side profiles extruded across the car with rounded edges, notched over the wheels.
- Airliner: about 0.56 long. Its navigation lights are separate chunks (LightL red, LightR green, Strobe, Beacon)
  so CityView can blink them.
- Helicopter, HeliRotor, HeliTail: the body, the main rotor (spins about its own origin, the hub) and the tail rotor
  (spins about local X). HELI_ROTOR / HELI_TAIL are where the hubs sit on the body.
- CraneMast (1 unit tall, stretched to height) and CraneTop (jib, cab and counterweight, turning about Y).
- Sp_*: the web-swinger, one piece per limb with its origin at the joint it turns about; limbs hang down -Y.
"""
import math
import bmesh
from mathutils import Vector
from city_core import Builder, mat_name, rot
from city_parts import *

HELI_ROTOR = (0.0, 0.092, 0.005)
HELI_TAIL = (0.012, 0.075, -0.205)

GLASS_CAR = C((0.10, 0.14, 0.18), 0.5, 0.92)
TIRE = C((0.06, 0.06, 0.07), 0.0, 0.25)
UNDER = C((0.07, 0.07, 0.08), 0.0, 0.2)
TRIM = C((0.22, 0.22, 0.24), 0.3, 0.4)
GRILLE = C((0.08, 0.08, 0.09), 0.5, 0.6)
CHROME = C((0.82, 0.84, 0.87), 0.9, 0.75)
PLATE = C((0.95, 0.93, 0.6))
TAIL = E((0.95, 0.08, 0.06))
AMBER = E((1.0, 0.55, 0.1))


# ---- body helpers ----

def _area(pts):
    """Signed area of a closed profile [(z, y)], positive when counter-clockwise."""
    return sum(pts[i - 1][0] * p[1] - p[0] * pts[i - 1][1] for i, p in enumerate(pts)) / 2


def _inset(pts, d):
    """Moves every corner of a closed profile [(z, y)] inward by d (mitred, clamped at sharp corners)."""
    s = 1 if _area(pts) > 0 else -1
    n = len(pts)

    def left(a, b):
        dz, dy = b[0] - a[0], b[1] - a[1]
        l = math.hypot(dz, dy) or 1.0
        return -dy / l * s, dz / l * s

    out = []
    for i in range(n):
        n1, n2 = left(pts[i - 1], pts[i]), left(pts[i], pts[(i + 1) % n])
        k = d / max(0.4, 1 + n1[0] * n2[0] + n1[1] * n2[1])
        out.append((pts[i][0] + (n1[0] + n2[0]) * k, pts[i][1] + (n1[1] + n2[1]) * k))
    return out


def _crosses(pts):
    """True when two edges of a closed profile cross (an inset folded over itself)."""
    n = len(pts)

    def ccw(a, b, c):
        return (c[1] - a[1]) * (b[0] - a[0]) - (b[1] - a[1]) * (c[0] - a[0])

    for i in range(n):
        a, b = pts[i], pts[(i + 1) % n]
        for j in range(i + 2, n):
            if (j + 1) % n == i:
                continue
            c, d = pts[j], pts[(j + 1) % n]
            if ccw(a, b, c) * ccw(a, b, d) < 0 and ccw(c, d, a) * ccw(c, d, b) < 0:
                return True
    return False


# Rounded side edge in two steps whose faces turn 30 degrees each, so the shading blends (core hardens at 40).
_ROUND = ((1.0, 1.0), (0.634, 0.366), (0.0, 0.0))


def _shell(b, pts, hw, mat, r=0.005, lean=0.0, bands=(), under=None):
    """
    A body panel: the side profile [(z, y)] extruded across X to +-hw with its side edges rounded by r; lean pulls
    the top in by that fraction of hw (a cabin's tumblehome). bands [(y, mat)] repaint everything above y (cut
    exactly there); under paints the faces turned downward (wheel wells, floor).
    """
    if _area(pts) > 0:
        pts = pts[::-1]  # clockwise in (z, y), so the walls come out facing outward
    assert not _crosses(_inset(pts, r)), "profile too thin for its rounding"
    bm = b.bm
    pre = set(bm.faces)
    y0, y1 = min(p[1] for p in pts), max(p[1] for p in pts)
    rings = []
    for sx, steps in ((-1, _ROUND), (1, _ROUND[::-1])):
        for fx, fi in steps:
            prof = _inset(pts, r * fi) if fi else pts
            xo = hw - r * fx
            rings.append([bm.verts.new(b.offset @ Vector((sx * xo * (1 - lean * (py - y0) / (y1 - y0)), py, pz)))
                          for pz, py in prof])
    n = len(pts)
    faces = [bm.faces.new((ra[j], ra[(j + 1) % n], rb[(j + 1) % n], rb[j])) for ra, rb in zip(rings, rings[1:])
             for j in range(n)]
    caps = [bm.faces.new(rings[0]), bm.faces.new(rings[-1])]
    bm.normal_update()
    axis = b.offset.to_3x3() @ Vector((1, 0, 0))
    for f, want in zip(caps, (-1, 1)):
        if f.normal.dot(axis) * want < 0:
            f.normal_flip()
    bmesh.ops.triangulate(bm, faces=caps)  # the caps are concave around the wheel arches
    for y, _ in bands:
        mine = [f for f in bm.faces if f not in pre]
        geom = mine + list({e for f in mine for e in f.edges}) + list({v for f in mine for v in f.verts})
        bmesh.ops.bisect_plane(bm, geom=geom, plane_co=b.offset @ Vector((0, y, 0)),
                               plane_no=b.offset.to_3x3() @ Vector((0, 1, 0)))
    bm.normal_update()
    inv = b.offset.inverted()
    up = inv.to_3x3()
    faces = [f for f in bm.faces if f not in pre]
    for f in faces:
        name = mat
        cy = (inv @ f.calc_center_median()).y
        for y, m in bands:
            if cy > y:
                name = m
        if under and (up @ f.normal).normalized().y < -0.5:
            name = under
        f.material_index = b.current.slot(name)
    b.current.smooth.update(faces)
    return faces


def _arches(y0, wheel_zs, wy, ra, n=5):
    """The underside of a body from rear to front at height y0, notched with an arch of radius ra over each wheel."""
    pts = []
    for zw in sorted(wheel_zs):
        # Straight sides below the axle: an arch that wrapped under it would leave slivers too thin to round.
        pts.append((zw - ra, y0))
        pts += [(zw - ra * math.cos(math.pi * k / n), max(y0, wy) + ra * math.sin(math.pi * k / n)) for k in range(n + 1)]
        pts.append((zw + ra, y0))
    return pts


def _cabin(b, pts, chw, lean, roof, glass=GLASS_CAR, pillars=(), pillar_w=0.004):
    """
    The greenhouse: a glass shell narrowing toward the top with the roof painted above roof (a y), and pillars
    (z centers) laid over the side windows.
    """
    _shell(b, pts, chw, glass, r=0.004, lean=lean, bands=[(roof, b._paint)])
    y0, y1 = min(p[1] for p in pts), max(p[1] for p in pts)
    lo, hi = y0 + 0.002, roof + 0.001

    def side(y):
        return chw * (1 - lean * (y - y0) / (y1 - y0)) + 0.0006

    for z in pillars:
        for sx in (-1, 1):
            b.quad_solid([(sx * side(lo), lo, z - pillar_w / 2), (sx * side(lo), lo, z + pillar_w / 2),
                          (sx * side(hi), hi, z + pillar_w / 2), (sx * side(hi), hi, z - pillar_w / 2)],
                         0.0012, b._paint, outward=(sx, 0, 0))


def _wheels(b, zs, track, dia=0.03, width=0.012, rim=(0.75, 0.77, 0.8), segs=10):
    """Tires with a rounded outer shoulder and a domed hubcap, centered track apart."""
    r = dia / 2
    hub = C(rim, 0.8, 0.6)
    for z in zs:
        for sx in (-1, 1):
            # Centered so the lowest ring vertex, not the axle circle, touches y = 0; local +Z points out of the car.
            prev = b.push((sx * track / 2, r * math.cos(math.pi / segs), z), 90 * sx)
            b.tube([(-width / 2, r, 0), (width / 2 - 0.0025, r, 0), (width / 2, r * 0.8, 0)], TIRE, segs=segs)
            b.cyl((0, 0, width / 2 - 0.0003), dia * 0.52, 0.0018, hub, segs=8, r=rot(90, 0, 0), dia_top=dia * 0.3,
                  smooth=False)
            b.pop(prev)


def _bumper(b, z, y, w, h=0.01, depth=0.009, mat=TRIM, face=1):
    """A wraparound bumper with rounded corners; face 1 at the front (z is its outer surface), -1 at the rear."""
    z1, z0 = z, z - face * depth
    pts = [(z0, y - h / 2), (z1 - face * 0.003, y - h / 2), (z1, y - h / 2 + 0.003), (z1, y + h / 2 - 0.003),
           (z1 - face * 0.003, y + h / 2), (z0, y + h / 2)]
    _shell(b, pts, w / 2, mat, r=min(0.003, h * 0.3))


def _pair(b, x, y, z, size, mat):
    for sx in (-1, 1):
        b.box((sx * x, y, z), size, mat)


def _mirrors(b, z, y, x, mat, size=(0.007, 0.006, 0.004)):
    for sx in (-1, 1):
        b.box((sx * (x - 0.002), y - 0.001, z), (0.004, 0.002, 0.002), GRILLE)
        b.box((sx * (x + size[0] / 2 - 0.001), y, z), size, mat)
        b.box((sx * (x + size[0] / 2 - 0.001), y, z - size[2] / 2 - 0.0004), (size[0] - 0.002, size[1] - 0.002, 0.001),
              GLASS_CAR)


def _decal(b, x, y, z, h, l, mat, both=True):
    """A thin panel laid on a car's vertical side at +-x."""
    for sx in ((-1, 1) if both else (1,)):
        b.box((sx * (x + 0.0004), y, z), (0.0012, h, l), mat)


def _new(paint):
    b = Builder()
    b._paint = paint
    return b


# ---- traffic ----

def sedan(paint=PAINT, taxi=False, police=False):
    b = _new(paint)
    W = 0.078
    hw = W / 2
    wz = (0.05, -0.052)
    body = ([(-0.082, 0.017)] + _arches(0.011, wz, 0.015, 0.0178) +
            [(0.078, 0.012), (0.084, 0.018), (0.0855, 0.034), (0.08, 0.04), (0.06, 0.0438), (0.034, 0.0462),
             (-0.05, 0.0462), (-0.072, 0.0452), (-0.0825, 0.041), (-0.0845, 0.025)])
    _shell(b, body, hw, paint, r=0.005, under=UNDER)
    _cabin(b, [(0.037, 0.044), (0.011, 0.0655), (0.006, 0.0695), (-0.027, 0.0705), (-0.033, 0.067), (-0.055, 0.044)],
           hw - 0.0065, 0.2, 0.0655, pillars=(-0.009,))
    _wheels(b, wz, W - 0.006)
    _bumper(b, 0.087, 0.0145, W + 0.002)
    _bumper(b, -0.087, 0.0155, W + 0.002, face=-1)
    # Headlights either side of a grille, indicators at the corners; taillights and a plate at the back.
    _pair(b, 0.025, 0.031, 0.0858, (0.016, 0.0065, 0.002), LAMP)
    _pair(b, 0.0345, 0.0245, 0.0852, (0.004, 0.003, 0.002), AMBER)
    b.box((0, 0.0255, 0.0858), (0.026, 0.0065, 0.002), GRILLE)
    _pair(b, 0.026, 0.0345, -0.0835, (0.018, 0.0065, 0.002), TAIL)
    b.box((0, 0.0275, -0.0848), (0.018, 0.0075, 0.002), PLATE)
    _mirrors(b, 0.031, 0.0505, hw - 0.001, paint)
    if taxi:
        b.box((0, 0.0715, -0.01), (0.034, 0.002, 0.016), GRILLE)
        b.box((0, 0.0765, -0.01), (0.03, 0.009, 0.013), E((1.0, 0.95, 0.75)))
        b.box((0, 0.0765, -0.01), (0.0315, 0.0045, 0.0105), C((0.2, 0.2, 0.2)))
        for sx in (-1, 1):
            b.box((sx * (hw + 0.0003), 0.034, -0.0005), (0.0012, 0.009, 0.11), WHITE)
            for k in range(9):
                for row in (0, 1):
                    if (k + row) % 2 == 0:
                        b.box((sx * (hw + 0.0007), 0.0318 + row * 0.0045, -0.0495 + k * 0.0123), (0.0012, 0.0045, 0.0123),
                              BLACK)
    if police:
        b.box((0, 0.072, -0.008), (0.054, 0.003, 0.012), GRILLE)
        b.box((-0.0135, 0.0775, -0.008), (0.025, 0.008, 0.01), E((0.95, 0.1, 0.1)))
        b.box((0.0135, 0.0775, -0.008), (0.025, 0.008, 0.01), E((0.15, 0.35, 1.0)))
        b.box((0, 0.0765, -0.008), (0.003, 0.006, 0.0105), GRILLE)
        _decal(b, hw, 0.032, 0.0, 0.014, 0.09, WHITE)
        _decal(b, hw + 0.0008, 0.032, 0.0, 0.003, 0.09, C((0.85, 0.7, 0.2), 0.6, 0.6))
        # Push bar on the nose.
        b.box((0, 0.024, 0.0875), (0.04, 0.003, 0.003), GRILLE)
        _pair(b, 0.015, 0.026, 0.0865, (0.003, 0.018, 0.003), GRILLE)
    return b


def van(paint=PAINT):
    b = _new(paint)
    W = 0.08
    hw = W / 2
    wz = (0.055, -0.058)
    body = ([(-0.085, 0.017)] + _arches(0.012, wz, 0.016, 0.0192) +
            [(0.08, 0.013), (0.086, 0.02), (0.087, 0.037), (0.081, 0.045), (0.056, 0.0505), (0.035, 0.0765),
             (0.027, 0.0795), (-0.079, 0.0795), (-0.085, 0.0735)])
    _shell(b, body, hw, paint, r=0.0035, under=UNDER)
    # Windshield and cab windows, laid on the slope and the flat sides.
    b.quad_solid([(-hw + 0.007, 0.0512, 0.0556), (hw - 0.007, 0.0512, 0.0556), (hw - 0.008, 0.0745, 0.0372),
                  (-hw + 0.008, 0.0745, 0.0372)], 0.0015, GLASS_CAR, outward=(0, 0.6, 0.8))
    for sx in (-1, 1):
        x = sx * (hw + 0.0003)
        b.quad_solid([(x, 0.05, 0.05), (x, 0.073, 0.0345), (x, 0.073, 0.024), (x, 0.05, 0.024)], 0.0012, GLASS_CAR,
                     outward=(sx, 0, 0))
    # Livery: a white panel with a stripe, and a roof box.
    _decal(b, hw, 0.05, -0.03, 0.024, 0.088, WHITE)
    _decal(b, hw + 0.0008, 0.045, -0.03, 0.007, 0.088, C((0.2, 0.45, 0.8)))
    _decal(b, hw + 0.0008, 0.054, -0.03, 0.003, 0.088, C((0.95, 0.6, 0.15)))
    b.box((0, 0.082, -0.025), (W - 0.012, 0.005, 0.1), WHITE, bevel=0.0015)
    # The back: split doors with small windows.
    b.box((0, 0.045, -0.0853), (0.0015, 0.064, 0.002), GRILLE)
    _pair(b, 0.017, 0.064, -0.0853, (0.022, 0.016, 0.002), GLASS_CAR)
    _pair(b, 0.004, 0.044, -0.0855, (0.003, 0.002, 0.0015), CHROME)
    _pair(b, 0.0355, 0.04, -0.0852, (0.006, 0.018, 0.002), TAIL)
    b.box((0, 0.0255, -0.0854), (0.018, 0.0075, 0.002), PLATE)
    # The front.
    _pair(b, 0.026, 0.033, 0.0874, (0.015, 0.008, 0.002), LAMP)
    b.box((0, 0.031, 0.0874), (0.03, 0.009, 0.002), GRILLE)
    _pair(b, 0.0355, 0.025, 0.087, (0.004, 0.003, 0.002), AMBER)
    _wheels(b, wz, W - 0.006, dia=0.032)
    _bumper(b, 0.092, 0.0155, W + 0.003, h=0.011)
    _bumper(b, -0.092, 0.0155, W + 0.003, h=0.011, face=-1)
    _mirrors(b, 0.046, 0.058, hw + 0.001, paint, size=(0.008, 0.01, 0.004))
    return b


def sports(paint=PAINT):
    b = _new(paint)
    W = 0.08
    hw = W / 2
    wz = (0.05, -0.05)
    body = ([(-0.081, 0.012)] + _arches(0.008, wz, 0.015, 0.0165) +
            [(0.077, 0.008), (0.0835, 0.012), (0.085, 0.02), (0.079, 0.0275), (0.062, 0.0355), (0.045, 0.0385),
             (0.024, 0.0395), (-0.05, 0.0395), (-0.073, 0.0405), (-0.083, 0.037), (-0.0845, 0.02)])
    _shell(b, body, hw, paint, r=0.0025, under=UNDER)
    _cabin(b, [(0.027, 0.0375), (0.003, 0.0505), (-0.004, 0.053), (-0.024, 0.0538), (-0.031, 0.0505),
               (-0.056, 0.0385)], hw - 0.0075, 0.3, 0.0505)
    # Side intakes, rear wing on struts, splitter, twin exhausts.
    _decal(b, hw, 0.024, -0.022, 0.009, 0.022, GRILLE)
    b.box((0, 0.0455, -0.0765), (W - 0.004, 0.003, 0.014), paint, bevel=0.001)
    _pair(b, 0.026, 0.0425, -0.075, (0.003, 0.006, 0.008), GRILLE)
    b.box((0, 0.0085, 0.0835), (W - 0.016, 0.002, 0.006), GRILLE)
    for sx in (-1, 1):
        b.cyl((sx * 0.014, 0.0155, -0.079), 0.005, 0.0065, CHROME, segs=8, r=rot(-90, 0, 0))
    # Slim headlights, a full-width taillight bar.
    _pair(b, 0.026, 0.0245, 0.0838, (0.018, 0.0045, 0.002), LAMP)
    b.box((0, 0.016, 0.0855), (0.032, 0.006, 0.002), GRILLE)
    b.box((0, 0.031, -0.0838), (W - 0.014, 0.004, 0.002), TAIL)
    b.box((0, 0.022, -0.0848), (0.016, 0.006, 0.002), PLATE)
    _wheels(b, wz, W - 0.004, dia=0.03, width=0.014, rim=(0.85, 0.75, 0.3))
    _mirrors(b, 0.022, 0.041, hw - 0.004, paint, size=(0.007, 0.005, 0.004))
    return b


def pickup(paint=PAINT):
    b = _new(paint)
    W = 0.082
    hw = W / 2
    wz = (0.055, -0.058)
    body = ([(-0.086, 0.019)] + _arches(0.014, wz, 0.018, 0.0212) +
            [(0.086, 0.022), (0.0875, 0.042), (0.082, 0.0475), (0.05, 0.0505), (0.034, 0.051),
             (-0.0865, 0.051)])
    _shell(b, body, hw, paint, r=0.0035, under=UNDER)
    _cabin(b, [(0.035, 0.049), (0.016, 0.0735), (0.011, 0.0775), (-0.019, 0.0778), (-0.0235, 0.074), (-0.026, 0.049)],
           hw - 0.006, 0.16, 0.073, pillars=(0.0,))
    # The bed: liner, side walls flush with the body, the cab's back wall and a tailgate.
    b.box((0, 0.0518, -0.056), (W - 0.012, 0.0016, 0.056), C((0.15, 0.15, 0.16)))
    for sx in (-1, 1):
        b.box((sx * (hw - 0.003), 0.059, -0.0555), (0.006, 0.016, 0.059), paint, bevel=0.0015)
    b.box((0, 0.059, -0.0835), (W - 0.004, 0.016, 0.005), paint, bevel=0.0015)
    b.box((0, 0.058, -0.0275), (W - 0.01, 0.014, 0.004), paint)
    b.box((0, 0.062, -0.0862), (0.02, 0.003, 0.0015), CHROME)
    _pair(b, 0.0355, 0.06, -0.0862, (0.006, 0.012, 0.002), TAIL)
    b.box((0, 0.033, -0.0868), (0.018, 0.008, 0.002), PLATE)
    # Tall chrome grille between the headlights.
    b.box((0, 0.035, 0.0878), (0.04, 0.012, 0.002), CHROME)
    b.box((0, 0.035, 0.0885), (0.036, 0.009, 0.0015), GRILLE)
    _pair(b, 0.0305, 0.038, 0.0876, (0.012, 0.008, 0.002), LAMP)
    _pair(b, 0.0365, 0.03, 0.0872, (0.004, 0.003, 0.002), AMBER)
    _wheels(b, wz, W - 0.004, dia=0.036, width=0.014)
    _bumper(b, 0.092, 0.0185, W + 0.002, h=0.011, mat=CHROME)
    _bumper(b, -0.092, 0.0185, W + 0.002, h=0.011, mat=TRIM, face=-1)
    _mirrors(b, 0.03, 0.057, hw, paint, size=(0.009, 0.009, 0.004))
    return b


def bus():
    white = C((0.95, 0.95, 0.94), 0.1, 0.5)
    blue = C((0.15, 0.32, 0.72), 0.1, 0.5)
    b = _new(white)
    W = 0.082
    hw = W / 2
    wz = (0.072, -0.07)
    body = ([(-0.1095, 0.012)] + _arches(0.012, wz, 0.017, 0.0205) +
            [(0.108, 0.012), (0.1125, 0.018), (0.113, 0.044), (0.111, 0.084), (0.105, 0.0905), (-0.105, 0.0905),
             (-0.1115, 0.085), (-0.1125, 0.02)])
    # Blue skirt, white sides, a blue stripe, the window band all the way round, white roof.
    _shell(b, body, hw, blue, r=0.0075, under=UNDER,
           bands=[(0.024, white), (0.043, blue), (0.048, GLASS_CAR), (0.0835, white)])
    for sx in (-1, 1):
        for k in range(8):
            if not (sx > 0 and k == 6):
                b.box((sx * (hw + 0.0003), 0.066, -0.094 + k * 0.026), (0.0012, 0.036, 0.0035), white)
    # Doors on the curb side (+X): front and middle, glazed.
    for z in (0.091, -0.004):
        b.box((hw + 0.0004, 0.046, z), (0.0012, 0.064, 0.022), GRILLE)
        for dz in (-0.005, 0.005):
            b.box((hw + 0.0009, 0.049, z + dz), (0.0012, 0.054, 0.0085), GLASS_CAR)
    # Front: tall windshield, destination sign, lamps; back: engine grille and lamps.
    b.box((0, 0.04, 0.1132), (W - 0.016, 0.02, 0.0015), GLASS_CAR)
    b.box((0, 0.0785, 0.1122), (W * 0.62, 0.007, 0.0015), E((1.0, 0.7, 0.15)))
    _pair(b, 0.03, 0.024, 0.1138, (0.012, 0.006, 0.002), LAMP)
    b.box((0, -0.0004 + 0.03, -0.1131), (0.05, 0.016, 0.002), GRILLE)
    _pair(b, 0.0335, 0.032, -0.113, (0.007, 0.018, 0.002), TAIL)
    b.box((0, 0.019, -0.1133), (0.018, 0.0075, 0.002), PLATE)
    b.box((0, 0.093, -0.02), (0.05, 0.007, 0.08), C((0.7, 0.7, 0.72), 0.4, 0.4), bevel=0.002)
    _wheels(b, wz, W - 0.004, dia=0.034, width=0.014)
    _bumper(b, 0.117, 0.015, W + 0.002, h=0.01, mat=GRILLE)
    _bumper(b, -0.117, 0.015, W + 0.002, h=0.01, mat=GRILLE, face=-1)
    for sx in (-1, 1):
        b.box((sx * (hw + 0.002), 0.08, 0.1085), (0.004, 0.002, 0.002), GRILLE)
        b.box((sx * (hw + 0.005), 0.07, 0.1085), (0.004, 0.016, 0.003), GRILLE)
    return b


def airliner():
    """A twin-engine airliner in white with a blue cheatline and tail, cabin windows, and blinking navigation lights."""
    b = Builder()
    white = C((0.96, 0.96, 0.97), 0.3, 0.65)
    belly = C((0.75, 0.77, 0.8), 0.3, 0.6)
    blue = C((0.12, 0.3, 0.72), 0.2, 0.55)
    r = 0.034
    b.chunk("Body")
    sections = [(0.29, 0.002, 0.0), (0.285, 0.012, -0.002), (0.27, 0.022, -0.002), (0.24, 0.031, 0.0), (0.2, r, 0.0),
                (-0.14, r, 0.0), (-0.2, 0.028, 0.006), (-0.25, 0.017, 0.014), (-0.275, 0.006, 0.02), (-0.28, 0.002, 0.021)]
    b.tube(sections, white, segs=20)
    # Belly fairing and cheatline.
    b.tube([(z, rr * 0.82, yc - rr * 0.22) for z, rr, yc in sections[2:-2]], belly, segs=16)
    for sx in (-1, 1):
        b.box((sx * (r - 0.001), 0.0, 0.0), (0.004, 0.006, 0.42), blue, r=rot(0, 0, 0))
        for k in range(30):
            b.box((sx * (r - 0.0005), 0.01, 0.17 - k * 0.011), (0.002, 0.005, 0.004), GLASS_CAR)
        b.box((sx * 0.012, 0.012, 0.262), (0.012, 0.006, 0.012), GLASS_CAR, r=rot(-30, sx * 25, 0))
        b.box((sx * (r - 0.001), 0.0, 0.14), (0.003, 0.016, 0.01), C((0.7, 0.72, 0.75)))
    b.chunk("Wings")
    for sx in (-1, 1):
        root_le, root_te, tip_le, tip_te = 0.07, -0.05, -0.04, -0.09
        span = 0.27
        pts = [(sx * 0.02, -0.012, root_le), (sx * span, 0.012, tip_le), (sx * span, 0.012, tip_te), (sx * 0.02, -0.012, root_te)]
        b.quad_solid(pts, 0.007, white, outward=(0, 1, 0))
        b.quad_solid([(sx * span, 0.012, tip_le), (sx * (span + 0.002), 0.045, tip_le - 0.035), (sx * (span + 0.002), 0.045, tip_te - 0.01), (sx * span, 0.012, tip_te)],
                     0.004, blue, outward=(sx, 0, 0))
        # Engine on a pylon under each wing.
        ex = sx * 0.1
        b.box((ex, -0.022, 0.03), (0.006, 0.018, 0.04), white)
        prev = b.push((ex, 0, 0))
        b.tube([(0.085, 0.017, -0.035), (0.08, 0.02, -0.035), (0.03, 0.02, -0.035), (0.0, 0.014, -0.035), (-0.01, 0.006, -0.035)], C((0.85, 0.86, 0.88), 0.5, 0.6), segs=14)
        b.pop(prev)
        b.cyl((ex, -0.035, 0.0855), 0.034, 0.002, C((0.12, 0.12, 0.14), 0.6, 0.5), segs=14, r=rot(90, 0, 0), smooth=False)
    b.chunk("Tail")
    for sx in (-1, 1):
        b.quad_solid([(sx * 0.01, 0.012, -0.2), (sx * 0.105, 0.016, -0.262), (sx * 0.105, 0.016, -0.282), (sx * 0.01, 0.012, -0.262)], 0.005, white, outward=(0, 1, 0))
    b.quad_solid([(0, 0.02, -0.19), (0, 0.11, -0.26), (0, 0.11, -0.287), (0, 0.022, -0.27)], 0.006, blue, outward=(1, 0, 0))
    b.cyl((0.0035, 0.06, -0.245), 0.025, 0.002, WHITE, segs=16, r=rot(0, 0, 90), smooth=False)
    b.cyl((-0.0035, 0.06, -0.245), 0.025, 0.002, WHITE, segs=16, r=rot(0, 0, 90), smooth=False)
    # Navigation lights.
    b.chunk("LightL")
    b.ball((-0.272, 0.014, -0.06), (0.012, 0.012, 0.012), mat_name("E", "glow", (1.0, 0.12, 0.08)), segs=8, rings=6)
    b.chunk("LightR")
    b.ball((0.272, 0.014, -0.06), (0.012, 0.012, 0.012), mat_name("E", "glow", (0.12, 1.0, 0.3)), segs=8, rings=6)
    b.chunk("Strobe")
    b.ball((0, 0.112, -0.285), (0.01, 0.01, 0.01), mat_name("E", "glow", (1.0, 1.0, 1.0)), segs=8, rings=6)
    b.chunk("Beacon")
    b.ball((0, r + 0.002, 0.0), (0.01, 0.008, 0.01), mat_name("E", "glow", (1.0, 0.15, 0.1)), segs=8, rings=6)
    b.ball((0, -r - 0.008, 0.05), (0.01, 0.008, 0.01), mat_name("E", "glow", (1.0, 0.15, 0.1)), segs=8, rings=6)
    return b


def helicopter():
    """A red and white helicopter: glass nose, cabin with doors, engine hump, tail boom with fin, skids."""
    b = Builder()
    red = C((0.82, 0.12, 0.1), 0.3, 0.6)
    white = C((0.95, 0.95, 0.95), 0.2, 0.55)
    skid = C((0.2, 0.2, 0.22), 0.5, 0.5)
    b.tube([(0.1, 0.004, 0.05), (0.095, 0.02, 0.05), (0.08, 0.034, 0.052), (0.05, 0.042, 0.056), (0.0, 0.044, 0.058),
            (-0.04, 0.04, 0.058), (-0.065, 0.026, 0.062), (-0.08, 0.012, 0.066), (-0.085, 0.004, 0.066)], red, segs=18, sy=0.9)
    # Glass bubble over the nose and windows down the sides.
    b.tube([(0.103, 0.002, 0.058), (0.097, 0.02, 0.06), (0.08, 0.033, 0.064), (0.055, 0.038, 0.068), (0.035, 0.03, 0.074), (0.03, 0.002, 0.075)], GLASS_CAR, segs=16, sy=0.85)
    for sx in (-1, 1):
        b.box((sx * 0.043, 0.06, -0.01), (0.003, 0.022, 0.04), GLASS_CAR)
        b.box((sx * 0.044, 0.04, -0.01), (0.002, 0.006, 0.09), white)
    b.box((0, 0.088, -0.015), (0.04, 0.02, 0.07), red, bevel=0.006)
    b.box((0, 0.098, -0.04), (0.03, 0.014, 0.03), C((0.3, 0.3, 0.32)), bevel=0.004)
    b.cyl((HELI_ROTOR[0], 0.095, HELI_ROTOR[2]), 0.014, 0.012, METAL, segs=10)
    b.chunk("Boom")
    b.tube([(-0.07, 0.018, 0.07), (-0.13, 0.011, 0.074), (-0.2, 0.008, 0.077), (-0.215, 0.006, 0.078)], white, segs=12)
    b.quad_solid([(0, 0.075, -0.19), (0, 0.115, -0.22), (0, 0.115, -0.232), (0, 0.075, -0.215)], 0.005, red, outward=(1, 0, 0))
    b.quad_solid([(-0.03, 0.077, -0.185), (0.03, 0.077, -0.185), (0.03, 0.077, -0.2), (-0.03, 0.077, -0.2)], 0.004, red, outward=(0, 1, 0))
    b.chunk("Skids")
    for sx in (-1, 1):
        b.cyl((sx * 0.045, 0.004, -0.08), 0.008, 0.152, skid, segs=8, r=rot(90, 0, 0))
        b.ball((sx * 0.045, 0.004, -0.08), (0.008, 0.008, 0.008), skid, segs=8, rings=4)
        # Upturned toe, and struts leaning in from the skid to the belly.
        b.cyl((sx * 0.045, 0.004, 0.07), 0.008, 0.022, skid, segs=8, r=rot(55, 0, 0))
        dx, dy = 0.021, 0.024
        for z in (0.04, -0.04):
            b.cyl((sx * 0.045, 0.004, z), 0.005, math.hypot(dx, dy), skid, segs=6,
                  r=rot(0, 0, sx * math.degrees(math.atan2(dx, dy))))
    b.chunk("Lights")
    b.ball((0, 0.019, -0.03), (0.01, 0.006, 0.01), mat_name("E", "glow", (1.0, 0.15, 0.1)), segs=8, rings=6)
    return b


def heli_rotor():
    b = Builder()
    blade = C((0.15, 0.15, 0.17), 0.4, 0.5)
    b.cyl((0, 0, 0), 0.02, 0.008, METAL, segs=10)
    for k in range(4):
        prev = b.push((0, 0, 0), k * 90)
        b.box((0.075, 0.006, 0), (0.14, 0.003, 0.014), blade, r=rot(5, 0, 0))
        b.box((0.143, 0.006, 0), (0.006, 0.0032, 0.014), C((0.95, 0.85, 0.2)))
        b.pop(prev)
    return b


def heli_tail():
    b = Builder()
    blade = C((0.15, 0.15, 0.17), 0.4, 0.5)
    b.cyl((0, 0, 0), 0.008, 0.006, METAL, segs=8, r=rot(0, 0, 90))
    for k in range(2):
        b.box((0.0, 0.0, 0.0), (0.003, 0.05, 0.007), blade, r=rot(k * 90, 0, 0))
    return b


def crane_mast():
    """A lattice tower crane mast, one unit tall, stretched to height in Unity."""
    b = Builder()
    yellow = C((0.96, 0.75, 0.12), 0.3, 0.5)
    s = 0.04
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * s / 2, 0.5, sz * s / 2), (0.005, 1.0, 0.005), yellow)
    for k in range(20):
        y = 0.025 + k * 0.05
        for side in range(4):
            prev = b.push((0, 0, 0), side * 90)
            b.box((0, y, -s / 2), (s, 0.003, 0.003), yellow)
            b.box((0, y + 0.025, -s / 2), (math.hypot(s, 0.05), 0.003, 0.003), yellow, r=rot(0, 0, math.degrees(math.atan2(0.05, s))))
            b.pop(prev)
    b.box((0, 0.01, 0), (0.08, 0.02, 0.08), C((0.5, 0.5, 0.52)))
    return b


def crane_top():
    """The slewing top of the crane: cab, a long jib to +X, a counter-jib with weights and a peak with ties."""
    b = Builder()
    yellow = C((0.96, 0.75, 0.12), 0.3, 0.5)
    b.box((0, 0.015, 0), (0.05, 0.03, 0.05), yellow)
    b.box((0.03, 0.025, -0.03), (0.03, 0.03, 0.025), GLASS_CAR)
    L, back = 0.42, 0.16
    for sz in (-1, 1):
        b.box((L / 2, 0.035, sz * 0.012), (L, 0.004, 0.004), yellow)
        b.box((-back / 2, 0.035, sz * 0.012), (back, 0.004, 0.004), yellow)
    b.box((L / 2, 0.058, 0), (L, 0.004, 0.004), yellow)
    for k in range(int(L / 0.03)):
        x = 0.015 + k * 0.03
        b.box((x, 0.046, 0), (0.003, 0.026, 0.024), yellow, r=rot(0, 0, 40 if k % 2 else -40))
    b.box((-back + 0.03, 0.025, 0), (0.05, 0.03, 0.035), C((0.55, 0.55, 0.57)))
    b.box((0, 0.09, 0), (0.012, 0.11, 0.012), yellow)
    for x, l in ((L * 0.6, None), (-back + 0.02, None)):
        dx, dy = x, 0.1
        b.box((x / 2, 0.04 + dy / 2 + 0.005, 0), (math.hypot(dx, dy), 0.002, 0.002), STEEL, r=rot(0, 0, -math.degrees(math.atan2(dy, dx)) if x > 0 else math.degrees(math.atan2(dy, -dx))))
    b.box((L * 0.7, 0.03, 0), (0.02, 0.01, 0.02), C((0.3, 0.3, 0.32)))
    return b


# ---- the web-swinger: limbs with their origin at the joint ----

SUIT_RED = C((0.78, 0.08, 0.1), 0.0, 0.45)
SUIT_BLUE = C((0.1, 0.22, 0.62), 0.0, 0.45)
SUIT_BLACK = C((0.05, 0.05, 0.06), 0.0, 0.4)
LENS = C((0.95, 0.97, 1.0), 0.2, 0.9)

# Joint positions on the body (pelvis origin), shared with CityView.
SP_WAIST = (0.0, 0.004, 0.0)
SP_NECK = (0.0, 0.05, 0.0)
SP_SHOULDER = (0.019, 0.044, 0.0)
SP_ELBOW = 0.028
SP_HIP = (0.009, -0.004, 0.0)
SP_KNEE = 0.034


def sp_pelvis():
    b = Builder()
    b.ball((0, -0.002, 0), (0.028, 0.02, 0.018), SUIT_BLUE, segs=12, rings=8)
    return b


def sp_torso():
    b = Builder()
    # Chest tapering to the waist, built as stacked ellipses.
    for k, (y, w, d) in enumerate(((0.008, 0.026, 0.017), (0.02, 0.03, 0.019), (0.034, 0.036, 0.021), (0.044, 0.038, 0.02))):
        b.ball((0, y, 0), (w, 0.02, d), SUIT_RED, segs=12, rings=8)
    for sx in (-1, 1):
        b.ball((sx * 0.015, 0.02, 0), (0.008, 0.03, 0.016), SUIT_BLUE, segs=8, rings=6)
    b.box((0, 0.035, 0.0105), (0.004, 0.012, 0.001), SUIT_BLACK)
    b.box((0, 0.035, 0.0105), (0.012, 0.002, 0.001), SUIT_BLACK)
    b.box((0, 0.037, 0.0105), (0.01, 0.002, 0.001), SUIT_BLACK, r=rot(0, 0, 30))
    b.box((0, 0.037, 0.0105), (0.01, 0.002, 0.001), SUIT_BLACK, r=rot(0, 0, -30))
    return b


def sp_head():
    b = Builder()
    b.ball((0, 0.005, 0), (0.01, 0.012, 0.01), SUIT_RED, segs=8, rings=6)
    b.ball((0, 0.017, 0.001), (0.019, 0.023, 0.02), SUIT_RED, segs=14, rings=10)
    for sx in (-1, 1):
        b.ball((sx * 0.0045, 0.019, 0.0095), (0.007, 0.0085, 0.002), SUIT_BLACK, segs=8, rings=6, r=rot(0, 0, sx * 25))
        b.ball((sx * 0.0045, 0.019, 0.0105), (0.0055, 0.007, 0.002), LENS, segs=8, rings=6, r=rot(0, 0, sx * 25))
    return b


def sp_upper_arm():
    b = Builder()
    b.ball((0, 0, 0), (0.011, 0.011, 0.011), SUIT_RED, segs=8, rings=6)
    b.cyl((0, -SP_ELBOW, 0), 0.0075, SP_ELBOW, SUIT_RED, segs=8, dia_top=0.0095)
    return b


def sp_forearm():
    b = Builder()
    b.ball((0, 0, 0), (0.0078, 0.0078, 0.0078), SUIT_RED, segs=8, rings=6)
    b.cyl((0, -0.024, 0), 0.006, 0.024, SUIT_RED, segs=8, dia_top=0.0075)
    b.ball((0, -0.028, 0), (0.008, 0.01, 0.0055), SUIT_RED, segs=8, rings=6)
    return b


def sp_thigh():
    b = Builder()
    b.ball((0, 0, 0), (0.013, 0.013, 0.013), SUIT_BLUE, segs=8, rings=6)
    b.cyl((0, -SP_KNEE, 0), 0.009, SP_KNEE, SUIT_BLUE, segs=8, dia_top=0.012)
    return b


def sp_shin():
    b = Builder()
    b.ball((0, 0, 0), (0.0095, 0.0095, 0.0095), SUIT_BLUE, segs=8, rings=6)
    b.cyl((0, -0.03, 0), 0.0072, 0.03, SUIT_RED, segs=8, dia_top=0.009)
    b.ball((0, -0.032, 0.004), (0.008, 0.007, 0.016), SUIT_RED, segs=8, rings=6)
    return b


def build():
    groups = {"Car0": sedan(), "Car1": sedan(C((0.98, 0.78, 0.1), 0.3, 0.7), taxi=True), "Car2": van(),
              "Car3": sports(), "Car4": pickup(), "Car5": bus(), "Police": sedan(C((0.1, 0.1, 0.12), 0.3, 0.7), police=True),
              "Airliner": airliner(), "Helicopter": helicopter(), "HeliRotor": heli_rotor(), "HeliTail": heli_tail(),
              "CraneMast": crane_mast(), "CraneTop": crane_top(),
              "Sp_Pelvis": sp_pelvis(), "Sp_Torso": sp_torso(), "Sp_Head": sp_head(), "Sp_UpperArm": sp_upper_arm(),
              "Sp_Forearm": sp_forearm(), "Sp_Thigh": sp_thigh(), "Sp_Shin": sp_shin()}
    return groups

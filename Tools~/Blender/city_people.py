"""
Body parts for the city's citizens (CityView.People.cs), drawn hundreds of times with GPU instancing.

Each group is one part with one material slot (the game draws it in its own shirt / pants / skin / hair colors). The
parts are modeled at their real size in the frame of the joint they hang from (body, hip or shoulder; front +Z), then
mapped into the unit volume of the Unity primitive they replace, so the C# part matrices (TorsoPart, LegPart...)
pose them exactly like the old cube / sphere:

- Torso (cube): shoulders, chest, waist and hips.             - Leg (cube): thigh to ankle with a shoe.
- Head (sphere): egg-shaped head with a neck, nose and ears.  - Arm (cube): sleeve and forearm.
- Hair0..2 (sphere): short cut, long hair, bun.                - Hand (sphere): a mitten with a thumb.

Export: city_core.export("People", city_people.build()).
"""
import math
from mathutils import Vector
from city_core import Builder, mat_name, trs

# The C# part matrices: (offset, scale) in the joint's frame; the meshes are modeled in that frame.
TORSO = ((0, 0.026, 0), (0.0125, 0.016, 0.008))
HEAD = ((0, 0.0395, 0), (0.0105,) * 3)
HAIR = ((0, 0.0425, 0.0008), (0.0112, 0.0068, 0.0112))
LEG = ((0, -0.009, 0), (0.0045, 0.018, 0.005))
SLEEVE = ((0, -0.0065, 0), (0.0035, 0.013, 0.0035))
HAND = ((0, -0.0135, 0), (0.0035,) * 3)

SHIRT = mat_name("C", "shirt", (0.85, 0.2, 0.2))
PANTS = mat_name("C", "pants", (0.2, 0.24, 0.36))
SKIN = mat_name("C", "skin", (0.96, 0.8, 0.66))
HAIRC = mat_name("C", "hair", (0.45, 0.28, 0.14))


def part(spec):
    """A builder whose geometry, given in the joint's frame, lands in the part's unit volume."""
    b = Builder()
    pos, scale = spec
    b.offset = trs(pos, None, scale).inverted()
    return b


def lathe(b, rings, mat, segs=8, power=2.0):
    """
    A closed solid through rings [(y, rx, rz, cx, cz)] (bottom to top), each a superellipse (power 2 = ellipse,
    higher = boxier) around (cx, cz). A ring with rx = 0 is a single pole vertex.
    """
    bm = b.bm
    loops = []
    for y, rx, rz, cx, cz in rings:
        if rx <= 0:
            loops.append([bm.verts.new(b.offset @ Vector((cx, y, cz)))])
            continue
        ring = []
        for i in range(segs):
            a = i / segs * math.tau + math.pi / segs
            c, s = math.cos(a), math.sin(a)
            x = cx + rx * math.copysign(abs(c) ** (2 / power), c)
            z = cz + rz * math.copysign(abs(s) ** (2 / power), s)
            ring.append(bm.verts.new(b.offset @ Vector((x, y, z))))
        loops.append(ring)
    sides, caps = [], []
    for k in range(len(loops) - 1):
        lo, hi = loops[k], loops[k + 1]
        for i in range(segs):
            j = (i + 1) % segs
            if len(lo) == 1:
                sides.append(bm.faces.new((lo[0], hi[j], hi[i])))
            elif len(hi) == 1:
                sides.append(bm.faces.new((lo[i], lo[j], hi[0])))
            else:
                sides.append(bm.faces.new((lo[i], lo[j], hi[j], hi[i])))
    if len(loops[0]) > 1:
        caps.append(bm.faces.new(list(reversed(loops[0]))))
    if len(loops[-1]) > 1:
        caps.append(bm.faces.new(loops[-1]))
    bm.normal_update()
    # Point every face away from the axis at its own height (caps away from the middle).
    inv = b.offset.inverted()
    mid_y = (rings[0][0] + rings[-1][0]) / 2
    for f in sides + caps:
        c = inv @ f.calc_center_median()
        n = (inv.to_3x3() @ f.normal)
        k = min(range(len(rings)), key=lambda r: abs(rings[r][0] - c.y))
        axis = Vector((rings[k][3], c.y, rings[k][4])) if f in sides else Vector((c.x, mid_y, c.z))
        if f in caps:
            out = Vector((0, 1 if c.y > mid_y else -1, 0))
        else:
            out = c - axis
        if out.length > 1e-9 and n.dot(out) < 0:
            f.normal_flip()
    b._assign(set(sides) | set(caps), mat)
    b.current.smooth.update(sides)
    return sides + caps


def torso(b):
    lathe(b, [
        (0.0175, 0.0060, 0.0036, 0, 0),       # hips (inside the tops of the legs)
        (0.0215, 0.0058, 0.0035, 0, 0),
        (0.0245, 0.0053, 0.0033, 0, 0),       # waist
        (0.0295, 0.0062, 0.0040, 0, 0.0002),  # chest
        (0.0325, 0.0066, 0.0038, 0, 0),       # shoulders
        (0.0340, 0.0050, 0.0030, 0, 0),       # sloping into the neck
        (0.0346, 0.0022, 0.0020, 0, 0),
    ], SHIRT, segs=10, power=2.6)
    return b


def head(b):
    lathe(b, [
        (0.0334, 0.0018, 0.0018, 0, -0.0003),  # neck, tucked into the collar
        (0.0352, 0.0022, 0.0022, 0, -0.0002),
        (0.0358, 0.0036, 0.0038, 0, 0.0004),   # jaw
        (0.0378, 0.0050, 0.0050, 0, 0.0002),
        (0.0405, 0.0053, 0.0052, 0, 0),
        (0.0430, 0.0044, 0.0044, 0, -0.0002),
        (0.0446, 0.0022, 0.0022, 0, -0.0002),
        (0.0450, 0, 0, 0, -0.0002),
    ], SKIN, segs=8)
    # A nose and two ears: enough for the head to read which way it faces, no face.
    lathe(b, [(0.0383, 0.0008, 0.0004, 0, 0.0048), (0.0390, 0.0006, 0.0010, 0, 0.0053), (0.0398, 0, 0, 0, 0.0048)],
          SKIN, segs=4)
    for side in (-1, 1):
        lathe(b, [(0.0383, 0.0004, 0.0007, side * 0.0050, -0.0002), (0.0392, 0.0006, 0.0009, side * 0.0052, -0.0002),
                  (0.0402, 0.0003, 0.0006, side * 0.0050, -0.0002)], SKIN, segs=4)
    return b


def hair_shell(b, front, back, drop=0.0, r=0.0058, c=(0, 0.0398, -0.0002), az=12, rows=5):
    """
    A cap over the head down to a hairline at polar angle front (degrees from the crown, at the forehead) to back
    (at the nape). Past the equator it hangs straight down instead of curving under, drop units per 90 degrees.
    """
    bm = b.bm
    cx, cy, cz = c
    top = bm.verts.new(b.offset @ Vector((cx, cy + r, cz)))
    grid = []
    for i in range(az):
        a = i / az * math.tau
        f = (1 + math.sin(a)) / 2  # 1 at the forehead (+Z), 0 at the nape
        tmax = math.radians(back + (front - back) * f ** 1.5)
        col = []
        for k in range(1, rows + 1):
            t = tmax * k / rows
            if t <= math.pi / 2:
                h, y = math.sin(t) * r, cy + math.cos(t) * r
            else:
                h, y = r, cy - (t - math.pi / 2) / (math.pi / 2) * drop
            col.append(bm.verts.new(b.offset @ Vector((cx + math.cos(a) * h, y, cz + math.sin(a) * h))))
        grid.append(col)
    faces = []
    for i in range(az):
        j = (i + 1) % az
        faces.append(bm.faces.new((top, grid[j][0], grid[i][0])))
        for k in range(rows - 1):
            faces.append(bm.faces.new((grid[i][k], grid[j][k], grid[j][k + 1], grid[i][k + 1])))
    bm.normal_update()
    center = b.offset @ Vector(c)
    for fc in faces:
        if (fc.calc_center_median() - center).dot(fc.normal) < 0:
            fc.normal_flip()
    b._assign(set(faces), HAIRC)
    b.current.smooth.update(faces)


def hair(b, style):
    if style == 0:  # short cut with a fringe
        hair_shell(b, 62, 112, drop=0.0030)
    elif style == 1:  # long hair down past the jaw at the back and sides
        hair_shell(b, 60, 165, drop=0.0072, r=0.0059)
    else:  # pulled back into a bun
        hair_shell(b, 58, 108, drop=0.0026)
        lathe(b, [(0.0418, 0, 0, 0, -0.0062), (0.0424, 0.0017, 0.0015, 0, -0.0064), (0.0441, 0.0021, 0.0019, 0, -0.0062),
                  (0.0456, 0.0013, 0.0012, 0, -0.0058), (0.0461, 0, 0, 0, -0.0058)], HAIRC, segs=6)
    return b


def leg(b):
    """In the hip's frame: from the hip (y 0) down to the sole (y -0.018), the shoe pointing forward."""
    lathe(b, [(-0.0150, 0.0016, 0.0017, 0, 0), (-0.0090, 0.0019, 0.0021, 0, 0.0001), (-0.0035, 0.0022, 0.0024, 0, 0),
              (0.0005, 0.0021, 0.0023, 0, 0)], PANTS, segs=6)
    lathe(b, [(-0.0180, 0.0019, 0.0034, 0, 0.0010), (-0.0165, 0.0020, 0.0034, 0, 0.0011),
              (-0.0152, 0.0016, 0.0024, 0, 0.0005), (-0.0145, 0, 0, 0, 0.0002)], PANTS, segs=6, power=2.4)
    return b


def arm(b):
    """In the shoulder's frame: the sleeve and forearm hanging to the wrist (y -0.012)."""
    lathe(b, [(-0.0125, 0.0013, 0.0013, 0, 0), (-0.0065, 0.0016, 0.0016, 0, 0), (-0.0010, 0.0019, 0.0019, 0, 0),
              (0.0005, 0.0013, 0.0013, 0, 0), (0.0010, 0, 0, 0, 0)], SHIRT, segs=6)
    return b


def hand(b):
    lathe(b, [(-0.0160, 0, 0, 0, 0), (-0.0155, 0.0009, 0.0013, 0, 0), (-0.0138, 0.0012, 0.0016, 0, 0),
              (-0.0122, 0.0010, 0.0013, 0, 0), (-0.0116, 0, 0, 0, 0)], SKIN, segs=6)
    lathe(b, [(-0.0137, 0, 0, 0, 0.0012), (-0.0133, 0.0005, 0.0005, 0, 0.0018), (-0.0127, 0, 0, 0, 0.0014)], SKIN, segs=4)
    return b


PARTS = {"Torso": (TORSO, torso), "Head": (HEAD, head), "Hair0": (HAIR, lambda b: hair(b, 0)),
         "Hair1": (HAIR, lambda b: hair(b, 1)), "Hair2": (HAIR, lambda b: hair(b, 2)), "Leg": (LEG, leg),
         "Arm": (SLEEVE, arm), "Hand": (HAND, hand)}


def build():
    out = {}
    for name, (spec, make) in PARTS.items():
        b = part(spec)
        make(b)
        out[name] = b
    return out


def preview():
    """Whole people at real size, one per hair style (for city_preview.py only; not exported)."""
    out = {}
    for style in range(3):
        b = Builder()
        for frame, fn in [(None, torso), (None, head), (None, lambda b: hair(b, style)),
                          ((-0.0032, 0.018, 0), leg), ((0.0032, 0.018, 0), leg),
                          ((-0.0082, 0.032, 0), arm), ((0.0082, 0.032, 0), arm),
                          ((-0.0082, 0.032, 0), hand), ((0.0082, 0.032, 0), hand)]:
            b.offset = trs(frame or (0, 0, 0))
            fn(b)
        out["Person%d" % style] = b
    return out

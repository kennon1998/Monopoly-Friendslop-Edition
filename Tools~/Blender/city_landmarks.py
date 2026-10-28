"""
One-off downtown landmarks (Landmarks.fbx), placed by CityView.Grand:
    Museum  a natural history museum about 1.9 x 0.5 units, front facing -Z: a limestone hall in two storeys with
            arched windows between pilasters, a six-column portico with a pediment over broad steps, a ribbed copper
            dome on a windowed drum with a lantern, end pavilions with balustrades and long banners.
    TRex    a T. rex skeleton striding on a low plinth, about 0.55 long and 0.24 tall, facing -Z: skull with jaws
            and teeth, a chain of vertebrae from the neck down the tail, ribs, pelvis, legs, feet and tiny arms.
"""
import math
from city_core import Builder, rot
from city_parts import C, P, WIN, E, GOLD, WHITE, BLACK, DARK, COPPER, GLASS, pediment, columns

LIMESTONE = WIN("stone", (0.93, 0.89, 0.8))
TRIM = C((0.96, 0.94, 0.88), 0.0, 0.3)
PLAIN = P("stone", (0.9, 0.86, 0.78))
BONE = C((0.9, 0.85, 0.72), 0.0, 0.35)
BONE_DARK = C((0.74, 0.68, 0.55), 0.0, 0.3)


def museum():
    b = Builder()
    W, D, H = 1.84, 0.46, 0.34
    b.chunk("Shaft")
    # Plinth, then the hall, a heavy cornice and a balustrade along the roof.
    b.box((0, 0.02, 0), (W + 0.04, 0.04, D + 0.04), PLAIN)
    b.box((0, 0.04 + H / 2, 0), (W, H, D), LIMESTONE, top=PLAIN, open_bottom=True)
    b.box((0, 0.04 + H + 0.012, 0), (W + 0.03, 0.024, D + 0.03), TRIM, bevel=0.004)
    b.box((0, 0.04 + H * 0.5, 0), (W + 0.008, 0.01, D + 0.008), TRIM)
    top = 0.04 + H + 0.024
    for z in (-1, 1):
        for k in range(46):
            x = -W / 2 + 0.03 + k * (W - 0.06) / 45
            b.cyl((x, top, z * (D / 2 - 0.01)), 0.012, 0.03, TRIM, segs=6)
        b.box((0, top + 0.034, z * (D / 2 - 0.01)), (W - 0.02, 0.01, 0.022), TRIM)
    # Pilasters and tall arched windows down the front and back.
    for z in (-1, 1):
        for k in range(13):
            x = -W / 2 + 0.07 + k * (W - 0.14) / 12
            b.box((x, 0.04 + H / 2, z * (D / 2 + 0.004)), (0.026, H, 0.008), TRIM)
            if k < 12 and abs(x + (W - 0.14) / 24) > 0.42:
                wx = x + (W - 0.14) / 24
                for storey in range(2):
                    y0 = 0.07 + storey * H * 0.5
                    b.box((wx, y0 + 0.05, z * (D / 2 + 0.002)), (0.05, 0.1, 0.004), GLASS)
                    b.cyl((wx, y0 + 0.1, z * (D / 2 + 0.002)), 0.05, 0.004, GLASS, segs=12, r=rot(90, 0, 0), smooth=False)
    # End pavilions standing a little proud, with tall banners.
    for sx in (-1, 1):
        x = sx * (W / 2 - 0.13)
        b.box((x, 0.04 + (H + 0.06) / 2, 0), (0.26, H + 0.06, D + 0.04), LIMESTONE, top=PLAIN, open_bottom=True)
        b.box((x, 0.04 + H + 0.072, 0), (0.29, 0.024, D + 0.07), TRIM, bevel=0.004)
        for k, color in enumerate(((0.75, 0.15, 0.12), (0.12, 0.3, 0.6))):
            bx = x + (k - 0.5) * 0.11
            b.box((bx, 0.04 + H * 0.55, -D / 2 - 0.028), (0.05, H * 0.75, 0.003), C(color, 0, 0.4))
            b.box((bx, 0.04 + H * 0.93, -D / 2 - 0.026), (0.06, 0.006, 0.006), GOLD)
            b.ball((bx, 0.04 + H * 0.6, -D / 2 - 0.0305), (0.03, 0.03, 0.002), C((0.95, 0.9, 0.75), 0, 0.3), segs=10, rings=6)

    b.chunk("Portico")
    pz = -D / 2 - 0.07
    span, ph = 0.62, H + 0.02
    b.box((0, 0.045, pz + 0.02), (span + 0.12, 0.09, 0.2), PLAIN)
    for k in range(6):
        x = -span / 2 + k * span / 5
        b.box((x, 0.1, pz), (0.06, 0.02, 0.06), TRIM)
        b.cyl((x, 0.11, pz), 0.045, ph - 0.06, TRIM, segs=14, dia_top=0.038)
        b.box((x, 0.06 + ph - 0.01, pz), (0.064, 0.024, 0.064), TRIM, bevel=0.004)
    b.box((0, 0.09 + ph + 0.02, pz + 0.02), (span + 0.1, 0.05, 0.13), TRIM, bevel=0.004)
    b.box((0, 0.09 + ph + 0.02, pz - 0.045), (span * 0.8, 0.022, 0.004), C((0.3, 0.27, 0.22)))
    pediment(b, 0, pz + 0.02, 0.09 + ph + 0.045, span + 0.12, 0.13, 0.13, TRIM)
    b.torus((0, 0.09 + ph + 0.09, pz - 0.046), 0.03, 0.006, GOLD, segs=16, tube_segs=4, r=rot(90, 0, 0))
    for k in range(6):
        b.box((0, 0.008 + k * 0.016, pz - 0.11 - k * 0.022), (span + 0.12 + k * 0.03, 0.016, 0.03), PLAIN)
    for sx in (-1, 1):
        b.box((sx * (span / 2 + 0.11), 0.06, pz - 0.15), (0.05, 0.12, 0.13), PLAIN)
        b.ball((sx * (span / 2 + 0.11), 0.14, pz - 0.15), (0.05, 0.05, 0.05), DARK, segs=10, rings=8)
    b.box((0, 0.12, -D / 2 - 0.003), (0.12, 0.17, 0.004), DARK)

    b.chunk("Dome")
    dy = top + 0.03
    b.cyl((0, dy - 0.03, 0.02), 0.44, 0.03, TRIM, segs=32)
    b.cyl((0, dy, 0.02), 0.38, 0.12, LIMESTONE, segs=32)
    for k in range(16):
        a = k * math.tau / 16
        b.box((math.cos(a) * 0.19, dy + 0.06, 0.02 + math.sin(a) * 0.19), (0.016, 0.12, 0.016), TRIM, r=rot(0, -math.degrees(a), 0))
        if k % 2 == 0:
            b.box((math.cos(a + 0.2) * 0.191, dy + 0.065, 0.02 + math.sin(a + 0.2) * 0.191), (0.035, 0.06, 0.004), GLASS, r=rot(0, 90 - math.degrees(a + 0.2), 0))
    b.cyl((0, dy + 0.12, 0.02), 0.41, 0.02, TRIM, segs=32)
    b.ball((0, dy + 0.14, 0.02), (0.37, 0.36, 0.37), COPPER, segs=32, rings=16, half=True)
    for k in range(12):
        a = k * 180 / 12
        b.ball((0, dy + 0.14, 0.02), (0.378, 0.366, 0.012), C((0.38, 0.6, 0.52), 0.3, 0.4), segs=20, rings=12, half=True, r=rot(0, a, 0))
    b.cyl((0, dy + 0.31, 0.02), 0.08, 0.06, TRIM, segs=12)
    for k in range(6):
        a = k * math.tau / 6
        b.box((math.cos(a) * 0.035, dy + 0.34, 0.02 + math.sin(a) * 0.035), (0.01, 0.05, 0.01), TRIM)
    b.cyl((0, dy + 0.37, 0.02), 0.09, 0.012, TRIM, segs=12)
    b.ball((0, dy + 0.4, 0.02), (0.06, 0.06, 0.06), COPPER, segs=12, rings=8, half=True)
    b.cyl((0, dy + 0.42, 0.02), 0.01, 0.06, GOLD, segs=6, dia_top=0.002)
    return b


def bone(b, a, c, r0, r1=None, segs=8):
    """A bone from point a to point c (Unity coordinates), thicker at the ends."""
    from mathutils import Vector
    a, c = Vector(a), Vector(c)
    d = c - a
    length = d.length
    up = Vector((0, 1, 0))
    axis = up.cross(d.normalized())
    ang = math.degrees(up.angle(d.normalized())) if axis.length > 1e-6 else 0.0
    from mathutils import Matrix
    r = Matrix.Rotation(math.radians(ang), 4, axis.normalized()) if axis.length > 1e-6 else None
    b.cyl(tuple(a), (r1 or r0) * 1.4, length, BONE, segs=segs, r=r, dia_top=(r1 or r0) * 1.4)
    b.ball(tuple(a), (r0 * 2.2, r0 * 2.2, r0 * 2.2), BONE, segs=8, rings=6)
    b.ball(tuple(c), ((r1 or r0) * 2.2,) * 3, BONE, segs=8, rings=6)


def trex():
    b = Builder()
    S = 1.0
    b.chunk("Plinth")
    b.box((0, 0.012, 0.02), (0.2, 0.024, 0.5), PLAIN, bevel=0.004)
    b.box((0, 0.025, 0.02), (0.21, 0.004, 0.51), TRIM)
    b.box((0.101, 0.012, 0.0), (0.004, 0.012, 0.09), GOLD)
    b.chunk("Skeleton")
    # The spine: a curve from the skull (front, -Z) over the hips and down the tail, as a chain of vertebrae.
    pts = []
    for k in range(34):
        t = k / 33
        z = -0.17 + t * 0.5
        y = 0.25 - 0.045 * math.sin(t * math.pi * 0.9) + 0.06 * math.exp(-((t - 0.25) / 0.13) ** 2) - 0.12 * max(0.0, t - 0.55) ** 1.4
        pts.append((0.0, y, z))
    for k in range(len(pts) - 1):
        r = 0.009 * (1 - 0.65 * (k / len(pts)))
        b.ball(pts[k], (r * 2.4, r * 2.0, r * 2.0), BONE, segs=8, rings=6)
        if 6 <= k <= 22:
            # Spines on top of the back vertebrae.
            b.box((0, pts[k][1] + r * 1.8, pts[k][2]), (0.004, r * 2.5, 0.006), BONE_DARK)
    for k in range(len(pts) - 1):
        bone(b, pts[k], pts[k + 1], 0.004 * (1 - 0.6 * k / len(pts)))
    # Ribs hanging from the back, curving round to the belly.
    for k in range(7, 16):
        z = pts[k][2]
        y = pts[k][1]
        size = 0.055 * math.sin((k - 6) / 10 * math.pi)
        for sx in (-1, 1):
            prev = None
            for s in range(6):
                a = math.pi * s / 5
                p = (sx * math.sin(a) * size * 0.75, y - (1 - math.cos(a)) * size, z + s * 0.002)
                if prev:
                    bone(b, prev, p, 0.0025)
                prev = p
    # The skull, jaws and teeth.
    hz, hy = pts[0][2], pts[0][1]
    b.chunk("Skull")
    b.box((0, hy + 0.012, hz - 0.045), (0.05, 0.048, 0.09), BONE, bevel=0.008)
    b.box((0, hy + 0.016, hz - 0.1), (0.038, 0.03, 0.04), BONE, bevel=0.006)
    for sx in (-1, 1):
        b.ball((sx * 0.02, hy + 0.018, hz - 0.03), (0.006, 0.014, 0.016), BLACK, segs=8, rings=6)
        b.ball((sx * 0.018, hy + 0.02, hz - 0.055), (0.004, 0.01, 0.012), BLACK, segs=6, rings=4)
    jaw = rot(18, 0, 0)
    b.box((0, hy - 0.02, hz - 0.055), (0.042, 0.014, 0.1), BONE, bevel=0.004, r=jaw)
    for k in range(6):
        for sx in (-1, 1):
            b.cyl((sx * 0.016, hy - 0.01, hz - 0.03 - k * 0.013), 0.005, 0.007, WHITE, segs=5, dia_top=0.001, r=rot(180, 0, 0))
    # Legs: thigh, shin, foot and three toes each, mid-stride; and the famous tiny arms.
    b.chunk("Legs")
    hip_z, hip_y = pts[13][2], pts[13][1]
    b.box((0, hip_y - 0.015, hip_z), (0.04, 0.03, 0.06), BONE, bevel=0.005)
    for sx, phase in ((1, 1.0), (-1, -1.0)):
        hip = (sx * 0.024, hip_y - 0.02, hip_z)
        knee = (sx * 0.032, hip_y - 0.1, hip_z - 0.02 + phase * 0.04)
        ankle = (sx * 0.028, 0.065, knee[2] + 0.04 - phase * 0.02)
        foot = (sx * 0.028, 0.03, ankle[2] - 0.02)
        bone(b, hip, knee, 0.01, 0.007)
        bone(b, knee, ankle, 0.006, 0.004)
        bone(b, ankle, foot, 0.004, 0.0035)
        for t in (-1, 0, 1):
            tip = (foot[0] + t * 0.012, 0.028, foot[2] - 0.025)
            bone(b, foot, tip, 0.0028, 0.002)
            b.cyl(tip, 0.004, 0.006, BONE_DARK, segs=5, dia_top=0.0005, r=rot(-90, 0, 0))
    arm_z = pts[8][2]
    for sx in (-1, 1):
        sh = (sx * 0.02, pts[8][1] - 0.035, arm_z)
        el = (sx * 0.026, sh[1] - 0.018, arm_z - 0.012)
        bone(b, sh, el, 0.003)
        bone(b, el, (sx * 0.024, el[1] - 0.004, el[2] - 0.014), 0.0022)
    # A support post under the belly, as in a museum mount.
    b.cyl((0, 0.025, hip_z - 0.06), 0.006, hip_y - 0.09, C((0.25, 0.25, 0.28), 0.6, 0.5), segs=6)
    return b


def build():
    return {"Museum": museum(), "TRex": trex()}

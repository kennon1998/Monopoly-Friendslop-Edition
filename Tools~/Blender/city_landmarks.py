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
from mathutils import Vector
from city_parts import C, P, WIN, E, GOLD, WHITE, BLACK, DARK, COPPER, GLASS, GLASS_LIGHT, METAL, LAMP, RED, pediment, gable
from city_specials import strand

LIMESTONE = WIN("stone", (0.93, 0.89, 0.8))
TRIM = C((0.96, 0.94, 0.88), 0.0, 0.3)
PLAIN = P("stone", (0.9, 0.86, 0.78))
BONE = C((0.62, 0.46, 0.3), 0.0, 0.3)
BONE_DARK = C((0.44, 0.31, 0.2), 0.0, 0.25)
TOOTH = C((0.86, 0.78, 0.6), 0.0, 0.5)
BRONZE = C((0.4, 0.3, 0.16), 0.7, 0.5)


def museum():
    b = Builder()
    W, D, H = 1.84, 0.46, 0.34
    b.chunk("Shaft")
    # Plinth, then the hall, a heavy cornice and a balustrade along the roof.
    b.box((0, 0.02, 0), (W + 0.04, 0.04, D + 0.04), PLAIN)
    b.box((0, 0.04 + H / 2, 0), (W, H, D), LIMESTONE, top=PLAIN, open_bottom=True)
    b.box((0, 0.04 + H + 0.012, 0), (W + 0.03, 0.024, D + 0.03), TRIM)
    b.box((0, 0.04 + H - 0.003, 0), (W + 0.016, 0.006, D + 0.016), TRIM)
    b.box((0, 0.04 + H * 0.5, 0), (W + 0.008, 0.01, D + 0.008), TRIM)
    top = 0.04 + H + 0.024
    for z in (-1, 1):
        for k in range(46):
            x = -W / 2 + 0.03 + k * (W - 0.06) / 45
            b.cyl((x, top, z * (D / 2 - 0.01)), 0.012, 0.03, TRIM, segs=6, dia_top=0.008)
        b.box((0, top + 0.034, z * (D / 2 - 0.01)), (W - 0.02, 0.01, 0.022), TRIM)
    # Pilasters with capitals, and tall arched windows with stone surrounds, keystones and sills, front and back.
    bay = (W - 0.14) / 12
    for z in (-1, 1):
        f = z * (D / 2)
        for k in range(13):
            x = -W / 2 + 0.07 + k * bay
            if abs(x) > W / 2 - 0.27:
                continue  # behind the end pavilions
            b.box((x, 0.04 + H / 2, f + z * 0.004), (0.026, H, 0.008), TRIM)
            b.box((x, 0.04 + H - 0.012, f + z * 0.007), (0.036, 0.016, 0.012), TRIM)
            wx = x + bay / 2
            if k < 12 and 0.42 < abs(wx) < W / 2 - 0.27:
                for storey in range(2):
                    y0 = 0.07 + storey * H * 0.5
                    b.box((wx, y0 + 0.045, f + z * 0.001), (0.064, 0.09, 0.002), TRIM)
                    b.ball((wx, y0 + 0.09, f + z * 0.001), (0.064, 0.064, 0.002), TRIM, segs=8, rings=6, half=True)
                    b.box((wx, y0 + 0.05, f + z * 0.003), (0.05, 0.08, 0.002), GLASS)
                    b.ball((wx, y0 + 0.09, f + z * 0.003), (0.05, 0.05, 0.002), GLASS, segs=8, rings=6, half=True)
                    b.box((wx, y0 + 0.07, f + z * 0.0045), (0.05, 0.003, 0.001), TRIM)
                    b.box((wx, y0 + 0.124, f + z * 0.004), (0.01, 0.014, 0.006), TRIM)
                    b.box((wx, y0 + 0.006, f + z * 0.006), (0.066, 0.008, 0.012), TRIM)
    # End pavilions standing a little proud, with rusticated corners, an attic and tall banners.
    for sx in (-1, 1):
        x = sx * (W / 2 - 0.13)
        b.box((x, 0.04 + (H + 0.06) / 2, 0), (0.26, H + 0.06, D + 0.04), LIMESTONE, top=PLAIN, open_bottom=True)
        b.box((x, 0.04 + H + 0.072, 0), (0.29, 0.024, D + 0.07), TRIM)
        b.box((x, 0.04 + H + 0.096, 0), (0.22, 0.024, D - 0.02), PLAIN, top=TRIM)
        for cx in (-1, 1):
            for k in range(6):
                b.box((x + cx * 0.125, 0.07 + k * 0.055, -D / 2 - 0.021), (0.03, 0.04, 0.006), TRIM)
        for k, color in enumerate(((0.75, 0.15, 0.12), (0.12, 0.3, 0.6))):
            bx = x + (k - 0.5) * 0.11
            b.box((bx, 0.04 + H * 0.55, -D / 2 - 0.028), (0.05, H * 0.75, 0.003), C(color, 0, 0.4))
            b.box((bx, 0.04 + H * 0.93, -D / 2 - 0.026), (0.06, 0.006, 0.006), GOLD)
            b.ball((bx, 0.04 + H * 0.6, -D / 2 - 0.0305), (0.03, 0.03, 0.002), C((0.95, 0.9, 0.75), 0, 0.3), segs=10, rings=6)
    # Glazed skylights over the two galleries.
    for sx in (-1, 1):
        gable(b, sx * 0.47, 0.0, top, 0.36, 0.16, 0.05, GLASS_LIGHT, PLAIN, overhang=0.008, thick=0.006)
        for k in range(5):
            b.box((sx * 0.47 - 0.16 + k * 0.08, top + 0.03, 0.0), (0.004, 0.006, 0.17), METAL)

    b.chunk("Portico")
    pz = -D / 2 - 0.07
    span, ph = 0.62, H + 0.02
    b.box((0, 0.045, pz + 0.02), (span + 0.12, 0.09, 0.2), PLAIN)
    for k in range(6):
        x = -span / 2 + k * span / 5
        b.box((x, 0.1, pz), (0.06, 0.02, 0.06), TRIM)
        b.cyl((x, 0.11, pz), 0.045, ph - 0.06, TRIM, segs=12, dia_top=0.038)
        b.cyl((x, 0.06 + ph - 0.034, pz), 0.04, 0.012, TRIM, segs=12, dia_top=0.056)
        b.box((x, 0.06 + ph - 0.01, pz), (0.064, 0.024, 0.064), TRIM)
    b.box((0, 0.09 + ph + 0.02, pz + 0.02), (span + 0.1, 0.05, 0.13), TRIM)
    b.box((0, 0.09 + ph + 0.02, pz - 0.045), (span * 0.8, 0.022, 0.004), C((0.3, 0.27, 0.22)))
    py, prise = 0.09 + ph + 0.045, 0.13
    pediment(b, 0, pz + 0.02, py, span + 0.12, prise, 0.13, TRIM)
    # Raking cornices along the pediment's slopes, a darker tympanum, a gold medallion and statues on top.
    hw = (span + 0.12) / 2
    ang = math.degrees(math.atan2(prise, hw))
    for sx in (-1, 1):
        b.box((sx * hw / 2, py + prise / 2 + 0.006, pz - 0.046), (math.hypot(hw, prise) + 0.02, 0.014, 0.012), TRIM, r=rot(0, 0, -sx * ang))
    tymp = b.poly([(-hw + 0.06, py + 0.012, pz - 0.0455), (hw - 0.06, py + 0.012, pz - 0.0455), (0, py + prise - 0.03, pz - 0.0455)],
                  C((0.8, 0.76, 0.66)))
    if tymp.normal.dot(b.offset.to_3x3() @ Vector((0, 0, -1))) < 0:
        tymp.normal_flip()
    b.torus((0, py + 0.045, pz - 0.048), 0.03, 0.006, GOLD, segs=16, tube_segs=4, r=rot(90, 0, 0))
    for x, y in ((0, py + prise), (-hw + 0.012, py), (hw - 0.012, py)):
        b.box((x, y + 0.008, pz - 0.03), (0.03, 0.016, 0.03), TRIM)
        b.cyl((x, y + 0.016, pz - 0.03), 0.018, 0.034, C((0.47, 0.6, 0.52), 0.3, 0.4), segs=8, dia_top=0.012)
        b.ball((x, y + 0.056, pz - 0.03), (0.016, 0.016, 0.016), C((0.47, 0.6, 0.52), 0.3, 0.4), segs=8, rings=6)
    for k in range(6):
        b.box((0, 0.008 + k * 0.016, pz - 0.11 - k * 0.022), (span + 0.12 + k * 0.03, 0.016, 0.03), PLAIN)
    for sx in (-1, 1):
        # Cheek walls by the steps, each with a bronze lamp standard.
        lx = sx * (span / 2 + 0.11)
        b.box((lx, 0.06, pz - 0.15), (0.05, 0.12, 0.13), PLAIN)
        b.box((lx, 0.124, pz - 0.15), (0.058, 0.008, 0.138), TRIM)
        b.cyl((lx, 0.128, pz - 0.15), 0.02, 0.014, BRONZE, segs=8)
        b.cyl((lx, 0.142, pz - 0.15), 0.008, 0.07, BRONZE, segs=6)
        b.box((lx, 0.2, pz - 0.15), (0.05, 0.004, 0.004), BRONZE)
        for dx in (-0.025, 0.0, 0.025):
            b.ball((lx + dx, 0.214 + (0.008 if dx == 0 else 0), pz - 0.15), (0.018, 0.022, 0.018), LAMP, segs=8, rings=6)
    # Bronze double doors under a glazed transom.
    f = -D / 2
    b.box((0, 0.11, f - 0.002), (0.13, 0.17, 0.004), TRIM)
    b.box((0, 0.095, f - 0.005), (0.1, 0.13, 0.002), BRONZE)
    b.box((0, 0.095, f - 0.0065), (0.004, 0.13, 0.001), DARK)
    for sx in (-1, 1):
        for y in (0.06, 0.12):
            b.box((sx * 0.025, y, f - 0.0065), (0.03, 0.04, 0.001), C((0.36, 0.26, 0.14), 0.6, 0.5))
    b.box((0, 0.175, f - 0.005), (0.1, 0.03, 0.002), GLASS)

    b.chunk("Dome")
    dy = top + 0.03
    b.cyl((0, dy - 0.03, 0.02), 0.44, 0.03, TRIM, segs=32)
    b.cyl((0, dy, 0.02), 0.38, 0.12, P("stone", (0.93, 0.89, 0.8)), segs=32)  # plain: its windows are the glass panes
    for k in range(16):
        a = k * math.tau / 16
        b.box((math.cos(a) * 0.19, dy + 0.06, 0.02 + math.sin(a) * 0.19), (0.016, 0.12, 0.016), TRIM, r=rot(0, -math.degrees(a), 0))
        if k % 2 == 0:
            b.box((math.cos(a + 0.2) * 0.191, dy + 0.065, 0.02 + math.sin(a + 0.2) * 0.191), (0.035, 0.06, 0.004), GLASS, r=rot(0, 90 - math.degrees(a + 0.2), 0))
    b.cyl((0, dy + 0.12, 0.02), 0.41, 0.02, TRIM, segs=32)
    b.ball((0, dy + 0.14, 0.02), (0.37, 0.36, 0.37), COPPER, segs=32, rings=16, half=True)
    # Ribs down the dome as thin strands following its curve, with little oculi between them.
    for k in range(16):
        a = k * math.tau / 16
        pts = []
        for j in range(7):
            t = j / 6 * math.pi / 2 * 0.93
            pts.append((math.cos(a) * math.cos(t) * 0.188, dy + 0.14 + math.sin(t) * 0.183, 0.02 + math.sin(a) * math.cos(t) * 0.188))
        strand(b, pts, 0.005, C((0.38, 0.6, 0.52), 0.3, 0.4), segs=4)
        if k % 4 == 2:
            b.ball((math.cos(a) * 0.17, dy + 0.19, 0.02 + math.sin(a) * 0.17), (0.026, 0.026, 0.026), TRIM, segs=8, rings=6)
            b.ball((math.cos(a) * 0.176, dy + 0.19, 0.02 + math.sin(a) * 0.176), (0.016, 0.016, 0.016), GLASS, segs=8, rings=6)
    b.cyl((0, dy + 0.31, 0.02), 0.08, 0.06, TRIM, segs=12)
    for k in range(6):
        a = k * math.tau / 6
        b.box((math.cos(a) * 0.035, dy + 0.34, 0.02 + math.sin(a) * 0.035), (0.01, 0.05, 0.01), TRIM)
    b.cyl((0, dy + 0.33, 0.02), 0.06, 0.03, LAMP, segs=6)
    b.cyl((0, dy + 0.37, 0.02), 0.09, 0.012, TRIM, segs=12)
    b.ball((0, dy + 0.4, 0.02), (0.06, 0.06, 0.06), COPPER, segs=12, rings=8, half=True)
    b.cyl((0, dy + 0.42, 0.02), 0.01, 0.06, GOLD, segs=6, dia_top=0.002)
    return b


def bone(b, a, c, r0, r1=None, segs=6):
    """A bone from point a to point c (Unity coordinates): a slim shaft with knobbly ends."""
    r1 = r1 or r0
    a, c = Vector(a), Vector(c)
    strand(b, [a, (a + c) / 2, c], [r0 * 0.7, (r0 + r1) * 0.28, r1 * 0.7], BONE, segs=segs)
    for p, r in ((a, r0), (c, r1)):
        if r >= 0.003:
            b.ball(tuple(p), (r * 2.2,) * 3, BONE, segs=6, rings=4)


def spine_curve(z):
    """Height of the spine at z, mounted like a modern museum T. rex: head high on an S-curved neck, the back
    level, the long tail held straight out behind and sloping gently to its tip."""
    keys = [(-0.26, 0.315), (-0.22, 0.3), (-0.17, 0.265), (-0.1, 0.258), (0.0, 0.266), (0.06, 0.272),
            (0.16, 0.262), (0.3, 0.242), (0.45, 0.218), (0.58, 0.198)]
    for (z0, y0), (z1, y1) in zip(keys, keys[1:]):
        if z <= z1:
            t = (z - z0) / (z1 - z0)
            t = t * t * (3 - 2 * t)
            return y0 + (y1 - y0) * t
    return keys[-1][1]


def trex():
    """
    A T. rex skeleton in the modern mount (like the real 'Gus' or 'Sue'): body level, the tail straight out
    behind, the head up on an S-curved neck, in fossil-brown bone on black steel posts over a black platform.
    About 0.84 long and 0.32 tall, facing -Z.
    """
    b = Builder()
    steel = C((0.08, 0.08, 0.09), 0.6, 0.45)
    b.chunk("Plinth")
    b.box((0, 0.012, 0.13), (0.24, 0.024, 0.82), C((0.1, 0.1, 0.11), 0.2, 0.4))
    b.box((0, 0.025, 0.13), (0.25, 0.004, 0.83), steel)
    b.box((0.121, 0.013, -0.15), (0.004, 0.014, 0.1), GOLD)
    # Brass stanchions round the edge with a red velvet rope sagging between them.
    posts = [(sx * 0.108, z) for sx in (-1, 1) for z in (-0.26, 0.0, 0.26, 0.52)]
    for x, z in posts:
        b.cyl((x, 0.027, z), 0.006, 0.04, GOLD, segs=6)
        b.ball((x, 0.07, z), (0.01, 0.01, 0.01), GOLD, segs=6, rings=4)
    for sx in (-1, 1):
        for z0, z1 in ((-0.26, 0.0), (0.0, 0.26), (0.26, 0.52)):
            x = sx * 0.108
            strand(b, [(x, 0.06, z0), (x, 0.05, (z0 + z1) / 2), (x, 0.06, z1)], 0.002, C((0.6, 0.08, 0.1), 0.0, 0.5), segs=4, caps=False)
    b.chunk("Skeleton")
    # The vertebral column, neck to tail tip: each vertebra a body with a spine on top (tall over the back and
    # hips, shrinking down the tail) and, under the tail, the chevron bones hanging down, all on one cord.
    pts = []
    n = 44
    for k in range(n):
        z = -0.26 + k * 0.84 / (n - 1)
        pts.append((0.0, spine_curve(z), z))
    radii = []
    for k, p in enumerate(pts):
        t = k / (n - 1)
        r = 0.011 * (1.0 - 0.75 * max(0.0, t - 0.3) / 0.7) if t > 0.06 else 0.009
        radii.append(r * 0.36)
        b.ball(p, (r * 1.8, r * 2.0, r * 1.7), BONE, segs=6, rings=4)
        spine = 0.026 * (1 - abs(t - 0.32) / 0.32) if t < 0.64 else 0.012 * (1 - t) / 0.36
        if spine > 0.004:
            b.box((0, p[1] + r + spine / 2, p[2]), (0.004, spine, 0.008), BONE_DARK, r=rot(-12, 0, 0))
        if t > 0.42:
            ch = 0.022 * (1 - t) / 0.58
            b.box((0, p[1] - r - ch / 2, p[2] + 0.002), (0.004, ch, 0.006), BONE_DARK, r=rot(20, 0, 0))
    strand(b, pts, radii, BONE, segs=6)

    # The rib cage: deep, hanging well below the back, widest over the belly; then the belly ribs (gastralia)
    # fanning across underneath. Each rib is one curved strand.
    for k in range(6, 18):
        p = pts[k]
        t = (k - 6) / 11
        depth = 0.1 * math.sin(min(1.0, t * 1.15 + 0.12) * math.pi) + 0.02
        width = 0.042 * math.sin(min(1.0, t * 1.1 + 0.15) * math.pi) + 0.012
        for sx in (-1, 1):
            rib = [(sx * 0.008, p[1] - 0.004, p[2])]
            for s in range(1, 7):
                a = math.pi * s / 7
                rib.append((sx * math.sin(a) * width, p[1] - (1 - math.cos(a)) / 2 * depth, p[2] + s * 0.004))
            strand(b, rib, [0.0028, 0.0024, 0.0022, 0.002, 0.0018, 0.0016, 0.0014], BONE, segs=5)
    for k in range(12):
        z = -0.13 + k * 0.012
        y = spine_curve(z) - 0.095 - 0.012 * math.sin(k / 11 * math.pi)
        for sx in (-1, 1):
            strand(b, [(0.0, y - 0.004, z), (sx * 0.035, y + 0.012, z + 0.01)], 0.0013, BONE, segs=4)

    # The pelvis: the long hip blade (ilium) over the legs, the pubis reaching down and forward to its big
    # 'boot', and the ischium angling down behind.
    hip_z = 0.04
    hip_y = spine_curve(hip_z)
    for sx in (-1, 1):
        b.box((sx * 0.016, hip_y - 0.008, hip_z), (0.006, 0.045, 0.13), BONE)
        bone(b, (sx * 0.014, hip_y - 0.03, hip_z - 0.01), (sx * 0.01, hip_y - 0.14, hip_z - 0.045), 0.006, 0.005)
        bone(b, (sx * 0.014, hip_y - 0.03, hip_z + 0.02), (sx * 0.008, hip_y - 0.1, hip_z + 0.07), 0.005, 0.003)
    b.box((0, hip_y - 0.148, hip_z - 0.05), (0.03, 0.016, 0.06), BONE)

    # The skull: a tapering cranium and snout, taller than wide, with its openings (eye socket, the big antorbital
    # window, the temporal hole behind the eye, nostrils) dark, brow horns, cheek flares, a knobbly nasal ridge,
    # and rows of curved teeth; the lower jaw hangs open on its hinge in a roar.
    hz, hy = pts[0][2], pts[0][1]
    b.chunk("Skull")
    # Built at the old size, then scaled up about the neck joint: a real T. rex skull is huge.
    from mathutils import Matrix
    body_offset = b.offset
    pivot = Matrix.Translation((0, hy, hz))
    b.offset = b.offset @ pivot @ Matrix.Scale(1.35, 4) @ pivot.inverted()
    HOLE = C((0.16, 0.13, 0.1), 0.0, 0.1)
    b.tube([(hz + 0.008, 0.016, hy + 0.022), (hz - 0.012, 0.021, hy + 0.02), (hz - 0.04, 0.019, hy + 0.019),
            (hz - 0.075, 0.0145, hy + 0.016), (hz - 0.105, 0.011, hy + 0.013), (hz - 0.122, 0.006, hy + 0.011)],
           BONE, segs=18, sy=1.3)
    # Back of the skull: the crest over the neck and the flared squamosal corners.
    b.ball((0, hy + 0.036, hz + 0.0), (0.024, 0.01, 0.018), BONE, segs=8, rings=6)
    for sx in (-1, 1):
        b.ball((sx * 0.018, hy + 0.024, hz + 0.003), (0.01, 0.016, 0.013), BONE, segs=8, rings=6)
        # Cheek (jugal) flares under the eye.
        b.ball((sx * 0.019, hy + 0.006, hz - 0.016), (0.006, 0.009, 0.026), BONE, segs=8, rings=6)
        # Brow horn (postorbital boss) over the eye, and a little lacrimal horn in front of it.
        b.ball((sx * 0.014, hy + 0.04, hz - 0.024), (0.007, 0.006, 0.01), BONE_DARK, segs=10, rings=6)
        b.ball((sx * 0.012, hy + 0.037, hz - 0.042), (0.005, 0.004, 0.007), BONE_DARK, segs=8, rings=6)
        # The openings, set into the side of the skull.
        b.ball((sx * 0.0195, hy + 0.027, hz - 0.027), (0.006, 0.019, 0.012), HOLE, segs=8, rings=6, r=rot(-15, 0, 0))   # eye socket
        b.ball((sx * 0.0172, hy + 0.017, hz - 0.062), (0.006, 0.017, 0.03), HOLE, segs=8, rings=6, r=rot(8, 0, 0))     # antorbital window
        b.ball((sx * 0.021, hy + 0.017, hz - 0.002), (0.006, 0.015, 0.011), HOLE, segs=8, rings=6)                     # temporal hole
        b.ball((sx * 0.007, hy + 0.017, hz - 0.112), (0.005, 0.006, 0.01), HOLE, segs=8, rings=6)                       # nostril
        # A ridge of bone between the windows (the struts that frame them).
        b.box((sx * 0.018, hy + 0.021, hz - 0.042), (0.004, 0.026, 0.006), BONE, r=rot(10, 0, 0))
    # Knobbly nasal ridge down the top of the snout.
    for k in range(8):
        z = hz - 0.045 - k * 0.0095
        b.ball((0, hy + 0.031 - k * 0.0026, z), (0.008 - k * 0.0004, 0.0035, 0.008), BONE_DARK if k % 2 else BONE, segs=8, rings=6)

    # Upper teeth: curved cones along the jaw line, biggest under the eye, smaller toward the tip and the back.
    def tooth(x, y, z, length, down):
        rake = 12 if down else -12
        b.cyl((x, y, z), length * 0.42, length, TOOTH, segs=6, dia_top=length * 0.06, r=rot((180 + rake) if down else rake, 0, 0))
    for k in range(10):
        z = hz - 0.006 - k * 0.0115
        size = 0.009 + 0.006 * math.sin(min(1.0, (k + 1) / 9) * math.pi)
        for sx in (-1, 1):
            w = 0.017 - k * 0.0009
            tooth(sx * w, hy - 0.003, z, size, True)
    # Premaxillary teeth across the very front.
    for sx in (-0.004, 0.004):
        tooth(sx, hy - 0.002, hz - 0.121, 0.009, True)

    # The lower jaw, hinged at the back of the skull and swung open: two halves (deep at the back, slim at the chin)
    # meeting at the front, each with a dark window and a row of teeth pointing up.
    prev = b.push((0, hy - 0.004, hz + 0.004), 0)
    b.offset = b.offset @ rot(-24, 0, 0)
    for sx in (-1, 1):
        half = b.push((sx * 0.0135, 0, 0), sx * 4.5)
        b.tube([(0.002, 0.005, 0.001), (-0.03, 0.0062, -0.002), (-0.07, 0.0052, -0.003), (-0.112, 0.0038, -0.003), (-0.122, 0.002, -0.002)],
               BONE, segs=10, sy=1.9)
        b.ball((sx * 0.0045, 0.0, -0.02), (0.003, 0.009, 0.016), HOLE, segs=8, rings=6)
        for k in range(9):
            size = 0.008 + 0.005 * math.sin(min(1.0, (k + 1) / 8) * math.pi)
            tooth(0, 0.008, -0.02 - k * 0.0108, size, False)
        b.pop(half)
    b.box((0, -0.003, -0.122), (0.012, 0.009, 0.008), BONE)
    b.pop(prev)
    b.offset = body_offset
    # Legs: a massive thigh down and forward, the shin back, the long foot bones forward to three clawed toes,
    # one leg striding ahead of the other. And the famous tiny two-fingered arms under the chest.
    b.chunk("Legs")
    for sx, stride in ((1, 1.0), (-1, -0.6)):
        hip = (sx * 0.03, hip_y - 0.03, hip_z)
        knee = (sx * 0.036, hip_y - 0.13, hip_z - 0.035 - stride * 0.03)
        ankle = (sx * 0.034, 0.085, knee[2] + 0.06 - stride * 0.02)
        foot = (sx * 0.034, 0.036, ankle[2] - 0.03)
        b.ball(tuple((hip[i] * 0.4 + knee[i] * 0.6) for i in range(3)), (0.022, 0.07, 0.03), BONE, segs=8, rings=6,
               r=rot(-18 - stride * 12, 0, 0))
        bone(b, hip, knee, 0.012, 0.008)
        bone(b, knee, ankle, 0.008, 0.005)
        bone(b, (knee[0] + sx * 0.008, knee[1], knee[2] + 0.004), (ankle[0] + sx * 0.006, ankle[1] + 0.01, ankle[2]), 0.004, 0.003)
        bone(b, ankle, foot, 0.005, 0.004)
        for t in (-1, 0, 1):
            mid = (foot[0] + t * 0.014, 0.03, foot[2] - 0.026)
            tip = (foot[0] + t * 0.018, 0.028, foot[2] - 0.046)
            bone(b, foot, mid, 0.0035, 0.003)
            bone(b, mid, tip, 0.003, 0.0022)
            b.cyl(tip, 0.006, 0.01, BONE_DARK, segs=6, dia_top=0.0008, r=rot(-100, 0, 0))
        b.box((foot[0], 0.032, foot[2] + 0.012), (0.008, 0.006, 0.014), BONE_DARK)
    sh_z = -0.13
    for sx in (-1, 1):
        sh = (sx * 0.026, spine_curve(sh_z) - 0.05, sh_z)
        b.box((sx * 0.026, spine_curve(sh_z) - 0.03, sh_z + 0.01), (0.006, 0.05, 0.016), BONE, r=rot(25, 0, 0))
        el = (sx * 0.03, sh[1] - 0.022, sh[2] - 0.01)
        wr = (sx * 0.029, el[1] - 0.006, el[2] - 0.02)
        bone(b, sh, el, 0.0035)
        bone(b, el, wr, 0.0028)
        for f in (-1, 1):
            bone(b, wr, (wr[0] + f * 0.003, wr[1] - 0.006, wr[2] - 0.008), 0.0016)

    # The mount: black steel posts up from the platform under the chest, the hips and the tail.
    b.chunk("Mount")
    for z in (-0.1, hip_z + 0.02, 0.36):
        y = spine_curve(z) - (0.11 if z < 0 else 0.02)
        b.cyl((0, 0.025, z), 0.007, y - 0.025, steel, segs=8)
        b.box((0, y, z), (0.03, 0.006, 0.012), steel)
    return b


def build():
    return {"Museum": museum(), "TRex": trex()}

"""Reusable architecture for the city models, in Unity coordinates (front of a building faces -Z)."""
import math
from mathutils import Vector
from city_core import mat_name, rot


# ---- materials ----

def WIN(style, c=(1, 1, 1)):
    return mat_name("W", style, c)


def P(style, c=(1, 1, 1)):
    return mat_name("P", style, c)


def R(style, c=(1, 1, 1)):
    return mat_name("R", style, c)


def C(c, metal=0.0, smooth=0.3):
    return mat_name("C", "flat", c, metal, smooth)


def E(c):
    return mat_name("E", "glow", c)


BRICK_PHOTO = mat_name("B", "photo", (1, 1, 1))
PAINT = mat_name("C", "paint", (1, 1, 1), 0.3, 0.7)
GRAVEL = R("gravel", (0.55, 0.55, 0.57))
SLATE = R("slate", (0.62, 0.66, 0.72))
WHITE = C((0.95, 0.95, 0.93))
CREAM = C((0.93, 0.89, 0.80))
STONE_TRIM = C((0.84, 0.82, 0.77))
DARK = C((0.16, 0.16, 0.18), 0.2, 0.4)
BLACK = C((0.09, 0.09, 0.10), 0.3, 0.5)
METAL = C((0.66, 0.68, 0.71), 0.6, 0.5)
STEEL = C((0.42, 0.44, 0.47), 0.6, 0.45)
GOLD = C((0.95, 0.76, 0.28), 0.8, 0.6)
COPPER = C((0.47, 0.72, 0.62), 0.3, 0.4)
GLASS = C((0.22, 0.32, 0.42), 0.4, 0.85)
GLASS_LIGHT = C((0.50, 0.66, 0.80), 0.3, 0.85)
DOOR = C((0.30, 0.20, 0.14))
WOOD = C((0.55, 0.40, 0.26))
LEAF = C((0.27, 0.55, 0.26), 0.0, 0.2)
LEAF_DARK = C((0.18, 0.42, 0.22), 0.0, 0.2)
TRUNK = C((0.40, 0.27, 0.16))
RED = C((0.78, 0.16, 0.13))
WATER = mat_name("A", "water", (0.32, 0.58, 0.82))
LAMP = E((1.0, 0.92, 0.65))
BEACON = E((1.0, 0.15, 0.1))


# ---- roofs ----

def flat_roof(b, cx, cz, w, d, y, parapet=0.025, wall=STONE_TRIM, roof=GRAVEL, thick=0.012, hatch=True):
    """A gravel roof inside a parapet, with a coping along its top and a roof hatch."""
    b.box((cx, y + 0.004, cz), (w - 0.002, 0.008, d - 0.002), roof)
    if parapet > 0:
        h = parapet
        for sx, sz, lw, ld in ((0, -1, w, thick), (0, 1, w, thick), (-1, 0, thick, d), (1, 0, thick, d)):
            b.box((cx + sx * (w - thick) / 2, y + h / 2, cz + sz * (d - thick) / 2), (lw, h, ld), wall)
        for sx, sz, lw, ld in ((0, -1, w + 0.008, thick + 0.008), (0, 1, w + 0.008, thick + 0.008),
                               (-1, 0, thick + 0.008, d + 0.008), (1, 0, thick + 0.008, d + 0.008)):
            b.box((cx + sx * (w - thick) / 2, y + h + 0.004, cz + sz * (d - thick) / 2), (lw, 0.008, ld), WHITE)
    if hatch and w > 0.18 and d > 0.14:
        b.box((cx + w * 0.22, y + 0.02, cz + d * 0.18), (0.05, 0.03, 0.05), C((0.6, 0.6, 0.62)))


def cornice(b, cx, cz, w, d, y, mat=STONE_TRIM, out=0.014, h=0.03):
    """A stepped cornice band around the top of a wall: a thin fillet under a deeper crown."""
    b.box((cx, y - h * 0.65, cz), (w + out, h * 0.35, d + out), mat)
    b.box((cx, y - h * 0.25, cz), (w + out * 2, h * 0.5, d + out * 2), mat)  # reaches down into the fillet: no slit


def band(b, cx, cz, w, d, y, mat=STONE_TRIM, out=0.006, h=0.012):
    b.box((cx, y, cz), (w + out * 2, h, d + out * 2), mat)


def _extrude(b, profile, length, mat, x=0.0, z=0.0, along_z=False):
    """Extrudes a closed profile [(s, y)] (s across the ridge) along the ridge, centered on (x, z)."""
    bm = b.bm

    def p(s, y, t):
        # Across the ridge, +s is toward the front (-Z) when the ridge runs along X.
        v = Vector((s, y, t)) if along_z else Vector((t, y, -s))
        return b.offset @ (v + Vector((x, 0, z)))

    n = len(profile)
    a = [bm.verts.new(p(s, y, -length / 2)) for s, y in profile]
    c = [bm.verts.new(p(s, y, length / 2)) for s, y in profile]
    faces = [bm.faces.new(a), bm.faces.new(list(reversed(c)))]
    for i in range(n):
        j = (i + 1) % n
        faces.append(bm.faces.new((a[i], a[j], c[j], c[i])))
    bm.normal_update()
    center = sum((v.co for v in a + c), Vector()) / (2 * n)
    for f in faces:
        if (f.calc_center_median() - center).dot(f.normal) < 0:
            f.normal_flip()
    b._assign(set(faces), mat)
    return faces


def gable(b, x, z, y, length, span, rise, roof, gable_mat, overhang=0.022, thick=0.014, along_z=False, ridge_cap=True):
    """
    A pitched roof on a wall top at height y: gable ends in the wall material, two roof slabs with overhanging
    eaves and rakes, and a ridge cap. The ridge runs along X (or Z with along_z); length is the ridge length.
    """
    hs = span / 2
    _extrude(b, [(-hs, y), (hs, y), (0, y + rise)], length, gable_mat, x, z, along_z)
    slope = Vector((hs, -rise)).normalized()
    ridge = Vector((0, rise))
    for side in (-1, 1):
        eave = Vector((side * hs, 0)) + Vector((side * slope.x, slope.y)) * overhang / max(0.3, slope.x)
        L = length / 2 + overhang
        pts = []
        for t, (s, yy) in ((-L, ridge), (L, ridge), (L, eave), (-L, eave)):
            if along_z:
                pts.append((x + s, y + yy + thick, z + t))
            else:
                pts.append((x + t, y + yy + thick, z - s))
        b.quad_solid(pts, thick, roof, outward=(0, 1, 0))
    if ridge_cap:
        cap = (length + overhang * 2, 0.012, 0.022) if not along_z else (0.022, 0.012, length + overhang * 2)
        b.box((x, y + rise + thick + 0.002, z), cap, roof)


def hip(b, x, z, y, w, d, rise, mat, overhang=0.02, soffit=WHITE):
    """A hipped roof over a w x d wall top at height y; a pyramid when w == d."""
    hw, hd = w / 2 + overhang, d / 2 + overhang
    drop = rise * overhang / max(0.01, min(w, d) / 2)
    y0 = y - drop
    if w >= d:
        r = (w - d) / 2
        ra, rb = (x - r, y + rise, z), (x + r, y + rise, z)
    else:
        r = (d - w) / 2
        ra, rb = (x, y + rise, z - r), (x, y + rise, z + r)
    c = [(x - hw, y0, z - hd), (x + hw, y0, z - hd), (x + hw, y0, z + hd), (x - hw, y0, z + hd)]
    if w >= d:
        faces = [(c[0], c[1], rb, ra), (c[1], c[2], rb), (c[2], c[3], ra, rb), (c[3], c[0], ra)]
    else:
        faces = [(c[0], c[1], ra), (c[1], c[2], rb, ra), (c[2], c[3], rb), (c[3], c[0], ra, rb)]
    center = Vector((x, y, z))
    for f in faces:
        pts = [Vector(p) for p in f if True]
        # Drop the duplicate apex of a pyramid.
        uniq = []
        for p in pts:
            if all((p - q).length > 1e-6 for q in uniq):
                uniq.append(p)
        face = b.poly([tuple(p) for p in uniq], mat)
        if (b.offset.inverted() @ face.calc_center_median() - center).dot(b.offset.inverted().to_3x3() @ face.normal) < 0:
            face.normal_flip()
    under = b.poly([c[3], c[2], c[1], c[0]], soffit)
    if (b.offset.inverted().to_3x3() @ under.normal).y > 0:
        under.normal_flip()


def spire(b, x, y, z, base, h, mat, segs=4):
    """A pointed spire (pyramid with segs sides)."""
    b.cyl((x, y, z), base, h, mat, segs=segs, dia_top=0.0005, smooth=False)


# ---- fronts ----

def door(b, x, z, w=0.04, h=0.07, frame=WHITE, leaf=DOOR, y=0.0, canopy=None):
    """A door on a wall facing -Z at depth z: a frame standing a little proud with the door set into it."""
    b.box((x, y + h / 2 + 0.004, z - 0.003), (w + 0.012, h + 0.008, 0.006), frame)
    b.box((x, y + h / 2, z - 0.0065), (w, h, 0.003), leaf)
    if canopy:
        b.box((x, y + h + 0.016, z - 0.018), (w + 0.03, 0.008, 0.036), canopy)


def steps(b, x, z, w, n=2, rise=0.012, run=0.014, mat=STONE_TRIM):
    for i in range(n):
        b.box((x, rise * (i + 0.5), z - run * (n - i - 0.5)), (w, rise, run * (n - i) * 2 - run), mat)


def awning(b, x, y, z, w, depth, c1, c2, stripes=6, drop=0.35):
    """A striped shop awning on a front wall at depth z, sloping down and out."""
    pitch = math.degrees(math.atan2(drop * depth, depth))
    sw = w / stripes
    for i in range(stripes):
        col = c1 if i % 2 == 0 else c2
        b.box((x - w / 2 + sw * (i + 0.5), y - drop * depth / 2, z - depth / 2), (sw, 0.006, depth * 1.05), col, r=rot(-pitch, 0, 0))
    b.box((x, y - drop * depth - 0.008, z - depth), (w, 0.016, 0.004), c1)


def columns(b, z, span, h, n, mat=WHITE, x=0.0, dia=None, y=0.0, entablature=True):
    """A row of columns (with bases and capitals) across the front at depth z, with a beam on top."""
    dia = dia or max(0.016, span * 0.06)
    for i in range(n):
        cx = x if n == 1 else x - span / 2 + span * i / (n - 1)
        b.box((cx, y + 0.005, z), (dia * 1.4, 0.01, dia * 1.4), mat)
        b.cyl((cx, y + 0.01, z), dia, h - 0.02, mat, segs=12)
        b.box((cx, y + h - 0.005, z), (dia * 1.4, 0.01, dia * 1.4), mat)
    if entablature:
        b.box((x, y + h + 0.012, z), (span + dia * 2.5, 0.024, dia * 2.2), mat)


def pediment(b, x, z, y, w, rise, depth=0.03, mat=WHITE):
    """A triangular pediment over a portico, standing on height y at depth z."""
    _extrude(b, [(-w / 2, y), (w / 2, y), (0, y + rise)], depth, mat, x=x, z=z, along_z=True)


def portico(b, z, span, h, n, mat=WHITE, x=0.0, rise=None, depth=0.07):
    """Columns with an entablature and pediment, standing out from a wall at depth z."""
    zc = z - depth / 2
    columns(b, zc - depth * 0.25, span, h, n, mat, x=x)
    b.box((x, h + 0.012, zc), (span + 0.05, 0.024, depth), mat)
    pediment(b, x, zc, h + 0.024, span + 0.05, rise or span * 0.22, depth, mat)
    b.box((x, 0.006, zc), (span + 0.04, 0.012, depth + 0.02), STONE_TRIM)


def shopfront(b, x, z, w, h, frame=DARK, glass=GLASS_LIGHT, door_x=None):
    """A ground-floor shop window across a front wall at depth z, with a sign band above."""
    b.box((x, h / 2 + 0.01, z - 0.002), (w, h - 0.02, 0.004), glass)
    b.box((x, h + 0.004, z - 0.006), (w + 0.01, 0.016, 0.012), frame)
    b.box((x, 0.006, z - 0.004), (w + 0.01, 0.012, 0.008), frame)
    for k in range(int(w / 0.08) + 1):
        b.box((x - w / 2 + k * w / max(1, int(w / 0.08)), h / 2, z - 0.004), (0.005, h, 0.006), frame)
    if door_x is not None:
        b.box((door_x, h * 0.42, z - 0.0055), (0.035, h * 0.84, 0.004), DOOR)  # just proud of the mullions: no z-fight


# ---- rooftop and details ----

def chimney(b, x, y, z, w=0.04, h=0.08, mat=BRICK_PHOTO):
    b.box((x, y + h / 2, z), (w, h, w), mat)
    b.box((x, y + h + 0.005, z), (w + 0.01, 0.01, w + 0.01), STONE_TRIM)
    b.box((x, y + h + 0.012, z), (w * 0.5, 0.008, w * 0.5), DARK)


def ac_unit(b, x, y, z, s=0.05):
    b.box((x, y + s * 0.35, z), (s, s * 0.7, s * 0.8), C((0.78, 0.79, 0.80), 0.4, 0.4))
    b.cyl((x, y + s * 0.7, z), s * 0.55, 0.004, DARK, segs=12, smooth=False)


def water_tank(b, x, y, z, dia=0.08, h=0.08):
    """A New York style wooden water tank on a steel stand, with a conical roof."""
    leg = h * 0.55
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((x + sx * dia * 0.32, y + leg / 2, z + sz * dia * 0.32), (0.008, leg, 0.008), STEEL)
    b.box((x, y + leg - 0.004, z), (dia * 0.85, 0.008, dia * 0.85), STEEL)
    b.cyl((x, y + leg, z), dia, h, P("planks", (0.62, 0.46, 0.32)), segs=16)
    for k in (0.25, 0.75):
        b.cyl((x, y + leg + h * k, z), dia * 1.02, 0.005, STEEL, segs=16)
    b.cyl((x, y + leg + h, z), dia * 1.06, h * 0.45, C((0.30, 0.24, 0.20)), segs=16, dia_top=0.004)


def antenna(b, x, y, z, h=0.25, light=True):
    b.cyl((x, y, z), 0.012, h, METAL, segs=8)
    b.cyl((x, y + h, z), 0.006, h * 0.4, METAL, segs=6)
    for k in (0.35, 0.65):
        b.box((x, y + h * k, z), (0.05, 0.004, 0.004), METAL)
    if light:
        b.ball((x, y + h * 1.4 + 0.008, z), (0.018, 0.018, 0.018), BEACON, segs=8, rings=6)


def flagpole(b, x, y, z, h=0.2, flag=RED, canton=None):
    b.cyl((x, y, z), 0.008, h, METAL, segs=8)
    b.ball((x, y + h + 0.004, z), (0.012, 0.012, 0.012), GOLD, segs=8, rings=6)
    b.box((x + 0.045, y + h - 0.03, z), (0.08, 0.05, 0.003), flag)
    if canton:
        b.box((x + 0.022, y + h - 0.018, z - 0.0025), (0.032, 0.026, 0.002), canton)


def fire_escape(b, x, z, w, y0, y1, floor=0.11, face=-1):
    """Black iron landings and stair runs on a wall facing face * Z at depth z."""
    y = y0 + floor * 0.95
    k = 0
    while y < y1 - 0.03:
        b.box((x, y, z + face * 0.022), (w, 0.004, 0.044), BLACK)
        b.box((x, y + 0.025, z + face * 0.043), (w, 0.003, 0.003), BLACK)
        for sx in (-1, 1):
            b.box((x + sx * w / 2, y + 0.0125, z + face * 0.043), (0.003, 0.025, 0.003), BLACK)
        if y + floor < y1 - 0.03:
            ang = math.degrees(math.atan2(floor, w * 0.7)) * (1 if k % 2 == 0 else -1)
            b.box((x, y + floor / 2, z + face * 0.022), (math.hypot(w * 0.7, floor), 0.004, 0.02), BLACK, r=rot(0, 0, ang))
        y += floor
        k += 1


def tree(b, x, z, size=0.18, kind=0, y=0.0):
    """A small tree: kind 0 round leafy, 1 conifer, 2 tall poplar-like."""
    if kind == 1:
        b.cyl((x, y, z), size * 0.12, size * 0.3, TRUNK, segs=6)
        for i, (dia, hh) in enumerate(((0.9, 0.45), (0.7, 0.4), (0.45, 0.35))):
            b.cyl((x, y + size * (0.22 + i * 0.25), z), size * dia, size * hh, LEAF_DARK, segs=8, dia_top=0.002, smooth=True)
        return
    b.cyl((x, y, z), size * 0.12, size * 0.5, TRUNK, segs=6)
    if kind == 2:
        b.ball((x, y + size * 0.8, z), (size * 0.45, size * 0.9, size * 0.45), LEAF, segs=10, rings=8)
        return
    b.ball((x, y + size * 0.72, z), (size * 0.75, size * 0.62, size * 0.75), LEAF, segs=10, rings=8)
    b.ball((x + size * 0.18, y + size * 0.62, z - size * 0.1), (size * 0.5, size * 0.42, size * 0.5), LEAF_DARK, segs=10, rings=8)
    b.ball((x - size * 0.16, y + size * 0.66, z + size * 0.12), (size * 0.48, size * 0.42, size * 0.48), LEAF, segs=10, rings=8)


def hedge(b, x, z, w, d, h=0.03):
    b.box((x, h / 2, z), (w, h, d), LEAF_DARK, bevel=0.006)


def fence(b, x, z, w, h=0.04, mat=WHITE, posts=6, along_x=True):
    for i in range(posts):
        t = -w / 2 + w * i / (posts - 1)
        px, pz = (x + t, z) if along_x else (x, z + t)
        b.box((px, h / 2, pz), (0.008, h, 0.008), mat)
    for yy in (h * 0.4, h * 0.8):
        b.box((x, yy, z), (w, 0.005, 0.004) if along_x else (0.004, 0.005, w), mat)


def lamp_post(b, x, z, h=0.12):
    b.cyl((x, 0, z), 0.008, h, BLACK, segs=6)
    b.ball((x, h + 0.008, z), (0.02, 0.022, 0.02), LAMP, segs=8, rings=6)


def sign_board(b, x, y, z, w, h, color, text_color=WHITE, posts=False):
    b.box((x, y, z), (w, h, 0.008), color)
    b.box((x, y, z - 0.0045), (w * 0.78, h * 0.3, 0.002), text_color)
    if posts:
        for sx in (-1, 1):
            b.box((x + sx * w * 0.4, y / 2, z + 0.004), (0.006, y, 0.006), METAL)

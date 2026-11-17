"""
Trees.fbx: the city's trees, read by TreeKit.cs (which falls back to its own procedural meshes without it).

- Tree0..Tree5: TreeKit's kinds. 0-3 broadleaves (a smooth trunk with a root flare and two branches under a
  cauliflower canopy of lumpy leaf blobs), 4-5 conifers (stacked tiers of drooping branch points). 0.2 units tall,
  base at the origin.
- Palm: about 1 unit tall, base at the origin: a ringed, curving trunk and seven drooping fronds folded along the rib.

Every group is one chunk with exactly two materials, bark first: C_bark_* (submesh 0) and C_leaf_* (submesh 1). The
game swaps both for its own bark and per-kind leaf colors, so only the order and the "C_bark" prefix matter
(TreeKit remaps by that name if the import ever reorders them). Leaf faces hidden inside another blob are dropped, so
the triangle budget goes into the visible canopy. These are placed hundreds of times: keep each kind within ~1.5x
the old TreeKit triangle counts (broadleaves 672/752/672/512, conifers 84, palm 172).
"""
import math, random
import bmesh
from mathutils import Vector, Matrix
from city_core import Builder, mat_name

BARK = mat_name("C", "bark", (0.42, 0.29, 0.19))
LEAF = mat_name("C", "leaf", (0.27, 0.58, 0.24))
HEIGHT = 0.2


def _start():
    b = Builder()
    b.current.slot(BARK)  # bark is material 0, leaves 1
    b.current.slot(LEAF)
    return b


def _faces(verts):
    return {f for v in verts for f in v.link_faces}


def trunk(b, a, c, r0, r1, sides, smooth=True):
    """An open tapered tube from a to c (Unity coordinates)."""
    a, c = Vector(a), Vector(c)
    axis = (c - a).normalized()
    side = axis.cross(Vector((0, 0, 1)) if abs(axis.y) > 0.9 else Vector((0, 1, 0))).normalized()
    other = axis.cross(side)
    bm = b.bm
    lo, hi = [], []
    for i in range(sides):
        t = i / sides * math.tau
        d = side * math.cos(t) + other * math.sin(t)
        lo.append(bm.verts.new(a + d * r0))
        hi.append(bm.verts.new(c + d * r1))
    faces = set()
    for i in range(sides):
        j = (i + 1) % sides
        faces.add(bm.faces.new((lo[i], lo[j], hi[j], hi[i])))
    bm.normal_update()
    for f in faces:
        if (f.calc_center_median() - (a + c) / 2).dot(f.normal) < 0:
            f.normal_flip()
    b._assign(faces, BARK, smooth=smooth)
    return lo, hi


def blob(b, center, radius, rnd, squash=0.82, flat=0.7, lump=0.22):
    """A lumpy leaf ball (80-face icosphere), flatter underneath. Returns (center, radii, verts) for culling."""
    pts, tris = _ico()
    c = Vector(center)
    verts = []
    for p in pts:
        d = p.copy()
        k = 1 + (rnd.random() - 0.5) * lump
        d.y *= squash if d.y > 0 else squash * flat
        verts.append(b.bm.verts.new(c + d * radius * k))
    faces = {b.bm.faces.new([verts[i] for i in t]) for t in tris}
    b.bm.normal_update()
    b._assign(faces, LEAF, smooth=True)
    return c, Vector((radius, radius * squash, radius)), verts


_ICO = []


def _ico():
    """Unit icosphere (80 faces) as points and index triangles. Built in its own bmesh: bmesh.ops.create_icosphere
    invalidates the Python references to verts made earlier in the same bmesh."""
    if not _ICO:
        bm = bmesh.new()
        bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0, matrix=Matrix.Identity(4))
        bm.verts.index_update()
        _ICO.append([v.co.copy() for v in bm.verts])
        _ICO.append([[v.index for v in f.verts] for f in bm.faces])
        bm.free()
    return _ICO


def cull(b, blobs, margin=0.86):
    """Deletes leaf faces whose corners all sit inside another blob (never seen)."""
    dead = set()
    for i, (_, _, verts) in enumerate(blobs):
        for f in _faces(verts):
            for j, (c, r, _) in enumerate(blobs):
                if i == j:
                    continue

                def inside(p):
                    d = p - c
                    # below a blob's center it is flatter; use the smaller radius there (conservative)
                    return Vector((d.x / r.x, d.y / (r.y * (1 if d.y > 0 else 0.7)), d.z / r.z)).length < margin

                if all(inside(v.co) for v in f.verts):
                    dead.add(f)
                    break
    bmesh.ops.delete(b.bm, geom=list(dead), context="FACES")


def finish(b):
    """Scales the tree to HEIGHT with its base at the origin."""
    top = max(v.co.y for v in b.bm.verts)
    for v in b.bm.verts:
        v.co *= HEIGHT / top
    return b


# Per broadleaf kind: trunk top, outer ring count, ring spread, blob size, small surface lumps (like TreeKit's layout).
BROAD = {
    0: (0.085, 6, 0.038, 0.050, 6),
    1: (0.085, 7, 0.038, 0.050, 7),
    2: (0.085, 6, 0.045, 0.050, 5),
    3: (0.070, 4, 0.038, 0.060, 4),
}


def broadleaf(kind):
    b = _start()
    rnd = random.Random(91 + kind * 17)
    tt, ring, spread, size, lumps = BROAD[kind]
    # Root flare, then the trunk leaning a touch, then two branches reaching into the canopy.
    trunk(b, (0, 0, 0), (0, 0.012, 0), 0.02, 0.013, 10)
    trunk(b, (0, 0.012, 0), (0.004, tt, 0), 0.013, 0.008, 10)
    trunk(b, (0.002, tt * 0.7, 0), (0.035, tt + 0.025, 0.01), 0.006, 0.004, 5, smooth=False)
    trunk(b, (0.002, tt * 0.75, 0), (-0.03, tt + 0.02, -0.015), 0.005, 0.0035, 5, smooth=False)

    blobs = [blob(b, (0, tt + 0.045, 0), size * 1.1, rnd)]
    for i in range(ring):
        a = i * math.tau / ring + rnd.random() * 0.6
        up = rnd.random() * 0.04
        blobs.append(blob(b, (math.cos(a) * spread, tt + 0.03 + up, math.sin(a) * spread),
                          size * (0.62 + rnd.random() * 0.3), rnd))
    blobs.append(blob(b, (0.006, tt + 0.085, -0.004), size * 0.75, rnd))
    # Small lumps sitting half out of the upper canopy: the cauliflower look.
    for i in range(lumps):
        a = (i + rnd.random() * 0.5) * math.tau / lumps
        el = math.radians(15 + rnd.random() * 55)
        d = Vector((math.cos(a) * math.cos(el), math.sin(el), math.sin(a) * math.cos(el)))
        p = Vector((0, tt + 0.05, 0)) + d * (spread + size * 0.62)
        blobs.append(blob(b, p, size * (0.38 + rnd.random() * 0.14), rnd))
    cull(b, blobs)
    return finish(b)


def conifer(kind):
    b = _start()
    rnd = random.Random(91 + kind * 17)
    bm = b.bm
    trunk(b, (0, 0, 0), (0, 0.06, 0), 0.012, 0.008, 6 if kind == 4 else 5, smooth=False)
    tiers, n = (4, 7) if kind == 4 else (5, 10)
    y = 0.035
    for t in range(tiers):
        f = t / (tiers - 1)
        r = (0.07 + (0.025 - 0.07) * f) * (1.0 if kind == 4 else 0.95)
        h = (0.07 + (0.05 - 0.07) * f) * (1.0 if kind == 4 else 0.85)
        spin = rnd.random() * math.tau
        tip = bm.verts.new((0, y + h, 0))
        made = []
        if kind == 4:
            # Fir: a tip, a ring of shoulders, then drooping branch points between them, and a raised underside.
            mid, rim = [], []
            for i in range(n):
                a = spin + (i + 0.5) * math.tau / n
                mid.append(bm.verts.new((math.cos(a) * r * 0.5, y + h * 0.5, math.sin(a) * r * 0.5)))
                a = spin + i * math.tau / n
                rr = r * (0.92 + rnd.random() * 0.16)
                rim.append(bm.verts.new((math.cos(a) * rr, y - 0.012, math.sin(a) * rr)))
            under = bm.verts.new((0, y + h * 0.2, 0))
            for i in range(n):
                j = (i + 1) % n
                made.append(bm.faces.new((tip, mid[j], mid[i])))
                made.append(bm.faces.new((mid[i], mid[j], rim[j])))   # rim[j] sits between mid[i] and mid[j]
                made.append(bm.faces.new((mid[i], rim[j], rim[i])))
                made.append(bm.faces.new((under, rim[i], rim[j])))
        else:
            # Spruce: a jagged cone, branch points alternating long and short, with an underside.
            rim = []
            for i in range(n):
                a = spin + i * math.tau / n
                long = i % 2 == 0
                rr = r * (1.0 if long else 0.74) * (0.94 + rnd.random() * 0.12)
                rim.append(bm.verts.new((math.cos(a) * rr, y - (0.012 if long else 0.0), math.sin(a) * rr)))
            under = bm.verts.new((0, y + h * 0.15, 0))
            for i in range(n):
                j = (i + 1) % n
                made.append(bm.faces.new((tip, rim[j], rim[i])))
                made.append(bm.faces.new((under, rim[i], rim[j])))
        bm.normal_update()
        center = Vector((0, y + h * 0.3, 0))
        for fc in made:
            # outward-ish: top faces up/out, underside down
            if fc.verts[0] is under or under in fc.verts:
                if fc.normal.y > 0:
                    fc.normal_flip()
            elif (fc.calc_center_median() - center).dot(fc.normal) < 0:
                fc.normal_flip()
        b._assign(set(made), LEAF)
        y += h * 0.55
    return finish(b)


def palm():
    """1 unit tall like TreeKit.Palm: five ringed trunk segments leaning then curving back, seven folded fronds."""
    b = _start()
    top = Vector((0, 0, 0))
    d = Matrix.Rotation(math.radians(9), 3, "X") @ Vector((0, 1, 0))
    for n in range(5):
        nxt = top + d * 0.2
        trunk(b, top, nxt, 0.034 - n * 0.003, 0.028 - n * 0.003, 6, smooth=False)
        top = nxt
        d = Matrix.Rotation(math.radians(-3), 3, "X") @ d
    bm = b.bm
    for n in range(7):
        a = math.radians(n * 360 / 7 + (8 if n % 2 else 0))
        head = Vector((math.sin(a), 0, math.cos(a)))
        side = Vector((math.cos(a), 0, -math.sin(a)))
        length = 0.42 if n % 2 == 0 else 0.38
        prev, pw = top.copy(), 0.055 * math.sin(0.3)
        made = []
        for k in range(1, 5):
            t = k / 4
            p = top + head * (length * t) + Vector((0, 0.09 * math.sin(t * math.pi) - 0.12 * t * t, 0))
            w = 0.055 * math.sin(t * math.pi + 0.3) if k < 4 else 0.0
            for s in (-1, 1):
                # Leaflets hang from the rib: the edges sit below it.
                e0 = prev + side * (s * pw) - Vector((0, pw * 0.45, 0))
                quad = [prev, p] + ([p + side * (s * w) - Vector((0, w * 0.45, 0))] if w > 0 else []) + [e0]
                pts = quad if s > 0 else list(reversed(quad))
                for order in (pts, list(reversed(pts))):
                    vs = [bm.verts.new(q) for q in order]
                    if len(vs) == 4:  # two triangles, so folded sections stay flat
                        made.append(bm.faces.new((vs[0], vs[1], vs[2])))
                        made.append(bm.faces.new((vs[0], vs[2], vs[3])))
                    else:
                        made.append(bm.faces.new(vs))
            prev, pw = p, w
        bm.normal_update()
        b._assign(set(made), LEAF)
    return b


def build():
    groups = {"Tree%d" % k: (broadleaf(k) if k < 4 else conifer(k)) for k in range(6)}
    groups["Palm"] = palm()
    return groups

"""
The colosseum where players roll for turn order (Arena.cs), in Unity coordinates centered on the arena's middle,
its entrance facing -Z (south, toward the board). Two groups in Colosseum.fbx:
    Colosseum     the detailed model for the turn order intro: a stepped stone podium, a sand floor ringed by a marble
                  kerb and a water channel, a podium wall with gates, three tiers of stepped benches (each fronted by a
                  marble-capped wall with vomitoria) and eight stairways, a colonnaded gallery at the top of the cavea,
                  then outside three storeys of arcades on engaged half columns (Tuscan, Ionic, Corinthian) with
                  statues in the upper arches and a vaulted corridor behind, an attic with Corinthian pilasters,
                  windows, gilded shields and corbels, a terracotta frieze under a heavy cornice, gold statues along the
                  top, a temple-front entrance on broad steps and smaller gates on the other three axes.
    ColosseumFar  the same outline at a fraction of the triangles, left on the skyline once the game starts.
The numbers match Arena.cs (FloorY 0.3, floor radius 2.5, wall radius 4.2, wall top 1.55; the seat tiers' tops are
where Arena.Seat stands spectators); the pedestals, braziers, pennants, $ inlay and lawn stay in code.

Rings are swept cross-sections (one welded mesh per ring, so no overlapping boxes at the seams) with a vertex on
every pier, so the 72 arcade bays, the moldings and the seats all share the same facets.
"""
import math
from mathutils import Vector
from city_core import Builder, rot
from city_parts import C, P, GOLD, WOOD, _extrude

FLOOR_Y, FLOOR_R, WALL_R, WALL_TOP = 0.3, 2.5, 4.2, 1.55
TOP = WALL_TOP + 0.055                       # the top of the cornice
WALK = TOP - 0.012                           # the sunken walkway along it, where the pennants and statues stand
BAYS = 72                                    # 5 degrees each: bay 0 is centered on the entrance, the pennants
HALF = 180.0 / BAYS                          # (every 30 degrees from 15) fall on bay middles
LEVELS = (FLOOR_Y, 0.62, 0.92, 1.22)         # the three arcade storeys; the attic runs from the last to the cornice
ENT = 0.04                                   # entablature height at the top of each storey
INNER = 3.96                                 # the corridor's back wall behind the arcades
SLAB = 0.08                                  # depth of the arcade wall
GALLERY = 3.84, 3.94, 1.4                    # the gallery over the top tier: front, back, ceiling

MARBLE = C((0.95, 0.93, 0.88), 0.0, 0.35)
SHADE = C((0.82, 0.79, 0.73), 0.0, 0.25)
SEAT = C((0.88, 0.84, 0.76), 0.0, 0.2)
DEEP = C((0.42, 0.38, 0.34), 0.0, 0.15)
TERRACOTTA = C((0.72, 0.36, 0.22), 0.0, 0.3)
SAND = C((0.92, 0.82, 0.60), 0.0, 0.05)
PODIUM = P("stone", (0.86, 0.83, 0.77))
STATUE = GOLD


# ---- geometry helpers ----

def _at(r, y, deg):
    """The point at radius r, height y, deg round from the front (the frame b.push(yaw=deg) puts at (0, y, -r))."""
    a = math.radians(deg)
    return Vector((-r * math.sin(a), y, -r * math.cos(a)))


def sweep(b, profile, mats, segs=BAYS, a0=HALF):
    """
    Revolves a cross-section [(r, y), ...] all the way round, welded into one ring. Walk the profile with the solid on
    the right (up the inside, over the top, down the outside); mats has one material per edge (None leaves it open).
    """
    bm, rot3 = b.bm, b.offset.to_3x3()
    rows = [[bm.verts.new(b.offset @ _at(r, y, a0 + k * 360 / segs)) for r, y in profile] for k in range(segs)]
    for k in range(segs):
        A, B = rows[k], rows[(k + 1) % segs]
        mid = math.radians(a0 + (k + 0.5) * 360 / segs)
        out = Vector((-math.sin(mid), 0, -math.cos(mid)))
        for j in range(len(profile) - 1):
            if mats[j] is None:
                continue
            (r0, y0), (r1, y1) = profile[j], profile[j + 1]
            f = bm.faces.new((A[j], B[j], B[j + 1], A[j + 1]))
            f.normal_update()
            if f.normal.dot(rot3 @ (out * -(y1 - y0) + Vector((0, r1 - r0, 0)))) < 0:
                f.normal_flip()
            b._assign({f}, mats[j])
    bmesh_loose = [v for row in rows for v in row if not v.link_faces]
    for v in bmesh_loose:
        bm.verts.remove(v)


def face(b, pts, mat, want):
    """One flat polygon from local points, turned to face the local direction want."""
    f = b.bm.faces.new([b.bm.verts.new(b.offset @ Vector(p)) for p in pts])
    f.normal_update()
    if f.normal.dot(b.offset.to_3x3() @ Vector(want)) < 0:
        f.normal_flip()
    b._assign({f}, mat)
    return f


def arch_bay(b, y0, y1, crown, mat, R=WALL_R, depth=SLAB, band=MARBLE, pieces=8):
    """
    One bay of an arcade wall (in the bay's own frame, its middle on -Z) from y0 to y1: piers to either side of a
    round-headed opening up to crown, the soffit and jambs inside it, and a raised archivolt round its head. The
    wall's front is the chord between this bay's two piers, its back is the same chord at R - depth.
    """
    hw, zf = R * math.sin(math.radians(HALF)), -R * math.cos(math.radians(HALF))
    s = (R - depth) / R
    a = hw - 0.045
    spring = crown - a
    front = lambda x, y: (x, y, zf)
    back = lambda x, y: (x * s, y, zf * s)
    phis = [math.pi * j / pieces for j in range(pieces + 1)]
    arc = [(a * math.cos(p), spring + a * math.sin(p)) for p in phis]

    def edge(p):  # where a ray from the arch's center leaves the bay: (point, side 0 right / 1 top / 2 left)
        c, sn = math.cos(p), math.sin(p)
        t_side = hw / abs(c) if abs(c) > 1e-9 else 1e9
        t_top = (y1 - spring) / sn if sn > 1e-9 else 1e9
        if t_top < t_side:
            return (t_top * c, y1), 1
        return (t_side * c, spring + t_side * sn), 0 if c > 0 else 2

    rim = [edge(p) for p in phis]
    polys = [[(-hw, y0), (-a, y0), (-a, spring), (-hw, spring)], [(a, y0), (hw, y0), (hw, spring), (a, spring)]]
    for j in range(pieces):
        (q0, e0), (q1, e1) = rim[j], rim[j + 1]
        cell = [arc[j], q0]
        if e0 != e1:
            cell.append((hw, y1) if e0 == 0 else (-hw, y1))
        cell += [q1, arc[j + 1]]
        polys.append(cell)
    for poly in polys:
        face(b, [front(*p) for p in poly], mat, (0, 0, -1))
        face(b, [back(*p) for p in poly], mat, (0, 0, 1))
    # Soffit and jambs, facing into the opening.
    for j in range(pieces):
        (x0, ya), (x1, yb) = arc[j], arc[j + 1]
        pm = (phis[j] + phis[j + 1]) / 2
        face(b, [front(x0, ya), front(x1, yb), back(x1, yb), back(x0, ya)], SHADE, (-math.cos(pm), -math.sin(pm), 0))
    for x in (-a, a):
        face(b, [front(x, y0), front(x, spring), back(x, spring), back(x, y0)], SHADE, (-x, 0, 0))
    # Archivolt: a band proud of the wall round the arch's head.
    w, p = 0.022, 0.008
    inner = [(a * math.cos(q), spring + a * math.sin(q)) for q in phis]
    outer = [((a + w) * math.cos(q), spring + (a + w) * math.sin(q)) for q in phis]
    for j in range(pieces):
        qm = (phis[j] + phis[j + 1]) / 2
        i0, i1, o0, o1 = inner[j], inner[j + 1], outer[j], outer[j + 1]
        face(b, [(*i0, zf - p), (*o0, zf - p), (*o1, zf - p), (*i1, zf - p)], band, (0, 0, -1))
        face(b, [(*o0, zf - p), (*o1, zf - p), (*o1, zf), (*o0, zf)], band, (math.cos(qm), math.sin(qm), 0))
        face(b, [(*i0, zf - p), (*i1, zf - p), (*i1, zf), (*i0, zf)], band, (-math.cos(qm), -math.sin(qm), 0))


def half_column(b, y0, y1, rc, mat, R=WALL_R, segs=6):
    """A half column engaged in the wall at radius R (in the pier's frame), from y0 to y1, no bottom."""
    pts = [(rc * math.cos(math.pi * k / segs), -R - rc * math.sin(math.pi * k / segs)) for k in range(segs + 1)]
    pts += [(-rc, -R + 0.02), (rc, -R + 0.02)]
    b.prism(pts, y0, y1, mat)


def capital(b, order, y, rc, R=WALL_R):
    """The capital of a half column whose shaft ends at y: Tuscan (0), Ionic (1) or Corinthian (2)."""
    z = -R
    if order == 0:
        b.box((0, y + 0.007, z), (rc * 2 + 0.012, 0.014, rc * 2 + 0.012), SHADE)
        b.box((0, y + 0.02, z), (rc * 2 + 0.026, 0.012, rc * 2 + 0.026), MARBLE)
    elif order == 1:
        b.box((0, y + 0.012, z), (rc * 2 + 0.03, 0.01, rc * 2 + 0.012), MARBLE)
        for x in (-1, 1):
            b.cyl((x * (rc + 0.006), y + 0.007, z - rc * 0.4), 0.02, rc * 1.6, SHADE, segs=6, r=rot(90, 0, 0),
                  smooth=False)
        b.box((0, y + 0.022, z), (rc * 2 + 0.022, 0.01, rc * 2 + 0.02), SHADE)
    else:
        b.cyl((0, y, z), rc * 2, 0.026, SHADE, segs=6, dia_top=rc * 2 + 0.03, smooth=False)
        b.box((0, y + 0.032, z), (rc * 2 + 0.034, 0.012, rc * 2 + 0.034), MARBLE)


def entablature(b, t, top=SHADE, R=WALL_R):
    """The beam ring at the top of a storey (t), from the corridor's back wall to just proud of the arcade."""
    sweep(b, [(INNER, t - ENT), (INNER, t), (R + 0.016, t), (R + 0.016, t - 0.01), (R + 0.006, t - 0.016),
              (R + 0.006, t - 0.028), (R + 0.011, t - 0.028), (R + 0.011, t - ENT), (INNER, t - ENT)],
          [None, top, MARBLE, MARBLE, MARBLE, MARBLE, MARBLE, DEEP])


def statue(b, x, y, z, scale=1.0):
    """A gold figure on a little plinth in a draped robe, one arm raised with a wreath."""
    s = scale
    b.box((x, y + 0.03 * s, z), (0.09 * s, 0.06 * s, 0.09 * s), SHADE)
    b.cyl((x, y + 0.06 * s, z), 0.065 * s, 0.09 * s, STATUE, segs=8, dia_top=0.05 * s, smooth=False)
    b.cyl((x, y + 0.15 * s, z), 0.05 * s, 0.05 * s, STATUE, segs=8, dia_top=0.036 * s)
    b.ball((x, y + 0.22 * s, z), (0.04 * s, 0.045 * s, 0.04 * s), STATUE, segs=8, rings=6)
    b.box((x + 0.03 * s, y + 0.235 * s, z), (0.014 * s, 0.1 * s, 0.014 * s), STATUE, r=rot(0, 0, -25))
    b.torus((x + 0.05 * s, y + 0.283 * s, z), 0.02 * s, 0.005 * s, STATUE, segs=10, tube_segs=4)  # held in the raised hand
    b.box((x - 0.024 * s, y + 0.16 * s, z), (0.012 * s, 0.07 * s, 0.012 * s), STATUE, r=rot(0, 0, 15))


def figure(b, y, z, mat=MARBLE):
    """A small marble statue standing in an arch."""
    b.box((0, y + 0.01, z), (0.05, 0.02, 0.04), SHADE)
    b.cyl((0, y + 0.02, z), 0.044, 0.1, mat, segs=6, dia_top=0.03, smooth=False)
    b.ball((0, y + 0.135, z), (0.028, 0.032, 0.028), mat, segs=6, rings=4)


def cavea_profile(far=False):
    """The kerb, water channel, podium wall and three tiers of benches up into the top gallery (r, y, material)."""
    pts = [(2.49, 0.26, MARBLE), (2.49, 0.34, MARBLE), (2.51, 0.355, MARBLE), (2.58, 0.355, MARBLE),
           (2.6, 0.335, MARBLE), (2.6, 0.31, SHADE)]
    y = 0.31
    for t in range(3):
        rf, T = 2.64 + 0.4 * t, 0.52 + 0.24 * t
        if far:
            pts += [(rf, y, SHADE), (rf, T, SEAT)]
            y = T
            continue
        pts += [(rf, y, SHADE), (rf, T - 0.065, MARBLE), (rf - 0.02, T - 0.065, MARBLE), (rf - 0.02, T - 0.035, MARBLE),
                (rf + 0.03, T - 0.035, SEAT), (rf + 0.13, T - 0.035, SHADE), (rf + 0.13, T, SEAT),
                (rf + 0.29, T, SHADE), (rf + 0.29, T + 0.035, SEAT)]
        y = T + 0.035
    front, back, ceil = GALLERY
    pts += [(front, y, SHADE), (back, y, DEEP), (back, ceil, SHADE), (front, ceil, MARBLE), (front, 1.47, MARBLE),
            (3.8, 1.47, MARBLE), (3.8, TOP, MARBLE), (3.87, TOP, MARBLE), (3.87, WALK, SHADE), (4.25, WALK, SHADE),
            (4.25, TOP, MARBLE), (4.3, TOP, MARBLE), (4.34, TOP - 0.02, MARBLE),
            (4.34, TOP - 0.04, MARBLE), (4.27, TOP - 0.04, MARBLE), (4.27, TOP - 0.06, MARBLE),
            (4.23, TOP - 0.06, TERRACOTTA), (4.23, WALL_TOP - 0.03, MARBLE), (WALL_R, WALL_TOP - 0.03, MARBLE)]
    if far:
        pts += [(WALL_R, FLOOR_Y, None)]
    else:
        pts += [(WALL_R, LEVELS[3], None), (INNER, LEVELS[3], DEEP), (INNER, FLOOR_Y, None)]
    return [(r, yy) for r, yy, _ in pts], [m for _, _, m in pts[:-1]]


PODIUM_PROFILE = [(2.6, FLOOR_Y), (4.4, FLOOR_Y), (4.4, 0.2), (4.6, 0.2), (4.6, 0.1), (4.8, 0.1), (4.8, 0.0)]


# ---- the detailed model ----

def detailed():
    b = Builder()
    # ---- podium and floor ----
    b.chunk("Podium")
    sweep(b, PODIUM_PROFILE, [PODIUM] * 6)
    b.chunk("Floor")
    b.cyl((0, 0, 0), FLOOR_R * 2, FLOOR_Y + 0.002, SAND, segs=64, smooth=False)
    # Trapdoors to the cells under the sand, in the ring the lawn leaves bare (clear of the pedestals and dice).
    for deg in (0, 120, 180, 240):
        prev = b.push((0, 0, 0), deg)
        b.box((0, FLOOR_Y + 0.003, -2.1), (0.2, 0.004, 0.13), WOOD)
        b.box((0, FLOOR_Y + 0.0045, -2.1), (0.012, 0.004, 0.135), DEEP)
        b.pop(prev)

    # ---- the cavea: kerb, channel, podium wall, benches, the top gallery and the shell of the outer wall ----
    b.chunk("Seats")
    profile, mats = cavea_profile()
    sweep(b, profile, mats)
    # Gates in the podium wall on the four axes, and vomitoria in the walls between the tiers.
    chord = math.cos(math.radians(HALF))
    for deg in range(0, 360, 90):
        prev = b.push((0, 0, 0), deg)
        b.box((0, 0.39, -(2.64 * chord - 0.002)), (0.16, 0.14, 0.006), DEEP)
        b.box((0, 0.465, -(2.64 * chord - 0.004)), (0.2, 0.014, 0.01), MARBLE)
        b.pop(prev)
    for deg in range(0, 360, 45):
        prev = b.push((0, 0, 0), deg)
        for t in (1, 2):
            rf, low = 2.64 + 0.4 * t, 0.52 + 0.24 * (t - 1) + 0.035
            b.box((0, low + 0.05, -(rf * chord - 0.002)), (0.08, 0.1, 0.006), DEEP)
        b.pop(prev)
    # Eight stairways from the podium wall up to the gallery.
    benches = [0.52 + 0.24 * t + d for t in range(3) for d in (-0.035, 0, 0.035)] + [0.485 - 0.03]
    for s in range(8):
        prev = b.push((0, 0, 0), s * 45 + 22.5)
        n, r0, r1, y0, y1 = 12, 2.62, GALLERY[0], 0.31, 0.52 + 0.48 + 0.035
        for k in range(n):
            top = y0 + (y1 - y0) * (k + 1) / n
            if min(abs(top - h) for h in benches) < 0.006:
                top += 0.007
            ra, rb = r0 + (r1 - r0) * k / n, r0 + (r1 - r0) * (k + 1) / n
            b.box((0, (0.27 + top) / 2, -(ra + rb) / 2), (0.18, top - 0.27, rb - ra), MARBLE if k % 2 else SHADE)
        b.pop(prev)
    # The gallery's colonnade.
    for i in range(BAYS):
        prev = b.push((0, 0, 0), i * 360 / BAYS + HALF)
        b.cyl((0, GALLERY[2] - 0.365, -3.87), 0.034, 0.345, MARBLE, segs=6, cap=False, smooth=False)
        b.box((0, GALLERY[2] - 0.01, -3.87), (0.05, 0.02, 0.05), SHADE)
        b.pop(prev)

    # ---- outside: three storeys of arcades on half columns, Tuscan, Ionic and Corinthian ----
    b.chunk("Arcade")
    for k in range(3):
        y0, t = LEVELS[k], LEVELS[k + 1]
        y1 = t - ENT
        rc = 0.032 - 0.002 * k
        entablature(b, t, top=None if k == 2 else SHADE)
        for i in range(BAYS):
            prev = b.push((0, 0, 0), i * 360 / BAYS)
            arch_bay(b, y0, y1, y1 - 0.02, MARBLE)
            if k and not (i % (BAYS // 4) == 0):
                figure(b, y0, -(WALL_R - SLAB / 2))
            b.pop(prev)
            prev = b.push((0, 0, 0), i * 360 / BAYS + HALF)
            b.box((0, y0 + 0.012, -WALL_R), (rc * 2 + 0.02, 0.024, rc * 2 + 0.02), SHADE)
            cap_h = (0.034, 0.03, 0.04)[k]
            half_column(b, y0 + 0.024, y1 - cap_h, rc, MARBLE)
            capital(b, k, y1 - cap_h, rc)
            b.pop(prev)
    # The corridor floors behind the arches.
    sweep(b, [(INNER, FLOOR_Y + 0.004), (WALL_R - SLAB, FLOOR_Y + 0.004)], [SHADE])

    # ---- the attic: pilasters, windows and gilded shields in turn, corbels for the awning masts ----
    b.chunk("Attic")
    a_lo, a_hi = LEVELS[3], WALL_TOP - 0.03
    for i in range(BAYS):
        prev = b.push((0, 0, 0), i * 360 / BAYS + HALF)
        b.box((0, (a_lo + a_hi) / 2 - 0.01, -WALL_R - 0.006), (0.05, a_hi - a_lo - 0.02, 0.012), SHADE)
        b.box((0, a_hi - 0.014, -WALL_R - 0.009), (0.062, 0.022, 0.018), MARBLE)
        b.pop(prev)
        prev = b.push((0, 0, 0), i * 360 / BAYS)
        zf = -WALL_R * math.cos(math.radians(HALF))
        if i % 2 == 0:
            b.box((0, a_lo + 0.12, zf - 0.002), (0.09, 0.08, 0.008), DEEP)
            b.box((0, a_lo + 0.075, zf - 0.006), (0.11, 0.012, 0.014), MARBLE)
        else:
            b.cyl((0, a_lo + 0.12, zf), 0.075, 0.012, GOLD, segs=10, r=rot(-90, 0, 0), smooth=False)
        for x in (-0.07, 0.07):
            b.box((x, a_hi - 0.035, zf - 0.012), (0.026, 0.03, 0.024), SHADE)
        b.pop(prev)

    # ---- the entrance on the south: a temple front on broad steps ----
    b.chunk("Entrance")
    z = -WALL_R - 0.28
    b.box((0, (FLOOR_Y + 0.02) / 2, -4.45), (1.36, FLOOR_Y + 0.02, 0.42), MARBLE)
    for k in range(6):
        top = FLOOR_Y + 0.02 - (k + 1) * 0.0533
        b.box((0, top / 2, -4.66 - 0.09 * (k + 0.5)), (1.36 + 0.06 * (k + 1), top, 0.09), MARBLE if k % 2 else SHADE)
    base = FLOOR_Y + 0.02
    for k in range(4):
        x = -0.48 + k * 0.32
        b.box((x, base + 0.015, z), (0.18, 0.03, 0.18), SHADE)
        b.cyl((x, base + 0.03, z), 0.16, 0.025, MARBLE, segs=16)
        b.cyl((x, base + 0.055, z), 0.13, 0.86, MARBLE, segs=16, dia_top=0.115)
        for f in range(8):
            a = f * math.pi / 4
            b.box((x + math.cos(a) * 0.06, base + 0.48, z + math.sin(a) * 0.06), (0.012, 0.8, 0.012), SHADE)
        b.cyl((x, base + 0.915, z), 0.115, 0.06, SHADE, segs=12, dia_top=0.17, smooth=False)
        b.box((x, base + 0.985, z), (0.19, 0.02, 0.19), MARBLE)
    # Entablature: architrave, terracotta frieze, cornice; the pediment over it with a gold wreath.
    ey = base + 0.995
    b.box((0, ey + 0.025, z + 0.02), (1.2, 0.05, 0.3), MARBLE)
    b.box((0, ey + 0.075, z + 0.02), (1.2, 0.05, 0.28), TERRACOTTA)
    b.box((0, ey + 0.115, z + 0.02), (1.3, 0.03, 0.36), MARBLE, bevel=0.008)
    _extrude(b, [(-0.66, ey + 0.13), (0.66, ey + 0.13), (0, ey + 0.43)], 0.36, MARBLE, x=0, z=z + 0.02, along_z=True)
    for k in range(2):  # the raking cornices along the gable's sides
        side = -1 if k else 1
        b.box((side * 0.33, ey + 0.13 + 0.15, z + 0.02), (0.74, 0.025, 0.38), MARBLE, r=rot(0, 0, -side * 24.4))
    b.torus((0, ey + 0.23, z - 0.165), 0.07, 0.012, GOLD, segs=16, tube_segs=6, r=rot(90, 0, 0))
    # Smaller gates on the other three axes: two half columns and a pediment framing the ground arch.
    for deg in (90, 180, 270):
        prev = b.push((0, 0, 0), deg)
        zf = -WALL_R * math.cos(math.radians(HALF))
        for x in (-0.22, 0.22):
            b.box((x, FLOOR_Y + 0.015, zf - 0.03), (0.08, 0.03, 0.08), SHADE)
            b.cyl((x, FLOOR_Y + 0.03, zf - 0.03), 0.06, 0.27, MARBLE, segs=10)
            b.box((x, FLOOR_Y + 0.31, zf - 0.03), (0.08, 0.02, 0.08), SHADE)
        b.box((0, LEVELS[1] - 0.005, zf - 0.03), (0.56, 0.03, 0.1), MARBLE)
        _extrude(b, [(-0.29, LEVELS[1] + 0.01), (0.29, LEVELS[1] + 0.01), (0, LEVELS[1] + 0.1)], 0.1, MARBLE, x=0, z=zf - 0.03, along_z=True)
        b.pop(prev)

    # ---- statues along the top and on the pediment ----
    b.chunk("Statues")
    statue(b, 0, ey + 0.43, z + 0.02, 1.3)
    for x in (-0.6, 0.6):
        statue(b, x, ey + 0.13, z + 0.02, 0.9)
    for i in range(10):
        prev = b.push((0, 0, 0), i * 36 + 18)
        statue(b, 0, WALK, -WALL_R + 0.05, 0.9)
        b.pop(prev)
    return b


# ---- the skyline stand-in ----

def far():
    """Podium, cavea and wall swept at 24 sides, arch shadows for every bay, the bands, the entrance."""
    b = Builder()
    segs, a0 = 24, 7.5
    sweep(b, PODIUM_PROFILE, [PODIUM] * 6, segs, a0)
    b.cyl((0, 0, 0), FLOOR_R * 2, FLOOR_Y + 0.002, SAND, segs=24, smooth=False)
    profile, mats = cavea_profile(far=True)
    sweep(b, profile, mats, segs, a0)
    for t in LEVELS[1:]:
        sweep(b, [(WALL_R - 0.01, t), (WALL_R + 0.014, t), (WALL_R + 0.014, t - ENT), (WALL_R - 0.01, t - ENT)],
              [MARBLE] * 3, segs, a0)
    zf = -WALL_R * math.cos(math.radians(a0)) - 0.004
    for i in range(segs):
        prev = b.push((0, 0, 0), i * 360 / segs)
        for k in range(3):
            y0, y1 = LEVELS[k], LEVELS[k + 1] - ENT
            for bay in (-1, 0, 1):
                xc = math.tan(math.radians(bay * 2 * HALF)) * -zf
                a = 0.135
                spring = y1 - 0.02 - a
                pts = [(xc - a, y0), (xc + a, y0)] + [(xc + a * math.cos(q), spring + a * math.sin(q))
                                                    for q in (0, math.pi / 4, math.pi / 2, 3 * math.pi / 4, math.pi)]
                face(b, [(x, y, zf) for x, y in pts], DEEP, (0, 0, -1))
        for bay in (-1, 0, 1):  # attic windows in the even bays, as on the detailed model (no shields: too small)
            if (3 * i + bay) % 2:
                continue
            xc = math.tan(math.radians(bay * 2 * HALF)) * -zf
            face(b, [(xc - 0.045, LEVELS[3] + 0.08, zf), (xc + 0.045, LEVELS[3] + 0.08, zf),
                     (xc + 0.045, LEVELS[3] + 0.16, zf), (xc - 0.045, LEVELS[3] + 0.16, zf)], DEEP, (0, 0, -1))
        b.pop(prev)
    z = -WALL_R - 0.28
    b.box((0, (FLOOR_Y + 0.02) / 2, -4.45), (1.36, FLOOR_Y + 0.02, 0.42), MARBLE)
    b.box((0, 0.08, -4.93), (1.6, 0.16, 0.54), SHADE)
    for k in range(4):
        b.cyl((-0.48 + k * 0.32, FLOOR_Y + 0.02, z), 0.13, 0.98, MARBLE, segs=6, cap=False, smooth=False)
    ey = FLOOR_Y + 0.02 + 0.995
    b.box((0, ey + 0.065, z + 0.02), (1.3, 0.13, 0.34), MARBLE)
    _extrude(b, [(-0.66, ey + 0.13), (0.66, ey + 0.13), (0, ey + 0.43)], 0.36, MARBLE, x=0, z=z + 0.02, along_z=True)
    return b


def build():
    return {"Colosseum": detailed(), "ColosseumFar": far()}

"""
The jail on the In Jail corner (CityView.Jail.cs), in Unity coordinates with y up.

- JailCell: the barred cell that drops over the In Jail square, centered on its origin, floor at y = 0. Keeps the
  C# footprint (1.36 square) and height (0.95): thick corner posts, bar walls, crossbars, a riveted top, a gate with a
  big padlock on the -Z wall and a JAIL plate on the +Z top beam. The inside stays clear for the pieces and inmates.
- GuardTower / GuardTowerSmall: stone tower with origin at its foot. A gallery with a railing and a ring track the
  searchlight rides on (the searchlight is C#'s, pivoting at y = CABIN_Y + 0.12 at REACH from the axis), an octagonal
  glazed cabin, a hipped roof, a ladder, and the roof's light bar. The flashing domes are separate chunks
  (SirenRed, SirenBlue) so C# can switch their renderers.
- SearchlightYoke: the U-yoke under a lamp (origin at the trunnion axis, upright).
- SearchlightHead: the lamp barrel along +Z with its trunnion axis at the origin; the lens (chunk Lens) faces +Z
  with its front at z = 0.09, where the C# beam starts.
- Fence: a chain-link fence FENCE_LEN long from the origin along +Z, razor wire on top (symmetric across X).
"""
import math
from mathutils import Vector
from city_core import Builder, rot
from city_parts import *

STEEL_DARK = C((0.24, 0.25, 0.28), 0.75, 0.55)
WIRE = C((0.62, 0.64, 0.66), 0.8, 0.5)
CONCRETE = C((0.62, 0.60, 0.56), 0.0, 0.2)
STONE = P("stone", (0.82, 0.80, 0.76))
ROOF = R("seam", (0.42, 0.26, 0.2))
GLASS_T = C((0.55, 0.66, 0.78), 0.1, 0.7)
ORANGE = C((0.95, 0.65, 0.12), 0.2, 0.5)
BRASS = C((0.86, 0.68, 0.24), 0.8, 0.6)
LENS = E((1.0, 0.97, 0.86))
SIREN_RED = E((1.0, 0.15, 0.1))
SIREN_BLUE = E((0.2, 0.4, 1.0))

CELL_HALF, CELL_H = 0.68, 0.95
FENCE_LEN = 7.11 - (7.0 - (609 - 18) / 4800 * 14)  # the C# fences' length (PromenadeFrom + 0.05 - end)
FENCE_H = 0.32


def rod(b, p0, p1, thick, mat, round_=False, segs=6):
    """A bar from p0 to p1: square (box) or round (cylinder)."""
    p0, p1 = Vector(p0), Vector(p1)
    d = p1 - p0
    r = Vector((0, 1, 0)).rotation_difference(d.normalized()).to_matrix().to_4x4()
    if round_:
        return b.cyl(tuple(p0), thick, d.length, mat, segs=segs, r=r)
    return b.box(tuple((p0 + p1) / 2), (thick, d.length, thick), mat, r=r)


def octagon(radius, rot_deg=22.5):
    return [(math.cos(math.radians(rot_deg + 45 * i)) * radius, math.sin(math.radians(rot_deg + 45 * i)) * radius)
            for i in range(8)]


# ---- the cell ----

def letters(b, x, y, z, s, face):
    """Block letters J A I L, s tall, on the plate face at z (face = +1 or -1, reading from that side)."""
    t, d = s * 0.22, 0.006
    zz = z + face * d / 2
    glyphs = []
    # Each glyph: boxes (cx, cy, w, h) in a unit 0.6 x 1 cell, drawn left to right as read.
    J = [(0.48, 0.55, 0.22, 0.9), (0.3, 0.11, 0.6, 0.22), (0.11, 0.25, 0.22, 0.3)]
    A = [(0.11, 0.5, 0.22, 1.0), (0.49, 0.5, 0.22, 1.0), (0.3, 0.89, 0.6, 0.22), (0.3, 0.5, 0.6, 0.18)]
    I = [(0.15, 0.5, 0.22, 1.0)]
    L = [(0.11, 0.5, 0.22, 1.0), (0.3, 0.11, 0.6, 0.22)]
    widths = [0.6, 0.6, 0.3, 0.6]
    total = (sum(widths) + 0.25 * 3) * s
    cursor = -total / 2
    for g, w in zip((J, A, I, L), widths):
        for cx, cy, bw, bh in g:
            px = cursor + cx * s
            b.box((x + (px if face < 0 else -px), y + (cy - 0.5) * s, zz), (bw * s, bh * s, d), BLACK)
        cursor += (w + 0.25) * s


def jail_cell():
    b = Builder()
    h, half = CELL_H, CELL_HALF
    # Corner posts with feet and caps.
    for sx in (-1, 1):
        for sz in (-1, 1):
            x, z = sx * half, sz * half
            b.box((x, h / 2, z), (0.07, h, 0.07), STEEL_DARK, bevel=0.006)
            b.box((x, 0.025, z), (0.1, 0.05, 0.1), STEEL_DARK, bevel=0.006)
            b.box((x, h + 0.035, z), (0.09, 0.03, 0.09), STEEL_DARK)
            b.ball((x, h + 0.05, z), (0.07, 0.07, 0.07), STEEL_DARK, segs=10, rings=6, half=True)
    # Bottom rails, a crossbar strap a third and two thirds up, and a heavy top beam on each side.
    for s in (-1, 1):
        for along_x in (True, False):
            def side_box(y, hh, th):
                if along_x:
                    b.box((0, y, s * half), (half * 2, hh, th), STEEL_DARK)
                else:
                    b.box((s * half, y, 0), (th, hh, half * 2), STEEL_DARK)
            side_box(0.025, 0.05, 0.04)
            side_box(h * 0.36, 0.03, 0.036)
            side_box(h * 0.7, 0.03, 0.036)
            side_box(h - 0.02, 0.06, 0.06)
    # Round bars down every side.
    t = -half + 0.12
    while t < half - 0.05:
        for s in (-1, 1):
            b.cyl((t, 0.05, s * half), 0.022, h - 0.1, STEEL_DARK, segs=6)
            b.cyl((s * half, 0.05, t), 0.022, h - 0.1, STEEL_DARK, segs=6)
        t += 0.12
    # The riveted top: a flat plate frame round the rim and a grid of straps, rivets at every crossing.
    ty = h + 0.01
    for s in (-1, 1):
        b.box((0, ty, s * (half - 0.03)), (half * 2, 0.012, 0.1), STEEL_DARK)
        b.box((s * (half - 0.03), ty, 0), (0.1, 0.012, half * 2), STEEL_DARK)
    grid = [-half + 0.272 * i for i in range(1, 5)]
    for g in grid:
        b.box((g, ty, 0), (0.035, 0.01, half * 2), STEEL_DARK)
        b.box((0, ty, g), (half * 2, 0.01, 0.035), STEEL_DARK)
    rivets = [(a, c) for a in grid for c in grid]
    k = -half + 0.12
    while k < half - 0.05:
        for s in (-1, 1):
            rivets += [(k, s * (half - 0.03)), (s * (half - 0.03), k)]
        k += 0.12
    for x, z in rivets:
        b.ball((x, ty + 0.006, z), (0.022, 0.016, 0.022), METAL, segs=6, rings=4, half=True)
    # The gate on the -Z wall: a heavy frame of its own bars hung on hinges, with a big padlock on a hasp.
    gz = -half - 0.03
    x0, x1, y0, y1 = -0.34, 0.1, 0.06, 0.78
    for y in (y0, (y0 + y1) / 2, y1):
        b.box(((x0 + x1) / 2, y, gz), (x1 - x0, 0.035, 0.022), STEEL_DARK, bevel=0.004)
    for x in (x0, x1):
        b.box((x, (y0 + y1) / 2, gz), (0.035, y1 - y0 + 0.035, 0.022), STEEL_DARK, bevel=0.004)
    gx = x0 + 0.06
    while gx < x1 - 0.03:
        b.cyl((gx, y0, gz), 0.016, y1 - y0, STEEL_DARK, segs=6)
        gx += 0.065
    for y in (y0 + 0.08, y1 - 0.08):
        b.cyl((x0 - 0.02, y - 0.04, gz), 0.03, 0.08, STEEL_DARK, segs=8)
    # Hasp and padlock on the latch side, facing out.
    b.box((x1 + 0.04, 0.45, gz - 0.005), (0.1, 0.04, 0.012), STEEL_DARK)
    pz = gz - 0.04
    b.torus((x1 + 0.06, 0.47, pz), 0.032, 0.014, METAL, segs=12, tube_segs=6, r=rot(90, 0, 0))
    b.box((x1 + 0.06, 0.41, pz), (0.11, 0.09, 0.04), BRASS, bevel=0.008)
    b.cyl((x1 + 0.06, 0.405, pz - 0.02), 0.02, 0.004, BLACK, segs=8, r=rot(-90, 0, 0))
    b.box((x1 + 0.06, 0.39, pz - 0.021), (0.007, 0.022, 0.004), BLACK)
    # The JAIL plate on the +Z top beam, lettered on both faces.
    px, py, pz = half * 0.25, h + 0.1, half
    b.box((px, py, pz), (0.54, 0.16, 0.024), BLACK, bevel=0.004)
    b.box((px, py, pz), (0.5, 0.13, 0.03), ORANGE, bevel=0.004)
    for sx in (-0.18, 0.18):
        b.box((px + sx, h + 0.02, pz), (0.03, 0.04, 0.02), STEEL_DARK)
    for face in (-1, 1):
        letters(b, px, py, pz + face * 0.015, 0.085, face)
    return b


# ---- the guard towers ----

def guard_tower(height, width):
    b = Builder()
    h, w = height, width
    cabin_y = h * 0.8 + 0.02
    reach = (w + 0.14) / 2 + 0.02      # where C# puts the searchlight
    gallery = reach + 0.09
    cabin_r = reach - 0.065
    # Footing, a slightly tapering stone shaft with quoin bands, the band under the gallery.
    b.box((0, 0.04, 0), (w + 0.08, 0.08, w + 0.08), CONCRETE, bevel=0.01)
    lo, hi = w / 2, w / 2 - 0.02
    b.loft([(-lo, -lo), (lo, -lo), (lo, lo), (-lo, lo)], [(-hi, -hi), (hi, -hi), (hi, hi), (-hi, hi)], 0.08, h * 0.8,
           STONE)
    y = 0.3
    while y < h * 0.75:
        f = 1 - y / (h * 0.8)
        hw = hi + (lo - hi) * f + 0.006
        b.box((0, y, 0), (hw * 2, 0.025, hw * 2), CONCRETE)
        y += 0.3
    b.box((0, h * 0.8, 0), (w + 0.06, 0.04, w + 0.06), CONCRETE, bevel=0.006)
    # Slit windows on the -Z face, deep-set.
    y = 0.25
    while y < h * 0.7:
        f = 1 - y / (h * 0.8)
        b.box((0, y, -(hi + (lo - hi) * f) - 0.001), (0.035, 0.11, 0.01), BLACK)
        b.box((0, y - 0.06, -(hi + (lo - hi) * f) - 0.006), (0.06, 0.012, 0.014), CONCRETE)
        y += 0.28
    # Corbels carrying the gallery.
    for i in range(8):
        a = math.radians(45 * i)
        cx, cz = math.cos(a) * (w / 2 + 0.02), math.sin(a) * (w / 2 + 0.02)
        b.box((cx * 1.15, cabin_y - 0.035, cz * 1.15), (0.06, 0.05, 0.06), CONCRETE, r=rot(0, -45 * i, 0))
    # Gallery slab, its railing, and the ring track the searchlight rides on.
    b.prism(octagon(gallery), cabin_y, cabin_y + 0.035, CONCRETE)
    b.prism(octagon(gallery + 0.012), cabin_y - 0.012, cabin_y + 0.002, CONCRETE)
    ring = octagon(gallery - 0.018)
    for i in range(8):
        p, q = ring[i], ring[(i + 1) % 8]
        b.cyl((p[0], cabin_y + 0.035, p[1]), 0.012, 0.08, STEEL_DARK, segs=6)
        mid = ((p[0] + q[0]) / 2, (p[1] + q[1]) / 2)
        b.cyl((mid[0], cabin_y + 0.035, mid[1]), 0.008, 0.08, STEEL_DARK, segs=4)
        for yy in (0.045, 0.08):
            rod(b, (p[0], cabin_y + 0.035 + yy, p[1]), (q[0], cabin_y + 0.035 + yy, q[1]), 0.008, STEEL_DARK)
    b.torus((0, cabin_y + 0.058, 0), reach, 0.012, METAL, segs=24, tube_segs=4)
    for i in range(8):
        a = math.radians(45 * i + 22.5)
        b.cyl((math.cos(a) * reach, cabin_y + 0.035, math.sin(a) * reach), 0.012, 0.02, STEEL_DARK, segs=4)
    # The octagonal cabin: a low wall, a band of glass between posts, a lintel.
    cy0 = cabin_y + 0.035
    b.prism(octagon(cabin_r), cy0, cy0 + 0.04, STONE)
    b.prism(octagon(cabin_r - 0.012), cy0 + 0.04, cy0 + 0.165, GLASS_T)
    for x, z in octagon(cabin_r - 0.004):
        b.box((x, cy0 + 0.1025, z), (0.018, 0.125, 0.018), CONCRETE)
    b.prism(octagon(cabin_r + 0.006), cy0 + 0.165, cy0 + 0.2, CONCRETE)
    # Hipped octagonal roof with eaves, a flat cap and the light bar.
    ry = cy0 + 0.2
    roof_r = cabin_r + 0.07
    b.prism(octagon(roof_r), ry, ry + 0.015, ROOF)
    b.loft(octagon(roof_r), octagon(0.06), ry + 0.015, ry + 0.14, ROOF)
    b.cyl((0, ry + 0.14, 0), 0.13, 0.025, STEEL_DARK, segs=12)
    b.box((0, ry + 0.17, 0), (0.15, 0.03, 0.05), DARK, bevel=0.005)
    b.chunk("SirenRed")
    b.ball((-0.05, cabin_y + 0.42, 0), (0.05, 0.05, 0.05), SIREN_RED, segs=10, rings=6)
    b.chunk("SirenBlue")
    b.ball((0.05, cabin_y + 0.42, 0), (0.05, 0.05, 0.05), SIREN_BLUE, segs=10, rings=6)
    b.chunk("Body")
    # A ladder up the -X face to a hatch in the gallery, grab rails poking through.
    lx = -(lo + 0.03)
    top = cabin_y + 0.1
    for z in (-0.045, 0.045):
        b.box((lx, top / 2, z), (0.012, top, 0.012), STEEL_DARK)
    y = 0.08
    while y < cabin_y - 0.02:
        b.box((lx, y, 0), (0.008, 0.008, 0.09), STEEL_DARK)
        y += 0.06
    for y in (0.4, cabin_y - 0.1):
        b.box((lx + 0.02, y, 0), (0.03, 0.01, 0.1), STEEL_DARK)
    b.box((lx - 0.01, cabin_y + 0.036, 0), (0.07, 0.004, 0.11), DARK)
    return b, reach


# ---- the searchlight ----

def searchlight_yoke():
    b = Builder()
    b.cyl((0, -0.058, 0), 0.045, 0.01, STEEL_DARK, segs=10)
    b.cyl((0, -0.05, 0), 0.02, 0.012, STEEL_DARK, segs=8)
    b.box((0, -0.042, 0), (0.11, 0.012, 0.02), STEEL_DARK)
    for s in (-1, 1):
        b.box((s * 0.05, -0.02, 0), (0.012, 0.05, 0.02), STEEL_DARK)
        b.cyl((s * 0.044, 0, 0), 0.022, 0.012, METAL, segs=8, r=rot(0, 0, s * 90))
    return b


def searchlight_head():
    b = Builder()
    b.tube([(-0.035, 0.022, 0), (-0.03, 0.034, 0), (0.07, 0.038, 0), (0.07, 0.044, 0), (0.088, 0.044, 0)],
           STEEL_DARK, segs=14)
    for z in (-0.02, -0.005, 0.01):
        b.cyl((0, 0, z), 0.08, 0.005, STEEL_DARK, segs=14, r=rot(90, 0, 0))
    b.box((0, 0.048, 0.02), (0.012, 0.012, 0.06), STEEL_DARK)
    for z in (-0.005, 0.045):
        b.box((0, 0.042, z), (0.012, 0.014, 0.008), STEEL_DARK)
    b.chunk("Lens")
    b.cyl((0, 0, 0.083), 0.074, 0.007, LENS, segs=14, r=rot(90, 0, 0))
    return b


# ---- the fence ----

def helix(b, z0, z1, y, radius, pitch, tube, mat, steps=8):
    """Razor wire: a coil along Z with a triangular cross-section."""
    bm = b.bm
    n = int((z1 - z0) / pitch * steps)
    rings = []
    for i in range(n + 1):
        a = i / steps * math.tau
        c = Vector((math.cos(a) * radius, y + math.sin(a) * radius, z0 + (z1 - z0) * i / n))
        out = Vector((math.cos(a), math.sin(a), 0))
        side = Vector((0, 0, 1))
        rings.append([bm.verts.new(b.offset @ (c + (out * math.cos(t) + side * math.sin(t)) * tube))
                      for t in (0, math.tau / 3, 2 * math.tau / 3)])
    faces = []
    for i in range(n):
        for j in range(3):
            k = (j + 1) % 3
            faces.append(bm.faces.new((rings[i][j], rings[i + 1][j], rings[i + 1][k], rings[i][k])))  # outward
    bm.normal_update()
    b._assign(set(faces), mat)


def fence():
    b = Builder()
    L, H = FENCE_LEN, FENCE_H
    posts = 7
    for i in range(posts):
        z = L * i / (posts - 1)
        b.cyl((0, 0, z), 0.026, H + 0.02, STEEL_DARK, segs=8)
        b.cyl((0, 0, z), 0.04, 0.03, CONCRETE, segs=8)
        b.ball((0, H + 0.02, z), (0.03, 0.02, 0.03), STEEL_DARK, segs=8, rings=4, half=True)
        for s in (-1, 1):  # Y-arms for the barbed strands
            rod(b, (0, H, z), (s * 0.06, H + 0.07, z), 0.01, STEEL_DARK)
    for y in (0.025, H * 0.5, H):
        b.box((0, y, L / 2), (0.012, 0.012, L), STEEL_DARK)
    for s in (-1, 1):
        for f in (0.5, 1.0):
            b.box((s * 0.06 * f, H + 0.07 * f, L / 2), (0.004, 0.004, L), WIRE)
    # Chain link: two sets of 45-degree wires forming diamonds, clipped to the panel.
    step, y0, y1 = 0.05, 0.03, H - 0.005
    rise = y1 - y0
    k = -rise
    while k < L:
        for lean in (1, -1):
            za, zb = (k, k + rise) if lean > 0 else (k + rise, k)
            # Clip the segment (za at y0, zb at y1) to 0 <= z <= L.
            pa, pb = Vector((0, y0, za)), Vector((0, y1, zb))
            ta, tb = (0 - za) / (zb - za), (L - za) / (zb - za)
            lo_t, hi_t = max(0.0, min(ta, tb)), min(1.0, max(ta, tb))
            if hi_t - lo_t > 0.02:
                rod(b, pa.lerp(pb, lo_t), pa.lerp(pb, hi_t), 0.003, WIRE)
        k += step
    helix(b, 0.01, L - 0.01, H + 0.05, 0.035, 0.045, 0.004, WIRE)
    return b


def build():
    tower, _ = guard_tower(1.7, 0.42)
    small, _ = guard_tower(1.1, 0.3)
    return {"JailCell": jail_cell(), "GuardTower": tower, "GuardTowerSmall": small,
            "SearchlightYoke": searchlight_yoke(), "SearchlightHead": searchlight_head(), "Fence": fence()}

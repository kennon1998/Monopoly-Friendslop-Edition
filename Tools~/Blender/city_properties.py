"""
The themed building for each color property, at every development level (0-4 houses, 5 = hotel).

Sizes match PropertyModels / CityView: a lot is W wide (0.6 units, 0.39 on the corner lots) and D = 0.8 W deep,
and the building's height H is 0.32 + 0.24 per house, or 1.7 for a hotel. The front faces -Z (the tile).
The FOR SALE sign stands at the front left (x = -0.4 W, z = -0.52 W), so fronts keep that corner clear.
"""
import math
from city_core import Builder, rot
from city_parts import *

TILE = 1.159861
CORNERS = {1, 9, 11, 19, 21, 29, 31, 39}
PROPERTIES = [1, 3, 6, 8, 9, 11, 13, 14, 16, 18, 19, 21, 23, 24, 26, 27, 29, 31, 32, 34, 37, 39]


def size(index, level):
    W = TILE * (0.34 if index in CORNERS else 0.52)
    houses = max(0, min(4, level))
    H = 1.7 if level == 5 else 0.32 + 0.24 * houses
    return W, W * 0.8, H


def walls(b, x, z, w, d, h, wall, y=0.0):
    """Four walls of a block standing on (x, y, z), open top and bottom."""
    b.box((x, y + h / 2, z), (w, h, d), wall, top=GRAVEL, open_bottom=True)


# ---- helpers for the brown, light blue, pink and orange sets (prefixed _p1_) ----

def _p1_lvl(H):
    """The development level (0-4 houses, 5 hotel) a height from size() stands for."""
    return 5 if H > 1.5 else max(0, min(4, int(round((H - 0.32) / 0.24))))


def _p1_floors(h, y0=0.0):
    """Heights of the window-bay boundaries on a W wall h tall standing on y0 (the skin snaps to whole 0.11 bays),
    which is where a string course can run without covering a window."""
    n = max(1, int(round(h / 0.11)))
    return [y0 + h * k / n for k in range(1, n)]


def _p1_courses(b, x, z, w, d, h, y0=0.0, mat=STONE_TRIM, every=1, out=0.004, t=0.008, skip=0):
    """String courses round a block of walls at every (or every n-th) floor line."""
    for k, y in enumerate(_p1_floors(h, y0)):
        if k >= skip and (k + 1 - skip) % every == 0:
            band(b, x, z, w, d, y, mat, out=out, h=t)


def _p1_parapet(b, cx, cz, w, d, y, h=0.016, t=0.012, mat=WHITE):
    """A low coping wall round the edge of a flat roof (the walls' own top is the gravel)."""
    for sx, sz, lw, ld in ((0, -1, w + 0.004, t), (0, 1, w + 0.004, t), (-1, 0, t, d - t * 2), (1, 0, t, d - t * 2)):
        b.box((cx + sx * (w - t + 0.004) / 2, y + h / 2, cz + sz * (d - t + 0.004) / 2), (lw, h, ld), mat)


def _p1_tank(b, x, y, z, dia=0.07, h=0.07):
    """A cheap wooden water tank on four steel legs with a band and a conical cap."""
    leg = h * 0.5
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((x + sx * dia * 0.3, y + leg / 2, z + sz * dia * 0.3), (0.007, leg, 0.007), STEEL)
    b.cyl((x, y + leg, z), dia, h, P("planks", (0.62, 0.46, 0.32)), segs=10)
    b.cyl((x, y + leg + h * 0.5, z), dia * 1.03, 0.005, STEEL, segs=10, cap=False)
    b.cyl((x, y + leg + h, z), dia * 1.06, h * 0.45, C((0.30, 0.24, 0.20)), segs=10, dia_top=0.004)


def _p1_gable(b, x, z, y, length, span, rise, roof, gable_mat, overhang=0.022, thick=0.014, along_z=False, ridge_cap=True):
    """city_parts.gable, copied with its gable-end fill standing on the wall top at y (the shared one builds it from
    y = 0, leaving the gable ends open)."""
    import city_parts
    from mathutils import Vector
    hs = span / 2
    city_parts._extrude(b, [(-hs, y), (hs, y), (0, y + rise)], length, gable_mat, x, z, along_z)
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


def _p1_shrub(b, x, z, s=0.03, mat=LEAF):
    b.ball((x, s * 0.4, z), (s, s * 0.9, s), mat, segs=8, rings=5)


def _p1_planter(b, x, z, w=0.03, mat=STONE_TRIM):
    b.box((x, 0.012, z), (w, 0.024, w), mat)
    b.ball((x, 0.03, z), (w * 0.9, w * 0.8, w * 0.9), LEAF, segs=8, rings=5)


def _p1_bulbs(b, x0, x1, y, z, n, mat=LAMP, s=0.008):
    """A row of n little bulbs from x0 to x1 (cheap boxes, they read as dots from the board camera)."""
    for k in range(n):
        b.box((x0 + (x1 - x0) * k / max(1, n - 1), y, z), (s, s, s), mat)


# ---- the properties ----

def diner(b, W, D, H):
    """Mediterranean: a chrome-trimmed stucco roadside diner with a ribbon window, neon, a porch canopy and a bulb-lit
    rooftop sign; with houses a streamline motel tower rises behind it, with speed stripes and a neon blade sign."""
    lvl = _p1_lvl(H)
    h = H * 0.85
    w, d = W, D * 0.7
    low = min(h, 0.2)
    cream = (0.96, 0.92, 0.82)
    stucco = P("stucco", cream)
    chrome = C((0.82, 0.84, 0.86), 0.8, 0.7)
    teal = C((0.25, 0.62, 0.62))
    neon = E((0.45, 1.0, 0.92))
    r = 0.05
    pts = []
    for cx, cz, a0 in ((w / 2 - r, -d / 2 + r, -90), (w / 2 - r, d / 2 - r, 0), (-w / 2 + r, d / 2 - r, 90), (-w / 2 + r, -d / 2 + r, 180)):
        for k in range(3):
            a = math.radians(a0 + k * 45)
            pts.append((cx + math.cos(a) * r, cz + math.sin(a) * r))
    pts.reverse()
    b.prism(pts, 0, low, stucco, top=GRAVEL)
    # Chrome skirt, a chrome line under the windows, the red stripe and the long window with chrome mullions.
    skirt = [(x * 1.012, z * 1.015) for x, z in pts]
    b.prism(skirt, 0, 0.045, chrome)
    b.prism(skirt, low * 0.78, low * 0.86, RED)
    gw = w - 0.14
    b.box((0, low * 0.5, -d / 2 - 0.002), (gw, low * 0.32, 0.006), GLASS_LIGHT)
    for k in range(4):
        b.box((-gw / 2 + gw * (k + 0.5) / 4, low * 0.5, -d / 2 - 0.006), (0.004, low * 0.32, 0.004), chrome)
    for sx in (-1, 1):
        b.box((sx * (w / 2 + 0.002), low * 0.5, 0), (0.006, low * 0.32, d - 0.12), GLASS_LIGHT)
    # Neon tube under the red stripe.
    b.box((-w * 0.08, low * 0.71, -d / 2 - 0.005), (w * 0.62, 0.006, 0.006), neon)
    b.chunk("Roof")
    b.prism([(x * 1.05, z * 1.08) for x, z in pts], low, low + 0.016, RED, top=C((0.85, 0.2, 0.16)))
    # Entrance: a chrome vestibule with a glass door under a red porch canopy on two posts, planters either side.
    ex = w * 0.22
    zf = -d / 2
    b.box((ex, 0.065, zf - 0.014), (0.07, 0.13, 0.028), chrome)
    b.box((ex, 0.055, zf - 0.029), (0.044, 0.1, 0.003), GLASS)
    b.box((ex, 0.112, zf - 0.03), (0.05, 0.012, 0.003), neon)
    b.box((ex, 0.14, zf - 0.034), (0.11, 0.012, 0.072), RED)
    b.box((ex, 0.133, zf - 0.07), (0.112, 0.004, 0.004), chrome)
    for sx in (-1, 1):
        b.box((ex + sx * 0.048, 0.067, zf - 0.064), (0.006, 0.134, 0.006), chrome)
    b.box((ex - 0.075, 0.012, zf - 0.035), (0.026, 0.024, 0.026), RED)
    b.box((ex - 0.075, 0.03, zf - 0.035), (0.022, 0.016, 0.022), LEAF, bevel=0.004)
    top = low + 0.016
    if h > low + 0.05:
        # The motel tower: cream stucco with teal speed stripes at every floor line.
        b.chunk("Tower")
        uw, ud, cz = w * 0.84, d * 0.8, 0.02
        walls(b, 0, cz, uw, ud, h - low, WIN("stucco", cream), y=low)
        _p1_courses(b, 0, cz, uw, ud, h - low, low, teal, out=0.003, t=0.006)
        band(b, 0, cz, uw, ud, h - 0.045, teal, out=0.004, h=0.008)
        band(b, 0, cz, uw, ud, h - 0.06, teal, out=0.004, h=0.008)
        cornice(b, 0, cz, uw, ud, h, WHITE)
        _p1_parapet(b, 0, cz, uw + 0.012, ud + 0.012, h)
        top = h
        if lvl >= 1:
            # The blade sign on the front right corner, lit both sides.
            y0, y1 = low + 0.04, h - 0.04
            bx, bz = uw / 2 - 0.03, cz - ud / 2 - 0.032
            b.box((bx, (y0 + y1) / 2, bz), (0.012, y1 - y0, 0.058), RED, bevel=0.002)
            n = max(2, min(4, int((y1 - y0) / 0.09)))
            for k in range(n):
                yy = y0 + (y1 - y0) * (k + 0.5) / n
                for sx in (-1, 1):
                    b.box((bx + sx * 0.0068, yy, bz), (0.002, (y1 - y0) / n * 0.62, 0.026), LAMP)
            b.box((bx, y1 + 0.006, bz), (0.016, 0.012, 0.062), chrome)
        if lvl >= 2:
            ac_unit(b, -uw * 0.28, h, cz + ud * 0.2, 0.045)
        if lvl == 5:
            # A stepped streamline crown with a neon band.
            b.box((0, h + 0.03, cz + 0.01), (uw * 0.62, 0.06, ud * 0.62), P("stucco", cream), top=GRAVEL)
            band(b, 0, cz + 0.01, uw * 0.62, ud * 0.62, h + 0.045, neon, out=0.003, h=0.008)
            b.box((0, h + 0.064, cz + 0.01), (uw * 0.66, 0.008, ud * 0.66), WHITE)
            top = h + 0.068
    # The rooftop sign: a red board on two posts, lit panels, a bulb border and a neon arrow.
    b.chunk("Sign")
    sx0 = -w * 0.25
    for k in (-1, 1):
        b.box((sx0 + k * 0.06, top + 0.075, 0.02), (0.008, 0.15, 0.008), METAL)
    b.box((sx0, top + 0.012, 0.02), (0.15, 0.008, 0.012), METAL)
    b.box((sx0, top + 0.2, 0.02), (0.2, 0.09, 0.022), RED, bevel=0.004)
    b.box((sx0, top + 0.212, 0.008), (0.16, 0.03, 0.004), LAMP)
    b.box((sx0, top + 0.212, 0.032), (0.16, 0.03, 0.004), LAMP)
    b.box((sx0, top + 0.176, 0.008), (0.1, 0.014, 0.004), neon)
    b.box((sx0, top + 0.176, 0.032), (0.1, 0.014, 0.004), neon)
    b.box((sx0, top + 0.249, 0.02), (0.19, 0.008, 0.008), LAMP)


def W_(style, c=(1, 1, 1)):
    return W(style, c)


def row_houses(b, W, D, H):
    """Baltic: three brick row houses on a stone base, with stoops and railings, full-height bay windows, string
    courses, bracketed cornices, a mansard on the middle one over a corner shop, chimneys and a water tank."""
    lvl = _p1_lvl(H)
    tints = [(1, 1, 1), (1, 0.86, 0.74), (0.82, 0.74, 0.72)]
    trims = [WHITE, CREAM, STONE_TRIM]
    leaves = [C((0.12, 0.22, 0.18)), C((0.45, 0.12, 0.12)), C((0.12, 0.18, 0.4))]
    heights = [H, H * 0.88, H * 1.08]
    unit = W / 3
    d = D * 0.7
    uw = unit * 0.97
    base = P("stone", (0.78, 0.76, 0.72))
    for i in range(3):
        x, h = (i - 1) * unit, heights[i]
        trim = trims[i]
        b.chunk("House%d" % i)
        walls(b, x, 0, uw, d, h, WIN("brick", tints[i]))
        b.box((x, 0.016, 0), (uw + 0.006, 0.032, d + 0.006), base, top=trim)
        _p1_courses(b, x, 0, uw, d, h, 0, trim, every=2 if h < 1.0 else 3, out=0.003, t=0.007)
        # Bracketed cornice.
        cornice(b, x, 0, uw, d, h + 0.012, trim, out=0.012, h=0.026)
        for k in range(4):
            b.box((x - unit * 0.36 + k * unit * 0.24, h - 0.008, -d / 2 - 0.01), (0.008, 0.018, 0.016), trim)
        top = h + 0.012
        if i == 1:
            # Mansard with a dormer.
            mh = 0.06
            lo = [(x - uw / 2, -d / 2), (x + uw / 2, -d / 2), (x + uw / 2, d / 2), (x - uw / 2, d / 2)]
            hi = [(x - uw / 2 + 0.03, -d / 2 + 0.03), (x + uw / 2 - 0.03, -d / 2 + 0.03), (x + uw / 2 - 0.03, d / 2 - 0.03), (x - uw / 2 + 0.03, d / 2 - 0.03)]
            b.loft(lo, hi, top, top + mh, SLATE, cap=GRAVEL)
            b.box((x, top + 0.03, -d / 2 + 0.018), (0.04, 0.05, 0.03), trim)
            b.box((x, top + 0.028, -d / 2 + 0.002), (0.024, 0.032, 0.003), GLASS)
            hip(b, x, -d / 2 + 0.018, top + 0.055, 0.04, 0.03, 0.015, SLATE, overhang=0.005)
        else:
            _p1_parapet(b, x, 0, uw, d, top, h=0.012, t=0.01, mat=trim)
        chimney(b, x + unit * 0.3 if i != 1 else x - unit * 0.32, top, d * 0.3, 0.032, 0.06 if i != 1 else 0.1)
        if i == 2 and lvl >= 2:
            _p1_tank(b, x - unit * 0.12, top, d * 0.12)
        elif i == 0 and lvl >= 1:
            b.box((x - unit * 0.15, top + 0.015, d * 0.1), (0.04, 0.03, 0.04), C((0.6, 0.6, 0.62)))
        zf = -d / 2
        if i == 1:
            # Corner shop under a striped awning; the bay window starts above it.
            shopfront(b, x, zf, uw * 0.82, 0.11, frame=C((0.2, 0.3, 0.25)), door_x=x + uw * 0.24)
            awning(b, x, 0.15, zf, uw * 0.86, 0.05, C((0.2, 0.5, 0.3)), WHITE, stripes=5)
            bx, by = x, 0.17
        else:
            # Stoop, door with a transom, railings; the bay window on the other side.
            dx = x + (unit * 0.22 if i == 0 else -unit * 0.22)
            door(b, dx, zf, 0.034, 0.075, frame=trim, leaf=leaves[i], y=0.036)
            b.box((dx, 0.132, zf - 0.004), (0.04, 0.012, 0.006), GLASS_LIGHT)
            b.box((dx, 0.146, zf - 0.008), (0.052, 0.008, 0.016), trim)
            steps(b, dx, zf, 0.05, n=3, rise=0.012, run=0.012)
            for sx in (-1, 1):
                b.box((dx + sx * 0.028, 0.03, zf - 0.02), (0.004, 0.05, 0.04), BLACK, r=rot(-35, 0, 0))
                b.box((dx + sx * 0.028, 0.03, zf - 0.04), (0.006, 0.06, 0.006), BLACK)
            bx, by = x - (unit * 0.2 if i == 0 else -unit * 0.2), 0.04
        bt = h - 0.03
        if bt > by + 0.08:
            b.prism([(bx - 0.045, zf), (bx + 0.045, zf), (bx + 0.03, zf - 0.03), (bx - 0.03, zf - 0.03)],
                    by, bt, WIN("brick", tints[i]), top=SLATE)
            b.prism([(bx - 0.05, zf), (bx + 0.05, zf), (bx + 0.033, zf - 0.035), (bx - 0.033, zf - 0.035)],
                    bt, bt + 0.012, trim)
            b.prism([(bx - 0.048, zf), (bx + 0.048, zf), (bx + 0.032, zf - 0.033), (bx - 0.032, zf - 0.033)],
                    by - 0.01, by, trim)
        # Window boxes of flowers along the first floor.
        if i != 1:
            b.box((bx, by + 0.012, zf - 0.037), (0.05, 0.012, 0.014), WOOD)
            b.box((bx, by + 0.021, zf - 0.037), (0.046, 0.008, 0.01), C((0.85, 0.3, 0.45)))


def pagoda(b, W, D, H):
    """Oriental: a red lacquered pagoda on a stone plinth; every tier has flared green tile eaves with upturned gold
    tipped corners, and a gold sorin crowns it. A torii gate between stone lanterns stands before the steps."""
    lvl = _p1_lvl(H)
    tile = R("clay", (0.36, 0.72, 0.52))
    tile_c = C((0.30, 0.62, 0.45))
    red = C((0.72, 0.12, 0.10), 0.0, 0.5)
    black = C((0.12, 0.1, 0.1))
    base = W * 0.72
    b.box((0, 0.015, 0), (W * 0.92, 0.03, D * 0.95), STONE_TRIM, bevel=0.004)
    b.box((0, 0.034, 0), (base * 1.08, 0.008, base * 0.98), P("stone", (0.7, 0.68, 0.64)))
    steps(b, 0, -D * 0.475, W * 0.3, n=2, rise=0.015, run=0.016)
    tiers = max(2, int(round(H / 0.16)))
    floor = H / tiers
    y = 0.03
    for t in range(tiers):
        s = base * (1 - t * 0.5 / tiers)
        sd = s * 0.9
        b.chunk("Tier%d" % t)
        walls(b, 0, 0, s, sd, floor - 0.02, WIN("stucco", (0.95, 0.35, 0.28)), y=y)
        for sx in (-1, 1):
            for sz in (-1, 1):
                b.cyl((sx * s * 0.47, y, sz * s * 0.42), 0.022, floor - 0.02, red, segs=6)
        b.box((0, y + floor - 0.025, 0), (s + 0.02, 0.014, sd + 0.02), GOLD)
        # Flared eaves: a thin red-soffited slab, a shallow tiled skirt and a steeper hip above it.
        yt = y + floor - 0.02
        ov = 0.05 + 0.01 * (tiers - t)
        hw, hd = (s + 0.02) / 2 + ov, (sd + 0.02) / 2 + ov
        ye = yt - 0.008
        b.box((0, ye - 0.004, 0), (hw * 2, 0.008, hd * 2), tile_c, bottom=red)
        iw, idp = hw - ov * 0.7, hd - ov * 0.7
        b.loft([(-hw, -hd), (hw, -hd), (hw, hd), (-hw, hd)], [(-iw, -idp), (iw, -idp), (iw, idp), (-iw, idp)],
               ye, yt + 0.006, tile, cap=tile)
        hip(b, 0, 0, yt + 0.006, iw * 2, idp * 2, 0.04, tile, overhang=0.0, soffit=red)
        for sx in (-1, 1):
            for sz in (-1, 1):
                phi = math.degrees(math.atan2(sx * hw, sz * hd))
                b.cyl((sx * (hw - 0.03), ye - 0.006, sz * (hd - 0.03)), 0.018, 0.045, tile_c, segs=4, dia_top=0.003,
                      smooth=False, r=rot(62, phi, 0))
        if t == 0:
            # The front doors in a gold frame.
            door(b, 0, -sd / 2, 0.05, min(0.09, floor - 0.04), frame=GOLD, leaf=red, y=y)
        y += floor
    b.chunk("Finial")
    b.box((0, y + 0.03, 0), (0.03, 0.02, 0.03), GOLD)
    b.cyl((0, y + 0.01, 0), 0.016, 0.18, GOLD, segs=8)
    for k in range(5):
        b.cyl((0, y + 0.05 + k * 0.022, 0), 0.042 - k * 0.006, 0.006, GOLD, segs=10)
    b.ball((0, y + 0.2, 0), (0.026, 0.03, 0.026), GOLD, segs=8, rings=6)
    b.chunk("Garden")
    # Torii gate before the steps.
    gz = -D * 0.5 - 0.012
    for sx in (-1, 1):
        b.cyl((sx * 0.05, 0, gz), 0.012, 0.1, red, segs=6)
    b.box((0, 0.082, gz), (0.12, 0.01, 0.01), red)
    b.box((0, 0.104, gz), (0.15, 0.012, 0.016), black)
    b.box((0, 0.112, gz), (0.16, 0.005, 0.018), black)
    # Stone lanterns either side of the gate.
    for lx in (-0.12, 0.12):
        b.box((lx, 0.004, gz), (0.03, 0.008, 0.03), STONE_TRIM)
        b.box((lx, 0.03, gz), (0.016, 0.044, 0.016), STONE_TRIM)
        b.box((lx, 0.06, gz), (0.026, 0.018, 0.026), LAMP)
        hip(b, lx, gz, 0.069, 0.026, 0.026, 0.016, STONE_TRIM, overhang=0.008, soffit=STONE_TRIM)


def _p1_gambrel(b, x, z, y, length, span, rise, roof, fill, trim, overhang=0.022, thick=0.012):
    """A barn's gambrel roof with its ridge along Z: gable ends in the wall material, four roof slabs (steep below the
    knee, shallow above) with eaves and rakes, a ridge cap and white rake boards on the front gable."""
    import city_parts
    from mathutils import Vector
    hs = span / 2
    prof = [(hs, 0.0), (hs * 0.56, rise * 0.62), (0.0, rise)]
    city_parts._extrude(b, [(-hs, 0), (hs, 0), prof[1], prof[2], (-prof[1][0], prof[1][1])], length, fill, x, z, along_z=True)
    L = length / 2 + overhang
    for side in (-1, 1):
        for k in range(2):
            a, c = Vector(prof[k]), Vector(prof[k + 1])
            seg = (c - a).normalized()
            n = Vector((seg.y, -seg.x))
            if n.y < 0:
                n = -n
            if k == 0:
                a = a - seg * overhang / max(0.4, abs(seg.y))
            pa, pc = a + n * thick, c + n * thick
            pts = [(x + side * pa.x, y + pa.y, z - L), (x + side * pc.x, y + pc.y, z - L),
                   (x + side * pc.x, y + pc.y, z + L), (x + side * pa.x, y + pa.y, z + L)]
            b.quad_solid(pts, thick, roof, outward=(0, 1, 0))
            # Rake board along the front gable edge.
            mid = (Vector(prof[k]) + Vector(prof[k + 1])) / 2
            ang = math.degrees(math.atan2(seg.y, seg.x * side))
            b.box((x + side * mid.x, y + mid.y, z - length / 2 - 0.004), ((Vector(prof[k + 1]) - Vector(prof[k])).length + 0.01, 0.012, 0.006),
                  trim, r=rot(0, 0, ang))
    b.box((x, y + rise + thick + 0.002, z), (0.024, 0.012, length + overhang * 2), roof)


def _p1_gambrel(b, x, z, y, length, span, rise, roof, fill, trim, overhang=0.022, thick=0.012):
    """A barn's gambrel roof with its ridge along Z: gable ends in the wall material, four roof slabs (steep below the
    knee, shallow above) with eaves and rakes, a ridge cap and white rake boards on the front gable."""
    import city_parts
    from mathutils import Vector
    hs = span / 2
    prof = [(hs, 0.0), (hs * 0.56, rise * 0.62), (0.0, rise)]
    city_parts._extrude(b, [(-hs, 0), (hs, 0), prof[1], prof[2], (-prof[1][0], prof[1][1])], length, fill, x, z, along_z=True)
    L = length / 2 + overhang
    for side in (-1, 1):
        for k in range(2):
            a, c = Vector(prof[k]), Vector(prof[k + 1])
            seg = (c - a).normalized()
            n = Vector((seg.y, -seg.x))
            if n.y < 0:
                n = -n
            if k == 0:
                a = a - seg * overhang / max(0.4, abs(seg.y))
            pa, pc = a + n * thick, c + n * thick
            pts = [(x + side * pa.x, y + pa.y, z - L), (x + side * pc.x, y + pc.y, z - L),
                   (x + side * pc.x, y + pc.y, z + L), (x + side * pa.x, y + pa.y, z + L)]
            b.quad_solid(pts, thick, roof, outward=(0, 1, 0))
            # Rake board along the front gable edge.
            mid = (Vector(prof[k]) + Vector(prof[k + 1])) / 2
            ang = math.degrees(math.atan2(seg.y, seg.x * side))
            b.box((x + side * mid.x, y + mid.y, z - length / 2 - 0.004), ((Vector(prof[k + 1]) - Vector(prof[k])).length + 0.01, 0.012, 0.006),
                  trim, r=rot(0, 0, ang))
    b.box((x, y + rise + thick + 0.002, z), (0.024, 0.012, length + overhang * 2), roof)


def _p1_gambrel(b, x, z, y, length, span, rise, roof, fill, trim, overhang=0.022, thick=0.012):
    """A barn's gambrel roof with its ridge along Z: gable ends in the wall material, four roof slabs (steep below the
    knee, shallow above) with eaves and rakes, a ridge cap and white rake boards on the front gable."""
    import city_parts
    from mathutils import Vector
    hs = span / 2
    prof = [(hs, 0.0), (hs * 0.56, rise * 0.62), (0.0, rise)]
    prev = b.push((0, y, 0))  # _extrude's profile heights are absolute
    city_parts._extrude(b, [(-hs, 0), (hs, 0), prof[1], prof[2], (-prof[1][0], prof[1][1])], length, fill, x, z, along_z=True)
    b.pop(prev)
    L = length / 2 + overhang
    for side in (-1, 1):
        for k in range(2):
            a, c = Vector(prof[k]), Vector(prof[k + 1])
            seg = (c - a).normalized()
            n = Vector((seg.y, -seg.x))
            if n.y < 0:
                n = -n
            if k == 0:
                a = a - seg * overhang / max(0.4, abs(seg.y))
            pa, pc = a + n * thick, c + n * thick
            pts = [(x + side * pa.x, y + pa.y, z - L), (x + side * pc.x, y + pc.y, z - L),
                   (x + side * pc.x, y + pc.y, z + L), (x + side * pa.x, y + pa.y, z + L)]
            b.quad_solid(pts, thick, roof, outward=(0, 1, 0))
            # Rake board along the front gable edge.
            mid = (Vector(prof[k]) + Vector(prof[k + 1])) / 2
            ang = math.degrees(math.atan2(seg.y, seg.x * side))
            b.box((x + side * mid.x, y + mid.y, z - length / 2 - 0.004), ((Vector(prof[k + 1]) - Vector(prof[k])).length + 0.01, 0.012, 0.006),
                  trim, r=rot(0, 0, ang))
    b.box((x, y + rise + thick + 0.002, z), (0.024, 0.012, length + overhang * 2), roof)


def barn(b, W, D, H):
    """Vermont: a red plank barn under a seamed-metal gambrel roof, white trim, a cross-braced door and hayloft with a
    hoist beam, a cupola with a weathervane, a banded silo with a ladder, and a yard with a fence, bales and a tractor."""
    lvl = _p1_lvl(H)
    h, w = H * 0.8, W * 0.66
    x = -W * 0.13
    barn_red = (0.80, 0.22, 0.16)
    seam = R("seam", (0.58, 0.60, 0.63))
    walls(b, x, 0, w, D, h, WIN("planks", barn_red))
    b.box((x, 0.012, 0), (w + 0.008, 0.024, D + 0.008), P("stone", (0.7, 0.68, 0.64)))
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((x + sx * w / 2, h / 2, sz * D / 2), (0.014, h, 0.014), WHITE)
    _p1_courses(b, x, 0, w, D, h, 0, WHITE, every=3, out=0.004, t=0.008)
    b.box((x, h - 0.004, 0), (w + 0.012, 0.012, D + 0.012), WHITE)
    rise = w * 0.42
    b.chunk("Roof")
    _p1_gambrel(b, x, 0, h, D, w, rise, seam, P("planks", barn_red), WHITE)
    b.chunk("Door")
    dw, dh = w * 0.42, min(0.17, h * 0.7)
    zf = -D / 2 - 0.004
    b.box((x, dh / 2, zf), (dw, dh, 0.006), P("planks", (0.7, 0.18, 0.13)))
    b.box((x, dh, zf - 0.003), (dw + 0.01, 0.01, 0.006), WHITE)
    for sx in (-1, 1):
        b.box((x + sx * dw / 2, dh / 2, zf - 0.003), (0.01, dh, 0.006), WHITE)
    b.box((x, dh / 2, zf - 0.003), (0.006, dh, 0.006), WHITE)
    for cx in (x - dw / 4, x + dw / 4):
        ang = math.degrees(math.atan2(dh, dw / 2))
        for a in (ang, -ang):
            b.box((cx, dh / 2, zf - 0.004), (math.hypot(dw / 2, dh) - 0.012, 0.008, 0.004), WHITE, r=rot(0, 0, a))
    b.box((x, dh + 0.014, zf - 0.01), (0.012, 0.008, 0.02), BLACK)
    b.box((x, dh + 0.018, zf - 0.006), (dw + 0.04, 0.006, 0.006), BLACK)
    # Hayloft door with a white frame and the hoist beam over it.
    ly = h + rise * 0.3
    b.box((x, ly, zf), (0.06, 0.07, 0.006), P("planks", (0.7, 0.18, 0.13)))
    for sx in (-1, 1):
        b.box((x + sx * 0.033, ly, zf - 0.003), (0.008, 0.078, 0.006), WHITE)
    for sy in (-1, 1):
        b.box((x, ly + sy * 0.037, zf - 0.003), (0.074, 0.008, 0.006), WHITE)
    b.box((x, ly - 0.002, zf - 0.004), (0.06, 0.006, 0.004), WHITE, r=rot(0, 0, 49))
    b.box((x, h + rise * 0.78, zf - 0.008), (0.014, 0.014, 0.036), WOOD)
    b.box((x, h + rise * 0.78 - 0.025, zf - 0.02), (0.002, 0.04, 0.002), BLACK)
    b.chunk("Cupola")
    cy = h + rise
    b.box((x, cy + 0.02, 0), (0.05, 0.05, 0.05), WHITE)
    for k in (-1, 1):
        b.box((x, cy + 0.022, k * 0.0255), (0.032, 0.03, 0.002), DARK)
        b.box((k * 0.0255 + x, cy + 0.022, 0), (0.002, 0.03, 0.032), DARK)
    hip(b, x, 0, cy + 0.045, 0.05, 0.05, 0.035, seam, overhang=0.01)
    b.cyl((x, cy + 0.08, 0), 0.004, 0.05, BLACK, segs=6)
    b.box((x, cy + 0.12, 0), (0.04, 0.012, 0.003), BLACK)
    b.box((x, cy + 0.105, 0), (0.024, 0.002, 0.002), BLACK)
    b.box((x, cy + 0.105, 0), (0.002, 0.002, 0.024), BLACK)
    b.chunk("Silo")
    sx, sh, sd = W * 0.34, H * 1.15, D * 0.34
    sz = D * 0.12
    b.cyl((sx, 0, sz), sd, sh, P("metal", (0.88, 0.88, 0.86)), segs=16)
    b.cyl((sx, 0, sz), sd + 0.012, 0.03, P("stone", (0.7, 0.68, 0.64)), segs=16)
    step = 0.08 if sh < 0.8 else 0.12
    for k in range(1, int(sh / step)):
        b.cyl((sx, k * step, sz), sd + 0.004, 0.006, METAL, segs=16, cap=False)
    b.ball((sx, sh, sz), (sd + 0.006, sd * 0.8, sd + 0.006), METAL, segs=16, rings=8, half=True)
    b.cyl((sx, sh + sd * 0.38, sz), 0.02, 0.025, METAL, segs=8)
    # Ladder up the front of the silo and a chute into the barn.
    lz = sz - sd / 2 - 0.004
    for k in (-1, 1):
        b.box((sx + k * 0.012, sh / 2, lz), (0.004, sh, 0.004), STEEL)
    for k in range(1, int(sh / 0.06)):
        b.box((sx, k * 0.06, lz), (0.024, 0.003, 0.003), STEEL)
    b.box((sx - sd * 0.5, sh / 2, sz), (0.006, sh, 0.02), STEEL)
    b.chunk("Yard")
    fence(b, W * 0.3, -D * 0.44, W * 0.32, h=0.035, mat=WHITE, posts=4)
    straw = C((0.86, 0.74, 0.38))
    for k in range(2):
        b.cyl((W * 0.16 + k * 0.055 + 0.022, 0.024, -D * 0.33), 0.048, 0.044, straw, segs=10, r=rot(0, 0, 90))
    if lvl >= 1:
        # A little red tractor.
        tx, tz = W * 0.37, -D * 0.3
        b.box((tx, 0.032, tz), (0.034, 0.026, 0.06), RED, bevel=0.003)
        b.box((tx, 0.058, tz + 0.012), (0.03, 0.026, 0.026), RED)
        b.box((tx, 0.073, tz + 0.012), (0.036, 0.004, 0.034), BLACK)
        b.cyl((tx + 0.006, 0.046, tz - 0.022), 0.006, 0.03, BLACK, segs=6)
        for k in (-1, 1):
            b.cyl((tx + k * 0.024, 0.022, tz + 0.016), 0.044, 0.012, BLACK, segs=10, r=rot(0, 0, 90 * k))
            b.cyl((tx + k * 0.022, 0.012, tz - 0.022), 0.024, 0.008, BLACK, segs=8, r=rot(0, 0, 90 * k))


def colonial(b, W, D, H):
    """Connecticut: a white clapboard colonial on a brick foundation, with corner boards, a frieze under the eaves, a slate
    roof with dormers and end chimneys, a columned portico over a fanlit door, a picket fence and a widow's walk."""
    lvl = _p1_lvl(H)
    w, d = W * 0.9, D * 0.72
    board = P("clapboard", (0.97, 0.97, 0.95))
    walls(b, 0, 0, w, d, H, WIN("clapboard", (0.97, 0.97, 0.95)))
    b.box((0, 0.014, 0), (w + 0.008, 0.028, d + 0.008), BRICK_PHOTO, top=STONE_TRIM)
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * w / 2, H / 2, sz * d / 2), (0.012, H, 0.012), WHITE)
    _p1_courses(b, 0, 0, w, d, H, 0, WHITE, every=2, out=0.003, t=0.007)
    b.box((0, H - 0.01, 0), (w + 0.01, 0.02, d + 0.01), WHITE)
    b.chunk("Roof")
    rise = d * 0.45
    _p1_gable(b, 0, 0, H, w, d, rise, SLATE, board)
    # Dormers standing out of the front slope.
    y0 = H + rise * 0.22
    zf = -d / 2 * (1 - 0.22) - 0.006
    zb = -d * 0.08
    for k in (-1, 1):
        dx = k * w * 0.22
        b.box((dx, y0 + 0.025, (zf + zb) / 2), (0.05, 0.05, zb - zf), board)
        b.box((dx, y0 + 0.024, zf - 0.0015), (0.034, 0.036, 0.003), WHITE)
        b.box((dx, y0 + 0.024, zf - 0.0025), (0.026, 0.028, 0.002), GLASS)
        _p1_gable(b, dx, (zf + zb) / 2, y0 + 0.05, zb - zf, 0.05, 0.028, SLATE, board, along_z=True, overhang=0.008, thick=0.008, ridge_cap=False)
    for sx in (-1, 1):
        chimney(b, sx * w * 0.42, H + rise * 0.2, 0, 0.045, rise * 0.95, BRICK_PHOTO)
    if lvl >= 2:
        # A widow's walk on the ridge.
        wy = H + rise + 0.016
        b.box((0, wy, 0), (w * 0.34, 0.008, 0.06), WHITE)
        for sz in (-1, 1):
            b.box((0, wy + 0.02, sz * 0.028), (w * 0.34, 0.004, 0.004), WHITE)
        for sx in (-1, 1):
            b.box((sx * w * 0.17, wy + 0.02, 0), (0.004, 0.004, 0.06), WHITE)
            for sz in (-1, 1):
                b.box((sx * w * 0.17, wy + 0.011, sz * 0.028), (0.005, 0.022, 0.005), WHITE)
    b.chunk("Portico")
    ph = min(H * 0.6, 0.2)
    portico(b, -d / 2, w * 0.36, ph, 4, WHITE, depth=0.06)
    door(b, 0, -d / 2, 0.04, 0.08, frame=WHITE, leaf=C((0.15, 0.25, 0.45)))
    b.cyl((0, 0.088, -d / 2 - 0.003), 0.05, 0.004, WHITE, segs=12, r=rot(90, 0, 0), smooth=False)
    b.cyl((0, 0.088, -d / 2 - 0.0065), 0.04, 0.003, GLASS_LIGHT, segs=12, r=rot(90, 0, 0), smooth=False)
    for sx in (-1, 1):
        b.box((sx * 0.03, 0.044, -d / 2 - 0.004), (0.012, 0.07, 0.003), GLASS_LIGHT)
        b.box((sx * 0.045, 0.075, -d / 2 - 0.008), (0.01, 0.016, 0.01), LAMP)
    b.chunk("Garden")
    for sx in (-1, 1):
        hedge(b, sx * w * 0.32, -d / 2 - 0.05, w * 0.26, 0.04)
    # Picket fence along the front right with a gate post, and a mailbox.
    fz = -D * 0.5 - 0.04
    fence(b, W * 0.27, fz, W * 0.38, h=0.035, mat=WHITE, posts=5)
    b.box((W * 0.07, 0.022, fz), (0.012, 0.044, 0.012), WHITE)
    b.box((W * 0.07, 0.047, fz), (0.016, 0.006, 0.016), WHITE)
    b.box((W * 0.38, 0.022, fz + 0.03), (0.004, 0.044, 0.004), WOOD)
    b.box((W * 0.38, 0.05, fz + 0.03), (0.016, 0.014, 0.024), C((0.2, 0.3, 0.5)))
    b.box((W * 0.38 + 0.009, 0.056, fz + 0.034), (0.002, 0.012, 0.004), RED)


def townhouse(b, W, D, H):
    """St. Charles: a pink stucco French Quarter townhouse with green louvered shutters, white quoins, iron lace
    galleries on slender columns, hanging ferns, gas lamps by a tall door, and a slate mansard with dormers."""
    w, d = W * 0.85, D * 0.7
    pink = (0.96, 0.72, 0.76)
    zf = -d / 2
    walls(b, 0, 0, w, d, H, WIN("stucco", pink))
    b.box((0, 0.015, 0), (w + 0.008, 0.03, d + 0.008), P("stone", (0.8, 0.78, 0.74)))
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * w / 2, H / 2, sz * d / 2), (0.012, H, 0.012), WHITE)
    # Shutters either side of every upper front window (the stucco skin centers one window in each bay).
    green = C((0.16, 0.38, 0.28))
    nx = max(1, int(round(w / 0.09)))
    ny = max(1, int(round(H / 0.11)))
    bw, fh = w / nx, H / ny
    for j in range(1, ny):
        cy = (j + 0.5) * fh
        for i in range(nx):
            cx = -w / 2 + (i + 0.5) * bw
            for sx in (-1, 1):
                b.box((cx + sx * (bw * 0.1875 + 0.006), cy, zf - 0.002), (0.011, fh * 0.55, 0.004), green)
    iron = C((0.12, 0.30, 0.22), 0.4, 0.4)
    b.chunk("Balconies")
    floors = [fh * k for k in range(1, ny, 2) if fh * k < H - 0.06]
    for n_b, y in enumerate(floors):
        b.box((0, y, zf - 0.028), (w + 0.02, 0.008, 0.056), iron)
        b.box((0, y + 0.035, zf - 0.054), (w + 0.02, 0.005, 0.004), iron)
        b.box((0, y + 0.008, zf - 0.054), (w + 0.02, 0.003, 0.003), iron)
        n = int(w / 0.04)
        for k in range(n + 1):
            b.box((-w / 2 - 0.01 + k * (w + 0.02) / n, y + 0.018, zf - 0.054), (0.002, 0.034, 0.002), iron)
        for sx in (-1, 1):
            b.box((sx * (w / 2 + 0.008), y + 0.018, zf - 0.028), (0.002, 0.034, 0.052), iron)
        if n_b == 0:
            # The ground floor gallery: slender iron columns carry the first balcony.
            for k in range(4):
                b.box((-w / 2 + k * w / 3, y / 2, zf - 0.052), (0.005, y, 0.005), iron)
        else:
            for sx in (-1, 1):
                b.box((sx * w * 0.3, y - 0.012, zf - 0.012), (0.004, 0.02, 0.022), iron)
        for k in range(3):
            b.ball((-w * 0.3 + k * w * 0.3, y + 0.045, zf - 0.05), (0.03, 0.022, 0.018), LEAF, segs=6, rings=4)
        for sx in (-1, 1):
            b.ball((sx * w * 0.42, y - 0.022, zf - 0.04), (0.02, 0.02, 0.02), LEAF_DARK, segs=6, rings=4)
    b.chunk("Roof")
    cornice(b, 0, 0, w, d, H + 0.02, WHITE)
    for k in range(5):
        b.box((-w * 0.4 + k * w * 0.2, H - 0.006, zf - 0.01), (0.008, 0.016, 0.014), WHITE)
    # Mansard: steep slate sides with dormers, chimneys on the flat.
    mh = 0.07
    b.prism([(-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (-w / 2, d / 2)], H + 0.02, H + 0.022, WHITE)
    _mansard(b, w, d, H + 0.022, mh, SLATE)
    b.prism([(-w / 2 + 0.036, -d / 2 + 0.036), (w / 2 - 0.036, -d / 2 + 0.036), (w / 2 - 0.036, d / 2 - 0.036), (-w / 2 + 0.036, d / 2 - 0.036)],
            H + 0.022 + mh - 0.004, H + 0.022 + mh + 0.004, WHITE)
    for k in (-1, 0, 1):
        dx = k * w * 0.3
        b.box((dx, H + 0.022 + mh * 0.42, -d / 2 + 0.02), (0.04, mh * 0.72, 0.022), WHITE)
        b.box((dx, H + 0.022 + mh * 0.4, -d / 2 + 0.0085), (0.024, mh * 0.5, 0.003), GLASS)
        b.cyl((dx, H + 0.022 + mh * 0.78, -d / 2 + 0.009), 0.04, 0.022, SLATE, segs=8, r=rot(90, 0, 0), smooth=False)
    for sx in (-1, 1):
        chimney(b, sx * w * 0.3, H + 0.002 + mh, d * 0.18, 0.03, 0.04, P("stucco", pink))
    b.chunk("Front")
    door(b, -w * 0.2, zf, 0.04, 0.1, frame=WHITE, leaf=C((0.12, 0.30, 0.22)))
    b.box((-w * 0.2, 0.11, zf - 0.004), (0.04, 0.012, 0.003), GLASS_LIGHT)
    for sx in (-1, 1):
        b.box((-w * 0.2 + sx * 0.034, 0.085, zf - 0.008), (0.004, 0.012, 0.012), BLACK)
        b.box((-w * 0.2 + sx * 0.034, 0.075, zf - 0.008), (0.012, 0.016, 0.012), LAMP)
    shopfront(b, w * 0.18, zf, w * 0.4, 0.11, frame=C((0.12, 0.30, 0.22)))


def _mansard(b, w, d, y, h, mat):
    inset = 0.04
    lo = [(-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (-w / 2, d / 2)]
    hi = [(-w / 2 + inset, -d / 2 + inset), (w / 2 - inset, -d / 2 + inset), (w / 2 - inset, d / 2 - inset), (-w / 2 + inset, d / 2 - inset)]
    for i in range(4):
        j = (i + 1) % 4
        f = b.poly([(lo[i][0], y, lo[i][1]), (lo[j][0], y, lo[j][1]), (hi[j][0], y + h, hi[j][1]), (hi[i][0], y + h, hi[i][1])], mat)
        _face_out(b, f, (0, y + h / 2, 0))
    f = b.poly([(p[0], y + h, p[1]) for p in hi], GRAVEL)
    _face_out(b, f, (0, y, 0))


def _face_out(b, f, center):
    from mathutils import Vector
    inv = b.offset.inverted()
    if ((inv @ f.calc_center_median()) - Vector(center)).dot(inv.to_3x3() @ f.normal) < 0:
        f.normal_flip()


def capitol(b, W, D, H):
    """States: a cut-stone capitol on a rusticated base, with pilastered wings behind balustrades, a grand stair between
    lamps and flags, a six-column portico with statues, a setback attic as it grows, and a colonnaded drum carrying a
    ribbed copper dome with a lantern."""
    lvl = _p1_lvl(H)
    h = H * 0.8
    w, d = W * 0.95, D * 0.7
    stone = WIN("stone", (0.88, 0.86, 0.80))
    rust = P("stone", (0.74, 0.72, 0.67))
    cw = w * 0.5
    # The central block; with houses it rises to a setback attic with corner piers.
    hm = h if lvl < 2 else h - 0.08
    walls(b, 0, 0, cw, d, hm, stone)
    b.box((0, 0.025, 0), (cw + 0.01, 0.05, d + 0.01), rust, top=WHITE)
    _p1_courses(b, 0, 0, cw, d, hm, 0, WHITE, every=2 if hm < 0.9 else 3, out=0.003, t=0.007, skip=1)
    for k in (-1.5, -0.5, 0.5, 1.5):
        b.box((k * cw / 3, hm / 2, -d / 2 - 0.003), (0.012, hm, 0.006), P("stone", (0.95, 0.94, 0.9)))
    cornice(b, 0, 0, cw, d, hm, WHITE)
    if lvl >= 2:
        aw, ad = cw * 0.78, d * 0.78
        walls(b, 0, 0, aw, ad, h - hm, stone, y=hm)
        for sx in (-1, 1):
            for sz in (-1, 1):
                b.box((sx * aw / 2, (hm + h) / 2, sz * ad / 2), (0.022, h - hm, 0.022), P("stone", (0.95, 0.94, 0.9)))
        cornice(b, 0, 0, aw, ad, h, WHITE, out=0.01, h=0.02)
        _p1_parapet(b, 0, 0, cw + 0.02, d + 0.02, hm, h=0.014, t=0.01)
    else:
        _p1_parapet(b, 0, 0, cw + 0.02, d + 0.02, h, h=0.012, t=0.01)
    b.chunk("Wings")
    for sx in (-1, 1):
        x0, z0, ww, wd, wh = sx * w * 0.36, d * 0.05, w * 0.28, d * 0.85, h * 0.8
        walls(b, x0, z0, ww, wd, wh, stone)
        b.box((x0, 0.025, z0), (ww + 0.01, 0.05, wd + 0.01), rust, top=WHITE)
        _p1_courses(b, x0, z0, ww, wd, wh, 0, WHITE, every=2 if wh < 0.9 else 3, out=0.003, t=0.007, skip=1)
        for k in (-1, 0, 1):
            b.box((x0 + k * ww / 2, wh / 2, z0 - wd / 2 - 0.003), (0.012, wh, 0.006), P("stone", (0.95, 0.94, 0.9)))
        cornice(b, x0, z0, ww, wd, wh, WHITE, out=0.01, h=0.02)
        # Balustrade: a rail on stubby posts.
        _p1_parapet(b, x0, z0, ww + 0.01, wd + 0.01, wh + 0.016, h=0.006, t=0.012)
        for k in range(6):
            b.box((x0 - ww * 0.42 + k * ww * 0.168, wh + 0.008, z0 - wd / 2 - 0.0), (0.006, 0.016, 0.006), WHITE)
        b.box((x0, wh + 0.004, z0), (ww * 0.4, 0.03, wd * 0.4), C((0.6, 0.6, 0.62)))
    b.chunk("Portico")
    ph = min(h * 0.72, 0.3)
    span = w * 0.42
    portico(b, -d / 2, span, ph, 6, WHITE, depth=0.075)
    rise = (span + 0.05) * 0.22
    zc = -d / 2 - 0.075 / 2
    b.cyl((0, ph + 0.024 + rise * 0.38, zc - 0.038), 0.03, 0.004, GOLD, segs=12, r=rot(90, 0, 0), smooth=False)
    for k in (-1, 0, 1):
        sxp = k * (span + 0.05) / 2
        sy = ph + 0.024 + (rise if k == 0 else 0)
        b.box((sxp, sy + 0.006, zc), (0.016, 0.012, 0.016), WHITE)
        b.cyl((sxp, sy + 0.012, zc), 0.012, 0.03, C((0.85, 0.85, 0.82)), segs=6)
        b.ball((sxp, sy + 0.048, zc), (0.012, 0.012, 0.012), C((0.85, 0.85, 0.82)), segs=6, rings=4)
    steps(b, 0, -d / 2 - 0.075, w * 0.5, n=4, rise=0.008, run=0.012)
    for sx in (-1, 1):
        b.box((sx * w * 0.27, 0.016, -d / 2 - 0.1), (0.02, 0.032, 0.05), WHITE)
        lamp_post(b, sx * w * 0.27, -d / 2 - 0.11, 0.09)
    b.chunk("Dome")
    dome = W * 0.36
    y = h + 0.012
    b.box((0, y - 0.004, 0), (dome * 1.2, 0.016, dome * 1.2), WHITE)
    b.cyl((0, y, 0), dome * 1.1, 0.03, WHITE, segs=24)
    b.cyl((0, y + 0.03, 0), dome * 0.92, 0.07, P("stone", (0.95, 0.94, 0.9)), segs=24)
    for k in range(12):
        a = k / 12 * math.tau
        b.cyl((math.cos(a) * dome * 0.5, y + 0.03, math.sin(a) * dome * 0.5), 0.012, 0.07, WHITE, segs=6)
        b.box((math.cos(a) * dome * 0.47, y + 0.065, math.sin(a) * dome * 0.47), (0.01, 0.04, 0.01), DARK, r=rot(0, -math.degrees(a), 0))
    b.cyl((0, y + 0.1, 0), dome * 1.02, 0.014, WHITE, segs=24)
    b.cyl((0, y + 0.114, 0), dome * 0.88, 0.02, P("stone", (0.95, 0.94, 0.9)), segs=24)
    yd = y + 0.134
    b.ball((0, yd, 0), (dome * 0.86, dome * 0.82, dome * 0.86), COPPER, segs=24, rings=12, half=True)
    # Gilded ribs down the dome.
    for k in range(8):
        a = k / 8 * math.tau
        for t0, t1 in ((0.0, 0.5), (0.5, 0.85)):
            a0, a1 = t0 * math.pi / 2, t1 * math.pi / 2
            p0 = (math.cos(a0) * dome * 0.432, math.sin(a0) * dome * 0.412)
            p1 = (math.cos(a1) * dome * 0.432, math.sin(a1) * dome * 0.412)
            mr, my = (p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2
            ln = math.hypot(p1[0] - p0[0], p1[1] - p0[1])
            tilt = math.degrees(math.atan2(p1[1] - p0[1], p1[0] - p0[0]))
            b.box((math.cos(a) * mr, yd + my, math.sin(a) * mr), (ln, 0.006, 0.006), GOLD, r=rot(0, -math.degrees(a), tilt))
    yl = yd + dome * 0.4
    b.cyl((0, yl, 0), 0.045, 0.04, WHITE, segs=12)
    for k in range(6):
        a = k / 6 * math.tau
        b.box((math.cos(a) * 0.024, yl + 0.02, math.sin(a) * 0.024), (0.006, 0.04, 0.006), WHITE)
    b.ball((0, yl + 0.04, 0), (0.05, 0.04, 0.05), COPPER, segs=12, rings=6, half=True)
    b.cyl((0, yl + 0.056, 0), 0.008, 0.05, GOLD, segs=6)
    b.ball((0, yl + 0.108, 0), (0.012, 0.012, 0.012), GOLD, segs=6, rings=4)
    flagpole(b, w * 0.36, h * 0.8 + 0.006, d * 0.25, 0.12, RED, C((0.15, 0.25, 0.6)))
    flagpole(b, -w * 0.36, h * 0.8 + 0.006, d * 0.25, 0.12, C((0.15, 0.25, 0.6)), WHITE)


def manor(b, W, D, H):
    """Virginia: a Georgian brick manor on a stone water table, with quoins, white belt courses, a pedimented center
    pavilion over a two-column portico and fanlit door, a hipped slate roof with dormers, chimneys and a gilded cupola,
    and a formal garden of hedges, topiary and gate piers."""
    lvl = _p1_lvl(H)
    w, d = W * 0.9, D * 0.7
    zf = -d / 2
    walls(b, 0, 0, w, d, H, WIN("brick"))
    b.box((0, 0.016, 0), (w + 0.01, 0.032, d + 0.01), P("stone", (0.8, 0.78, 0.74)), top=WHITE)
    band(b, 0, 0, w, d, min(H * 0.5, 0.13), WHITE)
    if H > 0.6:
        _p1_courses(b, 0, 0, w, d, H, 0, WHITE, every=3, out=0.004, t=0.008, skip=2)
    for sx in (-1, 1):
        for k in range(int(H / 0.04)):
            for sz in (-1, 1):
                b.box((sx * w / 2, 0.02 + k * 0.04, sz * d / 2), (0.022 if k % 2 else 0.014, 0.03, 0.022 if k % 2 == 0 else 0.014), WHITE)
    # The center pavilion stands a little proud and carries a pediment.
    pw = w * 0.32
    walls(b, 0, zf - 0.006, pw, 0.012, H, WIN("brick"))
    for sx in (-1, 1):
        b.box((sx * pw / 2, H / 2, zf - 0.006), (0.014, H, 0.016), WHITE)
    b.chunk("Roof")
    cornice(b, 0, 0, w, d, H + 0.01, WHITE, out=0.01, h=0.022)
    b.box((0, H - 0.001, zf - 0.009), (pw + 0.02, 0.022, 0.018), WHITE)
    pediment(b, 0, zf - 0.006, H + 0.01, pw + 0.02, 0.05, depth=0.03, mat=WHITE)
    b.cyl((0, H + 0.028, zf - 0.021), 0.022, 0.003, GLASS, segs=10, r=rot(90, 0, 0), smooth=False)
    rise = d * 0.36
    hip(b, 0, 0, H + 0.01, w + 0.01, d + 0.01, rise, SLATE, overhang=0.018)
    # Dormers standing out of the front slope.
    hd = (d + 0.01) / 2
    y0 = H + 0.01 + rise * 0.25
    zd = -hd * (1 - 0.25) - 0.004
    zb = -hd * 0.4
    for k in (-1, 1):
        dx = k * w * 0.26
        b.box((dx, y0 + 0.022, (zd + zb) / 2), (0.042, 0.044, zb - zd), WHITE)
        b.box((dx, y0 + 0.022, zd - 0.0015), (0.026, 0.03, 0.003), GLASS)
        hip(b, dx, (zd + zb) / 2, y0 + 0.044, 0.046, zb - zd + 0.004, 0.02, SLATE, overhang=0.006)
    for sx in (-1, 1):
        chimney(b, sx * w * 0.36, H + d * 0.1, 0, 0.05, d * 0.36, BRICK_PHOTO)
    if lvl >= 2:
        # A white cupola with a gilded dome on the ridge.
        cy = H + 0.01 + rise - 0.01
        b.box((0, cy + 0.004, 0), (0.05, 0.016, 0.05), WHITE)
        b.cyl((0, cy + 0.012, 0), 0.036, 0.03, WHITE, segs=8)
        b.cyl((0, cy + 0.042, 0), 0.044, 0.006, WHITE, segs=8)
        b.ball((0, cy + 0.048, 0), (0.034, 0.036, 0.034), GOLD, segs=8, rings=6, half=True)
    b.chunk("Portico")
    portico(b, zf - 0.012, w * 0.22, min(H * 0.55, 0.18), 2, WHITE, depth=0.05)
    door(b, 0, zf - 0.012, 0.036, 0.075, frame=WHITE, leaf=C((0.1, 0.1, 0.12)))
    b.cyl((0, 0.083, zf - 0.014), 0.042, 0.004, WHITE, segs=10, r=rot(90, 0, 0), smooth=False)
    b.cyl((0, 0.083, zf - 0.0185), 0.032, 0.003, GLASS_LIGHT, segs=10, r=rot(90, 0, 0), smooth=False)
    b.chunk("Garden")
    for sx in (-1, 1):
        hedge(b, sx * w * 0.3, zf - 0.06, w * 0.24, 0.035)
        b.cyl((sx * w * 0.14, 0, zf - 0.06), 0.012, 0.012, TRUNK, segs=5)
        b.cyl((sx * w * 0.14, 0.012, zf - 0.06), 0.034, 0.07, LEAF_DARK, segs=8, dia_top=0.002)
        b.box((sx * 0.06, 0.03, -D * 0.6), (0.02, 0.06, 0.02), BRICK_PHOTO)
        b.box((sx * 0.06, 0.061, -D * 0.6), (0.026, 0.006, 0.026), STONE_TRIM)
        b.ball((sx * 0.06, 0.074, -D * 0.6), (0.018, 0.018, 0.018), STONE_TRIM, segs=8, rings=6)
        if lvl >= 1:
            b.box((sx * 0.105, 0.015, -D * 0.6), (0.07, 0.03, 0.008), BRICK_PHOTO, top=STONE_TRIM)


def church(b, W, D, H):
    """St. James: a stone church with pinnacled buttresses and a slate roof, and a bell tower with corner buttresses,
    string courses, a rose window over an arched door, a clock, louvered belfry and a slate spire with lucarnes; a few
    gravestones and a yew stand in the churchyard."""
    lvl = _p1_lvl(H)
    nave, tower, tw = H * 0.7, H * 1.25, W * 0.28
    z = -D * 0.36
    zt = z - tw / 2
    stone = WIN("stone", (0.86, 0.84, 0.78))
    plain = P("stone", (0.86, 0.84, 0.78))
    dark_stone = P("stone", (0.82, 0.8, 0.74))
    walls(b, 0, D * 0.1, W * 0.55, D * 0.8, nave, stone)
    b.box((0, 0.015, D * 0.1), (W * 0.55 + 0.01, 0.03, D * 0.8 + 0.01), dark_stone, top=STONE_TRIM)
    band(b, 0, D * 0.1, W * 0.55, D * 0.8, nave - 0.006, STONE_TRIM, out=0.006, h=0.012)
    for sx in (-1, 1):
        for k in range(4):
            bz = -D * 0.2 + k * D * 0.2
            bh = nave * 0.8
            b.prism([(sx * W * 0.275, bz - 0.012), (sx * (W * 0.275 + 0.03), bz - 0.012), (sx * (W * 0.275 + 0.03), bz + 0.012), (sx * W * 0.275, bz + 0.012)],
                    0, bh, dark_stone, top=SLATE)
            spire(b, sx * (W * 0.275 + 0.015), bh, bz, 0.024, 0.05, dark_stone)
    b.chunk("Roof")
    _p1_gable(b, 0, D * 0.1, nave, D * 0.8, W * 0.55, W * 0.32, SLATE, plain, along_z=True)
    b.box((0, nave + W * 0.32 + 0.03, D * 0.1 + D * 0.4 - 0.01), (0.006, 0.04, 0.006), GOLD)
    b.box((0, nave + W * 0.32 + 0.038, D * 0.1 + D * 0.4 - 0.01), (0.024, 0.006, 0.006), GOLD)
    b.chunk("Tower")
    walls(b, 0, z, tw, tw, tower, plain)
    b.box((0, 0.015, z), (tw + 0.01, 0.03, tw + 0.01), dark_stone, top=STONE_TRIM)
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * (tw / 2 + 0.004), tower * 0.42, z + sz * (tw / 2 + 0.004)), (0.02, tower * 0.84, 0.02), dark_stone)
    step = 0.3 if tower < 1.2 else 0.45
    yy = step
    while yy < tower - 0.2:
        band(b, 0, z, tw, tw, yy, STONE_TRIM, out=0.008, h=0.01)
        yy += step
    for k in range(int((tower - 0.34) / 0.12)):
        b.box((0, 0.3 + k * 0.12, zt - 0.002), (0.02, 0.045, 0.004), GLASS)
    # Belfry with louvered openings, a clock below it, then the spire.
    by = tower - 0.07
    for side in range(4):
        prev = b.push((0, 0, z), side * 90)
        b.box((0, by + 0.03, -tw / 2 - 0.002), (tw * 0.45, 0.05, 0.004), DARK)
        b.cyl((0, by + 0.055, -tw / 2), tw * 0.45, 0.004, DARK, segs=8, r=rot(-90, 0, 0), smooth=False)
        for k in range(2):
            b.box((0, by + 0.018 + k * 0.02, -tw / 2 - 0.005), (tw * 0.42, 0.004, 0.004), STONE_TRIM)
        if side == 0:
            cy = by - 0.07
            b.cyl((0, cy, -tw / 2 - 0.001), tw * 0.5, 0.005, WHITE, segs=12, r=rot(-90, 0, 0), smooth=False)
            b.cyl((0, cy, -tw / 2 - 0.001), tw * 0.56, 0.003, GOLD, segs=12, r=rot(-90, 0, 0), smooth=False)
            b.box((0, cy + tw * 0.08, -tw / 2 - 0.0075), (0.004, tw * 0.17, 0.002), BLACK)
            b.box((tw * 0.05, cy, -tw / 2 - 0.0075), (tw * 0.12, 0.004, 0.002), BLACK, r=rot(0, 0, 30))
        b.pop(prev)
    band(b, 0, z, tw, tw, tower, STONE_TRIM, out=0.008, h=0.014)
    for sx in (-1, 1):
        for sz in (-1, 1):
            spire(b, sx * tw * 0.42, tower + 0.007, z + sz * tw * 0.42, 0.02, 0.05, SLATE)
    spire(b, 0, tower + 0.007, z, tw * 0.95, tw * 2.0, SLATE, segs=8)
    for side in range(2):
        prev = b.push((0, 0, z), side * 90)
        b.box((0, tower + 0.019, -tw * 0.4), (0.026, 0.024, 0.03), plain)
        _p1_gable(b, 0, -tw * 0.4, tower + 0.031, 0.03, 0.026, 0.02, SLATE, plain, along_z=True, overhang=0.004, thick=0.005, ridge_cap=False)
        b.box((0, tower + 0.02, -tw * 0.4 - 0.0155), (0.012, 0.016, 0.002), DARK)
        b.pop(prev)
    b.box((0, tower + tw * 2.0 + 0.04, z), (0.008, 0.06, 0.008), GOLD)
    b.box((0, tower + tw * 2.0 + 0.05, z), (0.035, 0.008, 0.008), GOLD)
    b.chunk("Front")
    # Rose window over the door, on the tower front.
    ry = min(0.2, tower * 0.3)
    b.cyl((0, ry, zt - 0.001), 0.075, 0.006, STONE_TRIM, segs=12, r=rot(-90, 0, 0), smooth=False)
    b.cyl((0, ry, zt - 0.006), 0.06, 0.003, C((0.55, 0.25, 0.45), 0.3, 0.9), segs=12, r=rot(-90, 0, 0), smooth=False)
    for k in range(2):
        b.box((0, ry, zt - 0.0095), (0.058, 0.004, 0.002), STONE_TRIM, r=rot(0, 0, k * 90))
    door(b, 0, zt, 0.04, 0.07, frame=STONE_TRIM, leaf=DOOR)
    b.cyl((0, 0.07, zt - 0.004), 0.04, 0.003, DOOR, segs=8, r=rot(90, 0, 0), smooth=False)
    b.cyl((0, 0.07, zt - 0.001), 0.054, 0.003, STONE_TRIM, segs=8, r=rot(90, 0, 0), smooth=False)
    steps(b, 0, zt, 0.08, n=2)
    b.chunk("Yard")
    for k, (gx, gz) in enumerate(((W * 0.2, -D * 0.47), (W * 0.27, -D * 0.5), (W * 0.2, -D * 0.53))):
        b.box((gx, 0.018, gz), (0.022, 0.036, 0.006), C((0.7, 0.7, 0.72)))
    b.cyl((W * 0.29, 0, -D * 0.43), 0.012, 0.02, TRUNK, segs=5)
    b.cyl((W * 0.29, 0.016, -D * 0.43), 0.05, 0.1, LEAF_DARK, segs=8, dia_top=0.004)


def music_hall(b, W, D, H):
    """Tennessee: a brick music hall with stone pilasters and string courses, a gold marquee ringed with bulbs over a
    lobby with poster cases, a chase-lit blade sign that grows with the building, a lit name board on the parapet,
    spotlights and a big guitar standing on the roof."""
    lvl = _p1_lvl(H)
    w, d = W * 0.9, D * 0.72
    brick = (0.80, 0.62, 0.62)
    walls(b, 0, 0, w, d, H, WIN("brick", brick))
    b.box((0, 0.018, 0), (w + 0.008, 0.036, d + 0.008), P("stone", (0.8, 0.78, 0.74)), top=STONE_TRIM)
    _p1_courses(b, 0, 0, w, d, H, 0, STONE_TRIM, every=2 if H < 1.0 else 3, out=0.003, t=0.008, skip=1)
    for k in (-1, -0.34, 0.34, 1):
        b.box((k * w / 2, H / 2, -d / 2 - 0.003), (0.016, H, 0.008), STONE_TRIM)
    cornice(b, 0, 0, w, d, H + 0.012, STONE_TRIM)
    _p1_parapet(b, 0, 0, w + 0.016, d + 0.016, H + 0.012, h=0.014, t=0.012, mat=STONE_TRIM)
    front = -d / 2
    b.chunk("Marquee")
    m = min(0.16, H * 0.5)
    b.box((0, m, front - 0.05), (w * 0.8, 0.07, 0.1), GOLD, bevel=0.004)
    b.box((0, m, front - 0.101), (w * 0.62, 0.035, 0.003), C((0.1, 0.1, 0.1)))
    for k in range(4):
        b.box((-w * 0.25 + k * w * 0.14, m, front - 0.1035), (0.04, 0.012, 0.002), LAMP)
    for sy in (0.038, -0.038):
        _p1_bulbs(b, -w * 0.38, w * 0.38, m + sy, front - 0.101, 12, s=0.009)
    b.box((0, m - 0.037, front - 0.05), (w * 0.78, 0.004, 0.096), LAMP)
    shopfront(b, 0, front, w * 0.6, m - 0.04, frame=C((0.4, 0.1, 0.1)), door_x=0)
    # Poster cases either side of the lobby.
    for sx in (-1, 1):
        px = sx * w * 0.4
        b.box((px, 0.07, front - 0.004), (0.045, 0.07, 0.006), GOLD)
        b.box((px, 0.07, front - 0.0075), (0.035, 0.058, 0.002), C((0.85, 0.3, 0.2)) if sx < 0 else C((0.2, 0.4, 0.75)))
    b.chunk("Blade")
    bh = min(H - m - 0.06, 0.3 + 0.08 * lvl)
    by0 = m + 0.06
    bx, bz = w * 0.38, front - 0.04
    b.box((bx, by0 + bh / 2, bz), (0.012, bh, 0.06), RED)
    n = max(3, int(bh / 0.06))
    for k in range(n):
        b.box((bx, by0 + 0.02 + k * (bh - 0.03) / n, bz), (0.016, (bh - 0.03) / n * 0.62, 0.036), LAMP)
    b.box((bx, by0 + bh / 2, bz - 0.031), (0.008, bh, 0.003), LAMP)
    b.box((bx, by0 + bh + 0.006, bz), (0.02, 0.012, 0.066), GOLD)
    b.box((bx, by0 - 0.006, bz), (0.02, 0.012, 0.066), GOLD)
    # The name board on the parapet.
    b.box((0, H + 0.05, front + 0.012), (w * 0.5, 0.05, 0.01), C((0.12, 0.12, 0.14)))
    b.box((0, H + 0.05, front + 0.006), (w * 0.42, 0.022, 0.003), LAMP)
    b.box((0, H + 0.077, front + 0.012), (w * 0.52, 0.006, 0.012), GOLD)
    for sx in (-1, 1):
        b.box((sx * w * 0.18, H + 0.03, front + 0.03), (0.006, 0.04, 0.04), STEEL)
    b.chunk("Guitar")
    guitar = C((0.85, 0.45, 0.15), 0.1, 0.6)
    gy = H + 0.04
    gz = d * 0.1
    prev = b.push((0, gy, gz), 0)
    b.ball((0, 0.1, 0), (0.17, 0.19, 0.035), guitar, segs=16, rings=8)
    b.ball((0, 0.22, 0), (0.13, 0.14, 0.035), guitar, segs=16, rings=8)
    b.cyl((0, 0.13, -0.019), 0.05, 0.004, DARK, segs=12, r=rot(90, 0, 0), smooth=False)
    b.box((0, 0.06, -0.019), (0.05, 0.01, 0.006), C((0.25, 0.15, 0.08)))
    b.box((0, 0.4, -0.004), (0.026, 0.28, 0.018), C((0.25, 0.15, 0.08)))
    b.box((0, 0.56, -0.004), (0.04, 0.06, 0.02), C((0.25, 0.15, 0.08)))
    for k in (-1, 0, 1):
        b.box((k * 0.007, 0.3, -0.0145), (0.0015, 0.48, 0.0015), METAL)
    for k in range(3):
        for sx in (-1, 1):
            b.box((sx * 0.024, 0.54 + k * 0.016, -0.004), (0.01, 0.006, 0.006), METAL)
    b.pop(prev)
    b.box((0, H + 0.02, gz), (0.1, 0.03, 0.04), STEEL)
    for sx in (-1, 1):
        b.box((sx * 0.04, H + 0.1, gz + 0.04), (0.006, 0.16, 0.006), STEEL, r=rot(-15, 0, 0))
    if lvl >= 2:
        _p1_tank(b, -w * 0.32, H + 0.012, d * 0.28, 0.08, 0.08)
        ac_unit(b, w * 0.3, H + 0.012, -d * 0.1, 0.05)
    if lvl >= 3:
        # Spotlights sweeping the sky either side of the guitar.
        for sx in (-1, 1):
            b.box((sx * w * 0.36, H + 0.02, d * 0.25), (0.03, 0.02, 0.03), STEEL)
            b.cyl((sx * w * 0.36, H + 0.03, d * 0.25), 0.026, 0.04, BLACK, segs=8, r=rot(-20, 0, sx * 15))
            b.cyl((sx * w * 0.36, H + 0.03, d * 0.25), 0.02, 0.0415, LAMP, segs=8, r=rot(-20, 0, sx * 15))


def art_deco(b, W, D, H):
    """New York: a stepped limestone Art Deco tower on a granite base, with fluted piers, gold bands, stainless eagles
    at the setbacks, a stepped gold portal under a canopy, and a floodlit stainless sunburst crown with a spire."""
    lvl = _p1_lvl(H)
    tall = H * 1.35 + 0.2
    lime = (0.92, 0.86, 0.74)
    steel = C((0.80, 0.82, 0.85), 0.8, 0.7)
    pier = P("stone", (0.98, 0.94, 0.86))
    tiers = [(W * 0.85, D * 0.8, tall * 0.55), (W * 0.62, D * 0.6, tall * 0.3), (W * 0.4, D * 0.4, tall * 0.15)]
    y = 0.0
    for i, (w, d, h) in enumerate(tiers):
        b.chunk("Tier%d" % i)
        walls(b, 0, 0, w, d, h, WIN("stone", lime), y=y)
        if i < 2:
            _p1_courses(b, 0, 0, w, d, h, y, C((0.97, 0.92, 0.8)), every=3, out=0.003, t=0.007)
        if i == 0:
            b.box((0, 0.022, 0), (w + 0.01, 0.044, d + 0.01), P("stone", (0.42, 0.4, 0.42)), top=GOLD)
        # Piers running up each face, with stepped caps proud of the parapet.
        n = 3 if i < 2 else 2
        for side in range(4):
            span = w if side % 2 == 0 else d
            depth = d if side % 2 == 0 else w
            prev = b.push((0, 0, 0), side * 90)
            for k in range(n):
                px = -span / 2 + span * (k + 0.5) / n if n > 1 else 0
                b.box((px, y + h / 2 + 0.01, -depth / 2 - 0.004), (0.014, h + 0.02, 0.008), pier)
            b.pop(prev)
        y += h
        b.box((0, y + 0.006, 0), (w + 0.012, 0.012, d + 0.012), GOLD)
        b.box((0, y + 0.004, 0), (w - 0.004, 0.008, d - 0.004), GRAVEL)
        if i < 2:
            # Stainless eagles on the corners of the setback.
            for sx in (-1, 1):
                for sz in (-1, 1):
                    b.box((sx * (w / 2 - 0.006), y + 0.024, sz * (d / 2 - 0.006)), (0.014, 0.024, 0.014), steel)
    b.chunk("Crown")
    w, d = tiers[-1][0], tiers[-1][1]
    for k in range(3):
        s = w * (0.8 - k * 0.2)
        b.box((0, y + 0.02 + k * 0.035, 0), (s, 0.035, s), steel)
        if k == 0 or (k == 1 and lvl >= 3):
            # Sunburst arches with lit windows on each face.
            for side in range(4):
                prev = b.push((0, 0, 0), side * 90)
                b.cyl((0, y + 0.0375 + k * 0.035, -s / 2), s * 0.7, 0.003, steel, segs=6, r=rot(-90, 0, 0), smooth=False)
                b.cyl((0, y + 0.0375 + k * 0.035, -s / 2 - 0.002), s * 0.45, 0.003, LAMP, segs=6, r=rot(-90, 0, 0), smooth=False)
                b.pop(prev)
    b.cyl((0, y + 0.12, 0), 0.03, 0.06, steel, segs=8)
    spire(b, 0, y + 0.18, 0, 0.026, 0.25, C((0.85, 0.87, 0.9), 0.8, 0.7), segs=8)
    b.ball((0, y + 0.43, 0), (0.008, 0.008, 0.008), BEACON, segs=6, rings=4)
    b.chunk("Entrance")
    d0 = tiers[0][1]
    zf = -d0 / 2
    for k, (pw, ph) in enumerate(((0.1, 0.16), (0.082, 0.14), (0.064, 0.124))):
        b.box((0, ph / 2, zf - 0.003 - k * 0.002), (pw, ph, 0.006), GOLD if k != 1 else C((0.2, 0.2, 0.22)))
    b.box((0, 0.05, zf - 0.01), (0.05, 0.1, 0.004), GLASS)
    b.box((0, 0.112, zf - 0.011), (0.05, 0.012, 0.002), GOLD)
    b.box((0, 0.17, zf - 0.007), (0.12, 0.01, 0.014), steel)
    b.box((0, 0.163, zf - 0.007), (0.1, 0.004, 0.01), LAMP)
    for sx in (-1, 1):
        b.box((sx * 0.07, 0.08, zf - 0.008), (0.012, 0.03, 0.012), LAMP)


def _p2_level(H):
    """The development level (0-5) a building height from size() stands for."""
    return 5 if H > 1.6 else max(0, min(4, round((H - 0.32) / 0.24)))


def _p2_rows(h, bay=0.11):
    """How many window rows a W wall h tall shows (city_core snaps window walls to whole bays)."""
    return max(1, round(h / bay))


def _p2_bands(b, x, z, w, d, y0, h, mat, out=0.004, t=0.008, every=1, first=1):
    """Thin storey bands around a w x d window wall from y0 to y0 + h, on the lines between its window rows."""
    n = _p2_rows(h)
    for k in range(first, n, every):
        b.box((x, y0 + k * h / n, z), (w + out * 2, t, d + out * 2), mat)


def _p2_corners(b, x, z, w, d, y0, h, mat, s=0.012):
    """Corner boards or pilasters up the four corners of a w x d block."""
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((x + sx * w / 2, y0 + h / 2, z + sz * d / 2), (s, h, s), mat)


def _p2_skirt(b, x, z, w0, d0, w1, d1, y, rise, mat):
    """Four sloped faces from a w0 x d0 rectangle at y up to a smaller w1 x d1 one at y + rise (a lean-to ring)."""
    lo = [(-w0 / 2, -d0 / 2), (w0 / 2, -d0 / 2), (w0 / 2, d0 / 2), (-w0 / 2, d0 / 2)]
    hi = [(-w1 / 2, -d1 / 2), (w1 / 2, -d1 / 2), (w1 / 2, d1 / 2), (-w1 / 2, d1 / 2)]
    for i in range(4):
        j = (i + 1) % 4
        f = b.poly([(x + lo[i][0], y, z + lo[i][1]), (x + lo[j][0], y, z + lo[j][1]),
                    (x + hi[j][0], y + rise, z + hi[j][1]), (x + hi[i][0], y + rise, z + hi[i][1])], mat)
        _face_out(b, f, (x, y, z))


def _p2_horse(b, x, z, coat, face=1):
    """A little standing horse with a mane and tail, facing +X (face=1) or -X."""
    s = face
    mane = C((0.16, 0.10, 0.06))
    b.ball((x, 0.075, z), (0.1, 0.045, 0.036), coat, segs=8, rings=5)
    b.box((x + s * 0.05, 0.1, z), (0.02, 0.05, 0.022), coat, r=rot(0, 0, -30 * s))
    b.ball((x + s * 0.07, 0.125, z), (0.045, 0.022, 0.02), coat, segs=6, rings=4)
    b.box((x + s * 0.046, 0.115, z), (0.03, 0.012, 0.008), mane, r=rot(0, 0, -50 * s))
    b.box((x + s * 0.058, 0.142, z), (0.004, 0.012, 0.012), coat)
    for lx in (-0.035, 0.035):
        for lz in (-0.01, 0.01):
            b.box((x + lx, 0.03, z + lz), (0.008, 0.06, 0.008), coat)
    b.box((x - s * 0.055, 0.07, z), (0.008, 0.04, 0.006), mane, r=rot(0, 0, 20 * s))


def stable(b, W, D, H):
    """Kentucky: a plank horse stable with a green shingle roof, cupola with a weathervane, paddock fence and a horse."""
    lvl = _p2_level(H)
    h, z = H * 0.6, D * 0.15
    w, d = W * 0.9, D * 0.5
    front = z - d / 2
    planks = (0.86, 0.66, 0.46)
    shingle = R("shingles", (0.42, 0.68, 0.48))
    trim = WHITE
    walls(b, 0, z, w, d, h, WIN("planks", planks))
    # A stone footing, white corner boards and a white board between the floors.
    b.box((0, 0.012, z), (w + 0.01, 0.024, d + 0.01), STONE_TRIM)
    _p2_corners(b, 0, z, w, d, 0, h, trim, s=0.012)
    _p2_bands(b, 0, z, w, d, 0, h, trim, out=0.003, t=0.007)
    # The center bay stands forward under its own gable: the hayloft door and hay hood at the top.
    cw, cp = 0.11, 0.022
    b.chunk("Bay")
    b.box((0, h / 2, front - cp / 2), (cw, h, cp), WIN("planks", planks), open_bottom=True)
    for sx in (-1, 1):
        b.box((sx * cw / 2, h / 2, front - cp / 2), (0.01, h, cp + 0.006), trim)
    gl = cp + d / 2
    gable(b, 0, front - cp + gl / 2, h, gl, cw, 0.055, shingle, P("planks", planks), overhang=0.012, along_z=True)
    b.box((0, h - 0.045, front - cp - 0.002), (0.045, 0.055, 0.004), C((0.55, 0.16, 0.12)))
    b.box((0, h - 0.045, front - cp - 0.004), (0.004, 0.055, 0.002), trim)
    b.box((0, h + 0.012, front - cp - 0.018), (0.008, 0.008, 0.04), DARK)
    # A wide center door with white X bracing, and a horseshoe plaque over it.
    b.box((0, 0.05, front - cp - 0.002), (0.07, 0.1, 0.004), C((0.55, 0.16, 0.12)))
    b.box((0, 0.102, front - cp - 0.003), (0.08, 0.008, 0.006), trim)
    for a in (-1, 1):
        b.box((0, 0.05, front - cp - 0.005), (0.006, 0.115, 0.002), trim, r=rot(0, 0, a * 33))
    b.box((0, 0.125, front - cp - 0.003), (0.03, 0.022, 0.004), GOLD)
    b.chunk("Roof")
    rise = D * 0.22
    gable(b, 0, z, h, w, d, rise, shingle, P("planks", planks))
    top = h + rise
    # The cupola: a louvered white box, a little hip roof and a weathervane with an arrow.
    b.box((0, top + 0.04, z), (0.05, 0.05, 0.05), trim)
    for side in range(4):
        prev = b.push((0, top + 0.042, z), side * 90)
        b.box((0, 0, -0.026), (0.03, 0.032, 0.003), DARK)
        b.pop(prev)
    hip(b, 0, z, top + 0.065, 0.05, 0.05, 0.03, shingle, overhang=0.008)
    b.cyl((0, top + 0.095, z), 0.004, 0.04, BLACK, segs=6)
    b.box((0, top + 0.13, z), (0.04, 0.004, 0.003), BLACK)
    b.box((0.016, top + 0.13, z), (0.008, 0.012, 0.003), BLACK, r=rot(0, 0, 45))
    b.box((-0.01, top + 0.138, z), (0.016, 0.012, 0.003), BLACK)
    if lvl >= 4:
        for sx in (-1, 1):
            b.cyl((sx * w * 0.5, top - 0.004, z), 0.004, 0.05, BLACK, segs=4)
            b.box((sx * w * 0.5 + 0.012, top + 0.035, z), (0.022, 0.014, 0.002), C((0.85, 0.12, 0.2)) if sx < 0 else GOLD)
    b.chunk("Stalls")
    for sx in (-1, 1):
        x = sx * W * 0.28
        # Dutch stall doors: dark leaves split in two, white frame and X bracing on the lower half.
        b.box((x, 0.05, front - 0.002), (0.064, 0.104, 0.004), trim)
        b.box((x, 0.026, front - 0.004), (0.054, 0.046, 0.002), C((0.55, 0.16, 0.12)))
        b.box((x, 0.077, front - 0.004), (0.054, 0.046, 0.002), C((0.24, 0.14, 0.08)))
        b.box((x, 0.026, front - 0.0055), (0.004, 0.064, 0.0015), trim, r=rot(0, 0, 50))
        b.box((x, 0.108, front - 0.012), (0.074, 0.006, 0.022), shingle)
    b.chunk("Paddock")
    fence(b, 0, -D * 0.42, W * 0.9, h=0.04, mat=WHITE, posts=7)
    fence(b, -W * 0.45, -D * 0.25, D * 0.34, h=0.04, mat=WHITE, posts=3, along_x=False)
    fence(b, W * 0.45, -D * 0.25, D * 0.34, h=0.04, mat=WHITE, posts=3, along_x=False)
    b.box((0, 0.003, -D * 0.25), (W * 0.88, 0.006, D * 0.34), C((0.62, 0.50, 0.34)))
    b.chunk("Horse")
    _p2_horse(b, W * 0.1, -D * 0.22, C((0.45, 0.28, 0.16), 0.0, 0.4))
    if lvl >= 3:
        _p2_horse(b, -W * 0.2, -D * 0.33, C((0.92, 0.9, 0.86), 0.0, 0.4), face=-1)
    b.chunk("Hay")
    hay = C((0.88, 0.76, 0.4))
    for k in range(2):
        b.box((-W * 0.3 + k * 0.05, 0.015, -D * 0.12), (0.045, 0.03, 0.03), hay, bevel=0.004)
    if lvl >= 1:
        b.box((-W * 0.275, 0.045, -D * 0.12), (0.045, 0.03, 0.03), hay, bevel=0.004)
    if lvl >= 2:
        # A water trough by the side fence.
        b.box((W * 0.36, 0.014, -D * 0.2), (0.03, 0.028, 0.07), WOOD, bevel=0.003)
        b.box((W * 0.36, 0.0285, -D * 0.2), (0.022, 0.002, 0.062), WATER)


def racing_garage(b, W, D, H):
    """Indiana: a metal racing garage with roll-up doors, a checkered band and flag, tires and a race car."""
    lvl = _p2_level(H)
    x0, z0, w, d = W * 0.12, D * 0.1, W * 0.65, D * 0.6
    front = z0 - d / 2
    walls(b, x0, z0, w, d, H, WIN("metal", (0.92, 0.92, 0.94)))
    # Red corner posts, a dark plinth and gray floor lines give the shed a frame.
    _p2_corners(b, x0, z0, w, d, 0, H, RED, s=0.014)
    _p2_bands(b, x0, z0, w, d, 0, H, C((0.5, 0.52, 0.55), 0.4, 0.4), out=0.003, t=0.006)
    b.box((x0, 0.01, z0), (w + 0.008, 0.02, d + 0.008), DARK)
    flat_roof(b, x0, z0, w, d, H, parapet=0.01, wall=METAL)
    b.chunk("Doors")
    for k in range(2):
        dx = x0 - w * 0.22 + k * w * 0.44
        b.box((dx, 0.055, front - 0.003), (w * 0.36, 0.11, 0.005), P("metal", (0.7, 0.72, 0.75)))
        for r_ in range(4):
            b.box((dx, 0.022 + r_ * 0.024, front - 0.0058), (w * 0.36, 0.004, 0.002), C((0.55, 0.57, 0.6), 0.4, 0.4))
        b.box((dx, 0.114, front - 0.006), (w * 0.38, 0.008, 0.008), RED)
        b.box((dx, 0.128, front - 0.003), (0.05, 0.014, 0.004), WHITE)
        b.box((dx, 0.128, front - 0.0052), (0.012, 0.009, 0.001), RED if k else C((0.15, 0.3, 0.75)))
    # The checkered band: black squares on a white strip under the parapet.
    sq = w / 12
    b.box((x0, H - 0.025 - sq / 2, front - 0.002), (w, sq * 2, 0.004), WHITE)
    for a in range(12):
        for c2 in range(2):
            if (a + c2) % 2 == 0:
                b.box((x0 - w / 2 + (a + 0.5) * sq, H - 0.025 - c2 * sq, front - 0.0045), (sq, sq, 0.002), BLACK)
    b.chunk("Control")
    # Race control: a glazed box hung out from the floor under the checkers, white slabs above and below.
    cy, ch, cd = H - 0.025 - sq * 2 - 0.1, 0.08, 0.05
    if cy > 0.13:
        b.box((x0, cy + ch / 2, front - cd / 2), (w * 0.72, ch, cd), GLASS_LIGHT, open_bottom=True)
        b.box((x0, cy - 0.005, front - cd / 2), (w * 0.76, 0.01, cd + 0.01), WHITE)
        b.box((x0, cy + ch + 0.006, front - cd / 2 - 0.002), (w * 0.8, 0.012, cd + 0.016), WHITE)
        b.box((x0, cy + ch + 0.006, front - cd - 0.0065), (w * 0.8, 0.004, 0.002), RED)
        for k in range(5):
            b.box((x0 - w * 0.36 + k * w * 0.18, cy + ch / 2, front - cd - 0.001), (0.004, ch, 0.004), WHITE)
    b.chunk("Flag")
    fx, fz = x0 + w * 0.4, z0 - d * 0.2
    b.cyl((fx, H, fz), 0.008, 0.18, METAL, segs=8)
    b.ball((fx, H + 0.182, fz), (0.012, 0.012, 0.012), GOLD, segs=6, rings=4)
    b.box((fx + 0.044, H + 0.154, fz), (0.064, 0.048, 0.002), WHITE)
    for a in range(4):
        for c2 in range(3):
            if (a + c2) % 2 == 0:
                b.box((fx + 0.02 + a * 0.016, H + 0.17 - c2 * 0.016, fz), (0.016, 0.016, 0.004), BLACK)
    # Track floodlights on the back corners of the roof and an air handler.
    for sx in (-1, 1):
        lx, lz = x0 + sx * (w / 2 - 0.03), z0 + d / 2 - 0.03
        b.cyl((lx, H, lz), 0.008, 0.11, STEEL, segs=6)
        b.box((lx, H + 0.115, lz), (0.05, 0.026, 0.008), DARK)
        b.box((lx, H + 0.115, lz - 0.0045), (0.044, 0.02, 0.002), LAMP)
    ac_unit(b, x0 - w * 0.2, H + 0.008, z0 + d * 0.1, 0.06)
    if lvl >= 2:
        # A tall sponsor sign on the front corner.
        sh = min(H * 0.6, 0.6)
        b.box((x0 + w / 2 + 0.012, H - 0.06 - sh / 2, front + 0.03), (0.01, sh, 0.05), RED)
        b.box((x0 + w / 2 + 0.018, H - 0.06 - sh / 2, front + 0.03), (0.002, sh * 0.85, 0.03), WHITE)
    b.chunk("Pit")
    # The pit lane in front of the doors, with a white edge line and a tool chest.
    b.box((x0, 0.003, front - 0.06), (w, 0.006, 0.11), C((0.25, 0.25, 0.27)))
    b.box((x0, 0.0065, front - 0.112), (w, 0.001, 0.006), WHITE)
    b.box((x0 + w * 0.47, 0.03, front - 0.02), (0.03, 0.06, 0.025), RED, bevel=0.002)
    b.box((x0 + w * 0.47, 0.062, front - 0.02), (0.032, 0.004, 0.027), DARK)
    b.chunk("Car")
    _race_car(b, -W * 0.3, -D * 0.25, 1.0)
    if lvl >= 3:
        prev = b.push((x0 + w * 0.2, 0, front - 0.06), 90)
        _race_car(b, 0, 0, 0.9, C((0.12, 0.3, 0.8), 0.3, 0.7))
        b.pop(prev)
    b.chunk("Tires")
    for k in range(3):
        b.cyl((-W * 0.38, k * 0.016, D * 0.25), 0.04, 0.015, BLACK, segs=10)
    if lvl >= 1:
        for k in range(2):
            b.cyl((-W * 0.38, k * 0.016, D * 0.25 - 0.05), 0.04, 0.015, BLACK, segs=10)
        b.cyl((-W * 0.38, 0.032, D * 0.25 - 0.05), 0.04, 0.015, RED, segs=10)


def _race_car(b, x, z, s, red=None):
    red = red or C((0.85, 0.1, 0.1), 0.3, 0.7)
    b.box((x, 0.022 * s, z), (0.04 * s, 0.018 * s, 0.15 * s), red, bevel=0.004)
    b.box((x, 0.034 * s, z + 0.01 * s), (0.026 * s, 0.014 * s, 0.03 * s), BLACK)
    b.box((x, 0.022 * s, z - 0.08 * s), (0.07 * s, 0.006 * s, 0.018 * s), red)
    b.box((x, 0.045 * s, z + 0.07 * s), (0.06 * s, 0.006 * s, 0.018 * s), red)
    for wx in (-1, 1):
        for wz in (-0.05, 0.05):
            b.cyl((x + wx * 0.03 * s - 0.006 * wx, 0.016 * s, z + wz * s), 0.03 * s, 0.014 * s, BLACK, segs=10, r=rot(0, 0, 90))


def chicago_towers(b, W, D, H):
    """Illinois: a bundled-tube black skyscraper of stepped heights with twin antennas."""
    # Nine tubes stepping down like the real one: two full height, three at ~83%, two at ~61%, two at ~46%.
    t0 = H * 1.3 + 0.15
    steps_ = {0: t0, 1: t0 * 0.83, 2: t0 * 0.61, 3: t0 * 0.46}
    plan = {(0, 2): 1, (1, 2): 1, (2, 2): 3, (0, 1): 0, (1, 1): 0, (2, 1): 1, (0, 0): 3, (1, 0): 2, (2, 0): 2}
    cell = W * 0.27
    cz_ = cell * 0.85
    frame = C((0.07, 0.07, 0.08), 0.4, 0.5)
    for (i, j), k in plan.items():
        h = steps_[k]
        x, z = (i - 1) * cell, (j - 1) * cz_
        b.chunk("Tube%d%d" % (i, j))
        walls(b, x, z, cell, cz_, h, mat_dark_glass())
        # Black corner columns, mechanical belts every 0.33 and a black cap with a gravel inset.
        _p2_corners(b, x, z, cell, cz_, 0, h, frame, s=0.008)
        for m in range(1, int((h - 0.05) / 0.33) + 1):
            b.box((x, m * 0.33, z), (cell + 0.006, 0.022, cz_ + 0.006), frame)
        b.box((x, h + 0.008, z), (cell, 0.016, cz_), frame)
        if k == 0:
            b.box((x + cell * 0.1, h + 0.04, z + cz_ * 0.1), (cell * 0.5, 0.05, cz_ * 0.5), frame)
    b.chunk("Antennas")
    top = t0 + 0.016
    for ax in (-0.03, 0.03):
        b.cyl((ax, top, 0), 0.018, 0.07, frame, segs=8)
        b.cyl((ax, top + 0.07, 0), 0.01, 0.16, C((0.92, 0.92, 0.92), 0.5, 0.5), segs=6)
        b.cyl((ax, top + 0.23, 0), 0.006, 0.1, C((0.92, 0.92, 0.92), 0.5, 0.5), segs=6)
        b.cyl((ax, top + 0.15, 0), 0.016, 0.008, RED, segs=6)
        b.ball((ax, top + 0.334, 0), (0.014, 0.014, 0.014), BEACON, segs=6, rings=4)
    b.box((0, top + 0.12, 0), (0.06, 0.004, 0.004), frame)
    b.chunk("Lobby")
    # A granite plinth round the base and a glazed lobby with a black canopy on the front.
    front = -1.5 * cz_
    b.box((0, 0.015, 0), (3 * cell + 0.006, 0.03, 3 * cz_ + 0.006), C((0.3, 0.29, 0.28), 0.1, 0.5))
    b.box((0, 0.06, front - 0.002), (W * 0.46, 0.06, 0.004), GLASS_LIGHT)
    for k in range(5):
        b.box((-W * 0.23 + k * W * 0.46 / 4, 0.06, front - 0.004), (0.004, 0.06, 0.003), frame)
    b.box((0, 0.094, front - 0.006), (W * 0.54, 0.008, 0.012), frame)
    b.box((0, 0.045, front - 0.0045), (0.04, 0.03, 0.002), GOLD)


def mat_dark_glass():
    from city_core import mat_name
    return mat_name("O", "office", (0.42, 0.44, 0.5))


def lighthouse(b, W, D, H):
    """Atlantic: a striped lighthouse with a gallery and lantern beside a clapboard keeper's cottage on the rocks."""
    lvl = _p2_level(H)
    white = (0.97, 0.97, 0.95)
    red_roof = R("shingles", (0.95, 0.42, 0.36))
    b.chunk("Cottage")
    cx, cz, cw, cd = W * 0.25, D * 0.05, W * 0.4, D * 0.5
    walls(b, cx, cz, cw, cd, 0.2, WIN("clapboard", white))
    b.box((cx, 0.01, cz), (cw + 0.008, 0.02, cd + 0.008), STONE_TRIM)
    _p2_corners(b, cx, cz, cw, cd, 0, 0.2, WHITE, s=0.01)
    b.box((cx, 0.2 - 0.005, cz), (cw + 0.008, 0.01, cd + 0.008), WHITE)
    gable(b, cx, cz, 0.2, cw, cd, D * 0.2, red_roof, P("clapboard", white))
    chimney(b, cx + W * 0.12, 0.25, D * 0.12, 0.03, 0.06)
    cf = cz - cd / 2
    door(b, cx, cf, 0.034, 0.07, frame=WHITE, leaf=C((0.15, 0.3, 0.55)))
    b.box((cx, 0.088, cf - 0.02), (0.07, 0.006, 0.04), red_roof, r=rot(-12, 0, 0))
    for sx in (-1, 1):
        b.box((cx + sx * 0.03, 0.043, cf - 0.035), (0.006, 0.086, 0.006), WHITE)
    steps(b, cx, cf, 0.06, n=2, rise=0.008, run=0.01)
    # A covered passage from the cottage to the tower door.
    b.box((-W * 0.04, 0.05, cz - cd * 0.1), (W * 0.2, 0.1, 0.06), WIN("clapboard", white), open_bottom=True)
    gable(b, -W * 0.04, cz - cd * 0.1, 0.1, W * 0.2, 0.06, 0.03, red_roof, P("clapboard", white), overhang=0.01, thick=0.008, ridge_cap=False)
    b.chunk("Tower")
    x, dia, top = -W * 0.2, W * 0.32, H * 1.3 + 0.2
    b.cyl((x, 0, 0), dia * 1.25, 0.05, P("stone", (0.8, 0.78, 0.74)), segs=8, smooth=False)
    b.cyl((x, 0.05, 0), dia * 1.3, 0.008, STONE_TRIM, segs=8, smooth=False)
    stripes = max(4, round(top / 0.24))
    y_ = 0.058
    for k in range(stripes):
        y0, y1 = y_ + (top - y_) * k / stripes, y_ + (top - y_) * (k + 1) / stripes
        d0 = dia * (1 - 0.3 * y0 / top)
        d1 = dia * (1 - 0.3 * y1 / top)
        b.cyl((x, y0, 0), d0, y1 - y0, P("stucco", white) if k % 2 == 0 else C((0.8, 0.14, 0.12)), segs=16, dia_top=d1, cap=k == stripes - 1)
    # The door in the base and small windows climbing the tower face.
    b.box((x, 0.04, -dia * 0.6), (0.04, 0.08, 0.016), STONE_TRIM)
    b.box((x, 0.036, -dia * 0.6 - 0.004), (0.03, 0.07, 0.012), DOOR)
    n_win = int((top - 0.15) / 0.22)
    for k in range(n_win):
        wy = 0.2 + k * 0.22
        r_ = dia / 2 * (1 - 0.3 * wy / top)
        a = math.radians(-90 + (25 if k % 2 else -25))
        prev = b.push((x + math.cos(a) * r_, wy, math.sin(a) * r_), -math.degrees(a) - 90)
        b.box((0, 0, 0), (0.016, 0.026, 0.008), C((0.12, 0.16, 0.22), 0.3, 0.8))
        b.box((0, -0.015, -0.002), (0.022, 0.004, 0.008), WHITE)
        b.pop(prev)
    dt = dia * 0.7
    b.chunk("Lantern")
    # Corbels under the gallery deck, a railing round it, a glazed lantern with mullions and a red dome.
    for k in range(8):
        a = k / 8 * math.tau
        b.box((x + math.cos(a) * dt * 0.58, top - 0.012, math.sin(a) * dt * 0.58), (0.012, 0.024, 0.012), DARK)
    b.cyl((x, top, 0), dt * 1.5, 0.014, DARK, segs=16)
    for k in range(12):
        a = k / 12 * math.tau
        b.box((x + math.cos(a) * dt * 0.72, top + 0.03, math.sin(a) * dt * 0.72), (0.004, 0.035, 0.004), BLACK)
    b.cyl((x, top + 0.045, 0), dt * 1.5, 0.004, BLACK, segs=16)
    b.cyl((x, top + 0.014, 0), dt * 0.8, 0.08, C((1.0, 0.95, 0.7), 0.0, 0.9), segs=12)
    for k in range(6):
        a = k / 6 * math.tau
        b.box((x + math.cos(a) * dt * 0.4, top + 0.054, math.sin(a) * dt * 0.4), (0.005, 0.08, 0.005), BLACK)
    b.ball((x, top + 0.05, 0), (dt * 0.5, 0.04, dt * 0.5), LAMP, segs=10, rings=6)
    b.cyl((x, top + 0.09, 0), dt * 0.9, 0.006, BLACK, segs=12)
    b.ball((x, top + 0.094, 0), (dt * 0.95, dt * 0.7, dt * 0.95), RED, segs=16, rings=8, half=True)
    b.ball((x, top + 0.094 + dt * 0.35, 0), (0.016, 0.016, 0.016), BLACK, segs=6, rings=4)
    b.cyl((x, top + 0.094 + dt * 0.35, 0), 0.004, 0.04, BLACK, segs=4)
    b.chunk("Rocks")
    rock = C((0.52, 0.52, 0.5), 0, 0.2)
    for i, (rx, rz, s) in enumerate(((-W * 0.42, -D * 0.3, 0.07), (-W * 0.05, -D * 0.38, 0.05), (W * 0.42, D * 0.35, 0.06),
                                     (-W * 0.38, D * 0.3, 0.05), (-W * 0.33, -D * 0.36, 0.035), (W * 0.36, D * 0.3, 0.035))):
        b.ball((rx, s * 0.25, rz), (s, s * 0.6, s * 0.8), rock, segs=7, rings=5)
    # A path of stepping stones from the cottage door to the front.
    for k in range(2):
        b.box((cx + (k % 2) * 0.012 - 0.006, 0.003, cf - 0.045 - k * 0.04), (0.035, 0.006, 0.025), STONE_TRIM, bevel=0.003)
    b.chunk("Boat")
    if lvl >= 1:
        # A little red rowboat pulled up on the shore, upside down beside the oars.
        bx, bz = W * 0.36, -D * 0.33
        b.ball((bx, 0.004, bz), (0.11, 0.05, 0.045), C((0.85, 0.2, 0.15)), segs=8, rings=4, half=True)
        b.box((bx, 0.012, bz - 0.032), (0.08, 0.004, 0.006), WOOD, r=rot(0, 8, 0))
    if lvl >= 2:
        flagpole(b, cx - cw * 0.35, 0, cf - 0.05, 0.16, C((0.15, 0.25, 0.6)))
    if lvl >= 3:
        fence(b, cx + cw * 0.1, -D * 0.4, cw * 0.7, h=0.03, mat=WHITE, posts=6)


def cottage(b, W, D, H):
    """Ventnor: a pale blue clapboard beach cottage with a shake roof, a front porch, a picket fence and a beach umbrella."""
    lvl = _p2_level(H)
    h, z = H * 0.8, D * 0.15
    w, d = W * 0.7, D * 0.5
    blue = (0.66, 0.84, 0.94)
    shakes = R("shakes", (0.82, 0.62, 0.44))
    b.box((0, 0.006, -D * 0.2), (W * 0.95, 0.012, D * 0.5), C((0.93, 0.85, 0.62)))
    walls(b, 0, z, w, d, h, WIN("clapboard", blue))
    # White corner boards, a white board at every floor and a white frieze under the eaves.
    _p2_corners(b, 0, z, w, d, 0, h, WHITE, s=0.012)
    _p2_bands(b, 0, z, w, d, 0, h, WHITE, out=0.003, t=0.006)
    b.box((0, h - 0.006, z), (w + 0.008, 0.012, d + 0.008), WHITE)
    b.chunk("Roof")
    rise = D * 0.24
    gable(b, 0, z, h, w, d, rise, shakes, P("clapboard", blue))
    chimney(b, W * 0.22, h + D * 0.1, z + D * 0.05, 0.035, D * 0.2)
    # A gabled dormer on the front slope.
    dz = z - d * 0.3
    dh = h + 0.03
    b.box((-W * 0.12, dh + 0.03, dz), (0.07, 0.06, 0.05), WIN("clapboard", blue), open_bottom=True)
    gable(b, -W * 0.12, dz, dh + 0.06, 0.05, 0.07, 0.03, shakes, P("clapboard", blue), overhang=0.008, thick=0.008, along_z=True, ridge_cap=False)
    if lvl >= 2:
        # A widow's walk railing on the ridge.
        wy = h + rise + 0.018
        b.box((W * 0.02, wy, z), (w * 0.4, 0.004, 0.05), WHITE)
        for sx in (-1, 1):
            b.box((W * 0.02 + sx * w * 0.2, wy - 0.012, z), (0.006, 0.03, 0.05), WHITE)
    b.chunk("Porch")
    pz = z - d / 2
    b.box((0, 0.012, pz - 0.04), (W * 0.6, 0.024, 0.08), WOOD)
    for k in range(4):
        b.box((-W * 0.28 + k * W * 0.56 / 3, 0.06, pz - 0.075), (0.01, 0.1, 0.01), WHITE)
    b.box((0, 0.106, pz - 0.075), (W * 0.58, 0.01, 0.012), WHITE)
    b.box((0, 0.118, pz - 0.04), (W * 0.64, 0.008, 0.095), shakes, r=rot(-8, 0, 0))
    for sx in (-1, 1):
        b.box((sx * W * 0.19, 0.045, pz - 0.078), (W * 0.17, 0.004, 0.003), WHITE)
    steps(b, 0, pz - 0.08, 0.06, n=2, rise=0.012, run=0.012, mat=WOOD)
    door(b, 0, pz, 0.034, 0.075, frame=WHITE, leaf=C((0.95, 0.85, 0.3)), y=0.024)
    # Flower boxes under the porch windows.
    for sx in (-1, 1):
        b.box((sx * W * 0.14, 0.055, pz - 0.006), (0.044, 0.012, 0.01), C((0.95, 0.4, 0.55)))
    b.chunk("Beach")
    if lvl >= 3:
        # A surfboard leaning on the side wall.
        b.box((w / 2 + 0.012, 0.078, z - d * 0.2), (0.008, 0.15, 0.03), C((0.98, 0.6, 0.2)), r=rot(0, 0, -6))
    ux, uz = W * 0.32, -D * 0.33
    b.cyl((ux, 0, uz), 0.006, 0.13, WHITE, segs=6)
    for k in range(8):
        a = k * 45
        prev = b.push((ux, 0.13, uz), a)
        b.poly([(0, 0.02, 0), (0.075 * math.cos(math.radians(22.5)), -0.01, 0.075 * math.sin(math.radians(22.5))), (0.075 * math.cos(math.radians(-22.5)), -0.01, 0.075 * math.sin(math.radians(-22.5)))],
               RED if k % 2 == 0 else WHITE)
        b.pop(prev)
    b.box((ux - 0.05, 0.012, uz + 0.01), (0.03, 0.004, 0.07), C((0.25, 0.5, 0.85)), r=rot(-20, 0, 0))
    fence(b, W * 0.1, -D * 0.47, W * 0.5, h=0.03, mat=WHITE, posts=8)


def gardens(b, W, D, H):
    """Marvin Gardens: a white-framed Victorian glasshouse with flower beds, hedges and a gazebo."""
    h, z = H * 0.7, D * 0.15
    w, d = W * 0.6, D * 0.45
    glass = mat_name_glass()
    frame = WHITE
    # A palm house of glass tiers stepping in as it grows, each tier white-framed with a glass skirt at its top.
    if h < 0.3:
        tiers = [(1.0, 1.0, h)]
    elif h < 0.5:
        tiers = [(1.0, 1.0, (h - 0.03) * 0.6), (0.78, 0.8, (h - 0.03) * 0.4)]
    else:
        tiers = [(1.0, 1.0, (h - 0.06) * 0.45), (0.8, 0.82, (h - 0.06) * 0.3), (0.62, 0.66, (h - 0.06) * 0.25)]
    y = 0.0
    for n, (fw, fd, th) in enumerate(tiers):
        tw, td = w * fw, d * fd
        b.chunk("Tier%d" % n)
        walls(b, 0, z, tw, td, th, glass, y=y)
        cols = max(2, round(tw / 0.05))
        for k in range(cols + 1):
            x = -tw / 2 + k * tw / cols
            for zz in (z - td / 2 - 0.002, z + td / 2 + 0.002):
                b.box((x, y + th / 2, zz), (0.005, th, 0.004), frame)
        for sx in (-1, 1):
            b.box((sx * tw / 2, y + th / 2, z), (0.006, th, td + 0.006), frame)
        _p2_bands(b, 0, z, tw, td, y, th, frame, out=0.003, t=0.005)
        b.box((0, y + th - 0.004, z), (tw + 0.012, 0.008, td + 0.012), frame)
        y += th
        if n + 1 < len(tiers):
            nw, nd = w * tiers[n + 1][0], d * tiers[n + 1][1]
            _p2_skirt(b, 0, z, tw, td, nw, nd, y, 0.03, glass)
            y += 0.03
    b.chunk("Roof")
    rise = td * 0.42
    gable(b, 0, z, y, tw, td, rise, glass, glass, overhang=0.008, thick=0.006)
    for k in range(cols + 1):
        x = -tw / 2 + k * tw / cols
        b.box((x, y + rise * 0.5 + 0.004, z), (0.005, 0.006, td * 0.02 + 0.004), frame)
    b.box((0, y + rise + 0.01, z), (tw + 0.02, 0.012, 0.012), frame)
    # Cresting finials on the ridge ends and a tall one in the middle.
    for sx in (-1, 1):
        b.ball((sx * tw / 2, y + rise + 0.022, z), (0.012, 0.012, 0.012), frame, segs=6, rings=4)
    b.cyl((0, y + rise + 0.016, z), 0.01, 0.025, frame, segs=6, dia_top=0.002)
    # Double doors with a white pediment on the front.
    fz = z - d / 2
    b.box((0, 0.045, fz - 0.003), (0.05, 0.09, 0.004), frame)
    b.box((0, 0.04, fz - 0.0055), (0.04, 0.078, 0.002), C((0.30, 0.55, 0.45)))
    pediment(b, 0, fz - 0.004, 0.09, 0.06, 0.02, depth=0.008, mat=frame)
    b.box((0, 0.003, fz - 0.03), (0.04, 0.006, 0.05), C((0.72, 0.62, 0.5)))
    b.chunk("Beds")
    flowers = [(0.95, 0.35, 0.45), (0.98, 0.85, 0.25), (0.65, 0.40, 0.85), (0.95, 0.55, 0.2)]
    for n in range(4):
        bx = (n - 1.5) * W * 0.2
        b.box((bx, 0.012, -D * 0.32), (0.08, 0.024, 0.06), C((0.35, 0.24, 0.16)))
        for k in range(3):
            b.ball((bx - 0.025 + k * 0.025, 0.032, -D * 0.32), (0.026, 0.02, 0.04), C(flowers[(n + k) % 4]), segs=6, rings=4)
    hedge(b, 0, -D * 0.44, W * 0.9, 0.025, 0.025)
    b.chunk("Gazebo")
    gx, gz = W * 0.36, D * 0.3
    b.cyl((gx, 0, gz), 0.12, 0.014, WHITE, segs=8, smooth=False)
    for k in range(8):
        a = k / 8 * math.tau
        b.box((gx + math.cos(a) * 0.05, 0.06, gz + math.sin(a) * 0.05), (0.006, 0.1, 0.006), WHITE)
    b.cyl((gx, 0.03, gz), 0.104, 0.004, WHITE, segs=8, smooth=False)
    b.cyl((gx, 0.104, gz), 0.112, 0.008, WHITE, segs=8, smooth=False)
    b.cyl((gx, 0.11, gz), 0.14, 0.05, R("seam", (0.88, 0.98, 0.98)), segs=8, dia_top=0.004, smooth=False)
    b.ball((gx, 0.163, gz), (0.012, 0.012, 0.012), WHITE, segs=6, rings=4)


def mat_name_glass():
    from city_core import mat_name
    return mat_name("O", "office", (0.80, 0.96, 0.92))


def surf_motel(b, W, D, H):
    """Pacific: a two-tone stucco surf motel with an open walkway on each floor, palms, a pool and a neon sign."""
    lvl = _p2_level(H)
    z, w, d = D * 0.18, W * 0.85, D * 0.42
    teal = (0.45, 0.80, 0.80)
    pink = P("stucco", (0.96, 0.62, 0.66))
    front = z - d / 2
    walls(b, 0, z, w, d, H, WIN("stucco", teal))
    cornice(b, 0, z, w, d, H + 0.01, WHITE, out=0.01, h=0.02)
    flat_roof(b, 0, z, w, d, H + 0.01, parapet=0.01, wall=WHITE)
    if lvl >= 1:
        for k, ax in enumerate((-w * 0.25, w * 0.15)):
            ac_unit(b, ax, H + 0.018, z + d * 0.15, 0.045)
    b.chunk("Fins")
    # Pink end fins frame the walkways, and a vertical neon MOTEL blade hangs off the left one.
    for sx in (-1, 1):
        b.box((sx * (w / 2 + 0.006), (H + 0.01) / 2, z - 0.03), (0.012, H + 0.01, d + 0.06), pink)
        b.box((sx * (w / 2 + 0.006), H + 0.014, z - 0.03), (0.016, 0.008, d + 0.064), WHITE)
    bx_ = -w / 2 - 0.018
    bh = min(H - 0.12, 0.42)
    by = H - 0.04 - bh / 2
    b.box((bx_, by, front - 0.03), (0.012, bh, 0.05), C((0.95, 0.4, 0.55)))
    b.box((bx_ - 0.007, by, front - 0.03), (0.002, bh - 0.012, 0.04), WHITE)
    n_let = max(2, min(5, int(bh / 0.07)))
    for k in range(n_let):
        b.box((bx_ - 0.009, by + bh / 2 - (k + 0.5) * bh / n_let, front - 0.03), (0.003, bh / n_let * 0.6, 0.026), LAMP)
    b.chunk("Walkways")
    doors = [C((0.98, 0.55, 0.15)), C((0.98, 0.85, 0.3)), C((0.95, 0.4, 0.55)), C((0.25, 0.6, 0.85))]
    y = 0.11
    f = 1
    while y < H - 0.05:
        b.box((0, y, front - 0.025), (w + 0.01, 0.008, 0.05), WHITE)
        b.box((0, y - 0.007, front - 0.049), (w + 0.01, 0.006, 0.003), C((0.95, 0.4, 0.55)))
        b.box((0, y + 0.03, front - 0.048), (w + 0.01, 0.004, 0.004), WHITE)
        for k in range(9):
            b.box((-w / 2 + k * w / 8, y + 0.015, front - 0.048), (0.003, 0.03, 0.003), WHITE)
        for k in range(5):
            b.box((-w * 0.4 + k * w * 0.2, y + 0.04, front - 0.002), (0.022, 0.066, 0.004), doors[(k + f) % 4])
        y += 0.11
        f += 1
    if H > 0.2:
        for px in (-w * 0.2, w * 0.2):
            b.box((px, (y - 0.11) / 2, front - 0.047), (0.006, y - 0.11, 0.006), WHITE)
    for k in range(5):
        b.box((-w * 0.4 + k * w * 0.2, 0.04, front - 0.003), (0.022, 0.07, 0.004), doors[k % 4])
    b.chunk("Pool")
    px_, pz_, pw, pd = W * 0.05, -D * 0.28, W * 0.44, D * 0.15
    b.box((px_, 0.003, pz_), (W * 0.5, 0.006, D * 0.2), C((0.93, 0.88, 0.78)))
    for sx in (-1, 1):
        b.box((px_ + sx * (pw / 2 + 0.006), 0.008, pz_), (0.012, 0.016, pd + 0.024), WHITE)
        b.box((px_, 0.008, pz_ + sx * (pd / 2 + 0.006)), (pw, 0.016, 0.012), WHITE)
    b.box((px_, 0.006, pz_), (pw, 0.006, pd), WATER)
    # A chrome ladder, two loungers and a striped umbrella.
    for lz in (-0.008, 0.008):
        b.box((px_ + pw / 2 - 0.012, 0.022, pz_ + lz), (0.003, 0.024, 0.003), METAL)
    for k, lx in enumerate((-W * 0.12, W * 0.0)):
        b.box((px_ + lx, 0.01, pz_ - pd / 2 - 0.022), (0.03, 0.006, 0.014), WHITE)
        b.box((px_ + lx - 0.018, 0.016, pz_ - pd / 2 - 0.022), (0.012, 0.004, 0.014), C((0.98, 0.55, 0.15)) if k else C((0.25, 0.6, 0.85)), r=rot(0, 0, -40))
    if lvl >= 2:
        ux, uz = px_ + pw * 0.28, pz_ - pd / 2 - 0.02
        b.cyl((ux, 0, uz), 0.004, 0.08, WHITE, segs=4)
        b.cyl((ux, 0.07, uz), 0.075, 0.025, C((0.98, 0.85, 0.3)), segs=8, dia_top=0.004, smooth=False)
    b.chunk("Palms")
    for px in (-W * 0.42, W * 0.42):
        _palm(b, px, -D * 0.34, 0.3)
    if lvl >= 1:
        # Surfboards leaning on the ground floor.
        for k, c in enumerate(((0.98, 0.55, 0.15), (0.25, 0.6, 0.85), (0.98, 0.85, 0.3))[:1 + min(2, lvl)]):
            b.box((w * 0.32 + k * 0.022, 0.05, front - 0.012), (0.016, 0.1, 0.004), C(c), r=rot(-6, 0, 4 - k * 4))
    b.chunk("Sign")
    sx = W * 0.44
    b.cyl((sx, 0, D * 0.4), 0.012, H * 0.6 + 0.12, METAL, segs=8)
    b.box((sx, H * 0.6 + 0.1, D * 0.4), (0.012, 0.09, 0.1), C((0.95, 0.4, 0.55)))
    b.box((sx - 0.007, H * 0.6 + 0.1, D * 0.4), (0.002, 0.03, 0.08), LAMP)


def _palm(b, x, z, h):
    lean = 8
    segs = 5
    px, py = x, 0.0
    for k in range(segs):
        b.cyl((px, py, z), 0.022 - k * 0.002, h / segs + 0.004, C((0.55, 0.42, 0.28)), segs=8, r=rot(0, 0, lean))
        px -= math.sin(math.radians(lean)) * h / segs
        py += math.cos(math.radians(lean)) * h / segs
    for f in range(7):
        prev = b.push((px, py, z), f * 360 / 7)
        b.box((0.045, -0.012, 0), (0.1, 0.004, 0.035), LEAF, r=rot(0, 0, -22))
        b.pop(prev)
    b.ball((px, py - 0.01, z), (0.03, 0.025, 0.03), C((0.45, 0.32, 0.15)), segs=6, rings=4)


def mill(b, W, D, H):
    """North Carolina: a brick textile mill with a glazed sawtooth roof, a stair tower and a banded smokestack."""
    lvl = _p2_level(H)
    h, z = H * 0.7, D * 0.1
    w, d = W * 0.85, D * 0.6
    front = z - d / 2
    walls(b, 0, z, w, d, h, WIN("brick"))
    cornice(b, 0, z, w, d, h + 0.01, P("brick", (1, 1, 1)), out=0.008, h=0.018)
    # Brick piers between the window bays, a stone water table and stone sill courses every other floor.
    b.box((0, 0.012, z), (w + 0.012, 0.024, d + 0.012), STONE_TRIM)
    _p2_bands(b, 0, z, w, d, 0, h, STONE_TRIM, out=0.004, t=0.007, every=2)
    piers = 5
    for k in range(piers):
        b.box((-w / 2 + k * w / (piers - 1), h / 2, front - 0.004), (0.016, h, 0.008), P("brick", (0.92, 0.92, 0.92)))
    # The mill's name on a dark board under the cornice.
    b.box((W * 0.1, h - 0.03, front - 0.006), (w * 0.4, 0.03, 0.006), C((0.12, 0.2, 0.16)))
    b.box((W * 0.1, h - 0.03, front - 0.0095), (w * 0.3, 0.008, 0.002), CREAM)
    if lvl >= 1:
        # A wooden water tank on a steel stand on the roof.
        tx, tz, ty = -w * 0.12, z + d * 0.2, h + 0.01
        for sx in (-1, 1):
            for sz in (-1, 1):
                b.box((tx + sx * 0.022, ty + 0.025, tz + sz * 0.022), (0.006, 0.05, 0.006), STEEL)
        b.cyl((tx, ty + 0.05, tz), 0.07, 0.06, P("planks", (0.62, 0.46, 0.32)), segs=8)
        b.cyl((tx, ty + 0.11, tz), 0.076, 0.03, C((0.30, 0.24, 0.20)), segs=8, dia_top=0.004, smooth=False)
    b.chunk("Sawtooth")
    teeth = 4
    tw = w / teeth
    for k in range(teeth):
        x0 = -w / 2 + k * tw
        # Each tooth: a vertical glazed face on the left, a long slope down to the right.
        prof = [(x0, h + 0.01), (x0 + tw, h + 0.01), (x0, h + 0.01 + tw * 0.55)]
        _tooth(b, prof, z, d)
    b.chunk("StairTower")
    walls(b, -w * 0.3, z - d / 2 - 0.03, 0.08, 0.07, h + 0.08, WIN("brick"))
    hip(b, -w * 0.3, z - d / 2 - 0.03, h + 0.08, 0.08, 0.07, 0.04, SLATE, overhang=0.01)
    door(b, -w * 0.3, z - d / 2 - 0.065, 0.035, 0.07, frame=STONE_TRIM, leaf=C((0.2, 0.3, 0.25)))
    b.chunk("Stack")
    chimney_h = H * 1.4 + 0.2
    cx, cz = W * 0.34, -D * 0.25
    b.box((cx, 0.03, cz), (0.1, 0.06, 0.1), BRICK_PHOTO)
    b.box((cx, 0.064, cz), (0.108, 0.008, 0.108), STONE_TRIM)
    b.cyl((cx, 0.06, cz), 0.075, chimney_h - 0.06, BRICK_PHOTO, segs=12, dia_top=0.055)
    for k in range(1, 4):
        y = chimney_h * k / 4
        b.cyl((cx, y, cz), 0.078 - 0.02 * y / chimney_h, 0.01, STONE_TRIM, segs=12)
    # A corbelled crown flaring out at the top.
    b.cyl((cx, chimney_h - 0.04, cz), 0.057, 0.03, BRICK_PHOTO, segs=12, dia_top=0.068)
    b.cyl((cx, chimney_h - 0.01, cz), 0.068, 0.01, STONE_TRIM, segs=12)
    b.cyl((cx, chimney_h, cz), 0.06, 0.02, DARK, segs=12)
    b.chunk("Dock")
    b.box((W * 0.05, 0.02, front - 0.02), (w * 0.3, 0.04, 0.04), STONE_TRIM)
    b.box((W * 0.05, 0.08, front - 0.004), (w * 0.24, 0.08, 0.006), P("metal", (0.6, 0.62, 0.65)))
    b.box((W * 0.05, 0.13, front - 0.028), (w * 0.32, 0.006, 0.056), R("seam", (0.55, 0.57, 0.6)), r=rot(-8, 0, 0))
    for sx in (-1, 1):
        b.box((W * 0.05 + sx * w * 0.15, 0.085, front - 0.052), (0.006, 0.09, 0.006), STEEL)
    crate = C((0.66, 0.5, 0.3))
    b.box((W * 0.05 - w * 0.08, 0.055, front - 0.022), (0.03, 0.03, 0.03), crate)
    if lvl >= 2:
        b.box((W * 0.05 - w * 0.04, 0.055, front - 0.024), (0.026, 0.03, 0.026), crate)
        b.box((W * 0.05 - w * 0.065, 0.085, front - 0.022), (0.026, 0.026, 0.026), crate)


def _tooth(b, prof, z, d):
    from mathutils import Vector
    (xa, ya), (xb, yb), (xc, yc) = prof
    z0, z1 = z - d / 2, z + d / 2
    glass = GLASS
    slope = R("seam", (0.62, 0.64, 0.66))
    # vertical glazed face (x = xa), slope from (xc, yc) down to (xb, yb), and end triangles.
    f = b.poly([(xa, ya, z0), (xa, ya, z1), (xa, yc, z1), (xa, yc, z0)], glass)
    _face_out(b, f, ((xa + xb) / 2, (ya + yc) / 2, z))
    f = b.poly([(xc, yc, z0), (xc, yc, z1), (xb, yb, z1), (xb, yb, z0)], slope)
    _face_out(b, f, ((xa + xb) / 2, ya, z))
    for zz in (z0, z1):
        f = b.poly([(xa, ya, zz), (xb, yb, zz), (xc, yc, zz)], P("brick"))
        _face_out(b, f, ((xa + xb) / 2, (ya + yc) / 2, z))


def white_house(b, W, D, H):
    """Pennsylvania: a white stone mansion with wings, a portico, a balustraded roof and a flag."""
    lvl = _p2_level(H)
    h = H * 0.75
    w, d = W * 0.95, D * 0.6
    stone = WIN("stone", (0.97, 0.97, 0.95))
    walls(b, 0, 0, w * 0.5, d, h, stone)
    # Rusticated ground course, a white band at every floor and pilasters on the corners.
    b.box((0, 0.012, 0), (w * 0.5 + 0.008, 0.024, d + 0.008), STONE_TRIM)
    _p2_bands(b, 0, 0, w * 0.5, d, 0, h, WHITE, out=0.003, t=0.007)
    _p2_corners(b, 0, 0, w * 0.5, d, 0, h, WHITE, s=0.016)
    wh = h * 0.82
    for sx in (-1, 1):
        wx, wz, ww, wd = sx * w * 0.37, d * 0.08, w * 0.26, d * 0.8
        walls(b, wx, wz, ww, wd, wh, stone)
        b.box((wx, 0.012, wz), (ww + 0.008, 0.024, wd + 0.008), STONE_TRIM)
        _p2_bands(b, wx, wz, ww, wd, 0, wh, WHITE, out=0.003, t=0.007)
        cornice(b, wx, wz, ww, wd, wh, WHITE, out=0.008, h=0.018)
        flat_roof(b, wx, wz, ww, wd, wh, parapet=0.016, wall=P("stone", (0.97, 0.97, 0.95)), hatch=False)
    cornice(b, 0, 0, w * 0.5, d, h + 0.01, WHITE)
    flat_roof(b, 0, 0, w * 0.5, d, h + 0.01, parapet=0.0, hatch=False)
    b.chunk("Balustrade")
    for side in range(4):
        span = w * 0.5 if side % 2 == 0 else d
        depth = d if side % 2 == 0 else w * 0.5
        prev = b.push((0, 0, 0), side * 90)
        n = int(span / 0.028)
        for k in range(n + 1):
            b.box((-span / 2 + k * span / n, h + 0.022, -depth / 2 + 0.006), (0.006, 0.022, 0.006), WHITE)
        b.box((0, h + 0.035, -depth / 2 + 0.006), (span, 0.006, 0.012), WHITE)
        b.pop(prev)
    # Chimneys at the ends of the main block.
    for sx in (-1, 1):
        b.box((sx * w * 0.2, h + 0.045, d * 0.15), (0.03, 0.07, 0.05), P("stone", (0.97, 0.97, 0.95)))
        b.box((sx * w * 0.2, h + 0.083, d * 0.15), (0.036, 0.008, 0.056), WHITE)
    b.chunk("Portico")
    # The north portico: four columns two floors tall carrying an entablature and a pediment over the door.
    ph = min(h * 0.8, 0.26)
    pz, pdp = -d / 2, 0.065
    zc = pz - pdp / 2
    span = w * 0.34
    b.box((0, 0.008, zc), (span + 0.04, 0.016, pdp + 0.02), STONE_TRIM)
    steps(b, 0, zc - pdp / 2 - 0.01, span * 0.6, n=2, rise=0.008, run=0.01)
    columns(b, zc - pdp * 0.25, span, ph, 4, WHITE, y=0.016, entablature=False)
    b.box((0, ph + 0.028, zc), (span + 0.05, 0.024, pdp), WHITE)
    rise = span * 0.2
    pediment(b, 0, zc, ph + 0.04, span + 0.05, rise, pdp, WHITE)
    b.box((0, ph + 0.04 + rise * 0.35, zc - pdp / 2 - 0.001), (0.03, 0.02, 0.002), C((0.85, 0.82, 0.7)))
    door(b, 0, pz, 0.035, 0.075, frame=WHITE, leaf=DOOR, y=0.016)
    b.box((0, ph * 0.55, zc), (0.012, 0.02, 0.012), LAMP)
    b.chunk("Flag")
    flagpole(b, 0, h + 0.01, d * 0.1, 0.2, RED, C((0.15, 0.25, 0.6)))
    b.chunk("Lawn")
    fz = -D * 0.48
    b.cyl((0, 0, fz), 0.1, 0.02, WHITE, segs=16)
    b.cyl((0, 0.002, fz), 0.085, 0.016, WATER, segs=16)
    b.cyl((0, 0.016, fz), 0.03, 0.012, WHITE, segs=8)
    b.cyl((0, 0.02, fz), 0.012, 0.04, WHITE, segs=8)
    b.ball((0, 0.062, fz), (0.016, 0.02, 0.016), WATER, segs=6, rings=4)
    # Clipped shrubs flanking the portico and a low iron fence with stone gate piers along the front.
    for sx in (-1, 1):
        for k in range(2 if lvl >= 2 else 1):
            b.ball((sx * (span / 2 + 0.05 + k * 0.05), 0.022, pz - 0.03), (0.04, 0.044, 0.04), LEAF_DARK, segs=8, rings=5)
    fz2 = -0.288
    for sx in (-1, 1):
        b.box((sx * 0.14, 0.004, fz2), (0.2, 0.008, 0.006), STONE_TRIM)
        b.box((sx * 0.14, 0.03, fz2), (0.2, 0.004, 0.004), BLACK)
        for k in range(6):
            b.box((sx * (0.05 + k * 0.036), 0.018, fz2), (0.003, 0.028, 0.003), BLACK)
        b.box((sx * 0.04, 0.025, fz2), (0.018, 0.05, 0.018), STONE_TRIM)
        b.box((sx * 0.04, 0.054, fz2), (0.022, 0.008, 0.022), WHITE)
    if lvl >= 3:
        for sx in (-1, 1):
            lamp_post(b, sx * 0.22, -0.26, 0.09)


def luxury_tower(b, W, D, H):
    """Park Place: a blue glass luxury tower with white balcony slabs, glass rails and a roof garden with a pool."""
    lvl = _p2_level(H)
    t = H * 1.3 + 0.25
    w, d = W * 0.7, D * 0.7
    glass = mat_name_grid((0.78, 0.88, 1.0))
    walls(b, 0, 0, w, d, t, glass)
    # A pale stone podium round the lobby floor and white fins up the corners.
    b.box((0, 0.065, 0), (w + 0.012, 0.13, d + 0.012), P("stone", (0.92, 0.9, 0.86)), open_bottom=True)
    _p2_corners(b, 0, 0, w, d, 0.13, t - 0.13, WHITE, s=0.02)
    b.chunk("Balconies")
    y = 0.15
    n = 0
    while y < t - 0.05:
        b.box((0, y, 0), (w + 0.04, 0.01, d + 0.04), WHITE, bevel=0.002)
        b.box((0, y + 0.018, 0), (w + 0.04, 0.026, d + 0.04), C((0.7, 0.85, 0.95), 0.2, 0.9), open_bottom=True)
        if n % 3 == 2:
            # Every third floor has planters of greenery along its rails.
            for sz in (-1, 1):
                b.box((0, y + 0.036, sz * (d / 2 + 0.012)), (w * 0.8, 0.012, 0.012), LEAF)
        y += 0.11
        n += 1
    b.chunk("Crown")
    b.box((0, t + 0.006, 0), (w + 0.03, 0.012, d + 0.03), WHITE)
    b.box((0, t + 0.014, 0), (w, 0.006, d), C((0.32, 0.6, 0.3), 0, 0.2))
    b.box((w * 0.15, t + 0.018, -d * 0.1), (w * 0.44, 0.008, d * 0.39), WHITE)
    b.box((w * 0.15, t + 0.0205, -d * 0.1), (w * 0.4, 0.006, d * 0.35), WATER)
    for k in range(3):
        b.box((w * 0.15 - w * 0.12 + k * w * 0.12, t + 0.022, -d * 0.1 - d * 0.28), (0.022, 0.006, 0.045), WHITE)
    for x, z in ((-w * 0.3, d * 0.3), (-w * 0.3, -d * 0.2), (w * 0.3, d * 0.3)):
        tree(b, x, z, 0.08, kind=0, y=t + 0.016)
    b.box((-w * 0.1, t + 0.05, d * 0.2), (w * 0.4, 0.07, d * 0.3), glass)
    b.box((-w * 0.1, t + 0.088, d * 0.2), (w * 0.44, 0.008, d * 0.34), WHITE)
    # A white halo frame standing over the roof garden.
    fh = 0.13
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * (w / 2 + 0.005), t + fh / 2, sz * (d / 2 + 0.005)), (0.014, fh, 0.014), WHITE)
        b.box((sx * (w / 2 + 0.005), t + fh, 0), (0.014, 0.014, d + 0.024), WHITE)
        b.box((0, t + fh, sx * (d / 2 + 0.005)), (w + 0.024, 0.014, 0.014), WHITE)
    if lvl >= 4:
        b.box((0, t + fh + 0.012, -d / 2 - 0.005), (w * 0.5, 0.01, 0.004), LAMP)
    b.chunk("Lobby")
    front = -d / 2 - 0.006
    b.box((0, 0.1, -d / 2 - 0.035), (w * 0.6, 0.008, 0.07), WHITE)
    b.box((0, 0.1, -d / 2 - 0.0705), (w * 0.6, 0.012, 0.002), GOLD)
    b.box((0, 0.045, front - 0.002), (w * 0.4, 0.09, 0.004), GLASS)
    for k in range(5):
        b.box((-w * 0.2 + k * w * 0.1, 0.045, front - 0.004), (0.004, 0.09, 0.003), GOLD)
    b.cyl((0, 0, front - 0.012), 0.04, 0.08, GLASS_LIGHT, segs=8)
    b.cyl((0, 0.08, front - 0.012), 0.044, 0.006, GOLD, segs=8)
    tree(b, -W * 0.4, -D * 0.38, 0.09, kind=2)
    if lvl >= 1:
        tree(b, W * 0.31, -D * 0.38, 0.09, kind=2)
    for sx in (-1, 1):
        b.box((sx * w * 0.36, 0.015, front - 0.03), (0.03, 0.03, 0.03), STONE_TRIM)
        b.ball((sx * w * 0.36, 0.04, front - 0.03), (0.034, 0.03, 0.034), LEAF_DARK, segs=6, rings=4)


def mat_name_grid(c):
    from city_core import mat_name
    return mat_name("G", "grid", c)


def casino(b, W, D, H):
    """Boardwalk: a cream stucco casino with a gilded dome on a drum, red marquee with bulbs, flags and a boardwalk."""
    lvl = _p2_level(H)
    h, w, d = H * 1.1, W * 0.9, D * 0.75
    cream = (0.98, 0.94, 0.84)
    stucco = WIN("stucco", cream)
    # A two-floor podium with a gold cornice; the hotel tower rises from it, set back from the front.
    pod = min(h * 0.55, 0.24)
    walls(b, 0, 0, w, d, pod, stucco)
    b.box((0, 0.012, 0), (w + 0.008, 0.024, d + 0.008), C((0.75, 0.2, 0.18)))
    cornice(b, 0, 0, w, d, pod + 0.012, GOLD, out=0.01, h=0.024)
    flat_roof(b, 0, 0, w, d, pod + 0.012, parapet=0.012, wall=P("stucco", cream), hatch=False)
    tw, td, tz = w * 0.84, d * 0.72, d * 0.12
    b.chunk("Tower")
    th = h - pod - 0.012
    walls(b, 0, tz, tw, td, th, stucco, y=pod + 0.012)
    _p2_corners(b, 0, tz, tw, td, pod + 0.012, th, GOLD, s=0.012)
    _p2_bands(b, 0, tz, tw, td, pod + 0.012, th, P("stucco", (0.93, 0.86, 0.7)), out=0.003, t=0.008, every=2)
    cornice(b, 0, tz, tw, td, h + 0.012, GOLD)
    flat_roof(b, 0, tz, tw, td, h + 0.012, parapet=0.015, wall=P("stucco", cream), hatch=False)
    if th > 0.3:
        # A red neon blade with the name in lights down the tower's front corner.
        bh = min(th - 0.1, 0.6)
        bx, bz, by = -tw / 2 + 0.01, tz - td / 2 - 0.02, h - 0.04 - bh / 2
        b.box((bx, by, bz), (0.01, bh, 0.04), RED)
        b.box((bx, by, bz), (0.014, bh + 0.012, 0.03), GOLD)
        n_let = max(3, min(6, int(bh / 0.06)))
        for k in range(n_let):
            b.box((bx, by + bh / 2 - (k + 0.5) * bh / n_let, bz - 0.0205), (0.02, bh / n_let * 0.6, 0.002), LAMP)
    b.chunk("Dome")
    dome = W * 0.5
    dy = h + 0.012
    b.cyl((0, dy, tz), dome * 0.8, 0.05, P("stucco", cream), segs=16)
    for k in range(10):
        a = k / 10 * math.tau
        b.box((math.cos(a) * dome * 0.4, dy + 0.028, tz + math.sin(a) * dome * 0.4), (0.008, 0.05, 0.008), GOLD)
    b.cyl((0, dy + 0.046, tz), dome * 0.86, 0.006, GOLD, segs=16)
    b.ball((0, h + 0.062, tz), (dome * 0.82, dome * 0.85, dome * 0.82), GOLD, segs=20, rings=10, half=True)
    for k in range(8):
        a = k / 8 * math.tau
        b.box((math.cos(a) * dome * 0.3, h + 0.062 + dome * 0.18, tz + math.sin(a) * dome * 0.3), (0.004, dome * 0.3, 0.004),
              C((0.85, 0.62, 0.2), 0.8, 0.6), r=rot(0, -math.degrees(a), 0) @ rot(0, 0, 0))
    b.cyl((0, h + 0.062 + dome * 0.42, tz), 0.02, 0.03, GOLD, segs=8)
    b.ball((0, h + 0.1 + dome * 0.42, tz), (0.025, 0.025, 0.025), GOLD, segs=8, rings=6)
    b.chunk("Marquee")
    m = min(0.16, pod * 0.8)
    front = -d / 2
    b.box((0, m, front - 0.05), (w * 0.8, 0.06, 0.1), RED, bevel=0.004)
    b.box((0, m + 0.034, front - 0.05), (w * 0.82, 0.008, 0.104), GOLD)
    for k in range(12):
        b.box((-w * 0.38 + k * w * 0.76 / 11, m - 0.034, front - 0.098), (0.01, 0.01, 0.01), LAMP)
        b.box((-w * 0.38 + k * w * 0.76 / 11, m + 0.04, front - 0.098), (0.008, 0.008, 0.008), LAMP)
    b.box((0, m, front - 0.101), (w * 0.6, 0.03, 0.002), GOLD)
    b.box((0, m, front - 0.1025), (w * 0.5, 0.016, 0.002), C((0.75, 0.1, 0.1)))
    columns(b, front - 0.09, w * 0.7, m - 0.03, 4, GOLD, entablature=False)
    shopfront(b, 0, front, w * 0.7, m - 0.04, frame=GOLD, door_x=0)
    b.box((0, 0.004, front - 0.05), (w * 0.3, 0.008, 0.09), C((0.7, 0.08, 0.1)))
    b.chunk("Flags")
    for sx in (-1, 1):
        flagpole(b, sx * w * 0.42, pod + 0.012, -d * 0.4, 0.12, RED if sx < 0 else C((0.15, 0.25, 0.6)))
    b.chunk("Boardwalk")
    b.box((0, 0.006, -D * 0.47), (W, 0.012, 0.1), P("planks", (0.55, 0.40, 0.26)))
    for k in range(5):
        lamp_post(b, -W * 0.45 + k * W * 0.225, -D * 0.53, 0.1)
    if lvl >= 2:
        # Gilded urns with clipped bay trees either side of the entrance.
        for sx in (-1, 1):
            b.cyl((sx * w * 0.45, 0, front - 0.03), 0.026, 0.03, GOLD, segs=8, dia_top=0.032)
            b.ball((sx * w * 0.45, 0.055, front - 0.03), (0.04, 0.05, 0.04), LEAF_DARK, segs=8, rings=5)


BUILDERS = {
    1: diner, 3: row_houses, 6: pagoda, 8: barn, 9: colonial, 11: townhouse, 13: capitol, 14: manor,
    16: church, 18: music_hall, 19: art_deco, 21: stable, 23: racing_garage, 24: chicago_towers, 26: lighthouse,
    27: cottage, 29: gardens, 31: surf_motel, 32: mill, 34: white_house, 37: luxury_tower, 39: casino,
}


def build(index):
    """{"L0": Builder, ..., "L5": Builder} for one property."""
    groups = {}
    for level in range(6):
        W_, D_, H_ = size(index, level)
        b = Builder()
        BUILDERS[index](b, W_, D_, H_)
        groups["L%d" % level] = b
    return groups

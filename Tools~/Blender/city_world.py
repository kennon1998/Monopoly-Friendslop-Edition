"""
The world around the board (CityView.World.cs): boats, the pier's Ferris wheel, rail buffer stops, palms and the
rooftop dressing of the midtown blocks. Exported as World.fbx, together with the groups of city_world_rail.py
(station square, train, waterfront, park, lamps, blimp, skyline roofs).

- Sailboat, Tugboat, Yacht, Ferry: face +Z (the way they sail), waterline at y = 0, about 0.22-0.25 wide and
  0.7-0.9 long like the boxes they replace. "paint" is the hull color the caller passes.
- FerrisBase (A-frame legs, bearings and boarding platform, origin at the foot), FerrisWheel (rims, spokes and
  hub, origin at the hub, turning about Z) and FerrisCabin (origin at the pivot it hangs from, body in "paint").
  Built for a 1.5 radius wheel whose hub is 1.75 above the foot; CityView scales by radius / 1.5.
- Buffers: a buffer stop facing +Z (the track runs on toward +Z), origin on the ground between the rails.
- Palm: 1 unit tall, base at the origin, one chunk (bark, fronds, coconuts) so it is one renderer.
- MidCap0/1 (cornice, parapet and gravel roof over a 1 x 1 footprint, origin at the top of the walls) and MidBase
  (a ground floor shop band over a 1 x 1 footprint) are scaled by (w, 1, d) to fit a block; MidGear0-2 (rooftop
  plant, at true size) sit on top.
"""
import math
from city_core import Builder, rot
from city_parts import *

PAINT_HULL = PAINT
DECK = C((0.62, 0.45, 0.30), 0.0, 0.35)
ANTIFOUL = C((0.55, 0.13, 0.11), 0.0, 0.3)
SAIL = C((0.97, 0.96, 0.92), 0.0, 0.2)
TINT = C((0.10, 0.16, 0.24), 0.5, 0.9)
YELLOW = C((0.96, 0.76, 0.16), 0.2, 0.5)
ORANGE = C((0.98, 0.45, 0.10), 0.0, 0.4)
RIM = C((0.95, 0.30, 0.35), 0.3, 0.5)
FRAME = C((0.92, 0.92, 0.95), 0.4, 0.5)
BUFFER_RED = C((0.80, 0.15, 0.12), 0.2, 0.5)
BARK = C((0.55, 0.45, 0.33), 0.0, 0.1)
BARK_RING = C((0.45, 0.36, 0.26), 0.0, 0.1)
FROND = C((0.22, 0.55, 0.20), 0.0, 0.2)
FROND_DARK = C((0.16, 0.44, 0.17), 0.0, 0.2)
COCONUT = C((0.36, 0.25, 0.14), 0.0, 0.2)
BULB = E((1.0, 0.86, 0.45))


# ---- helpers ----

def tri2(b, p1, p2, p3, mat):
    """A two-sided triangle (a sail, a frond half)."""
    b.poly((p1, p2, p3), mat)
    b.poly((p3, p2, p1), mat)


def outline(w, l, bow, n=5, z=0.0, stern=0.8):
    """Deck outline [(x, z)] of a hull l long, w wide: a transom aft (-Z), straight sides, a curved bow to +Z."""
    hw, z0, zb = w / 2, z - l / 2, z + l / 2 - bow
    right = [(hw * stern, z0), (hw, z0 + 0.08 * l)]
    right += [(hw * (1 - (i / n) ** 2), zb + bow * i / n) for i in range(n)]
    left = [(-x, zz) for x, zz in reversed(right)]
    return right + [(0.0, z + l / 2)] + left


def scaled(pts, sx, sz=1.0, z=0.0):
    return [(x * sx, (zz - z) * sz + z) for x, zz in pts]


def hull(b, w, l, bow, deck_y, z=0.0, rail=WHITE, deck=DECK, draft=0.03):
    """Antifouled bottom, painted topsides with a rub rail, and the deck on top."""
    top = outline(w, l, bow, z=z)
    water = scaled(top, 0.93, 0.97, z)
    b.loft(scaled(top, 0.6, 0.85, z), water, -draft, 0.006, ANTIFOUL)
    b.loft(water, top, 0.006, deck_y, PAINT_HULL, cap=deck)
    b.loft(scaled(top, 1.0, 1.0, z), scaled(top, 1.03, 1.015, z), deck_y - 0.014, deck_y - 0.004, rail)


def windows(b, cx, y, cz, w, h, d, glass=TINT):
    """A glass band around a deckhouse (slightly proud of it)."""
    b.box((cx, y, cz), (w + 0.004, h, d + 0.004), glass)


# ---- boats ----

def sailboat():
    b = Builder()
    hull(b, 0.22, 0.8, 0.26, 0.06, z=0.04)
    # Cabin trunk with port lights, a cockpit aft of it.
    b.prism([(-0.065, -0.17), (0.065, -0.17), (0.06, 0.03), (0.03, 0.08), (-0.03, 0.08), (-0.06, 0.03)], 0.06, 0.105, WHITE)
    windows(b, 0, 0.085, -0.06, 0.12, 0.016, 0.12)
    b.box((0, 0.064, -0.25), (0.14, 0.008, 0.14), C((0.85, 0.85, 0.82)))
    b.cyl((0, 0.06, -0.27), 0.03, 0.04, BLACK, segs=8)  # wheel pedestal
    # Rig: mast, boom, mainsail and jib, a pennant at the top.
    b.cyl((0, 0.06, 0.05), 0.014, 0.62, METAL, segs=8)
    b.box((0, 0.135, -0.13), (0.01, 0.01, 0.36), METAL)
    tri2(b, (0, 0.145, 0.045), (0, 0.66, 0.05), (0, 0.145, -0.3), SAIL)
    tri2(b, (0, 0.075, 0.41), (0, 0.6, 0.06), (0, 0.11, 0.08), SAIL)
    b.box((0, 0.66, 0.02), (0.003, 0.03, 0.06), RED)
    # Pulpit rail at the bow, a stern rail.
    for x in (-0.06, 0.06):
        b.box((x, 0.08, 0.28), (0.006, 0.04, 0.006), METAL)
    b.box((0, 0.1, 0.28), (0.13, 0.006, 0.006), METAL)
    b.box((0, 0.1, -0.34), (0.15, 0.006, 0.006), METAL)
    return b


def tugboat():
    b = Builder()
    hull(b, 0.24, 0.7, 0.2, 0.07, z=0.02, rail=BLACK)
    # A heavy fender belt round the hull and a bow fender.
    top = outline(0.24, 0.7, 0.2, z=0.02)
    b.loft(scaled(top, 1.0, 1.0, 0.02), scaled(top, 1.09, 1.05, 0.02), 0.02, 0.05, BLACK)
    b.box((0, 0.045, 0.38), (0.06, 0.05, 0.04), BLACK, bevel=0.008)
    # Deckhouse, wheelhouse with windows all round, roof and mast.
    b.box((0, 0.11, 0.06), (0.16, 0.08, 0.18), WHITE, bevel=0.006)
    b.box((0, 0.185, 0.08), (0.13, 0.07, 0.11), WHITE, bevel=0.005)
    windows(b, 0, 0.19, 0.08, 0.13, 0.03, 0.11)
    b.box((0, 0.225, 0.08), (0.15, 0.012, 0.13), DARK)
    b.cyl((0, 0.23, 0.04), 0.01, 0.12, METAL, segs=6)
    b.ball((0, 0.355, 0.04), (0.018, 0.018, 0.018), LAMP, segs=8, rings=6)
    # Funnel: yellow with a black top.
    b.cyl((0, 0.07, -0.1), 0.075, 0.17, YELLOW, segs=12)
    b.cyl((0, 0.24, -0.1), 0.078, 0.03, BLACK, segs=12)
    # Towing bitt and hook aft.
    b.cyl((0, 0.07, -0.24), 0.035, 0.035, BLACK, segs=8)
    b.box((0, 0.1, -0.24), (0.06, 0.01, 0.01), BLACK)
    return b


def yacht():
    b = Builder()
    hull(b, 0.22, 0.84, 0.3, 0.06, z=0.04)
    # A blue boot stripe along the topsides.
    top = outline(0.22, 0.84, 0.3, z=0.04)
    b.loft(scaled(top, 0.955, 0.98, 0.04), scaled(top, 0.97, 0.985, 0.04), 0.018, 0.03, C((0.12, 0.22, 0.45), 0.3, 0.6))
    # Main deck saloon, raked forward, with tinted windows; flybridge above with a windscreen and radar arch.
    saloon = [(-0.085, -0.26), (0.085, -0.26), (0.085, 0.1), (0.05, 0.2), (-0.05, 0.2), (-0.085, 0.1)]
    b.prism(saloon, 0.06, 0.12, WHITE)
    b.prism(scaled(saloon, 1.04, 1.02, -0.03), 0.078, 0.105, TINT, top=WHITE)
    b.prism(scaled(saloon, 1.06, 1.04, -0.03), 0.12, 0.128, WHITE)
    fly = [(-0.07, -0.2), (0.07, -0.2), (0.07, 0.05), (0.04, 0.1), (-0.04, 0.1), (-0.07, 0.05)]
    b.prism(fly, 0.128, 0.15, WHITE)
    b.box((0, 0.165, 0.07), (0.1, 0.03, 0.006), TINT, r=rot(-25, 0, 0))
    for x in (-0.06, 0.06):
        b.box((x, 0.19, -0.12), (0.01, 0.08, 0.012), WHITE)
    b.box((0, 0.23, -0.12), (0.13, 0.012, 0.03), WHITE)
    b.cyl((0, 0.236, -0.12), 0.04, 0.012, DARK, segs=10)  # radar dome
    # Swim platform at the stern.
    b.box((0, 0.01, -0.39), (0.17, 0.012, 0.05), DECK)
    return b


def ferry():
    b = Builder()
    w = 0.25
    hull(b, w, 0.9, 0.24, 0.06, z=0.03)
    # Two passenger decks with window bands and a bridge at the front of the upper deck.
    b.box((0, 0.1, -0.02), (0.21, 0.08, 0.6), WHITE)
    windows(b, 0, 0.105, -0.02, 0.21, 0.03, 0.6)
    b.box((0, 0.143, -0.02), (0.23, 0.008, 0.62), WHITE)
    b.box((0, 0.177, -0.06), (0.18, 0.06, 0.42), WHITE)
    windows(b, 0, 0.18, -0.06, 0.18, 0.024, 0.42)
    b.box((0, 0.21, -0.06), (0.19, 0.008, 0.44), C((0.2, 0.3, 0.5), 0.2, 0.5))
    b.box((0, 0.235, 0.12), (0.14, 0.04, 0.07), WHITE)
    windows(b, 0, 0.24, 0.12, 0.14, 0.018, 0.07)
    # Funnel in the hull color with a black top, lifeboats on the upper deck.
    b.box((0, 0.25, -0.18), (0.07, 0.07, 0.1), PAINT_HULL, bevel=0.012)
    b.box((0, 0.29, -0.18), (0.072, 0.015, 0.102), BLACK, bevel=0.005)
    for x in (-0.1, 0.1):
        b.box((x, 0.16, -0.06), (0.03, 0.022, 0.12), ORANGE, bevel=0.008)
    # Railings along the open foredeck.
    b.box((0, 0.08, 0.33), (0.14, 0.006, 0.006), METAL)
    return b


# ---- Ferris wheel ----

R, HUB = 1.5, 1.75
SPOKES = 16


def ferris_base():
    b = Builder()
    for s in (-0.22, 0.22):
        for lean in (-1, 1):
            bx, top = lean * R * 0.45, (0.0, HUB, s)
            dx, dy = -bx, HUB
            length = math.hypot(dx, dy)
            ang = math.degrees(math.atan2(-dx, dy))
            b.box((bx / 2, HUB / 2, s), (0.045, length, 0.045), FRAME, r=rot(0, 0, ang))
            b.box((bx, 0.03, s), (0.09, 0.06, 0.09), STEEL)  # footing
        # Cross braces between the legs of each A-frame.
        for k in (0.3, 0.62):
            y = HUB * k
            half = R * 0.45 * (1 - k)
            b.box((0, y, s), (half * 2, 0.025, 0.025), FRAME)
        # Bearing block at the top.
        b.box((0, HUB, s), (0.1, 0.12, 0.06), STEEL)
    # Diagonal ties between the two A-frames.
    for lean in (-1, 1):
        x = lean * R * 0.45 * 0.62
        b.box((x, HUB * 0.38, 0), (0.02, 0.02, 0.46), FRAME)
    # Boarding platform with a ticket booth, steps and a rail.
    b.box((0, 0.025, 0.0), (0.56, 0.05, 0.42), C((0.84, 0.82, 0.77)))
    b.box((0, 0.052, 0.0), (0.5, 0.004, 0.36), RED)
    b.box((0.36, 0.08, -0.12), (0.12, 0.16, 0.12), WHITE, bevel=0.01)
    b.box((0.36, 0.17, -0.12), (0.15, 0.02, 0.15), RED, bevel=0.006)
    windows(b, 0.36, 0.11, -0.12, 0.12, 0.04, 0.12, GLASS_LIGHT)
    for x in (-0.26, 0.26):
        b.box((x, 0.08, 0.0), (0.008, 0.06, 0.42), WHITE)
    return b


def ferris_wheel():
    b = Builder()
    xy = rot(90, 0, 0)  # rings lie in the wheel's plane (XY), the axle runs along Z
    for side in (-0.15, 0.15):
        b.torus((0, 0, side), R, 0.035, RIM, segs=48, tube_segs=6, r=xy)
        b.torus((0, 0, side), R * 0.72, 0.02, RIM, segs=32, tube_segs=5, r=xy)
        b.torus((0, 0, side), 0.18, 0.03, FRAME, segs=16, tube_segs=5, r=xy)
        for n in range(SPOKES):
            a = n * 360 / SPOKES
            c = math.radians(a)
            b.box((math.sin(-c) * R / 2, math.cos(c) * R / 2, side), (0.02, R, 0.02), FRAME, r=rot(0, 0, a))
    for n in range(SPOKES):
        c = math.radians(n * 360 / SPOKES)
        d = (-math.sin(c), math.cos(c))
        # Cross bars between the rims, where the cabins hang, and a truss between the two rings.
        b.box((d[0] * R, d[1] * R, 0), (0.025, 0.025, 0.32), FRAME)
        b.box((d[0] * R * 0.72, d[1] * R * 0.72, 0), (0.018, 0.018, 0.32), FRAME)
        # Bulbs round the outer rim, two per bay.
        for k in (0.0, 0.5):
            e = c + k * math.tau / SPOKES
            for side in (-0.15, 0.15):
                b.box((-math.sin(e) * (R + 0.025), math.cos(e) * (R + 0.025), side), (0.022, 0.022, 0.022), BULB)
    # Hub and axle.
    b.cyl((0, 0, -0.27), 0.14, 0.54, STEEL, segs=12, r=xy)
    b.cyl((0, 0, -0.08), 0.24, 0.16, RIM, segs=12, r=xy)
    return b


def ferris_cabin():
    b = Builder()
    # Hanger from the pivot, a domed roof, then a gondola body in the caller's color with windows round it.
    for x in (-0.035, 0.035):
        b.box((x, -0.012, 0), (0.008, 0.03, 0.008), METAL)
    b.box((0, -0.03, 0), (0.16, 0.018, 0.22), WHITE, bevel=0.006)
    b.cyl((0, -0.022, 0), 0.1, 0.02, WHITE, segs=10, dia_top=0.02)
    b.box((0, -0.108, 0), (0.14, 0.13, 0.2), PAINT, bevel=0.012)
    windows(b, 0, -0.08, 0, 0.13, 0.045, 0.19, GLASS_LIGHT)
    b.box((0, -0.168, 0), (0.15, 0.014, 0.21), WHITE, bevel=0.004)
    return b


# ---- rail ----

def buffers():
    b = Builder()
    # Two raked side frames from the rails up to the beam, the red beam with two buffers facing the track, a lamp.
    for x in (-0.06, 0.06):
        b.box((x, 0.006, -0.01), (0.014, 0.012, 0.12), STEEL)
        b.box((x, 0.04, -0.035), (0.014, 0.012, 0.09), STEEL, r=rot(-40, 0, 0))
        b.box((x, 0.045, 0.012), (0.014, 0.09, 0.014), STEEL)
    b.box((0, 0.07, 0.02), (0.24, 0.07, 0.04), BUFFER_RED, bevel=0.006)
    for x in (-0.075, 0.075):
        b.box((x, 0.07, 0.005), (0.035, 0.035, 0.006), WHITE)
    fwd = rot(90, 0, 0)
    for x in (-0.07, 0.07):
        b.cyl((x, 0.07, 0.04), 0.022, 0.025, STEEL, segs=10, r=fwd)
        b.cyl((x, 0.07, 0.065), 0.045, 0.008, DARK, segs=12, r=fwd)
    b.cyl((0, 0.105, 0.02), 0.012, 0.03, BLACK, segs=6)
    b.ball((0, 0.145, 0.02), (0.03, 0.03, 0.03), BEACON, segs=8, rings=6)
    return b


# ---- palm ----

def palm():
    b = Builder()
    # A curving, tapering trunk in rings (like TreeKit's palm: 1 unit tall, leaning toward +Z then back).
    pos = [0.0, 0.0, 0.0]
    tilt = 9.0
    for n in range(8):
        seg = 0.125
        dia = 0.07 - n * 0.004
        b.cyl(tuple(pos), dia, seg, BARK if n % 2 == 0 else BARK_RING, segs=7, r=rot(tilt, 0, 0),
              dia_top=dia - 0.006)
        t = math.radians(tilt)
        pos = [pos[0], pos[1] + math.cos(t) * seg, pos[2] + math.sin(t) * seg]
        tilt -= 1.8
    top = tuple(pos)
    b.ball(top, (0.06, 0.05, 0.06), FROND_DARK, segs=8, rings=5)
    for n in range(3):
        a = math.radians(n * 120 + 30)
        b.ball((top[0] + math.sin(a) * 0.035, top[1] - 0.03, top[2] + math.cos(a) * 0.035), (0.035, 0.035, 0.035),
               COCONUT, segs=6, rings=4)
    # Nine drooping fronds, each folded along its rib into two halves.
    for n in range(9):
        a = math.radians(n * 40 + (12 if n % 2 else 0))
        hx, hz = math.sin(a), math.cos(a)
        sx, sz = hz, -hx
        length = 0.4 if n % 2 == 0 else 0.34
        rise = 0.08 if n % 2 == 0 else 0.03
        mat = FROND if n % 3 else FROND_DARK
        prev = top
        prev_w = 0.0
        for k in range(1, 6):
            t = k / 5
            r = length * t
            y = top[1] + rise * math.sin(t * math.pi) - 0.16 * t * t
            p = (top[0] + hx * r, y, top[2] + hz * r)
            wdt = 0.06 * math.sin(min(1.0, t * 1.15) * math.pi) + (0.004 if k == 5 else 0)
            fold = wdt * 0.35  # the halves rise toward their edges
            for side in (-1, 1):
                e0 = (prev[0] + sx * side * prev_w, prev[1] + fold * (prev_w / max(wdt, 1e-3)), prev[2] + sz * side * prev_w)
                e1 = (p[0] + sx * side * wdt, p[1] + fold, p[2] + sz * side * wdt)
                tri2(b, prev, p, e1, mat)
                if prev_w > 0:
                    tri2(b, prev, e1, e0, mat)
            prev, prev_w = p, wdt
    return b


# ---- midtown blocks ----

def mid_cap(modern):
    """Over a 1 x 1 footprint, origin at the top of the walls: cornice under, parapet round a gravel roof."""
    b = Builder()
    if modern:
        b.box((0, -0.006, 0), (1.01, 0.012, 1.01), METAL)
        b.box((0, 0.004, 0), (0.98, 0.008, 0.98), GRAVEL)
        for sx, sz, w, d in ((0, -1, 1.01, 0.012), (0, 1, 1.01, 0.012), (-1, 0, 0.012, 1.01), (1, 0, 0.012, 1.01)):
            b.box((sx * 0.499, 0.022, sz * 0.499), (w, 0.044, d), GLASS_LIGHT)
        return b
    cornice(b, 0, 0, 1.0, 1.0, 0.0, out=0.02, h=0.045)
    flat_roof(b, 0, 0, 1.0, 1.0, 0.0, parapet=0.045, thick=0.03, hatch=False)
    return b


def mid_base():
    """A ground floor over a 1 x 1 footprint: a stone plinth, dark shop windows on every side, a sign band above."""
    b = Builder()
    b.box((0, 0.006, 0), (1.012, 0.012, 1.012), STONE_TRIM)
    b.box((0, 0.045, 0), (1.006, 0.065, 1.006), C((0.16, 0.2, 0.26), 0.4, 0.8))
    for k in range(5):
        t = -0.4 + k * 0.2
        for sx, sz in ((t, -0.504), (t, 0.504), (-0.504, t), (0.504, t)):
            b.box((sx, 0.045, sz), (0.02 if abs(sz) > 0.5 else 0.008, 0.065, 0.008 if abs(sz) > 0.5 else 0.02), DARK)
    b.box((0, 0.088, 0), (1.016, 0.022, 1.016), STONE_TRIM)
    return b


def mid_gear(kind):
    """Rooftop plant at true size, centered on the roof (fits on a 0.6 x 0.6 roof)."""
    b = Builder()
    if kind == 0:
        water_tank(b, 0.1, 0, 0.05, dia=0.15, h=0.14)
        ac_unit(b, -0.12, 0, -0.08, s=0.09)
        ac_unit(b, -0.12, 0, 0.06, s=0.09)
    elif kind == 1:
        b.box((-0.05, 0.06, 0.0), (0.22, 0.12, 0.16), C((0.78, 0.78, 0.76)))  # stair and lift penthouse
        b.box((-0.05, 0.125, 0.0), (0.24, 0.012, 0.18), STONE_TRIM)
        b.box((0.0, 0.05, -0.081), (0.04, 0.07, 0.004), DOOR)
        ac_unit(b, 0.15, 0, 0.1, s=0.08)
        antenna(b, -0.1, 0.13, 0.03, h=0.22)
    else:
        b.box((0, 0.05, 0), (0.26, 0.1, 0.18), C((0.62, 0.64, 0.66), 0.4, 0.4))  # cooling tower
        for x in (-0.065, 0.065):
            b.cyl((x, 0.1, 0), 0.1, 0.02, DARK, segs=12)
        b.box((0.0, 0.006, 0.17), (0.16, 0.012, 0.1), GLASS_LIGHT)  # skylight
        b.cyl((-0.18, 0, -0.1), 0.035, 0.09, METAL, segs=8)  # vent stack
    return b


def build():
    import city_world_rail
    groups = {
        "Sailboat": sailboat(), "Tugboat": tugboat(), "Yacht": yacht(), "Ferry": ferry(),
        "FerrisBase": ferris_base(), "FerrisWheel": ferris_wheel(), "FerrisCabin": ferris_cabin(),
        "Buffers": buffers(), "Palm": palm(),
        "MidCap0": mid_cap(False), "MidCap1": mid_cap(True), "MidBase": mid_base(),
        "MidGear0": mid_gear(0), "MidGear1": mid_gear(1), "MidGear2": mid_gear(2),
    }
    groups.update(city_world_rail.build())  # station square, waterfront, park, lamps, blimp, skyline roofs
    return groups

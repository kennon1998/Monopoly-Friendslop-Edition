"""
More of the world around the board (CityView.World.cs), merged into World.fbx by city_world.build().
Every group is placed by CityView at the spot (and in the orientation) of the primitives it replaces.

West, the station square (origin on the ground, LandY):
- StationHall: brick hall 0.9 x 2.6 (long side along Z) with a slate roof, its clock gable facing +X (the platform).
- Platform: 0.45 x 3.6 platform with its canopy, origin at its middle; the yellow edge line is on +X.
- Wagon0-2: freight wagons (box van, tank, open wagon of coal) facing +Z, origin on the track between the rails.
- Loco (front at z = 0.06, body back to z = -0.5) and Coach (centered): the train's cars, origin on the rails' foot.
- GirderSpan: 0.4 of girder bridge along Z (CityView stretches it to each segment), origin mid-span at ground
  level; BridgePier: the stone pier under every other span.
- Signal: a two-aspect signal facing -Z.
South, the waterfront (origin on the deck / sand):
- Railing: 1 unit of boardwalk railing along +X from the origin (posts every 0.25).
- PierBent: the two piles and cap beam across the pier at one bent (x = +-0.4), origin at deck level.
- Kiosk0-4: boardwalk kiosks facing -Z, awnings in the five shirt colors.
- Umbrella0-3: beach umbrellas 0.12 tall, canopy 0.16 across.
- Lighthouse: origin at its foot, 0.5 across, lantern roof top ~2.1.
North, the park: Bandstand (origin at its foot, 1.1 across, opening toward -Z) and Footbridge (spans z -1..1).
Everywhere: WorldLamp (the promenade's double lamp), Blimp (origin at its center, nose +Z, 2.2 long),
FarRoof0/1 (the skyline blocks' roof over a 1 x 1 footprint, origin at the top of the walls; 1 adds plant).
"""
import math
from city_core import Builder, rot
from city_parts import *
from city_parts import _extrude

COPING = C((0.93, 0.91, 0.87), 0.0, 0.25)
WOODM = C((0.58, 0.40, 0.24), 0.0, 0.25)
DKGREEN = C((0.12, 0.22, 0.17), 0.5, 0.45)
CANOPY = C((0.20, 0.42, 0.32), 0.3, 0.4)
GIRDER = C((0.30, 0.32, 0.36), 0.6, 0.45)
RAIL = C((0.50, 0.48, 0.46), 0.7, 0.5)
TIE = C((0.35, 0.27, 0.20), 0.0, 0.1)
ROOFDARK = C((0.36, 0.37, 0.40), 0.0, 0.2)
YELLOW_LINE = C((0.95, 0.80, 0.20))
COACH = C((0.85, 0.85, 0.88), 0.3, 0.5)
STRIPE = C((0.85, 0.20, 0.15), 0.2, 0.5)
WINDOW = C((0.55, 0.66, 0.78), 0.1, 0.7)
WAGONS = [C((0.55, 0.18, 0.12), 0.2, 0.3), C((0.20, 0.32, 0.50), 0.2, 0.3), C((0.75, 0.55, 0.20), 0.2, 0.3)]
SHIRTS = [(0.85, 0.2, 0.2), (0.3, 0.7, 0.4), (0.2, 0.45, 0.85), (0.85, 0.45, 0.7), (0.95, 0.85, 0.25)]
LH_RED = C((0.85, 0.15, 0.12))
BLIMP_BODY = C((0.95, 0.82, 0.25), 0.2, 0.6)
BLIMP_RED = C((0.85, 0.15, 0.12), 0.1, 0.5)
BAND_ROOF = C((0.20, 0.55, 0.45), 0.3, 0.4)
GREEN_LAMP = E((0.3, 1.0, 0.45))

XAX = rot(0, 0, -90)  # a cylinder along +X
ZAX = rot(90, 0, 0)   # a cylinder along +Z


# ---- station square ----

def arched_window(b, x, z, side, y0=0.105, h=0.17, w=0.14):
    """An arched window on a wall facing side * X at x: stone surround, glass, sill."""
    o = side * 0.002
    b.box((x + o, y0 + h / 2, z), (0.004, h + 0.02, w + 0.03), COPING)
    b.cyl((x + o, y0 + h, z), w + 0.03, 0.004, COPING, segs=10, r=rot(0, 0, -90 * side))
    b.box((x + side * 0.004, y0 + h / 2, z), (0.004, h, w), GLASS)
    b.cyl((x + side * 0.004, y0 + h, z), w, 0.003, GLASS, segs=10, r=rot(0, 0, -90 * side))
    b.box((x + side * 0.008, y0 - 0.006, z), (0.014, 0.01, w + 0.035), COPING)


def station_hall():
    b = Builder()
    b.box((0, 0.01, 0), (0.94, 0.02, 2.64), STONE_TRIM)
    b.block((0, 0.02, 0), 0.9, 2.6, 0.38, BRICK_PHOTO)
    band(b, 0, 0, 0.9, 2.6, 0.1, COPING, out=0.006, h=0.012)
    b.box((0, 0.41, 0), (0.96, 0.025, 2.66), COPING)
    gable(b, 0, 0, 0.4225, 2.6, 0.9, 0.21, SLATE, BRICK_PHOTO, overhang=0.04, along_z=True)
    for z in (-1.302, 1.302):  # oculus in each gable end
        b.cyl((0, 0.52, z), 0.1, 0.004, GLASS, segs=10, r=ZAX)
    for s in (-1, 1):
        for i in range(7):
            z = -1.05 + i * 0.35
            if i == 3:
                # The middle bay is the entrance on both sides.
                b.box((s * 0.452, 0.13, z), (0.006, 0.22, 0.18), COPING)
                b.box((s * 0.456, 0.12, z), (0.004, 0.2, 0.14), DOOR)
                b.box((s * 0.5, 0.255, z), (0.1, 0.012, 0.26), CANOPY)
                continue
            arched_window(b, s * 0.45, z, s)
    # The clock gable over the platform side.
    b.block((0.39, 0.4, 0), 0.18, 0.5, 0.3, BRICK_PHOTO)
    b.box((0.39, 0.705, 0), (0.2, 0.012, 0.52), COPING)
    gable(b, 0.39, 0, 0.71, 0.2, 0.5, 0.13, SLATE, BRICK_PHOTO, overhang=0.03)
    b.cyl((0.48, 0.56, 0), 0.24, 0.006, COPING, segs=16, r=XAX)
    b.cyl((0.486, 0.56, 0), 0.2, 0.004, WHITE, segs=16, r=XAX)
    b.box((0.492, 0.59, 0), (0.004, 0.06, 0.012), BLACK)
    b.box((0.492, 0.56, 0.03), (0.004, 0.012, 0.06), BLACK)
    spire(b, 0.39, 0.86, 0, 0.03, 0.08, GOLD)
    for z in (-0.9, 0.9):
        chimney(b, -0.18, 0.47, z, w=0.07, h=0.24)
    return b


def platform():
    b = Builder()
    b.block((0, 0, 0), 0.45, 3.6, 0.055, COPING)
    b.box((0.2, 0.058, 0), (0.06, 0.006, 3.6), STONE_TRIM)  # edge coping
    b.box((0.205, 0.0615, 0), (0.015, 0.002, 3.6), YELLOW_LINE)
    for i in range(7):
        z = -1.5 + i * 0.5
        b.box((0, 0.065, z), (0.05, 0.01, 0.05), CANOPY)
        b.cyl((0, 0.06, z), 0.025, 0.24, CANOPY, segs=8)
        b.box((0, 0.29, z), (0.4, 0.014, 0.014), CANOPY)  # bracket beam
        for s in (-1, 1):
            b.box((s * 0.07, 0.265, z), (0.12, 0.012, 0.01), CANOPY, r=rot(0, 0, -s * 35))
    # The roof sheet, lower over the hall side, with a fretted valance along the line side.
    b.box((0, 0.31, 0), (0.62, 0.02, 3.4), CANOPY, r=rot(0, 0, 6))
    b.box((0.31, 0.32, 0), (0.008, 0.012, 3.42), WHITE, r=rot(0, 0, 6))
    for i in range(34):
        b.box((0.312, 0.3, -1.65 + i * 0.1), (0.004, 0.035, 0.05), WHITE, r=rot(0, 45, 0))
    # Hanging lamps and the platform clock.
    for z in (-1.25, -0.25, 0.75):
        b.cyl((0.0, 0.24, z), 0.004, 0.04, BLACK, segs=4)
        b.ball((0.0, 0.235, z), (0.03, 0.03, 0.03), LAMP, segs=8, rings=5)
    b.box((0.0, 0.25, 0.25), (0.02, 0.05, 0.05), BLACK)
    for s in (-1, 1):
        b.cyl((s * 0.011, 0.25, 0.25), 0.04, 0.002, WHITE, segs=10, r=XAX if s > 0 else rot(0, 0, 90))
    return b


def bogie(b, z, y=0.0):
    b.box((0, y + 0.048, z), (0.12, 0.02, 0.12), DARK)
    for x in (-0.066, 0.06):
        for dz in (-0.035, 0.035):
            b.cyl((x, y + 0.038, z + dz), 0.044, 0.006, BLACK, segs=10, r=XAX)


def wagon(kind):
    b = Builder()
    col = WAGONS[kind]
    b.box((0, 0.068, 0), (0.17, 0.016, 0.46), DARK)  # underframe
    for z in (-0.15, 0.15):
        bogie(b, z)
    for z in (-0.245, 0.245):  # buffers
        for x in (-0.055, 0.055):
            b.cyl((x, 0.068, z - 0.01 if z > 0 else z + 0.01), 0.018, 0.02, STEEL, segs=6, r=ZAX if z > 0 else rot(-90, 0, 0))
    if kind == 0:
        # Box van: ribbed sides, a sliding door, a rounded roof.
        b.box((0, 0.13, 0), (0.18, 0.115, 0.44), col, bevel=0.004)
        for z in (-0.2, -0.13, 0.13, 0.2):
            for s in (-1, 1):
                b.box((s * 0.091, 0.13, z), (0.004, 0.11, 0.008), col)
        for s in (-1, 1):
            b.box((s * 0.092, 0.128, 0), (0.004, 0.1, 0.16), C((0.45, 0.15, 0.10), 0.2, 0.3))
            b.box((s * 0.094, 0.18, 0), (0.004, 0.006, 0.2), STEEL)
        b.box((0, 0.19, 0), (0.19, 0.012, 0.45), ROOFDARK, bevel=0.004)
        b.box((0, 0.199, 0), (0.15, 0.008, 0.45), ROOFDARK)
    elif kind == 1:
        # Tank wagon: a barrel on cradles, a dome and a walkway.
        b.box((0, 0.082, 0), (0.17, 0.012, 0.44), DARK)
        b.cyl((0, 0.15, -0.21), 0.15, 0.42, col, segs=12, r=ZAX)
        b.cyl((0, 0.215, 0), 0.06, 0.03, col, segs=10)
        b.cyl((0, 0.245, 0), 0.07, 0.006, DARK, segs=10)
        for z in (-0.12, 0.12):
            b.box((0, 0.15, z), (0.156, 0.008, 0.008), DARK, r=rot(0, 0, 0))
    else:
        # Open wagon heaped with coal.
        b.block((0, 0.076, 0), 0.18, 0.44, 0.1, col)
        for z in (-0.16, -0.08, 0.0, 0.08, 0.16):
            for s in (-1, 1):
                b.box((s * 0.091, 0.125, z), (0.004, 0.1, 0.008), col)
        b.box((0, 0.17, 0), (0.17, 0.008, 0.43), BLACK)
        b.prism([(-0.08, -0.2), (0.08, -0.2), (0.08, 0.2), (-0.08, 0.2)], 0.17, 0.2, BLACK)
        b.box((0, 0.2, 0), (0.1, 0.02, 0.32), BLACK, r=rot(0, 0, 45))
    return b


def loco():
    b = Builder()
    b.box((0, 0.068, -0.22), (0.17, 0.016, 0.56), DARK)
    for z in (-0.4, -0.06):
        bogie(b, z)
    # Body from the side: a long hood, the cab at the front with a raked windscreen and a sloping nose.
    side = [(0.5, 0.076), (-0.04, 0.076), (-0.065, 0.11), (-0.03, 0.2), (0.5, 0.2)]  # (s = -z, y)
    _extrude(b, side, 0.19, STRIPE, along_z=False)
    for s in (-1, 1):
        b.box((s * 0.0955, 0.105, -0.22), (0.002, 0.02, 0.56), WHITE)  # white band low down the sides
        b.box((s * 0.0955, 0.16, -0.02), (0.002, 0.035, 0.07), WINDOW)  # cab side window
        b.box((s * 0.0955, 0.15, -0.25), (0.002, 0.04, 0.2), DARK)  # louvres
    b.box((0, 0.16, 0.05), (0.17, 0.045, 0.004), WINDOW, r=rot(-24, 0, 0))
    for x in (-0.06, 0.06):
        b.ball((x, 0.095, 0.058), (0.025, 0.02, 0.012), LAMP, segs=8, rings=4)
    b.box((0, 0.205, -0.28), (0.12, 0.012, 0.24), DARK)  # roof radiator
    b.cyl((0, 0.2, -0.12), 0.03, 0.025, DARK, segs=8)  # exhaust
    b.box((0, 0.071, 0.07), (0.15, 0.012, 0.03), DARK)  # pilot
    return b


def coach():
    b = Builder()
    b.box((0, 0.068, 0), (0.17, 0.016, 0.5), DARK)
    for z in (-0.17, 0.17):
        bogie(b, z)
    b.box((0, 0.135, 0), (0.18, 0.12, 0.5), COACH, bevel=0.006)
    for s in (-1, 1):
        b.box((s * 0.0905, 0.093, 0), (0.002, 0.024, 0.48), STRIPE)
        b.box((s * 0.0905, 0.15, 0), (0.002, 0.038, 0.4), WINDOW)
        for z in (-0.215, 0.215):
            b.box((s * 0.0905, 0.135, z), (0.002, 0.09, 0.04), C((0.55, 0.57, 0.6), 0.3, 0.5))  # doors
    b.box((0, 0.198, 0), (0.17, 0.012, 0.48), ROOFDARK, bevel=0.004)
    for z in (-0.26, 0.26):
        b.box((0, 0.13, z), (0.12, 0.11, 0.025), BLACK)  # gangway bellows
    return b


def girder_span():
    b = Builder()
    L = 0.4
    b.box((0, 0.03, 0), (0.36, 0.04, L), GIRDER)
    b.box((0, 0.052, 0), (0.24, 0.004, L), TIE)
    for x in (-0.06, 0.06):
        b.box((x, 0.058, 0), (0.012, 0.008, L), RAIL)
    for s in (-1, 1):
        x = s * 0.19
        b.box((x, 0.03, 0), (0.03, 0.03, L), GIRDER)
        b.box((x, 0.22, 0), (0.04, 0.025, L), GIRDER)
        b.box((x, 0.125, -L / 2), (0.025, 0.2, 0.025), GIRDER)
        b.box((x, 0.125, 0), (0.018, 0.018, math.hypot(L, 0.19)), GIRDER, r=rot(-25.4, 0, 0))
    return b


def bridge_pier():
    b = Builder()
    b.box((0, -0.05, 0), (0.3, 0.1, 0.12), COPING)
    b.box((0, 0.004, 0), (0.33, 0.012, 0.15), STONE_TRIM)
    for s in (-1, 1):
        b.box((s * 0.15, -0.05, 0), (0.06, 0.1, 0.06), COPING, r=rot(0, 45, 0))
    return b


def signal():
    b = Builder()
    b.box((0, 0.015, 0), (0.05, 0.03, 0.05), STONE_TRIM)
    b.cyl((0, 0.03, 0), 0.018, 0.36, DARK, segs=8)
    b.box((0, 0.37, 0), (0.05, 0.11, 0.03), BLACK, bevel=0.006)
    for y, lamp in ((0.395, BEACON), (0.345, GREEN_LAMP)):
        b.cyl((0, y, -0.015), 0.024, 0.004, lamp, segs=10, r=rot(-90, 0, 0))
        b.box((0, y + 0.016, -0.02), (0.03, 0.004, 0.014), BLACK)
    b.box((0, 0.2, 0.012), (0.012, 0.3, 0.004), STEEL)  # ladder
    return b


# ---- waterfront ----

def railing():
    b = Builder()
    for i in range(4):
        b.block((i * 0.25, 0, 0), 0.014, 0.014, 0.06, WOODM)
    b.box((0.5, 0.06, 0), (1.0, 0.01, 0.02), COPING)
    b.box((0.5, 0.032, 0), (1.0, 0.008, 0.008), WOODM)
    return b


def pier_bent():
    b = Builder()
    for x in (-0.4, 0.4):
        b.cyl((x, -0.245, 0), 0.06, 0.245, WOODM, segs=8)
        b.cyl((x, -0.06, 0), 0.064, 0.025, DARK, segs=8)
        b.cyl((x, 0.0, 0), 0.07, 0.008, COPING, segs=8)
    b.box((0, -0.012, 0), (0.9, 0.02, 0.05), WOODM)
    return b


def kiosk(i):
    b = Builder()
    col = C(SHIRTS[i])
    b.block((0, 0, 0), 0.3, 0.22, 0.12, WHITE)
    b.box((0, 0.065, -0.112), (0.24, 0.05, 0.004), DARK)  # serving hatch
    b.box((0, 0.042, -0.122), (0.28, 0.008, 0.03), col)  # counter
    b.box((0, 0.02, -0.112), (0.3, 0.04, 0.006), col)
    b.box((0, 0.124, 0.0), (0.31, 0.008, 0.23), STONE_TRIM)
    awning(b, 0, 0.15, 0.11, 0.34, 0.3, col, WHITE, stripes=7, drop=0.21)
    b.box((0, 0.17, 0.08), (0.2, 0.05, 0.012), col, bevel=0.003)  # sign board
    b.box((0, 0.17, 0.073), (0.16, 0.026, 0.004), WHITE)
    return b


def umbrella(i):
    b = Builder()
    col = C(SHIRTS[(0, 2, 4, 1)[i]])
    b.cyl((0, 0, 0), 0.008, 0.13, WHITE, segs=5, smooth=False)
    n, r, y0, y1 = 8, 0.08, 0.117, 0.155
    rim = [(math.cos(a) * r, y0, math.sin(a) * r) for a in (k * math.tau / n for k in range(n))]
    for k in range(n):
        b.poly(((0, y1, 0), rim[(k + 1) % n], rim[k]), col if k % 2 == 0 else WHITE)
    b.poly(list(reversed([(x, y0 - 0.001, z) for x, _, z in rim])), col)
    return b


def lighthouse():
    b = Builder()
    b.cyl((0, 0, 0), 0.66, 0.06, STONE_TRIM, segs=8, smooth=False)
    dia = lambda y: 0.5 - 0.08 * y / 1.6
    bands = [(0.06, 0.5, WHITE), (0.5, 0.8, LH_RED), (0.8, 1.1, WHITE), (1.1, 1.4, LH_RED), (1.4, 1.6, WHITE)]
    for y0, y1, mat in bands:
        b.cyl((0, y0, 0), dia(y0), y1 - y0, mat, segs=16, dia_top=dia(y1), cap=(y1 == 1.6))
    b.box((0, 0.13, 0.245), (0.09, 0.15, 0.02), DOOR)
    b.box((0, 0.215, 0.25), (0.12, 0.02, 0.03), STONE_TRIM)
    for y, a in ((0.65, 0), (0.95, 180), (1.25, 0)):
        c = math.radians(a)
        rr = dia(y) / 2
        b.box((math.sin(c) * rr, y, math.cos(c) * rr), (0.04, 0.07, 0.02), DARK, r=rot(0, a, 0))
    # Gallery with its railing, the lantern and its red cap.
    b.cyl((0, 1.6, 0), 0.62, 0.05, DKGREEN, segs=16)
    for k in range(12):
        a = k * math.tau / 12
        b.box((math.cos(a) * 0.29, 1.68, math.sin(a) * 0.29), (0.01, 0.06, 0.01), DKGREEN)
    b.torus((0, 1.71, 0), 0.29, 0.007, DKGREEN, segs=16, tube_segs=4)
    b.cyl((0, 1.65, 0), 0.3, 0.22, LAMP, segs=12)
    for k in range(6):
        a = k * math.tau / 6
        b.box((math.cos(a) * 0.152, 1.76, math.sin(a) * 0.152), (0.014, 0.22, 0.014), DKGREEN)
    b.cyl((0, 1.87, 0), 0.42, 0.02, LH_RED, segs=12)
    b.cyl((0, 1.89, 0), 0.4, 0.17, LH_RED, segs=12, dia_top=0.06)
    b.ball((0, 2.08, 0), (0.05, 0.05, 0.05), DKGREEN, segs=8, rings=5)
    return b


# ---- park ----

def bandstand():
    b = Builder()
    b.cyl((0, 0, 0), 1.2, 0.03, COPING, segs=8, smooth=False)
    b.cyl((0, 0.03, 0), 1.1, 0.05, COPING, segs=8, smooth=False)
    b.box((0, 0.015, -0.6), (0.3, 0.03, 0.08), COPING)  # step
    cols = [(math.cos(n * math.pi / 4) * 0.48, math.sin(n * math.pi / 4) * 0.48) for n in range(8)]
    for x, z in cols:
        b.box((x, 0.09, z), (0.045, 0.02, 0.045), WHITE)
        b.cyl((x, 0.08, z), 0.03, 0.35, WHITE, segs=8)
        b.box((x, 0.425, z), (0.045, 0.015, 0.045), WHITE)
    for n in range(8):
        (x0, z0), (x1, z1) = cols[n], cols[(n + 1) % 8]
        mx, mz = (x0 + x1) / 2, (z0 + z1) / 2
        L = math.hypot(x1 - x0, z1 - z0)
        yaw = math.degrees(math.atan2(x1 - x0, z1 - z0))
        b.box((mx, 0.415, mz), (0.02, 0.03, L), WHITE, r=rot(0, yaw, 0))  # ring beam
        if mz < -0.3:
            continue  # the opening toward the path
        b.box((mx, 0.16, mz), (0.012, 0.012, L), WHITE, r=rot(0, yaw, 0))
        for t in (-0.3, -0.1, 0.1, 0.3):
            b.box((mx + (x1 - x0) * t, 0.12, mz + (z1 - z0) * t), (0.008, 0.07, 0.008), WHITE)
    b.cyl((0, 0.43, 0), 1.27, 0.035, WHITE, segs=8, smooth=False)
    b.cyl((0, 0.465, 0), 1.25, 0.32, BAND_ROOF, segs=8, dia_top=0.05, smooth=False)
    b.cyl((0, 0.78, 0), 0.012, 0.08, GOLD, segs=6)
    b.ball((0, 0.86, 0), (0.04, 0.04, 0.04), GOLD, segs=8, rings=5)
    return b


def footbridge():
    b = Builder()
    n = 10
    top = lambda t: math.sin(t * math.pi) * 0.18 + 0.04
    for i in range(n):
        t0, t1 = i / n, (i + 1) / n
        z0, z1 = -1 + 2 * t0, -1 + 2 * t1
        y0, y1 = top(t0), top(t1)
        b.quad_solid([(-0.2, y0, z0), (0.2, y0, z0), (0.2, y1, z1), (-0.2, y1, z1)], 0.04, COPING, outward=(0, 1, 0))
        for s in (-1, 1):
            x = s * 0.19
            b.quad_solid([(x, y0, z0), (x, y1, z1), (x, y1 + 0.06, z1), (x, y0 + 0.06, z0)], 0.02, COPING, outward=(s, 0, 0))
            b.quad_solid([(x - 0.014, y0 + 0.06, z0), (x + 0.014, y0 + 0.06, z0), (x + 0.014, y1 + 0.06, z1),
                          (x - 0.014, y1 + 0.06, z1)], 0.008, STONE_TRIM, outward=(0, -1, 0))
    for z in (-1, 1):
        for s in (-1, 1):
            b.box((s * 0.19, 0.06, z), (0.04, 0.12, 0.04), STONE_TRIM)
            b.ball((s * 0.19, 0.13, z), (0.035, 0.035, 0.035), STONE_TRIM, segs=8, rings=5)
    return b


# ---- everywhere ----

def world_lamp():
    b = Builder()
    b.cyl((0, 0, 0), 0.05, 0.03, DKGREEN, segs=6, smooth=False)
    b.cyl((0, 0.03, 0), 0.024, 0.29, DKGREEN, segs=6, dia_top=0.018)
    b.cyl((0, 0.3, 0), 0.03, 0.012, DKGREEN, segs=6)
    b.box((0, 0.322, 0), (0.12, 0.01, 0.016), DKGREEN)
    b.cyl((0, 0.327, 0), 0.008, 0.04, DKGREEN, segs=4, dia_top=0.001)
    for s in (-0.055, 0.055):
        b.cyl((s, 0.317, 0), 0.03, 0.008, DKGREEN, segs=6)
        b.ball((s, 0.3, 0), (0.04, 0.04, 0.04), LAMP, segs=8, rings=5)
    return b


def blimp():
    b = Builder()
    secs = []
    for k in range(13):
        z = -1.1 + 2.2 * k / 12
        t = z / 1.1
        r = 0.35 * math.sqrt(max(0.0, 1 - t * t)) * (1 - 0.12 * max(0.0, -t))
        secs.append((z, max(r, 0.004), 0.0))
    faces = b.tube(secs, BLIMP_BODY, segs=16)
    for f in faces:
        c = f.calc_center_median()
        # Unity y is Blender z after export, but the builder stays in Unity axes until then.
        if abs(c.y) < 0.075 and abs(c.z) < 0.68:
            b._assign({f}, BLIMP_RED, smooth=True)
    for s in (-1, 1):
        b.box((s * 0.12, -0.25, 0.1), (0.008, 0.008, 0.05), STEEL, r=rot(0, 0, s * 50))
    b.box((0, -0.38, 0.1), (0.2, 0.12, 0.45), WHITE, bevel=0.03)
    b.box((0, -0.375, 0.12), (0.205, 0.035, 0.36), TINT_GLASS)
    for s in (-1, 1):  # engine pods with propellers
        b.box((s * 0.13, -0.36, 0.0), (0.08, 0.008, 0.012), STEEL)
        b.cyl((s * 0.17, -0.36, -0.06), 0.05, 0.12, WHITE, segs=8, r=ZAX)
        b.box((s * 0.17, -0.36, -0.07), (0.12, 0.012, 0.004), DARK)
    for a in (0, 90, 180, 270):
        c = math.radians(a)
        d = (-math.sin(c), math.cos(c))
        b.box((d[0] * 0.3, d[1] * 0.3, -0.95), (0.03, 0.35, 0.4), BLIMP_RED, r=rot(0, 0, a), bevel=0.01)
        b.box((d[0] * 0.38, d[1] * 0.38, -1.12), (0.02, 0.18, 0.08), WHITE, r=rot(0, 0, a))
    return b


TINT_GLASS = C((0.10, 0.16, 0.24), 0.5, 0.9)


def far_roof(plant):
    b = Builder()
    b.box((0, 0.01, 0), (1.02, 0.02, 1.02), ROOFDARK)
    for sx, sz, w, d in ((0, -1, 1.02, 0.03), (0, 1, 1.02, 0.03), (-1, 0, 0.03, 1.02), (1, 0, 0.03, 1.02)):
        b.box((sx * 0.495, 0.035, sz * 0.495), (w, 0.03, d), ROOFDARK)
    if plant:
        b.box((0.15, 0.06, 0), (0.3, 0.1, 0.3), ROOFDARK)
        b.box((-0.2, 0.04, 0.2), (0.15, 0.06, 0.12), C((0.62, 0.64, 0.66), 0.4, 0.4))
    return b


def build():
    g = {
        "StationHall": station_hall(), "Platform": platform(),
        "Loco": loco(), "Coach": coach(), "GirderSpan": girder_span(), "BridgePier": bridge_pier(), "Signal": signal(),
        "Railing": railing(), "PierBent": pier_bent(), "Lighthouse": lighthouse(),
        "Bandstand": bandstand(), "Footbridge": footbridge(), "WorldLamp": world_lamp(), "Blimp": blimp(),
        "FarRoof0": far_roof(False), "FarRoof1": far_roof(True),
    }
    for i in range(3):
        g["Wagon%d" % i] = wagon(i)
    for i in range(5):
        g["Kiosk%d" % i] = kiosk(i)
    for i in range(4):
        g["Umbrella%d" % i] = umbrella(i)
    return g

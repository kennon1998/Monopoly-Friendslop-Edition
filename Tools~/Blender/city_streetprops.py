"""
Street furniture and ground props for CityView.Ground (StreetProps.fbx). Each prop stands on y = 0 at its origin,
front facing -Z, at the size of the primitive version it replaces. They are placed hundreds of times, so CityView
pulls the meshes out once and bakes copies into its batcher: keep each one low-poly.

- Lamp: cast-iron post on a fluted base with a collar and a flared capital, a glowing globe with a cap and finial.
- Hydrant: red barrel with flanges, bonnet, operating nut, two side nozzles and a pumper nozzle, caps on chains.
- Bench: three seat slats and two back slats (local X along the bench, backrest on +Z) on cast-iron end frames.
- Kiosk: green newsstand with a service window, striped awning, sign band and magazine racks on its sides.
- Planter0..2: a stone planter with a shrub, a flowering bush or a topiary ball.
- Shrub0..2: unit-size shrubs (1 across, about 0.8 tall), scaled by the caller: round, lumpy, flowering.
- Bin, Mailbox, BusStop: litter bin, blue mailbox and a glass bus shelter facing the street (-Z).
"""
import math
from city_core import Builder, rot
from city_parts import C, E, METAL, BLACK, CREAM, GLASS_LIGHT

# The same colors the C# primitives used, so the city reads the same.
IRON = C((0.12, 0.22, 0.17), 0.5, 0.45)
GLOBE = E((1.0, 0.97, 0.86))
HYDRANT = C((0.85, 0.14, 0.10), 0.2, 0.6)
WOOD = C((0.58, 0.40, 0.24), 0.0, 0.25)
STONE = C((0.93, 0.91, 0.87), 0.0, 0.25)
STONE_DARK = C((0.74, 0.69, 0.62), 0.0, 0.15)
SOIL = C((0.36, 0.25, 0.17), 0.0, 0.05)
SHRUB = C((0.26, 0.56, 0.24), 0.0, 0.15)
SHRUB2 = C((0.42, 0.64, 0.22), 0.0, 0.15)
HEDGE = C((0.17, 0.42, 0.19), 0.0, 0.15)
KIOSK_RED = C((0.85, 0.15, 0.12), 0.0, 0.5)
FLOWERS = [C(c) for c in ((0.92, 0.20, 0.25), (1.0, 0.82, 0.18), (0.98, 0.55, 0.75), (0.97, 0.97, 0.95),
                          (0.58, 0.36, 0.85), (1.0, 0.55, 0.15))]
MAIL_BLUE = C((0.12, 0.25, 0.62), 0.3, 0.5)
COVERS = [C(c) for c in ((0.95, 0.85, 0.2), (0.2, 0.5, 0.9), (0.95, 0.95, 0.92), (0.9, 0.3, 0.5))]


def lamp():
    b = Builder()
    b.cyl((0, 0, 0), 0.022, 0.006, IRON, segs=8, smooth=False)
    b.cyl((0, 0.006, 0), 0.018, 0.016, IRON, segs=8, dia_top=0.011, smooth=False)
    b.cyl((0, 0.022, 0), 0.009, 0.1, IRON, segs=8, dia_top=0.007, cap=False)
    b.cyl((0, 0.07, 0), 0.012, 0.004, IRON, segs=8, smooth=False)
    b.cyl((0, 0.118, 0), 0.007, 0.012, IRON, segs=8, dia_top=0.017, cap=False)
    b.cyl((0, 0.13, 0), 0.02, 0.003, IRON, segs=8, smooth=False)
    b.ball((0, 0.143, 0), (0.024, 0.024, 0.024), GLOBE, segs=10, rings=7)
    b.cyl((0, 0.152, 0), 0.016, 0.006, IRON, segs=8, dia_top=0.004, smooth=False)
    b.ball((0, 0.16, 0), (0.004, 0.004, 0.004), IRON, segs=6, rings=4)
    return b


def hydrant():
    b = Builder()
    b.cyl((0, 0, 0), 0.02, 0.003, HYDRANT, segs=10, smooth=False)
    b.cyl((0, 0.003, 0), 0.015, 0.021, HYDRANT, segs=10, cap=False)
    b.cyl((0, 0.024, 0), 0.019, 0.003, HYDRANT, segs=10, smooth=False)
    b.ball((0, 0.027, 0), (0.016, 0.014, 0.016), HYDRANT, segs=10, rings=6, half=True)
    b.cyl((0, 0.033, 0), 0.004, 0.004, METAL, segs=5, smooth=False)
    # Side nozzles with caps, and the big pumper nozzle on the front.
    for sx in (-1, 1):
        b.cyl((sx * 0.006, 0.017, 0), 0.006, 0.005, HYDRANT, segs=6, r=rot(0, 0, -90 * sx), smooth=False)
        b.cyl((sx * 0.011, 0.017, 0), 0.0065, 0.002, METAL, segs=6, r=rot(0, 0, -90 * sx), smooth=False)
        # The cap's chain hanging back to the barrel.
        b.box((sx * 0.0095, 0.0135, 0.0035), (0.001, 0.006, 0.001), BLACK)
    b.cyl((0, 0.014, -0.006), 0.008, 0.005, HYDRANT, segs=6, r=rot(-90, 0, 0), smooth=False)
    b.cyl((0, 0.014, -0.011), 0.0085, 0.002, METAL, segs=6, r=rot(-90, 0, 0), smooth=False)
    return b


def bench():
    b = Builder()
    for z in (-0.008, -0.0005, 0.007):
        b.box((0, 0.0165, z), (0.074, 0.003, 0.0065), WOOD)
    for y in (0.027, 0.036):
        b.box((0, y, 0.0125 + (y - 0.027) * 0.2), (0.074, 0.0065, 0.003), WOOD, r=rot(12, 0, 0))
    for sx in (-0.03, 0.03):
        b.box((sx, 0.0075, -0.009), (0.004, 0.015, 0.004), IRON)                       # front leg
        b.box((sx, 0.021, 0.0105), (0.004, 0.042, 0.004), IRON, r=rot(10, 0, 0))     # back leg into the back
        b.box((sx, 0.0135, 0), (0.004, 0.003, 0.024), IRON)                           # seat bearer
        b.box((sx, 0.026, -0.002), (0.0045, 0.003, 0.022), IRON)                      # armrest
        b.box((sx, 0.02, -0.011), (0.003, 0.012, 0.003), IRON)                         # armrest post
        b.box((sx, 0.001, 0), (0.005, 0.002, 0.026), IRON)                            # foot rail
    return b


def kiosk():
    b = Builder()
    b.block((0, 0, 0), 0.064, 0.049, 0.004, STONE_DARK)
    b.block((0, 0.004, 0), 0.06, 0.045, 0.052, IRON)
    # Service window with a counter, and a cream sign band over it.
    b.box((0, 0.034, -0.0228), (0.044, 0.02, 0.001), GLASS_LIGHT)
    b.box((0, 0.0235, -0.027), (0.05, 0.003, 0.01), WOOD)
    b.box((0, 0.0585, -0.0232), (0.058, 0.009, 0.002), CREAM)
    # Striped awning over the window.
    stripes, w, depth, drop = 6, 0.06, 0.016, 0.006
    sw = w / stripes
    for i in range(stripes):
        b.box((-w / 2 + sw * (i + 0.5), 0.05 - drop / 2, -0.0225 - depth / 2), (sw, 0.002, depth * 1.05),
              KIOSK_RED if i % 2 == 0 else CREAM, r=rot(-math.degrees(math.atan2(drop, depth)), 0, 0))
    # Roof: a red slab with a lip, as before (0.075 x 0.06, top at 0.072).
    b.box((0, 0.066, 0), (0.075, 0.009, 0.06), KIOSK_RED)
    b.box((0, 0.0715, 0), (0.06, 0.002, 0.045), KIOSK_RED)
    # Magazine racks on both sides: a sloped board with covers.
    for sx in (-1, 1):
        x = sx * 0.032
        b.box((x, 0.025, 0), (0.004, 0.036, 0.04), WOOD, r=rot(0, 0, 8 * sx))
        for row in range(2):
            for col in range(3):
                b.box((x + sx * (0.0022 - row * 0.0015), 0.016 + row * 0.016, -0.012 + col * 0.012),
                      (0.001, 0.013, 0.01), COVERS[(row * 3 + col + (sx > 0)) % len(COVERS)], r=rot(0, 0, 8 * sx))
    return b


def planter_box(b):
    """The stone box (0.07 across, 0.034 tall) with soil on top; returns the soil height."""
    b.block((0, 0, 0), 0.07, 0.07, 0.004, STONE_DARK)
    b.block((0, 0.004, 0), 0.064, 0.064, 0.024, STONE)
    b.box((0, 0.031, 0), (0.072, 0.006, 0.072), STONE)
    b.box((0, 0.0342, 0), (0.06, 0.001, 0.06), SOIL)
    return 0.034


def planter(kind):
    b = Builder()
    soil = planter_box(b)
    if kind == 0:
        b.ball((0, soil + 0.02, 0), (0.06, 0.045, 0.06), SHRUB, segs=8, rings=6)
        b.ball((0.012, soil + 0.032, -0.008), (0.035, 0.03, 0.035), SHRUB, segs=8, rings=6)
        b.ball((-0.012, soil + 0.03, 0.01), (0.034, 0.028, 0.034), SHRUB, segs=8, rings=6)
    elif kind == 1:
        b.ball((0, soil + 0.018, 0), (0.06, 0.04, 0.06), SHRUB2, segs=8, rings=6)
        for n in range(7):
            a = n * 0.9
            r = 0.022 if n < 6 else 0.0
            b.ball((math.cos(a) * r, soil + 0.033 + (0.006 if n == 6 else 0), math.sin(a) * r),
                   (0.013, 0.012, 0.013), FLOWERS[n % 4], segs=6, rings=4)
    else:
        b.cyl((0, soil, 0), 0.006, 0.04, WOOD, segs=6, cap=False)
        b.ball((0, soil + 0.055, 0), (0.045, 0.045, 0.045), HEDGE, segs=10, rings=7)
        b.ball((0, soil + 0.006, 0), (0.03, 0.012, 0.03), HEDGE, segs=8, rings=4)
    return b


def shrub(kind):
    """Unit size: 1 across, from just under the ground to about 0.8 tall (the C# scales by the shrub's size)."""
    b = Builder()
    if kind == 0:
        b.ball((0, 0.35, 0), (1.0, 0.8, 1.0), SHRUB, segs=10, rings=6)
        b.ball((0.18, 0.5, -0.1), (0.5, 0.42, 0.5), SHRUB, segs=8, rings=5)
    elif kind == 1:
        for x, y, z, s in ((-0.2, 0.3, 0.05, 0.65), (0.22, 0.28, -0.05, 0.6), (0.0, 0.42, 0.0, 0.62), (0.02, 0.26, 0.25, 0.5)):
            b.ball((x, y, z), (s, s * 0.85, s), SHRUB2, segs=8, rings=5)
    else:
        b.ball((0, 0.33, 0), (1.0, 0.75, 1.0), SHRUB, segs=10, rings=6)
        for n in range(6):
            a = n * math.tau / 6 + 0.3
            b.ball((math.cos(a) * 0.32, 0.55 + (n % 2) * 0.08, math.sin(a) * 0.32), (0.16, 0.14, 0.16),
                   FLOWERS[(n % 2) * 3 + 0], segs=6, rings=4)
    return b


def trash_bin():
    b = Builder()
    b.cyl((0, 0, 0), 0.017, 0.026, IRON, segs=10, dia_top=0.019, cap=False)
    for n in range(5):
        a = n * math.tau / 5
        b.box((math.cos(a) * 0.0088, 0.013, math.sin(a) * 0.0088), (0.0015, 0.026, 0.0015), BLACK, r=rot(0, -math.degrees(a), 0))
    b.cyl((0, 0.026, 0), 0.021, 0.003, IRON, segs=10, smooth=False)
    b.ball((0, 0.029, 0), (0.018, 0.01, 0.018), IRON, segs=10, rings=4, half=True)
    return b


def mailbox():
    b = Builder()
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * 0.007, 0.003, sz * 0.006), (0.002, 0.006, 0.002), MAIL_BLUE)
    b.box((0, 0.016, 0), (0.018, 0.02, 0.016), MAIL_BLUE)
    b.cyl((0, 0.026, -0.008), 0.018, 0.016, MAIL_BLUE, segs=10, r=rot(90, 0, 0), smooth=True)
    b.box((0, 0.028, -0.0085), (0.012, 0.002, 0.002), METAL)  # the slot's lip
    b.box((0, 0.016, -0.0081), (0.012, 0.006, 0.0005), CREAM)  # label
    return b


def bus_stop():
    b = Builder()
    w, d, h = 0.12, 0.04, 0.07
    for sx in (-1, 1):
        for z in (-d / 2 + 0.003, d / 2 - 0.003):
            b.box((sx * (w / 2 - 0.003), h / 2, z), (0.004, h, 0.004), IRON)
        # Glass side panels and the ad panel at one end.
        b.box((sx * (w / 2 - 0.003), 0.038, 0.002), (0.0015, 0.05, d - 0.01), GLASS_LIGHT)
    b.box((-w / 2 - 0.0005, 0.036, 0.002), (0.002, 0.04, d - 0.014), COVERS[0])
    b.box((0, 0.038, d / 2 - 0.003), (w - 0.008, 0.05, 0.0015), GLASS_LIGHT)
    b.box((0, h + 0.002, 0.001), (w + 0.01, 0.004, d + 0.008), IRON)
    b.box((0, h + 0.0045, 0.001), (w + 0.004, 0.0015, d + 0.002), METAL)
    # A bench along the back.
    b.box((0, 0.016, d / 2 - 0.01), (w - 0.02, 0.003, 0.01), WOOD)
    for sx in (-1, 1):
        b.box((sx * (w / 2 - 0.02), 0.0075, d / 2 - 0.01), (0.003, 0.015, 0.008), IRON)
    # Route sign on a post at the front corner.
    b.box((w / 2 + 0.008, 0.045, -d / 2), (0.002, 0.09, 0.002), IRON)
    b.box((w / 2 + 0.008, 0.088, -d / 2), (0.003, 0.012, 0.012), MAIL_BLUE)
    return b


def build():
    groups = {"Lamp": lamp(), "Hydrant": hydrant(), "Bench": bench(), "Kiosk": kiosk(),
              "Bin": trash_bin(), "Mailbox": mailbox(), "BusStop": bus_stop()}
    for k in range(3):
        groups["Planter%d" % k] = planter(k)
    for k in range(3):
        groups["Shrub%d" % k] = shrub(k)
    return groups

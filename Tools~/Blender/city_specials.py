"""
One-off city models: the center landmark, the railroad station, the two utilities, the fountain park, trees and cars.
Sizes follow CityView: the landmark's lot is 0.88 units, a station 0.87 wide, the power plant 0.81, the water tower
0.7. Lot models face -Z (their tile); cars drive toward +Z.
"""
import math
from city_core import Builder, mat_name, rot
from city_parts import *
from city_towers import walls, piers, each_side, mast, stone_base

LOT = 0.8815


def landmark():
    """The center landmark: an Empire State style Art Deco tower with setbacks, a mooring mast and an antenna."""
    b = Builder()
    w = LOT * 0.9
    lime = WIN("stone", (0.93, 0.89, 0.8))
    pier = P("stone", (0.99, 0.96, 0.9))
    b.chunk("Base")
    stone_base(b, w, 0.14, (0.82, 0.78, 0.7))
    walls(b, w, 0.26, lime, y=0.14)
    piers(b, w, 0.14, 0.4, pier, n=4, size=0.016, out=0.004)
    b.box((0, 0.404, 0), (w + 0.01, 0.012, w + 0.01), C((0.8, 0.76, 0.68)))
    b.box((0, 0.402, 0), (w - 0.004, 0.008, w - 0.004), GRAVEL)
    tiers = [(0.72, 0.4, 3.35), (0.6, 3.35, 3.62), (0.48, 3.62, 3.86)]
    for i, (f, y0, y1) in enumerate(tiers):
        b.chunk("Shaft" if i == 0 else "Tier%d" % i)
        tw = w * f
        walls(b, tw, y1 - y0, lime, y=y0)
        piers(b, tw, y0, y1, pier, n=5 if i == 0 else 3, size=0.018, out=0.005)
        # Chamfered corner wings, like the Empire State's.
        for sx in (-1, 1):
            for sz in (-1, 1):
                b.box((sx * tw * 0.5, (y0 + y1) / 2, sz * tw * 0.5), (0.03, y1 - y0, 0.03), pier, r=rot(0, 45, 0))
        b.box((0, y1 + 0.008, 0), (tw + 0.014, 0.016, tw + 0.014), C((0.86, 0.82, 0.72)))
        b.box((0, y1 + 0.004, 0), (tw - 0.004, 0.008, tw - 0.004), GRAVEL)
    b.chunk("Crown")
    y = 3.87
    s = w * 0.4
    for k in range(3):
        b.box((0, y + 0.05, 0), (s, 0.1, s), lime)
        for side in range(4):
            prev = b.push((0, 0, 0), side * 90)
            for j in range(5):
                b.box((-s * 0.4 + j * s * 0.2, y + 0.06, -s / 2 - 0.006), (0.01, 0.12, 0.012), C((0.86, 0.88, 0.92), 0.8, 0.7))
            b.pop(prev)
        y += 0.1
        s *= 0.78
    b.chunk("Mast")
    b.cyl((0, y, 0), s * 1.1, 0.06, C((0.86, 0.88, 0.92), 0.8, 0.7), segs=12)
    b.cyl((0, y + 0.06, 0), s * 1.25, 0.012, METAL, segs=12)
    b.cyl((0, y + 0.072, 0), s * 0.9, 0.18, C((0.86, 0.88, 0.92), 0.8, 0.7), segs=12, dia_top=s * 0.55)
    for k in range(8):
        a = k / 8 * math.tau
        b.box((math.cos(a) * s * 0.38, y + 0.16, math.sin(a) * s * 0.38), (0.008, 0.17, 0.008), METAL, r=rot(0, -math.degrees(a), 0))
    b.cyl((0, y + 0.252, 0), s * 0.6, 0.04, GLASS, segs=12)
    b.cyl((0, y + 0.292, 0), s * 0.55, 0.06, METAL, segs=12, dia_top=0.02)
    mast(b, y + 0.35, 0.75)
    return b


def station():
    """A railroad station: a brick hall with arched windows and a slate roof, a clock tower, a platform canopy
    over the track, and a steam train waiting."""
    b = Builder()
    w = 0.87
    hall_w, hall_d, hall_h = w * 0.62, w * 0.34, 0.24
    hz = w * 0.08
    b.chunk("Hall")
    walls(b, hall_w, hall_h, P("brick"), d=hall_d, z=hz)
    def arches(side):
        span = hall_w if side % 2 == 0 else hall_d
        depth = hall_d if side % 2 == 0 else hall_w
        n = 5 if side % 2 == 0 else 2
        for k in range(n):
            x = -span / 2 + span * (k + 0.5) / n
            b.box((x, 0.1, -depth / 2 - 0.002), (span / n * 0.55, 0.12, 0.004), GLASS_LIGHT)
            b.ball((x, 0.16, -depth / 2 - 0.002), (span / n * 0.55, span / n * 0.4, 0.004), GLASS_LIGHT, segs=12, rings=6, half=True)
            b.box((x, 0.1, -depth / 2 - 0.004), (0.004, 0.12, 0.004), WHITE)
    prev = b.push((0, 0, hz))
    each_side(b, arches)
    b.pop(prev)
    band(b, 0, hz, hall_w, hall_d, 0.035, STONE_TRIM, out=0.004, h=0.012)
    cornice(b, 0, hz, hall_w, hall_d, hall_h + 0.01, STONE_TRIM, out=0.008, h=0.02)
    b.chunk("Roof")
    hip(b, 0, hz, hall_h + 0.01, hall_w + 0.01, hall_d + 0.01, 0.1, SLATE, overhang=0.02)
    b.chunk("ClockTower")
    tx, tw, th = hall_w * 0.5 + 0.03, 0.12, 0.62
    walls(b, tw, th, P("brick"), x=tx, z=hz)
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((tx + sx * tw / 2, th / 2, hz + sz * tw / 2), (0.014, th, 0.014), STONE_TRIM)
    prev = b.push((tx, 0, hz))
    def clock(side):
        b.cyl((0, th - 0.07, -tw / 2 - 0.003), tw * 0.7, 0.005, WHITE, segs=20, r=rot(90, 0, 0), smooth=False)
        b.cyl((0, th - 0.07, -tw / 2 - 0.0055), tw * 0.76, 0.003, BLACK, segs=20, r=rot(90, 0, 0), smooth=False)
        b.box((0, th - 0.055, -tw / 2 - 0.007), (0.005, 0.03, 0.002), BLACK)
        b.box((0.012, th - 0.07, -tw / 2 - 0.007), (0.025, 0.005, 0.002), BLACK)
    each_side(b, clock)
    b.pop(prev)
    cornice(b, tx, hz, tw, tw, th + 0.012, STONE_TRIM, out=0.01, h=0.02)
    hip(b, tx, hz, th + 0.012, tw + 0.01, tw + 0.01, 0.12, SLATE, overhang=0.012)
    b.cyl((tx, th + 0.13, hz), 0.006, 0.06, GOLD, segs=6)
    b.chunk("Platform")
    pz = -w * 0.2
    b.box((0, 0.012, pz), (w * 1.0, 0.024, 0.12), STONE_TRIM)
    b.box((0, 0.025, pz - 0.058), (w, 0.004, 0.008), C((0.95, 0.85, 0.2)))
    for k in range(6):
        x = -w * 0.45 + k * w * 0.18
        b.cyl((x, 0.024, pz + 0.02), 0.012, 0.12, C((0.2, 0.32, 0.25), 0.4, 0.5), segs=8)
    b.box((0, 0.15, pz - 0.005), (w * 1.02, 0.008, 0.16), C((0.2, 0.32, 0.25), 0.4, 0.5), r=rot(-6, 0, 0))
    b.box((0, 0.155, pz + 0.076), (w * 1.02, 0.012, 0.01), C((0.2, 0.32, 0.25), 0.4, 0.5))
    for sx in (-1, 1):
        lamp_post(b, sx * w * 0.36, pz - 0.04, 0.09)
    b.chunk("Track")
    tz = -w * 0.38
    for k in range(22):
        b.box((-w * 0.6 + k * w * 1.2 / 21, 0.004, tz), (0.014, 0.008, 0.075), WOOD)
    for dz in (-0.022, 0.022):
        b.box((0, 0.011, tz + dz), (w * 1.22, 0.008, 0.006), METAL)
    b.chunk("Train")
    _train(b, tz)
    return b


def _train(b, tz):
    loco = C((0.12, 0.12, 0.13), 0.4, 0.5)
    red = C((0.62, 0.12, 0.12), 0.3, 0.55)
    x0 = -0.2
    # Locomotive: boiler, smokebox, stack, dome, cab, cowcatcher and wheels.
    b.cyl((x0 - 0.06, 0.05, tz), 0.05, 0.16, loco, segs=14, r=rot(0, 0, 90))
    b.cyl((x0 - 0.12, 0.038, tz), 0.04, 0.012, METAL, segs=14, r=rot(0, 0, 90))
    b.cyl((x0 - 0.1, 0.07, tz), 0.018, 0.04, loco, segs=10, dia_top=0.026)
    b.ball((x0 - 0.04, 0.078, tz), (0.022, 0.018, 0.022), GOLD, segs=8, rings=6)
    b.box((x0 + 0.05, 0.06, tz), (0.06, 0.07, 0.06), loco)
    b.box((x0 + 0.05, 0.1, tz), (0.07, 0.008, 0.07), red)
    b.box((x0 + 0.05, 0.07, tz - 0.031), (0.03, 0.025, 0.002), GLASS_LIGHT)
    b.box((x0 - 0.155, 0.022, tz), (0.02, 0.02, 0.05), red, r=rot(0, 0, 35))
    for k in range(3):
        for dz in (-0.024, 0.024):
            b.cyl((x0 - 0.09 + k * 0.05, 0.018, tz + dz), 0.034, 0.008, red, segs=12, r=rot(90, 0, 0))
    # Tender and a coach.
    b.box((x0 + 0.12, 0.045, tz), (0.07, 0.05, 0.056), loco)
    b.box((x0 + 0.12, 0.074, tz), (0.06, 0.012, 0.05), C((0.1, 0.1, 0.1)))
    cx = x0 + 0.27
    b.box((cx, 0.055, tz), (0.2, 0.065, 0.058), C((0.2, 0.32, 0.25), 0.3, 0.55))
    b.box((cx, 0.092, tz), (0.21, 0.012, 0.064), C((0.25, 0.25, 0.27)), bevel=0.003)
    for k in range(5):
        b.box((cx - 0.08 + k * 0.04, 0.065, tz - 0.0295), (0.024, 0.022, 0.002), C((1.0, 0.9, 0.6), 0.0, 0.9))
    for k in (-1, 1):
        for dz in (-0.024, 0.024):
            b.cyl((cx + k * 0.07, 0.016, tz + dz), 0.028, 0.008, BLACK, segs=10, r=rot(90, 0, 0))


def power_plant():
    """The Electric Company: a brick turbine hall with tall windows, two striped smokestacks and a fenced
    transformer yard with a pylon."""
    b = Builder()
    w = 0.81
    hw, hd, hh = w * 0.62, w * 0.42, 0.28
    hx, hz = -w * 0.12, w * 0.1
    b.chunk("Hall")
    walls(b, hw, hh, P("brick"), d=hd, x=hx, z=hz)
    prev = b.push((hx, 0, hz))
    def tall_windows(side):
        span = hw if side % 2 == 0 else hd
        depth = hd if side % 2 == 0 else hw
        n = 5 if side % 2 == 0 else 3
        for k in range(n):
            x = -span / 2 + span * (k + 0.5) / n
            b.box((x, hh * 0.5, -depth / 2 - 0.002), (span / n * 0.5, hh * 0.65, 0.004), GLASS)
            for j in range(4):
                b.box((x, hh * 0.2 + j * hh * 0.65 / 4, -depth / 2 - 0.004), (span / n * 0.5, 0.004, 0.003), WHITE)
    each_side(b, tall_windows)
    b.pop(prev)
    cornice(b, hx, hz, hw, hd, hh + 0.01, STONE_TRIM, out=0.008, h=0.02)
    b.chunk("Roof")
    gable(b, hx, hz, hh + 0.01, hw, hd, 0.07, R("seam", (0.55, 0.57, 0.6)), P("brick"))
    b.chunk("Stacks")
    for k in range(2):
        sx, sz = hx - hw * 0.25 + k * hw * 0.5, hz + hd * 0.5 + 0.06
        b.cyl((sx, 0, sz), 0.1, 0.06, STONE_TRIM, segs=14)
        bands = 7
        height = 0.95
        for j in range(bands):
            y0 = 0.06 + j * height / bands
            d0 = 0.085 - 0.025 * j / bands
            d1 = 0.085 - 0.025 * (j + 1) / bands
            b.cyl((sx, y0, sz), d0, height / bands, C((0.95, 0.95, 0.93)) if j % 2 == 0 else C((0.82, 0.15, 0.12)), segs=16, dia_top=d1, cap=j == bands - 1)
        b.cyl((sx, 0.06 + height, sz), 0.07, 0.02, DARK, segs=16)
        b.ball((sx, 0.06 + height + 0.012, sz), (0.016, 0.016, 0.016), BEACON, segs=6, rings=4)
    b.chunk("Yard")
    yx, yz = w * 0.36, -w * 0.15
    b.box((yx, 0.006, yz), (0.22, 0.012, 0.3), C((0.6, 0.6, 0.58)))
    for k in range(3):
        bx = yx - 0.06 + (k % 2) * 0.12
        bz = yz - 0.08 + k * 0.08
        b.box((bx, 0.035, bz), (0.06, 0.05, 0.04), C((0.55, 0.6, 0.55), 0.3, 0.5))
        for j in range(3):
            b.cyl((bx - 0.02 + j * 0.02, 0.06, bz), 0.008, 0.035, C((0.85, 0.8, 0.7)), segs=6)
    fence(b, yx, yz - 0.15, 0.22, h=0.05, mat=METAL, posts=6)
    fence(b, yx - 0.11, yz, 0.3, h=0.05, mat=METAL, posts=7, along_x=False)
    fence(b, yx + 0.11, yz, 0.3, h=0.05, mat=METAL, posts=7, along_x=False)
    # A lattice pylon.
    px, pz = yx, yz + 0.12
    for sx in (-1, 1):
        b.box((px + sx * 0.03, 0.18, pz), (0.006, 0.36, 0.006), STEEL, r=rot(0, 0, -sx * 4))
    for k in range(5):
        y = 0.05 + k * 0.07
        b.box((px, y, pz), (0.07 - k * 0.008, 0.004, 0.004), STEEL)
    b.box((px, 0.33, pz), (0.14, 0.006, 0.006), STEEL)
    b.box((px, 0.28, pz), (0.11, 0.006, 0.006), STEEL)
    b.chunk("Sign")
    b.box((hx, hh * 0.85, hz - hd / 2 - 0.006), (0.05, 0.07, 0.004), C((0.98, 0.85, 0.2)))
    b.box((hx, hh * 0.85, hz - hd / 2 - 0.009), (0.012, 0.05, 0.002), BLACK, r=rot(0, 0, 25))
    return b


def water_tower():
    """Water Works: a riveted steel water tower on braced legs with a catwalk and ladder, beside a brick pump house."""
    b = Builder()
    w = 0.696
    legs_h, tank_d, tank_h = 0.48, w * 0.56, 0.24
    tx = w * 0.08
    b.chunk("Legs")
    r = tank_d * 0.38
    for k in range(4):
        a = math.radians(45 + 90 * k)
        lx, lz = tx + math.cos(a) * r, math.sin(a) * r
        b.box((lx, legs_h / 2, lz), (0.016, legs_h, 0.016), STEEL)
        b.box((lx, 0.01, lz), (0.04, 0.02, 0.04), STONE_TRIM)
    for k in range(4):
        a0, a1 = math.radians(45 + 90 * k), math.radians(135 + 90 * k)
        x0, z0 = tx + math.cos(a0) * r, math.sin(a0) * r
        x1, z1 = tx + math.cos(a1) * r, math.sin(a1) * r
        mx, mz = (x0 + x1) / 2, (z0 + z1) / 2
        length = math.hypot(x1 - x0, z1 - z0)
        yaw = -math.degrees(math.atan2(z1 - z0, x1 - x0))
        for y in (0.16, 0.33):
            b.box((mx, y, mz), (length, 0.006, 0.006), STEEL, r=rot(0, yaw, 0))
        ang = math.degrees(math.atan2(0.17, length))
        for s in (-1, 1):
            b.box((mx, 0.245, mz), (math.hypot(length, 0.17), 0.004, 0.004), STEEL, r=rot(0, yaw, 0) @ rot(0, 0, s * ang))
    b.chunk("Tank")
    blue = C((0.36, 0.62, 0.84), 0.4, 0.55)
    b.ball((tx, legs_h + 0.02, 0), (tank_d, 0.08, tank_d), blue, segs=20, rings=10)
    b.cyl((tx, legs_h + 0.02, 0), tank_d, tank_h, blue, segs=24)
    for k in range(1, 4):
        b.cyl((tx, legs_h + 0.02 + k * tank_h / 4, 0), tank_d + 0.004, 0.004, C((0.3, 0.52, 0.72), 0.4, 0.5), segs=24)
    b.cyl((tx, legs_h + 0.02 + tank_h, 0), tank_d * 1.04, 0.1, blue, segs=24, dia_top=0.02)
    b.ball((tx, legs_h + 0.12 + tank_h, 0), (0.025, 0.025, 0.025), blue, segs=8, rings=6)
    b.box((tx, legs_h + 0.02 + tank_h * 0.55, -tank_d / 2 - 0.003), (tank_d * 0.6, 0.06, 0.004), WHITE)
    b.box((tx, legs_h + 0.02 + tank_h * 0.55, -tank_d / 2 - 0.006), (tank_d * 0.45, 0.022, 0.002), C((0.2, 0.4, 0.7)))
    b.chunk("Catwalk")
    b.cyl((tx, legs_h + 0.015, 0), tank_d * 1.25, 0.006, STEEL, segs=24)
    for k in range(16):
        a = k / 16 * math.tau
        b.box((tx + math.cos(a) * tank_d * 0.62, legs_h + 0.04, math.sin(a) * tank_d * 0.62), (0.003, 0.05, 0.003), STEEL)
    b.torus((tx, legs_h + 0.065, 0), tank_d * 0.62, 0.004, STEEL, segs=24, tube_segs=4)
    for sx in (-1, 1):
        b.box((tx + sx * 0.012, legs_h / 2, -r - 0.02), (0.003, legs_h, 0.003), STEEL)
    for k in range(12):
        b.box((tx, 0.03 + k * legs_h / 12, -r - 0.02), (0.024, 0.003, 0.003), STEEL)
    b.chunk("PumpHouse")
    px, pz = -w * 0.32, -w * 0.12
    walls(b, 0.16, 0.12, P("brick"), d=0.14, x=px, z=pz)
    gable(b, px, pz, 0.12, 0.16, 0.14, 0.06, SLATE, P("brick"))
    door(b, px, pz - 0.07, 0.035, 0.07, frame=STONE_TRIM, leaf=C((0.2, 0.3, 0.45)))
    b.cyl((px + 0.09, 0.03, pz), 0.025, 0.2, METAL, segs=10, r=rot(0, 0, 90))
    b.cyl((tx - 0.02, 0.0, 0), 0.03, legs_h + 0.03, METAL, segs=10)
    return b


def fountain():
    """The fountain park's centerpiece: three tiers of bowls over a wide basin, with paths, benches and lamps."""
    b = Builder()
    size = LOT
    b.chunk("Paths")
    for along in (True, False):
        b.box((0, 0.002, 0), (size * 0.98, 0.006, 0.08) if along else (0.08, 0.006, size * 0.98), P("stone", (0.85, 0.82, 0.76)))
    b.cyl((0, 0, 0), size * 0.55, 0.006, P("stone", (0.85, 0.82, 0.76)), segs=32, smooth=False)
    b.chunk("Basin")
    d = size * 0.42
    b.torus((0, 0.03, 0), d / 2, 0.035, WHITE, segs=32, tube_segs=8)
    b.cyl((0, 0, 0), d - 0.02, 0.03, P("stone", (0.92, 0.9, 0.86)), segs=32, smooth=False)
    b.cyl((0, 0.03, 0), d - 0.03, 0.006, WATER, segs=32, smooth=False)
    b.chunk("Tiers")
    y = 0.03
    for k, (bowl, stem) in enumerate(((0.2, 0.09), (0.13, 0.07), (0.07, 0.05))):
        b.cyl((0, y, 0), 0.03 - k * 0.006, stem, WHITE, segs=12)
        y += stem
        b.cyl((0, y - 0.012, 0), 0.03, bowl * 0.5, WHITE, segs=16, dia_top=bowl)
        b.cyl((0, y - 0.012 + bowl * 0.5 - 0.004, 0), bowl * 0.9, 0.005, WATER, segs=16, smooth=False)
        y += bowl * 0.5 - 0.012
    b.ball((0, y + 0.02, 0), (0.03, 0.05, 0.03), C((0.55, 0.75, 0.68), 0.5, 0.5), segs=10, rings=8)
    b.cyl((0, y + 0.04, 0), 0.006, 0.07, C((0.75, 0.88, 1.0), 0.0, 0.95), segs=6, dia_top=0.002)
    b.chunk("Benches")
    for k in range(4):
        prev = b.push((0, 0, 0), k * 90 + 45)
        bz = -size * 0.33
        b.box((0, 0.025, bz), (0.09, 0.006, 0.03), WOOD)
        b.box((0, 0.045, bz + 0.016), (0.09, 0.03, 0.005), WOOD)
        for sx in (-1, 1):
            b.box((sx * 0.04, 0.012, bz), (0.005, 0.024, 0.03), BLACK)
        b.pop(prev)
    for k in range(4):
        prev = b.push((0, 0, 0), k * 90)
        lamp_post(b, 0.07, -size * 0.32, 0.13)
        b.pop(prev)
    return b


def tree_model(kind):
    b = Builder()
    tree(b, 0, 0, 0.2, kind=kind)
    return b


def car(kind):
    """A small car 0.08 wide and 0.16 long driving toward +Z; the body is the caller's paint color."""
    b = Builder()
    tire = C((0.08, 0.08, 0.09), 0.0, 0.3)
    window = C((0.15, 0.2, 0.26), 0.4, 0.9)
    L, Wd = 0.16, 0.078
    if kind == 2:
        # A box van.
        b.box((0, 0.042, -0.01), (Wd, 0.06, 0.13), PAINT, bevel=0.004)
        b.box((0, 0.035, 0.06), (Wd, 0.045, 0.04), PAINT, bevel=0.004)
        b.box((0, 0.05, 0.081), (Wd - 0.012, 0.018, 0.003), window)
        b.box((0, 0.074, -0.01), (Wd * 0.9, 0.004, 0.12), WHITE)
    else:
        b.box((0, 0.025, 0), (Wd, 0.026, L), PAINT, bevel=0.005)
        b.loft([(-Wd * 0.46, -L * 0.3), (Wd * 0.46, -L * 0.3), (Wd * 0.46, L * 0.18), (-Wd * 0.46, L * 0.18)],
               [(-Wd * 0.4, -L * 0.22), (Wd * 0.4, -L * 0.22), (Wd * 0.4, L * 0.08), (-Wd * 0.4, L * 0.08)],
               0.038, 0.062, window, cap=PAINT)
        if kind == 1:
            b.box((0, 0.068, -0.01), (0.03, 0.012, 0.016), C((0.95, 0.85, 0.2)))
            b.box((0, 0.025, 0), (Wd + 0.002, 0.006, L * 0.6), C((0.1, 0.1, 0.1)))
    for sx in (-1, 1):
        for sz in (-0.05, 0.05):
            b.cyl((sx * Wd * 0.48, 0.015, sz), 0.03, 0.012, tire, segs=10, r=rot(0, 0, 90))
    for sx in (-1, 1):
        b.box((sx * Wd * 0.32, 0.03, L / 2 + 0.001), (0.014, 0.008, 0.002), LAMP)
        b.box((sx * Wd * 0.32, 0.03, -L / 2 - 0.001), (0.014, 0.008, 0.002), C((0.9, 0.1, 0.1)))
    return b


def build():
    groups = {"Landmark": landmark(), "Station": station(), "PowerPlant": power_plant(), "WaterTower": water_tower(),
              "Fountain": fountain()}
    for k in range(3):
        groups["Tree%d" % k] = tree_model(k)
        groups["Car%d" % k] = car(k)
    return groups

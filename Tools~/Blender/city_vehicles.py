"""
Things that move: cars, the airliner, the helicopter, the construction crane and the web-swinger's body parts.
Vehicles face +Z (Unity's forward) with their wheels or skids on y = 0.

- Car0..Car5: sedan, taxi, van, sports car, pickup, city bus. "paint" is the caller's color (fixed on the taxi and bus).
- Airliner: about 0.56 long. Its navigation lights are separate chunks (LightL red, LightR green, Strobe, Beacon)
  so CityView can blink them.
- Helicopter, HeliRotor, HeliTail: the body, the main rotor (spins about its own origin, the hub) and the tail rotor
  (spins about local X). HELI_ROTOR / HELI_TAIL are where the hubs sit on the body.
- CraneMast (1 unit tall, stretched to height) and CraneTop (jib, cab and counterweight, turning about Y).
- Sp_*: the web-swinger, one piece per limb with its origin at the joint it turns about; limbs hang down -Y.
"""
import math
from city_core import Builder, mat_name, rot
from city_parts import *
from city_parts import _extrude

HELI_ROTOR = (0.0, 0.092, 0.005)
HELI_TAIL = (0.012, 0.075, -0.205)


def side_profile(b, pts, width, mat, x=0.0):
    """Extrudes a side profile [(z, y)] across the car's width (along X)."""
    _extrude(b, [(-z, y) for z, y in pts], width, mat, x=x, z=0.0, along_z=False)


def wheels(b, zs, track, dia=0.03, width=0.012, rim=(0.75, 0.77, 0.8)):
    tire = C((0.06, 0.06, 0.07), 0.0, 0.25)
    for z in zs:
        for sx in (-1, 1):
            x = sx * track / 2
            b.cyl((x + width / 2, dia / 2, z), dia, width, tire, segs=14, r=rot(0, 0, 90))
            b.cyl((x + sx * width / 2 + 0.001, dia / 2, z), dia * 0.58, 0.002, C(rim, 0.8, 0.6), segs=10, r=rot(0, 0, 90), smooth=False)


def lights(b, front, rear, y, half_w, glow=True):
    for sx in (-1, 1):
        b.box((sx * half_w * 0.7, y, front + 0.001), (0.014, 0.008, 0.003), LAMP)
        b.box((sx * half_w * 0.72, y, rear - 0.001), (0.012, 0.008, 0.003), mat_name("E", "glow", (0.9, 0.08, 0.06)))
    b.box((0, y - 0.01, front + 0.0015), (half_w * 0.9, 0.008, 0.003), C((0.08, 0.08, 0.09), 0.5, 0.6))
    b.box((0, y - 0.004, rear - 0.0015), (0.018, 0.009, 0.002), C((0.95, 0.93, 0.6)))


def bumpers(b, front, rear, w, y=0.014):
    gray = C((0.22, 0.22, 0.24), 0.3, 0.4)
    b.box((0, y, front), (w + 0.002, 0.01, 0.008), gray, bevel=0.002)
    b.box((0, y, rear), (w + 0.002, 0.01, 0.008), gray, bevel=0.002)


def mirrors(b, z, y, half_w, paint):
    for sx in (-1, 1):
        b.box((sx * (half_w + 0.004), y, z), (0.008, 0.006, 0.006), paint)


GLASS_CAR = C((0.10, 0.14, 0.18), 0.5, 0.92)


def sedan(paint=PAINT, taxi=False, police=False):
    b = Builder()
    W, L = 0.078, 0.16
    hw = W / 2
    body = [(-0.08, 0.012), (0.08, 0.012), (0.083, 0.028), (0.078, 0.04), (0.035, 0.046), (-0.052, 0.046), (-0.08, 0.044), (-0.083, 0.028)]
    side_profile(b, body, W, paint)
    cabin = [(0.034, 0.046), (0.012, 0.067), (-0.032, 0.068), (-0.052, 0.046)]
    side_profile(b, cabin, W - 0.01, GLASS_CAR)
    side_profile(b, [(0.012, 0.067), (-0.032, 0.068), (-0.032, 0.0705), (0.012, 0.0695)], W - 0.008, paint)
    for z in (-0.009,):
        b.box((0, 0.057, z), (W - 0.009, 0.022, 0.006), paint)
    wheels(b, (0.05, -0.052), W - 0.004)
    bumpers(b, L / 2 + 0.003, -L / 2 - 0.003, W)
    lights(b, L / 2 + 0.003, -L / 2 - 0.003, 0.034, hw)
    mirrors(b, 0.03, 0.05, hw - 0.004, paint)
    if taxi:
        b.box((0, 0.076, -0.01), (0.03, 0.011, 0.014), C((0.98, 0.95, 0.85)))
        b.box((0, 0.076, -0.0175), (0.024, 0.006, 0.002), C((0.2, 0.2, 0.2)))
        for k in range(8):
            for sx in (-1, 1):
                b.box((sx * (hw + 0.0005), 0.036, -0.05 + k * 0.0125), (0.001, 0.006, 0.0062), BLACK if k % 2 == 0 else C((0.98, 0.98, 0.95)))
    if police:
        b.box((0, 0.075, -0.008), (0.05, 0.008, 0.012), C((0.15, 0.15, 0.17)))
        b.box((-0.014, 0.08, -0.008), (0.02, 0.006, 0.01), mat_name("E", "glow", (0.95, 0.1, 0.1)))
        b.box((0.014, 0.08, -0.008), (0.02, 0.006, 0.01), mat_name("E", "glow", (0.15, 0.35, 1.0)))
        for sx in (-1, 1):
            b.box((sx * (hw + 0.0005), 0.034, 0.0), (0.001, 0.012, 0.09), WHITE)
    return b


def van(paint=PAINT):
    b = Builder()
    W, L = 0.08, 0.17
    hw = W / 2
    body = [(-0.085, 0.012), (0.085, 0.012), (0.087, 0.03), (0.08, 0.044), (0.05, 0.05), (0.035, 0.078), (-0.085, 0.078)]
    side_profile(b, body, W, paint)
    side_profile(b, [(0.049, 0.05), (0.036, 0.074), (0.026, 0.074), (0.026, 0.05)], W + 0.001, GLASS_CAR)
    b.box((0, 0.081, -0.025), (W - 0.004, 0.006, 0.11), WHITE)
    for sx in (-1, 1):
        b.box((sx * (hw + 0.0005), 0.045, -0.03), (0.001, 0.02, 0.07), C((0.95, 0.95, 0.93)))
        b.box((sx * (hw + 0.001), 0.045, -0.03), (0.001, 0.008, 0.05), C((0.2, 0.45, 0.8)))
    wheels(b, (0.055, -0.058), W - 0.004, dia=0.032)
    bumpers(b, L / 2 + 0.003, -L / 2 - 0.003, W)
    lights(b, L / 2 + 0.003, -L / 2 - 0.003, 0.036, hw)
    mirrors(b, 0.04, 0.058, hw, paint)
    b.box((0, 0.05, -L / 2 - 0.0005), (0.002, 0.05, 0.001), C((0.1, 0.1, 0.1)))
    return b


def sports(paint=PAINT):
    b = Builder()
    W, L = 0.08, 0.16
    hw = W / 2
    body = [(-0.08, 0.008), (0.08, 0.008), (0.085, 0.018), (0.075, 0.03), (0.02, 0.036), (-0.06, 0.038), (-0.082, 0.036), (-0.084, 0.02)]
    side_profile(b, body, W, paint)
    side_profile(b, [(0.024, 0.036), (0.0, 0.052), (-0.03, 0.052), (-0.05, 0.038)], W - 0.016, GLASS_CAR)
    side_profile(b, [(0.0, 0.052), (-0.03, 0.052), (-0.03, 0.054), (0.0, 0.054)], W - 0.014, paint)
    b.box((0, 0.045, -0.077), (W - 0.004, 0.004, 0.014), C((0.1, 0.1, 0.1)))
    for sx in (-1, 1):
        b.box((sx * hw * 0.8, 0.04, -0.075), (0.004, 0.012, 0.006), C((0.1, 0.1, 0.1)))
        b.box((sx * (hw + 0.0005), 0.02, -0.01), (0.001, 0.008, 0.03), C((0.08, 0.08, 0.08)))
    wheels(b, (0.05, -0.05), W - 0.002, dia=0.03, width=0.014, rim=(0.85, 0.75, 0.3))
    for sx in (-1, 1):
        b.box((sx * hw * 0.62, 0.026, 0.0815), (0.016, 0.006, 0.003), LAMP)
        b.box((sx * hw * 0.62, 0.03, -0.0835), (0.02, 0.005, 0.003), mat_name("E", "glow", (0.9, 0.08, 0.06)))
    b.box((0, 0.013, 0.083), (W * 0.6, 0.008, 0.003), C((0.08, 0.08, 0.09), 0.5, 0.6))
    return b


def pickup(paint=PAINT):
    b = Builder()
    W, L = 0.082, 0.17
    hw = W / 2
    side_profile(b, [(-0.085, 0.014), (0.085, 0.014), (0.087, 0.032), (0.08, 0.046), (0.035, 0.05), (-0.085, 0.05)], W, paint)
    side_profile(b, [(0.034, 0.05), (0.018, 0.074), (-0.022, 0.075), (-0.025, 0.05)], W - 0.01, GLASS_CAR)
    side_profile(b, [(0.018, 0.074), (-0.022, 0.075), (-0.022, 0.078), (0.018, 0.077)], W - 0.008, paint)
    b.box((0, 0.064, -0.015), (W - 0.009, 0.026, 0.006), paint)
    # The bed: walls around an open box behind the cab.
    b.box((0, 0.052, -0.055), (W - 0.012, 0.004, 0.058), C((0.15, 0.15, 0.16)))
    for sx in (-1, 1):
        b.box((sx * (hw - 0.003), 0.062, -0.055), (0.006, 0.024, 0.06), paint)
    b.box((0, 0.062, -0.085), (W, 0.024, 0.005), paint)
    b.box((0, 0.062, -0.027), (W, 0.024, 0.004), paint)
    wheels(b, (0.055, -0.058), W - 0.002, dia=0.036, width=0.014)
    bumpers(b, L / 2 + 0.003, -L / 2 - 0.003, W, y=0.018)
    lights(b, L / 2 + 0.003, -L / 2 - 0.003, 0.038, hw)
    mirrors(b, 0.03, 0.058, hw, paint)
    return b


def bus():
    b = Builder()
    W, L = 0.082, 0.22
    hw = W / 2
    white = C((0.95, 0.95, 0.94), 0.1, 0.5)
    blue = C((0.15, 0.32, 0.72), 0.1, 0.5)
    side_profile(b, [(-0.11, 0.012), (0.11, 0.012), (0.112, 0.03), (0.11, 0.09), (-0.11, 0.09)], W, white)
    for sx in (-1, 1):
        b.box((sx * (hw + 0.0005), 0.062, -0.002), (0.001, 0.034, 0.2), GLASS_CAR)
        b.box((sx * (hw + 0.001), 0.032, 0), (0.001, 0.012, 0.21), blue)
        for k in range(7):
            b.box((sx * (hw + 0.001), 0.062, -0.09 + k * 0.03), (0.001, 0.034, 0.004), white)
    b.box((0, 0.06, 0.1125), (W - 0.01, 0.045, 0.002), GLASS_CAR)
    b.box((0, 0.085, 0.1125), (W * 0.6, 0.008, 0.002), mat_name("E", "glow", (1.0, 0.7, 0.15)))
    b.box((0, 0.093, -0.02), (W * 0.6, 0.008, 0.08), C((0.7, 0.7, 0.72), 0.4, 0.4))
    wheels(b, (0.072, -0.07), W - 0.002, dia=0.034, width=0.014)
    bumpers(b, L / 2 + 0.003, -L / 2 - 0.003, W)
    lights(b, L / 2 + 0.003, -L / 2 - 0.003, 0.028, hw)
    return b


def airliner():
    """A twin-engine airliner in white with a blue cheatline and tail, cabin windows, and blinking navigation lights."""
    b = Builder()
    white = C((0.96, 0.96, 0.97), 0.3, 0.65)
    belly = C((0.75, 0.77, 0.8), 0.3, 0.6)
    blue = C((0.12, 0.3, 0.72), 0.2, 0.55)
    r = 0.034
    b.chunk("Body")
    sections = [(0.29, 0.002, 0.0), (0.285, 0.012, -0.002), (0.27, 0.022, -0.002), (0.24, 0.031, 0.0), (0.2, r, 0.0),
                (-0.14, r, 0.0), (-0.2, 0.028, 0.006), (-0.25, 0.017, 0.014), (-0.275, 0.006, 0.02), (-0.28, 0.002, 0.021)]
    b.tube(sections, white, segs=20)
    # Belly fairing and cheatline.
    b.tube([(z, rr * 0.82, yc - rr * 0.22) for z, rr, yc in sections[2:-2]], belly, segs=16)
    for sx in (-1, 1):
        b.box((sx * (r - 0.001), 0.0, 0.0), (0.004, 0.006, 0.42), blue, r=rot(0, 0, 0))
        for k in range(30):
            b.box((sx * (r - 0.0005), 0.01, 0.17 - k * 0.011), (0.002, 0.005, 0.004), GLASS_CAR)
        b.box((sx * 0.012, 0.012, 0.262), (0.012, 0.006, 0.012), GLASS_CAR, r=rot(-30, sx * 25, 0))
        b.box((sx * (r - 0.001), 0.0, 0.14), (0.003, 0.016, 0.01), C((0.7, 0.72, 0.75)))
    b.chunk("Wings")
    for sx in (-1, 1):
        root_le, root_te, tip_le, tip_te = 0.07, -0.05, -0.04, -0.09
        span = 0.27
        pts = [(sx * 0.02, -0.012, root_le), (sx * span, 0.012, tip_le), (sx * span, 0.012, tip_te), (sx * 0.02, -0.012, root_te)]
        b.quad_solid(pts, 0.007, white, outward=(0, 1, 0))
        b.quad_solid([(sx * span, 0.012, tip_le), (sx * (span + 0.002), 0.045, tip_le - 0.035), (sx * (span + 0.002), 0.045, tip_te - 0.01), (sx * span, 0.012, tip_te)],
                     0.004, blue, outward=(sx, 0, 0))
        # Engine on a pylon under each wing.
        ex = sx * 0.1
        b.box((ex, -0.022, 0.03), (0.006, 0.018, 0.04), white)
        prev = b.push((ex, 0, 0))
        b.tube([(0.085, 0.017, -0.035), (0.08, 0.02, -0.035), (0.03, 0.02, -0.035), (0.0, 0.014, -0.035), (-0.01, 0.006, -0.035)], C((0.85, 0.86, 0.88), 0.5, 0.6), segs=14)
        b.pop(prev)
        b.cyl((ex, -0.035, 0.0855), 0.034, 0.002, C((0.12, 0.12, 0.14), 0.6, 0.5), segs=14, r=rot(90, 0, 0), smooth=False)
    b.chunk("Tail")
    for sx in (-1, 1):
        b.quad_solid([(sx * 0.01, 0.012, -0.2), (sx * 0.105, 0.016, -0.262), (sx * 0.105, 0.016, -0.282), (sx * 0.01, 0.012, -0.262)], 0.005, white, outward=(0, 1, 0))
    b.quad_solid([(0, 0.02, -0.19), (0, 0.11, -0.26), (0, 0.11, -0.287), (0, 0.022, -0.27)], 0.006, blue, outward=(1, 0, 0))
    b.cyl((0.0035, 0.06, -0.245), 0.025, 0.002, WHITE, segs=16, r=rot(0, 0, 90), smooth=False)
    b.cyl((-0.0035, 0.06, -0.245), 0.025, 0.002, WHITE, segs=16, r=rot(0, 0, 90), smooth=False)
    # Navigation lights.
    b.chunk("LightL")
    b.ball((-0.272, 0.014, -0.06), (0.012, 0.012, 0.012), mat_name("E", "glow", (1.0, 0.12, 0.08)), segs=8, rings=6)
    b.chunk("LightR")
    b.ball((0.272, 0.014, -0.06), (0.012, 0.012, 0.012), mat_name("E", "glow", (0.12, 1.0, 0.3)), segs=8, rings=6)
    b.chunk("Strobe")
    b.ball((0, 0.112, -0.285), (0.01, 0.01, 0.01), mat_name("E", "glow", (1.0, 1.0, 1.0)), segs=8, rings=6)
    b.chunk("Beacon")
    b.ball((0, r + 0.002, 0.0), (0.01, 0.008, 0.01), mat_name("E", "glow", (1.0, 0.15, 0.1)), segs=8, rings=6)
    b.ball((0, -r - 0.008, 0.05), (0.01, 0.008, 0.01), mat_name("E", "glow", (1.0, 0.15, 0.1)), segs=8, rings=6)
    return b


def helicopter():
    """A red and white helicopter: glass nose, cabin with doors, engine hump, tail boom with fin, skids."""
    b = Builder()
    red = C((0.82, 0.12, 0.1), 0.3, 0.6)
    white = C((0.95, 0.95, 0.95), 0.2, 0.55)
    skid = C((0.2, 0.2, 0.22), 0.5, 0.5)
    b.tube([(0.1, 0.004, 0.05), (0.095, 0.02, 0.05), (0.08, 0.034, 0.052), (0.05, 0.042, 0.056), (0.0, 0.044, 0.058),
            (-0.04, 0.04, 0.058), (-0.065, 0.026, 0.062), (-0.08, 0.012, 0.066), (-0.085, 0.004, 0.066)], red, segs=18, sy=0.9)
    # Glass bubble over the nose and windows down the sides.
    b.tube([(0.103, 0.002, 0.058), (0.097, 0.02, 0.06), (0.08, 0.033, 0.064), (0.055, 0.038, 0.068), (0.035, 0.03, 0.074), (0.03, 0.002, 0.075)], GLASS_CAR, segs=16, sy=0.85)
    for sx in (-1, 1):
        b.box((sx * 0.043, 0.06, -0.01), (0.003, 0.022, 0.04), GLASS_CAR)
        b.box((sx * 0.044, 0.04, -0.01), (0.002, 0.006, 0.09), white)
    b.box((0, 0.088, -0.015), (0.04, 0.02, 0.07), red, bevel=0.006)
    b.box((0, 0.098, -0.04), (0.03, 0.014, 0.03), C((0.3, 0.3, 0.32)), bevel=0.004)
    b.cyl((HELI_ROTOR[0], 0.095, HELI_ROTOR[2]), 0.014, 0.012, METAL, segs=10)
    b.chunk("Boom")
    b.tube([(-0.07, 0.018, 0.07), (-0.13, 0.011, 0.074), (-0.2, 0.008, 0.077), (-0.215, 0.006, 0.078)], white, segs=12)
    b.quad_solid([(0, 0.075, -0.19), (0, 0.115, -0.22), (0, 0.115, -0.232), (0, 0.075, -0.215)], 0.005, red, outward=(1, 0, 0))
    b.quad_solid([(-0.03, 0.077, -0.185), (0.03, 0.077, -0.185), (0.03, 0.077, -0.2), (-0.03, 0.077, -0.2)], 0.004, red, outward=(0, 1, 0))
    b.chunk("Skids")
    for sx in (-1, 1):
        b.cyl((sx * 0.045, 0.004, -0.08), 0.008, 0.16, skid, segs=8, r=rot(90, 0, 0))
        b.box((sx * 0.045, 0.004, 0.085), (0.008, 0.008, 0.012), skid, r=rot(-30, 0, 0))
        for z in (0.04, -0.04):
            b.box((sx * 0.036, 0.022, z), (0.004, 0.036, 0.004), skid, r=rot(0, 0, -sx * 20))
    b.chunk("Lights")
    b.ball((0, 0.019, -0.03), (0.01, 0.006, 0.01), mat_name("E", "glow", (1.0, 0.15, 0.1)), segs=8, rings=6)
    return b


def heli_rotor():
    b = Builder()
    blade = C((0.15, 0.15, 0.17), 0.4, 0.5)
    b.cyl((0, 0, 0), 0.02, 0.008, METAL, segs=10)
    for k in range(4):
        prev = b.push((0, 0, 0), k * 90)
        b.box((0.075, 0.006, 0), (0.14, 0.003, 0.014), blade, r=rot(5, 0, 0))
        b.box((0.143, 0.006, 0), (0.006, 0.0032, 0.014), C((0.95, 0.85, 0.2)))
        b.pop(prev)
    return b


def heli_tail():
    b = Builder()
    blade = C((0.15, 0.15, 0.17), 0.4, 0.5)
    b.cyl((0, 0, 0), 0.008, 0.006, METAL, segs=8, r=rot(0, 0, 90))
    for k in range(2):
        b.box((0.0, 0.0, 0.0), (0.003, 0.05, 0.007), blade, r=rot(k * 90, 0, 0))
    return b


def crane_mast():
    """A lattice tower crane mast, one unit tall, stretched to height in Unity."""
    b = Builder()
    yellow = C((0.96, 0.75, 0.12), 0.3, 0.5)
    s = 0.04
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * s / 2, 0.5, sz * s / 2), (0.005, 1.0, 0.005), yellow)
    for k in range(20):
        y = 0.025 + k * 0.05
        for side in range(4):
            prev = b.push((0, 0, 0), side * 90)
            b.box((0, y, -s / 2), (s, 0.003, 0.003), yellow)
            b.box((0, y + 0.025, -s / 2), (math.hypot(s, 0.05), 0.003, 0.003), yellow, r=rot(0, 0, math.degrees(math.atan2(0.05, s))))
            b.pop(prev)
    b.box((0, 0.01, 0), (0.08, 0.02, 0.08), C((0.5, 0.5, 0.52)))
    return b


def crane_top():
    """The slewing top of the crane: cab, a long jib to +X, a counter-jib with weights and a peak with ties."""
    b = Builder()
    yellow = C((0.96, 0.75, 0.12), 0.3, 0.5)
    b.box((0, 0.015, 0), (0.05, 0.03, 0.05), yellow)
    b.box((0.03, 0.025, -0.03), (0.03, 0.03, 0.025), GLASS_CAR)
    L, back = 0.42, 0.16
    for sz in (-1, 1):
        b.box((L / 2, 0.035, sz * 0.012), (L, 0.004, 0.004), yellow)
        b.box((-back / 2, 0.035, sz * 0.012), (back, 0.004, 0.004), yellow)
    b.box((L / 2, 0.058, 0), (L, 0.004, 0.004), yellow)
    for k in range(int(L / 0.03)):
        x = 0.015 + k * 0.03
        b.box((x, 0.046, 0), (0.003, 0.026, 0.024), yellow, r=rot(0, 0, 40 if k % 2 else -40))
    b.box((-back + 0.03, 0.025, 0), (0.05, 0.03, 0.035), C((0.55, 0.55, 0.57)))
    b.box((0, 0.09, 0), (0.012, 0.11, 0.012), yellow)
    for x, l in ((L * 0.6, None), (-back + 0.02, None)):
        dx, dy = x, 0.1
        b.box((x / 2, 0.04 + dy / 2 + 0.005, 0), (math.hypot(dx, dy), 0.002, 0.002), STEEL, r=rot(0, 0, -math.degrees(math.atan2(dy, dx)) if x > 0 else math.degrees(math.atan2(dy, -dx))))
    b.box((L * 0.7, 0.03, 0), (0.02, 0.01, 0.02), C((0.3, 0.3, 0.32)))
    return b


# ---- the web-swinger: limbs with their origin at the joint ----

SUIT_RED = C((0.78, 0.08, 0.1), 0.0, 0.45)
SUIT_BLUE = C((0.1, 0.22, 0.62), 0.0, 0.45)
SUIT_BLACK = C((0.05, 0.05, 0.06), 0.0, 0.4)
LENS = C((0.95, 0.97, 1.0), 0.2, 0.9)

# Joint positions on the body (pelvis origin), shared with CityView.
SP_WAIST = (0.0, 0.004, 0.0)
SP_NECK = (0.0, 0.05, 0.0)
SP_SHOULDER = (0.019, 0.044, 0.0)
SP_ELBOW = 0.028
SP_HIP = (0.009, -0.004, 0.0)
SP_KNEE = 0.034


def sp_pelvis():
    b = Builder()
    b.ball((0, -0.002, 0), (0.028, 0.02, 0.018), SUIT_BLUE, segs=12, rings=8)
    return b


def sp_torso():
    b = Builder()
    # Chest tapering to the waist, built as stacked ellipses.
    for k, (y, w, d) in enumerate(((0.008, 0.026, 0.017), (0.02, 0.03, 0.019), (0.034, 0.036, 0.021), (0.044, 0.038, 0.02))):
        b.ball((0, y, 0), (w, 0.02, d), SUIT_RED, segs=12, rings=8)
    for sx in (-1, 1):
        b.ball((sx * 0.015, 0.02, 0), (0.008, 0.03, 0.016), SUIT_BLUE, segs=8, rings=6)
    b.box((0, 0.035, 0.0105), (0.004, 0.012, 0.001), SUIT_BLACK)
    b.box((0, 0.035, 0.0105), (0.012, 0.002, 0.001), SUIT_BLACK)
    b.box((0, 0.037, 0.0105), (0.01, 0.002, 0.001), SUIT_BLACK, r=rot(0, 0, 30))
    b.box((0, 0.037, 0.0105), (0.01, 0.002, 0.001), SUIT_BLACK, r=rot(0, 0, -30))
    return b


def sp_head():
    b = Builder()
    b.ball((0, 0.005, 0), (0.01, 0.012, 0.01), SUIT_RED, segs=8, rings=6)
    b.ball((0, 0.017, 0.001), (0.019, 0.023, 0.02), SUIT_RED, segs=14, rings=10)
    for sx in (-1, 1):
        b.ball((sx * 0.0045, 0.019, 0.0095), (0.007, 0.0085, 0.002), SUIT_BLACK, segs=8, rings=6, r=rot(0, 0, sx * 25))
        b.ball((sx * 0.0045, 0.019, 0.0105), (0.0055, 0.007, 0.002), LENS, segs=8, rings=6, r=rot(0, 0, sx * 25))
    return b


def sp_upper_arm():
    b = Builder()
    b.ball((0, 0, 0), (0.011, 0.011, 0.011), SUIT_RED, segs=8, rings=6)
    b.cyl((0, -SP_ELBOW, 0), 0.0075, SP_ELBOW, SUIT_RED, segs=8, dia_top=0.0095)
    return b


def sp_forearm():
    b = Builder()
    b.ball((0, 0, 0), (0.0078, 0.0078, 0.0078), SUIT_RED, segs=8, rings=6)
    b.cyl((0, -0.024, 0), 0.006, 0.024, SUIT_RED, segs=8, dia_top=0.0075)
    b.ball((0, -0.028, 0), (0.008, 0.01, 0.0055), SUIT_RED, segs=8, rings=6)
    return b


def sp_thigh():
    b = Builder()
    b.ball((0, 0, 0), (0.013, 0.013, 0.013), SUIT_BLUE, segs=8, rings=6)
    b.cyl((0, -SP_KNEE, 0), 0.009, SP_KNEE, SUIT_BLUE, segs=8, dia_top=0.012)
    return b


def sp_shin():
    b = Builder()
    b.ball((0, 0, 0), (0.0095, 0.0095, 0.0095), SUIT_BLUE, segs=8, rings=6)
    b.cyl((0, -0.03, 0), 0.0072, 0.03, SUIT_RED, segs=8, dia_top=0.009)
    b.ball((0, -0.032, 0.004), (0.008, 0.007, 0.016), SUIT_RED, segs=8, rings=6)
    return b


def build():
    groups = {"Car0": sedan(), "Car1": sedan(C((0.98, 0.78, 0.1), 0.3, 0.7), taxi=True), "Car2": van(),
              "Car3": sports(), "Car4": pickup(), "Car5": bus(), "Police": sedan(C((0.1, 0.1, 0.12), 0.3, 0.7), police=True),
              "Airliner": airliner(), "Helicopter": helicopter(), "HeliRotor": heli_rotor(), "HeliTail": heli_tail(),
              "CraneMast": crane_mast(), "CraneTop": crane_top(),
              "Sp_Pelvis": sp_pelvis(), "Sp_Torso": sp_torso(), "Sp_Head": sp_head(), "Sp_UpperArm": sp_upper_arm(),
              "Sp_Forearm": sp_forearm(), "Sp_Thigh": sp_thigh(), "Sp_Shin": sp_shin()}
    return groups

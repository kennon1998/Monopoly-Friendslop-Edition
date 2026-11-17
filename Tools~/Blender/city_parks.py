"""
Park and ground pieces for CityView.Ground / CityView.Grand (Parks.fbx). Everything stands on y = 0 at its origin at
the size of the primitive version it replaces. CityView pulls the meshes out once and bakes copies into its batcher
(the FBX must stay Read/Write enabled), so keep them low-poly.

Edge strips: one unit long on X (centered), outer face toward -Z at z = 0, scaled along X by the caller to the edge's
length and laid round a rectangle:
- Curb: the chamfered curb round every sidewalk and park block, from the street (Base) to 1.2 mm over the paving.
- PlinthEdge: a property plinth's side: base course, stone wall and the pale coping 6 mm proud of the lawn.
- Rim: the stone rim round the Grand Park canal.

Pieces:
- Balustrade: one lot's length (0..TILE_W on X) of the board-edge balustrade, posts line on z = 0, broken for the walk.
- Gazebo: octagonal floor, six columns, railings, entablature, ribbed copper dome, lantern and gold finial.
- Playground: slide tower, slide, swing set and climbing frame, laid out round the pocket park's center.
- SandPit: timber frame for a 0.22 x 0.18 sandpit (the sand itself stays the C# textured quad).
- Obelisk: the garden square's obelisk on a pedestal.
- Stone: a unit-size faceted stepping stone (1 across), scaled by the caller like the ball it replaces.
- Reeds: a clump of reeds with cattails, 0.08 long on X.
- LilyPad0/1: a lily pad, plain or flowering.
- JetBase: the little basin and nozzle under each canal jet.
- PlazaPlanter: the corner plaza's round planter with its soil and flowers (the tree is planted by CityView).
- Bloom0..5: a little flowering clump in each of the six flower colors (replaces the flower balls).
"""
import math
from city_core import Builder, rot
from city_parts import C, _extrude, WATER
from city_streetprops import STONE, STONE_DARK, SOIL, WOOD, FLOWERS

TILE_W = (4188 - 609) / 9 / 4800 * 14  # BoardLayout.TileWidthWorld

CURB = C((0.84, 0.83, 0.80), 0.0, 0.2)
PLINTH_BASE = C((0.62, 0.57, 0.51), 0.0, 0.15)
WHITE = C((0.97, 0.97, 0.95), 0.0, 0.4)
DOME = C((0.25, 0.55, 0.45), 0.3, 0.5)
GOLD = C((1.0, 0.8, 0.25), 0.8, 0.7)
RED = C((0.9, 0.22, 0.18), 0.0, 0.5)
BLUE = C((0.2, 0.45, 0.9), 0.0, 0.5)
YELLOW = C((1.0, 0.8, 0.15), 0.0, 0.5)
CHAIN = C((0.35, 0.36, 0.38), 0.6, 0.45)
REED = C((0.42, 0.64, 0.22), 0.0, 0.15)
CATTAIL = C((0.40, 0.26, 0.15))
LEAF = C((0.24, 0.50, 0.22), 0.0, 0.2)
PAD = C((0.28, 0.55, 0.25), 0.0, 0.35)
ROCK = C((0.78, 0.76, 0.72), 0.0, 0.2)


def strip(profile, mat, b=None):
    """A unit-long profile [(s, y)] extruded along X; s > 0 is outward (-Z)."""
    b = b or Builder()
    _extrude(b, profile, 1.0, mat)
    return b


def curb():
    return strip([(0.0008, 0), (0.0008, 0.0162), (-0.0022, 0.0192), (-0.022, 0.0192), (-0.022, 0)], CURB)


def plinth_edge():
    # Origin at the sidewalk top (WalkTop); the lawn is at 0.03, the coping top at 0.036. 0.018 deep inward.
    b = strip([(0.003, 0), (0.003, 0.0045), (0.0015, 0.006), (-0.018, 0.006), (-0.018, 0)], PLINTH_BASE)
    strip([(0.0015, 0.006), (0.0015, 0.028), (-0.018, 0.028), (-0.018, 0.006)], STONE_DARK, b)
    strip([(0.003, 0.028), (0.003, 0.0335), (0.0005, 0.036), (-0.018, 0.036), (-0.018, 0.028)], STONE, b)
    return b


def rim():
    return strip([(0, 0), (0, 0.016), (-0.003, 0.02), (-0.012, 0.02), (-0.015, 0.017), (-0.015, 0)], STONE)


def balustrade():
    b = Builder()
    for fa, fb in ((0.06, 0.42), (0.58, 0.94)):
        xa, xb = fa * TILE_W, fb * TILE_W
        mid, ln = (xa + xb) / 2, xb - xa
        b.box((mid, 0.0025, 0), (ln, 0.005, 0.016), STONE)
        b.box((mid, 0.0335, 0), (ln, 0.005, 0.02), STONE)
        b.box((mid, 0.0368, 0), (ln - 0.004, 0.0016, 0.014), STONE)
        # Square piers with caps at the segment ends; the gate piers by the lot's walk get a ball finial.
        for x, gate in ((xa, fa > 0.5), (xb, fb < 0.5)):
            b.box((x, 0.019, 0), (0.016, 0.038, 0.016), STONE)
            b.box((x, 0.04, 0), (0.021, 0.004, 0.021), STONE)
            if gate:
                b.ball((x, 0.047, 0), (0.01, 0.01, 0.01), STONE, segs=6, rings=4)
        # Vase balusters between the piers.
        n = max(1, round((ln - 0.016) / 0.028))
        for i in range(n):
            x = xa + 0.008 + (ln - 0.016) * (i + 0.5) / n
            b.cyl((x, 0.005, 0), 0.006, 0.01, STONE, segs=6, dia_top=0.011, cap=False)
            b.cyl((x, 0.015, 0), 0.011, 0.016, STONE, segs=6, dia_top=0.005, cap=False)
    return b


def gazebo():
    b = Builder()
    b.cyl((0, 0, 0), 0.21, 0.006, STONE, segs=8, smooth=False)
    b.cyl((0, 0.006, 0), 0.19, 0.006, STONE, segs=8, smooth=False)
    cols = []
    for n in range(6):
        a = n * math.pi / 3
        x, z = math.cos(a) * 0.085, math.sin(a) * 0.085
        cols.append((x, z))
        b.box((x, 0.014, z), (0.016, 0.004, 0.016), WHITE)
        b.cyl((x, 0.016, z), 0.011, 0.092, WHITE, segs=8)
        b.box((x, 0.11, z), (0.016, 0.004, 0.016), WHITE)
    # Low railings between the columns, open on the -Z side for the entrance.
    for n in range(6):
        (x0, z0), (x1, z1) = cols[n], cols[(n + 1) % 6]
        if n == 4:
            continue
        mx, mz = (x0 + x1) / 2, (z0 + z1) / 2
        yaw = -math.degrees(math.atan2(z1 - z0, x1 - x0))
        ln = math.hypot(x1 - x0, z1 - z0) - 0.012
        b.box((mx, 0.042, mz), (ln, 0.004, 0.006), WHITE, r=rot(0, yaw, 0))
        b.box((mx, 0.016, mz), (ln, 0.003, 0.005), WHITE, r=rot(0, yaw, 0))
        for t in (-0.25, 0, 0.25):
            b.box((mx + (x1 - x0) * t, 0.029, mz + (z1 - z0) * t), (0.003, 0.024, 0.003), WHITE, r=rot(0, yaw, 0))
    b.cyl((0, 0.112, 0), 0.21, 0.012, WHITE, segs=12, smooth=False)
    b.ball((0, 0.124, 0), (0.2, 0.12, 0.2), DOME, segs=12, rings=8, half=True)
    b.cyl((0, 0.124, 0), 0.204, 0.004, WHITE, segs=12, smooth=False)
    b.cyl((0, 0.178, 0), 0.03, 0.011, WHITE, segs=8)
    b.ball((0, 0.194, 0), (0.012, 0.012, 0.012), GOLD, segs=8, rings=5)
    return b


def playground():
    b = Builder()
    # Slide tower at (-0.16, 0.1): four posts, a deck, a ladder on the far side and a little pyramid roof.
    tx, tz = -0.16, 0.1
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((tx + sx * 0.016, 0.035, tz + sz * 0.016), (0.004, 0.07, 0.004), BLUE)
    b.box((tx, 0.045, tz), (0.038, 0.004, 0.038), YELLOW)
    for sz in (-1, 1):
        b.box((tx, 0.055, tz + sz * 0.016), (0.034, 0.003, 0.002), BLUE)
    b.cyl((tx, 0.07, tz), 0.06, 0.022, RED, segs=4, dia_top=0.0, smooth=False, r=rot(0, 45, 0))
    for sz in (-1, 1):
        b.box((tx - 0.03, 0.023, tz + sz * 0.009), (0.003, 0.05, 0.003), BLUE, r=rot(0, 0, -20))
    for k in range(4):
        y = 0.008 + k * 0.011
        b.box((tx - 0.038 + y * 0.36, y, tz), (0.003, 0.002, 0.018), BLUE)
    # The slide down toward +X, with side walls and a run-out.
    sr = rot(0, 0, -32)
    b.box((-0.105, 0.035, tz), (0.11, 0.003, 0.026), YELLOW, r=sr)
    for sz in (-1, 1):
        b.box((-0.105, 0.04, tz + sz * 0.013), (0.11, 0.008, 0.002), YELLOW, r=sr)
    b.box((-0.045, 0.006, tz), (0.025, 0.003, 0.026), YELLOW)
    # Swing set at (0, -0.02): A-frame legs, top bar, two seats on chains.
    sx0, sz0 = 0.0, -0.02
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.cyl((sx0 + sx * 0.062, 0, sz0 + sz * 0.018), 0.006, 0.083, RED, segs=6, r=rot(-sz * 12, 0, 0))
    b.cyl((sx0 - 0.068, 0.08, sz0), 0.007, 0.136, RED, segs=6, r=rot(0, 0, -90))
    for sx in (-1, 1):
        x = sx0 + sx * 0.028
        for d in (-1, 1):
            b.box((x + d * 0.007, 0.05, sz0), (0.0012, 0.058, 0.0012), CHAIN)
        b.box((x, 0.021, sz0), (0.02, 0.003, 0.012), WOOD)
    # Climbing frame at (0.06, 0.12): a cage of bars under a red deck.
    cx, cz = 0.06, 0.12
    for i in range(3):
        for k in range(3):
            if i == 1 and k == 1:
                continue
            b.box((cx - 0.033 + i * 0.033, 0.03, cz - 0.033 + k * 0.033), (0.004, 0.06, 0.004), YELLOW)
    for y in (0.02, 0.04):
        for s in (-1, 1):
            b.box((cx, y, cz + s * 0.033), (0.07, 0.003, 0.003), YELLOW)
            b.box((cx + s * 0.033, y, cz), (0.003, 0.003, 0.07), YELLOW)
    b.box((cx, 0.065, cz), (0.08, 0.008, 0.08), RED)
    b.box((cx, 0.071, cz), (0.07, 0.004, 0.07), RED)
    return b


def sandpit():
    b = Builder()
    w, d, t = 0.22, 0.18, 0.008
    for s in (-1, 1):
        b.box((0, 0.006, s * (d / 2 + t / 2 - 0.002)), (w + 2 * t - 0.004, 0.012, t), WOOD)
        b.box((s * (w / 2 + t / 2 - 0.002), 0.006, 0), (t, 0.012, d - 0.004), WOOD)
        for sz in (-1, 1):
            b.box((s * (w / 2 + t / 2 - 0.002), 0.008, sz * (d / 2 + t / 2 - 0.002)), (t + 0.003, 0.016, t + 0.003), WOOD)
    return b


def obelisk():
    b = Builder()
    b.box((0, 0.003, 0), (0.058, 0.006, 0.058), STONE_DARK)
    b.box((0, 0.017, 0), (0.046, 0.022, 0.046), STONE)
    b.box((0, 0.03, 0), (0.052, 0.004, 0.052), STONE)
    sq = lambda h: [(-h, -h), (h, -h), (h, h), (-h, h)]
    b.loft(sq(0.0125), sq(0.008), 0.032, 0.102, STONE)
    b.loft(sq(0.008), sq(0.0003), 0.102, 0.115, GOLD)
    return b


def stone():
    b = Builder()
    faces = b.ball((0, 0, 0), (1, 1, 1), ROCK, segs=7, rings=4)
    verts = {v for f in faces for v in f.verts}
    for v in verts:
        k = (v.co.x * 12.9898 + v.co.z * 78.233 + v.co.y * 37.719)
        j = 0.88 + 0.16 * (math.sin(k) * 43758.5453 % 1.0)
        v.co.x *= j
        v.co.z *= j
    b.current.smooth.clear()  # faceted
    return b


def reeds():
    b = Builder()
    for n in range(9):
        x = -0.036 + n * 0.009
        z = 0.006 * math.sin(n * 2.3)
        h = 0.034 + 0.012 * ((n * 7) % 3) / 2
        b.cyl((x, 0, z), 0.0045, h, REED, segs=3, dia_top=0.0, smooth=False, r=rot(6 * math.sin(n * 1.7), 0, 8 * math.cos(n * 1.3)))
    for x, z, h in ((-0.014, 0.002, 0.042), (0.02, -0.003, 0.038)):
        b.cyl((x, 0, z), 0.0015, h, REED, segs=4, cap=False)
        b.cyl((x, h - 0.012, z), 0.0045, 0.011, CATTAIL, segs=6)
    return b


def lily_pad(flower):
    b = Builder()
    b.cyl((0, 0.001, 0), 0.03, 0.002, PAD, segs=10, smooth=False)
    if flower:
        b.cyl((0.003, 0.003, 0.002), 0.012, 0.006, FLOWERS[2], segs=6, dia_top=0.003, smooth=False)
        b.ball((0.003, 0.0085, 0.002), (0.003, 0.003, 0.003), FLOWERS[1], segs=5, rings=3)
    return b


def jet_base():
    b = Builder()
    b.cyl((0, 0, 0), 0.034, 0.004, STONE, segs=10, smooth=False)
    b.cyl((0, 0.004, 0), 0.028, 0.008, STONE, segs=10, smooth=False)
    b.cyl((0, 0.0121, 0), 0.022, 0.0004, WATER, segs=10, smooth=False)
    b.cyl((0, 0.012, 0), 0.006, 0.002, GOLD, segs=6, smooth=False)
    b.cyl((0, 0.014, 0), 0.003, 0.002, GOLD, segs=6, smooth=False)
    return b


def bloom(b, color, x=0.0, z=0.0):
    """A little flowering clump about 0.022 across and 0.02 tall at (x, 0, z)."""
    b.ball((x, 0.0, z), (0.022, 0.024, 0.022), LEAF, segs=6, rings=4, half=True)
    for n in range(3):
        a = n * math.tau / 3 + 0.4
        b.ball((x + math.cos(a) * 0.005, 0.013, z + math.sin(a) * 0.005), (0.009, 0.006, 0.009), color, segs=5, rings=3)
    return b


def plaza_planter():
    b = Builder()
    b.cyl((0, 0, 0), 0.206, 0.006, STONE_DARK, segs=16, smooth=False)
    b.cyl((0, 0.006, 0), 0.196, 0.023, STONE, segs=16)
    b.cyl((0, 0.029, 0), 0.208, 0.006, STONE, segs=16)
    b.cyl((0, 0.035, 0), 0.17, 0.0005, SOIL, segs=16, smooth=False)
    prev = b.push((0, 0.0355, 0))
    for n in range(6):
        a = n * math.pi / 3
        bloom(b, FLOWERS[(n + 1) % len(FLOWERS)], math.cos(a) * 0.065, math.sin(a) * 0.065)
    b.pop(prev)
    return b


def build():
    groups = {"Curb": curb(), "PlinthEdge": plinth_edge(), "Rim": rim(), "Balustrade": balustrade(),
              "Gazebo": gazebo(), "Playground": playground(), "SandPit": sandpit(), "Obelisk": obelisk(),
              "Stone": stone(), "Reeds": reeds(), "LilyPad0": lily_pad(False), "LilyPad1": lily_pad(True),
              "JetBase": jet_base(), "PlazaPlanter": plaza_planter()}
    for k, c in enumerate(FLOWERS):
        groups["Bloom%d" % k] = bloom(Builder(), c)
    return groups

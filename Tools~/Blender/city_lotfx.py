"""
Props that come and go with a lot's state (CityView.Transitions / CityView.Yard), exported to LotFx.fbx.
Every origin is the point the C# places, scales or swings the piece about; sizes match the old primitives.

- SignPost (origin: foot of the post) and SignBoard (origin: the swing pivot under the arm's end, 0.062 along, 0.19 up).
- Banner (rod, cloth and label for a 0.4 wide banner, scaled in X to the lot; origin: the rod, which it unrolls from),
  RodKnob (end cap at each end of the rod), Chain (0.4 long along X, centered, scaled and turned by the C#),
  Padlock (origin: the swing pivot at the top of the shackle).
- Scaffold modules, tiled by CityView.Scaffold along each face (x along the face, outer side -Z, y up):
  ScaffoldBay / ScaffoldBayBrace (0.1 x 0.11 lift: standards at x = 0, deck on top), ScaffoldEnd (closing pair of
  standards), ScaffoldTop (guard rails over the top deck), ScaffoldFoot (sole board and base plates), ScaffoldLadder.
- CraneSection (0.05 of lattice mast, stacked), CraneBase (footing), CraneTop (slewing unit turning about Y at its
  origin: cab, lattice jib to +X, counter-jib with weights, cat head and ties, trolley, hook and a steel beam load).
- Yard pieces (baked into the garden mesh; origin at the base): GrassTuft, Bush, Shrub, Hedge (0.1 module along X),
  HedgeTall (0.1 module), PicketFence (0.1 module), BedEdge (0.05 module), Flower ("paint" = the lot's flower color),
  Lamp ("paint" = post color), Topiary, PathStone (0.06 module), Flagpole.
- PlaqueFrame: brass frame with the panel in "paint" (the owner's color); the token disc and icon stay in C#.
- Crate (the delivery crate dropped on a lot that's just been bought; 0.5 cube, origin at the bottom center, front -Z,
  scaled by the C# to 0.85 of the lot): planked sides and lid in a batten frame with Z braces, a strap in "paint" (the
  owner's color) round the middle and a gold $ badge on the front. CratePlank: one board (0.4 x 0.05 x 0.02, centered)
  that the burst throws off.
"""
import math
from mathutils import Vector
from city_core import Builder, mat_name, rot
from city_parts import C, E, METAL, GLASS, WHITE, _extrude

WOOD = C((0.55, 0.40, 0.26), 0.0, 0.2)
WOOD_DARK = C((0.42, 0.29, 0.18), 0.0, 0.2)
SIGN_WHITE = C((0.97, 0.97, 0.95), 0.0, 0.4)
SIGN_RED = C((1.0, 0.15, 0.1), 0.0, 0.8)
INK = C((0.15, 0.15, 0.18))
CHAIN = C((0.25, 0.25, 0.27), 0.7, 0.5)
LOCK_GOLD = C((0.95, 0.76, 0.28), 0.8, 0.6)
BANNER = C((0.8, 0.1, 0.08), 0.0, 0.35)
ROD = C((0.35, 0.08, 0.06), 0.3, 0.4)
POLE = C((0.72, 0.74, 0.76), 0.6, 0.5)
COUPLER = C((0.38, 0.40, 0.43), 0.6, 0.45)
PLANK = C((0.62, 0.46, 0.28), 0.0, 0.2)
PLANK2 = C((0.55, 0.40, 0.24), 0.0, 0.2)
TOE = C((0.95, 0.55, 0.12), 0.0, 0.3)
YELLOW = C((0.96, 0.75, 0.12), 0.3, 0.5)
CONCRETE = C((0.55, 0.55, 0.57))
CONCRETE_LIGHT = C((0.70, 0.69, 0.66))
CAB_GLASS = C((0.10, 0.14, 0.18), 0.5, 0.92)
LOAD = C((0.85, 0.55, 0.15))
HOOK_BLOCK = C((0.15, 0.15, 0.17), 0.4, 0.5)
SHRUB = C((0.26, 0.56, 0.24), 0.0, 0.15)
SHRUB2 = C((0.42, 0.64, 0.22), 0.0, 0.15)
HEDGE = C((0.17, 0.42, 0.19), 0.0, 0.15)
HEDGE_LIGHT = C((0.22, 0.49, 0.22), 0.0, 0.15)
STEM = C((0.20, 0.45, 0.20), 0.0, 0.15)
MULCH = C((0.36, 0.25, 0.17), 0.0, 0.05)
COPING = C((0.93, 0.91, 0.87), 0.0, 0.25)
EDGE_STONE = C((0.80, 0.77, 0.71), 0.0, 0.2)
PATH = C((0.86, 0.80, 0.68), 0.0, 0.08)
PICKET = C((0.97, 0.97, 0.95), 0.0, 0.4)
GLOBE = E((1.0, 0.97, 0.86))
FLOWER_EYE = C((1.0, 0.86, 0.3), 0.0, 0.3)
CREAM_POLE = C((1.0, 0.97, 0.86), 0.0, 0.9)
GOLD = C((0.95, 0.78, 0.3), 0.8, 0.6)
BRASS = C((0.78, 0.62, 0.30), 0.8, 0.55)
PANEL = mat_name("C", "paint", (1, 1, 1), 0.0, 0.45)
POST_PAINT = mat_name("C", "paint", (1, 1, 1), 0.5, 0.45)
PETAL = mat_name("C", "paint", (1, 1, 1), 0.0, 0.4)


def strut(b, p0, p1, t, mat, t2=None):
    """A square bar from p0 to p1 (Unity coordinates), t thick (t2 deep)."""
    p0, p1 = Vector(p0), Vector(p1)
    d = p1 - p0
    r = Vector((1, 0, 0)).rotation_difference(d.normalized()).to_matrix().to_4x4()
    b.box(tuple((p0 + p1) / 2), (d.length, t, t if t2 is None else t2), mat, r=r)


def arc(b, center, radius, a0, a1, n, t, mat, plane="xy"):
    """A bent bar along a circular arc from angle a0 to a1 (degrees), in the XY or XZ plane."""
    cx, cy, cz = center
    pts = []
    for i in range(n + 1):
        a = math.radians(a0 + (a1 - a0) * i / n)
        if plane == "xy":
            pts.append((cx + math.cos(a) * radius, cy + math.sin(a) * radius, cz))
        else:
            pts.append((cx + math.cos(a) * radius, cy, cz + math.sin(a) * radius))
    for p, q in zip(pts, pts[1:]):
        strut(b, p, q, t, mat)


# ---- for sale sign ----

def sign_post():
    b = Builder()
    # Post 0.2 tall with a cap, the arm out to +X at 0.195, a brace under it and a stake collar at the foot.
    b.box((0, 0.1, 0), (0.012, 0.2, 0.012), WOOD, bevel=0.0015)
    b.box((0, 0.204, 0), (0.016, 0.006, 0.016), WOOD_DARK, bevel=0.0015)
    b.box((0, 0.004, 0), (0.02, 0.008, 0.02), WOOD_DARK, bevel=0.002)
    b.box((0.05, 0.195, 0), (0.11, 0.01, 0.01), WOOD, bevel=0.0015)
    strut(b, (0.004, 0.155, 0), (0.042, 0.191, 0), 0.006, WOOD)
    # Eye bolts under the arm for the board's chains.
    for x in (0.062 - 0.035, 0.062 + 0.035):
        b.torus((x, 0.188, 0), 0.0025, 0.0012, METAL, segs=6, tube_segs=3, r=rot(90, 0, 0))
    return b


def sign_board():
    b = Builder()
    # Short chains from the eye bolts to the board's top corners.
    for cx in (-0.035, 0.035):
        for k in range(4):
            y = -0.003 - k * 0.0055
            b.torus((cx, y, 0), 0.0028, 0.0012, CHAIN, segs=6, tube_segs=3, r=rot(90, 90 * (k % 2), 0))
    # The board: a white panel with a raised rim, a red FOR SALE band and a phone-number line, on both faces.
    b.box((0, -0.06, 0), (0.1, 0.07, 0.008), SIGN_WHITE, bevel=0.0015)
    for face in (-1, 1):
        z = face * 0.0045
        b.box((0, -0.05, z), (0.088, 0.022, 0.002), SIGN_RED)
        b.box((0, -0.078, z), (0.06, 0.008, 0.002), INK)
        # Little white letter strokes on the band suggest the words.
        for i in range(7):
            if i == 3:
                continue
            x = -0.036 + i * 0.012
            b.box((x, -0.05, z + face * 0.0012), (0.006, 0.01, 0.001), SIGN_WHITE)
    return b


# ---- mortgage banner ----

def banner():
    """Rod, cloth and label for a 0.4 wide banner; the C# scales X to the lot's width."""
    b = Builder()
    bw = 0.4
    b.cyl((-(bw + 0.02) / 2, 0, 0), 0.008, bw + 0.02, ROD, segs=8, r=rot(0, 0, -90))
    # Cloth wrapped over the rod, with a swallow-tail hem (points along the bottom).
    b.box((0, -0.04, 0), (bw, 0.08, 0.004), BANNER)
    n = 8
    for i in range(n):
        x0 = -bw / 2 + bw * i / n
        x1 = x0 + bw / n
        tri = [(x0, -0.08, 0), (x1, -0.08, 0), ((x0 + x1) / 2, -0.094, 0)]
        b.poly(tri, BANNER)
        b.poly(tri[::-1], BANNER)
    # Gold trim along the top and above the hem, and the white label.
    for y in (-0.008, -0.074):
        b.box((0, y, 0), (bw, 0.004, 0.0052), LOCK_GOLD)
    b.box((0, -0.045, -0.003), (bw * 0.78, 0.026, 0.002), SIGN_WHITE)
    b.box((0, -0.045, 0.003), (bw * 0.78, 0.026, 0.002), SIGN_WHITE)
    return b


def rod_knob():
    b = Builder()
    b.ball((0, 0, 0), (0.014, 0.014, 0.014), LOCK_GOLD, segs=8, rings=6)
    return b


def chain():
    """A chain of alternating links, 0.4 long along X and centered."""
    b = Builder()
    pitch, radius = 0.008, 0.0045
    n = int(0.4 / pitch)
    for i in range(n):
        x = -0.2 + (i + 0.5) * 0.4 / n
        b.torus((x, 0, 0), radius, 0.0017, CHAIN, segs=6, tube_segs=3, r=rot(90, 0, 0) if i % 2 else None)
    return b


def padlock():
    b = Builder()
    # Chunky body with a rounded top, a keyhole and a cover plate, under a steel shackle.
    b.box((0, -0.034, 0), (0.032, 0.028, 0.012), LOCK_GOLD, bevel=0.003)
    b.box((0, -0.034, -0.0062), (0.02, 0.018, 0.001), BRASS)
    b.cyl((0, -0.031, -0.0062), 0.005, 0.0015, CHAIN, segs=8, r=rot(-90, 0, 0))
    b.box((0, -0.036, -0.0068), (0.0022, 0.006, 0.0015), CHAIN)
    for sx in (-0.011, 0.011):
        b.cyl((sx, -0.022, 0), 0.0045, 0.013, METAL, segs=8)
    arc(b, (0, -0.009, 0), 0.011, 0, 180, 6, 0.0045, METAL)
    return b


# ---- scaffolding ----

SB_W, SB_H, SB_IN, SB_OUT = 0.1, 0.11, 0.012, -0.012


def _standards(b, h, y0=0.0):
    for z in (SB_IN, SB_OUT):
        b.box((0, y0 + h / 2, z), (0.005, h, 0.005), POLE)


def scaffold_bay(brace=False):
    b = Builder()
    _standards(b, SB_H)
    for z in (SB_IN, SB_OUT):
        b.box((SB_W / 2, SB_H - 0.002, z), (SB_W, 0.004, 0.004), POLE)
        b.box((0, SB_H - 0.002, z), (0.008, 0.008, 0.008), COUPLER)
    b.box((0, SB_H - 0.002, 0), (0.004, 0.004, 0.03), POLE)
    # Deck: three boards in two tones, then the guard rails and toe board over the deck below.
    for i, z in enumerate((-0.01, 0.0, 0.01)):
        b.box((SB_W / 2, SB_H + 0.002, z), (SB_W - 0.002, 0.004, 0.0092), PLANK if i != 1 else PLANK2)
    for y in (0.045, 0.085):
        b.box((SB_W / 2, y, SB_OUT - 0.004), (SB_W, 0.003, 0.003), POLE)
    b.box((SB_W / 2, 0.007, SB_OUT - 0.004), (SB_W, 0.012, 0.0018), TOE)
    if brace:
        strut(b, (0.003, 0.004, SB_OUT - 0.007), (SB_W - 0.003, SB_H - 0.006, SB_OUT - 0.007), 0.003, POLE)
    return b


def scaffold_end():
    b = Builder()
    _standards(b, SB_H)
    b.box((0, SB_H - 0.002, 0), (0.004, 0.004, 0.03), POLE)
    for z in (SB_IN, SB_OUT):
        b.box((0, SB_H - 0.002, z), (0.008, 0.008, 0.008), COUPLER)
    return b


def scaffold_top():
    """Guard rails and toe board standing on the top deck (origin on the deck)."""
    b = Builder()
    _standards(b, 0.06)
    for y in (0.03, 0.055):
        b.box((SB_W / 2, y, SB_OUT - 0.004), (SB_W, 0.003, 0.003), POLE)
    b.box((SB_W / 2, 0.01, SB_OUT - 0.004), (SB_W, 0.012, 0.0018), TOE)
    return b


def scaffold_foot():
    b = Builder()
    b.box((0, 0.0025, 0), (0.018, 0.005, 0.036), WOOD_DARK)
    for z in (SB_IN, SB_OUT):
        b.box((0, 0.006, z), (0.01, 0.002, 0.01), COUPLER)
    return b


def scaffold_ladder():
    """A ladder up through one lift, between the standards near the inner side, poking over the deck."""
    b = Builder()
    for x in (0.03, 0.055):
        b.box((x, 0.068, 0.004), (0.003, 0.136, 0.003), POLE)
    for k in range(7):
        b.box((0.0425, 0.012 + k * 0.018, 0.004), (0.025, 0.002, 0.002), POLE)
    return b


# ---- tower crane ----

def crane_section():
    """0.05 of lattice mast, 0.04 square, stacked by the C#."""
    b = Builder()
    s, h = 0.04, 0.05
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * s / 2, h / 2, sz * s / 2), (0.005, h, 0.005), YELLOW)
    for side in range(4):
        prev = b.push((0, 0, 0), side * 90)
        b.box((0, 0.0015, -s / 2), (s, 0.003, 0.003), YELLOW)
        strut(b, (-s / 2, 0.002, -s / 2), (s / 2, h - 0.002, -s / 2), 0.0028, YELLOW)
        b.pop(prev)
    return b


def crane_base():
    b = Builder()
    b.box((0, 0.01, 0), (0.08, 0.02, 0.08), CONCRETE_LIGHT, bevel=0.002)
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * 0.026, 0.026, sz * 0.026), (0.018, 0.012, 0.018), CONCRETE, bevel=0.0015)
            b.box((sx * 0.02, 0.024, sz * 0.02), (0.008, 0.008, 0.008), YELLOW)
    return b


def crane_top():
    """The slewing top: jib to +X (0.42), counter-jib to -X (0.16), cab, cat head, trolley, hook and a beam load."""
    b = Builder()
    L, back, y0, y1, half = 0.42, 0.16, 0.035, 0.062, 0.012
    # Slewing ring and platform.
    b.cyl((0, 0, 0), 0.05, 0.012, CONCRETE, segs=12)
    b.box((0, 0.02, 0), (0.05, 0.016, 0.05), YELLOW, bevel=0.002)
    # Operator's cab on the front side, glazed.
    b.box((0.022, 0.028, -0.032), (0.03, 0.03, 0.024), YELLOW, bevel=0.002)
    b.box((0.022, 0.03, -0.0445), (0.026, 0.02, 0.002), CAB_GLASS)
    b.box((0.0375, 0.03, -0.032), (0.002, 0.02, 0.02), CAB_GLASS)
    # Jib: a triangular lattice (two bottom chords, one top chord) with zigzag lacing on both sloped faces.
    for sz in (-half, half):
        b.box((L / 2, y0, sz), (L, 0.004, 0.004), YELLOW)
    b.box((L / 2, y1, 0), (L, 0.004, 0.004), YELLOW)
    n = 14
    step = L / n
    for k in range(n):
        x0, x1 = k * step, (k + 1) * step
        for sz in (-half, half):
            a, c = ((x0, y0, sz), (x1, y1, 0)) if k % 2 == 0 else ((x0, y1, 0), (x1, y0, sz))
            strut(b, a, c, 0.0025, YELLOW)
        b.box((x1, y0, 0), (0.0025, 0.0025, 2 * half), YELLOW)
    strut(b, (L, y0, 0), (L, y1, 0), 0.004, YELLOW)
    # Counter-jib: a walkway with rails and two concrete weights at the tail.
    b.box((-back / 2, y0, 0), (back, 0.004, 0.03), YELLOW)
    for sz in (-0.015, 0.015):
        b.box((-back / 2, y0 + 0.014, sz), (back, 0.0025, 0.0025), YELLOW)
        for x in (-0.02, -0.07, -0.12):
            b.box((x, y0 + 0.007, sz), (0.0025, 0.014, 0.0025), YELLOW)
    for i, x in enumerate((-back + 0.018, -back + 0.044)):
        b.box((x, y0 - 0.006, 0), (0.024, 0.034, 0.034), CONCRETE if i else CONCRETE_LIGHT, bevel=0.002)
    # Cat head (an A-frame over the mast) and the pendant ties out to the jib and the counter-jib.
    peak = (0.0, 0.13, 0.0)
    for sz in (-0.01, 0.01):
        strut(b, (-0.012, y0, sz), peak, 0.004, YELLOW)
        strut(b, (0.012, y0, sz), peak, 0.004, YELLOW)
    b.box(peak, (0.008, 0.008, 0.024), YELLOW)
    b.ball((0, 0.136, 0), (0.008, 0.008, 0.008), C((1.0, 0.15, 0.1), 0.0, 0.8), segs=6, rings=4)
    for x in (L * 0.62, -back + 0.03):
        strut(b, peak, (x, y1 if x > 0 else y0 + 0.004, 0), 0.0018, METAL)
    # Trolley under the jib at 0.3, the hook cable, block and hook, slings and an orange steel beam.
    tx = 0.3
    b.box((tx, y0 - 0.006, 0), (0.022, 0.008, 0.03), C((0.3, 0.3, 0.32), 0.4, 0.5))
    for sx in (-0.004, 0.004):
        b.box((tx + sx, -0.12, 0), (0.0018, 0.29, 0.0018), METAL)
    b.box((tx, -0.27, 0), (0.016, 0.016, 0.01), LOAD, bevel=0.002)
    b.box((tx, -0.27, -0.0053), (0.016, 0.004, 0.001), HOOK_BLOCK)
    arc(b, (tx, -0.284, 0), 0.0045, 180, 360 + 60, 6, 0.0025, METAL)
    for sx in (-0.022, 0.022):
        strut(b, (tx, -0.285, 0), (tx + sx, -0.304, 0), 0.0015, INK)
    b.box((tx, -0.305, 0), (0.06, 0.002, 0.016), LOAD)
    b.box((tx, -0.31, 0), (0.06, 0.008, 0.002), LOAD)
    b.box((tx, -0.315, 0), (0.06, 0.002, 0.016), LOAD)
    return b


# ---- garden pieces ----

def grass_tuft():
    b = Builder()
    for i, (yaw, tilt, h) in enumerate(((0, 14, 0.026), (120, 18, 0.022), (240, 12, 0.024), (60, 4, 0.02))):
        b.cyl((0, 0, 0), 0.005, h, SHRUB2 if i % 2 == 0 else STEM, segs=3, dia_top=0.0, cap=False,
              smooth=False, r=rot(0, yaw, 0) @ rot(tilt, 0, 0))
    return b


def bush():
    """A straggly bush about 0.06 x 0.04 x 0.05 with a few twigs poking out."""
    b = Builder()
    b.ball((0, 0.018, 0), (0.042, 0.034, 0.036), SHRUB, segs=8, rings=5)
    b.ball((0.014, 0.022, 0.008), (0.03, 0.03, 0.03), SHRUB2, segs=8, rings=5)
    b.ball((-0.016, 0.014, -0.006), (0.028, 0.026, 0.028), SHRUB, segs=8, rings=5)
    for yaw, tilt in ((30, 35), (160, 40), (260, 30)):
        b.cyl((0, 0.02, 0), 0.0025, 0.03, C((0.40, 0.27, 0.16)), segs=3, dia_top=0.0005, smooth=False,
              r=rot(0, yaw, 0) @ rot(tilt, 0, 0))
    return b


def shrub():
    """A clipped round shrub (0.055 wide, 0.05 tall) on a ring of mulch."""
    b = Builder()
    b.cyl((0, 0, 0), 0.066, 0.003, MULCH, segs=10, smooth=False)
    b.ball((0, 0.028, 0), (0.055, 0.05, 0.055), SHRUB, segs=12, rings=8)
    for a in (20, 140, 260):
        x, z = math.cos(math.radians(a)) * 0.018, math.sin(math.radians(a)) * 0.018
        b.ball((x, 0.036, z), (0.02, 0.016, 0.02), HEDGE_LIGHT, segs=6, rings=4)
    return b


def _hedge(h, d, length=0.1):
    b = Builder()
    r = min(d, h) * 0.3
    prof = [(-d / 2, 0), (d / 2, 0), (d / 2, h - r), (d / 2 - r * 0.4, h - r * 0.4), (d / 2 - r, h),
            (-d / 2 + r, h), (-d / 2 + r * 0.4, h - r * 0.4), (-d / 2, h - r)]
    _extrude(b, prof, length, HEDGE, x=length / 2)
    # Leafy lumps along the top so the run doesn't read as a plain box.
    for i, x in enumerate((0.02, 0.055, 0.085)):
        b.ball((x, h - 0.002, (i - 1) * d * 0.15), (0.022, 0.01, d * 0.7), HEDGE_LIGHT, segs=6, rings=4)
    return b


def picket_fence():
    """A white picket fence module, 0.1 long and about 0.04 tall."""
    b = Builder()
    b.box((0.0, 0.022, 0), (0.008, 0.044, 0.008), PICKET)
    b.box((0.0, 0.046, 0), (0.01, 0.004, 0.01), PICKET)
    for y in (0.012, 0.03):
        b.box((0.05, y, 0.003), (0.1, 0.004, 0.003), PICKET)
    for i in range(5):
        x = 0.01 + i * 0.02
        b.box((x, 0.017, -0.001), (0.007, 0.034, 0.003), PICKET)
        for z in (-0.0025, 0.0005):
            tip = [(x - 0.0035, 0.034, z), (x + 0.0035, 0.034, z), (x, 0.039, z)]
            b.poly(tip, PICKET)
            b.poly(tip[::-1], PICKET)
    return b


def bed_edge():
    """Scalloped stone edging for a flower bed, 0.05 long."""
    b = Builder()
    for i in range(2):
        x = 0.0125 + i * 0.025
        b.box((x, 0.004, 0), (0.023, 0.008, 0.006), EDGE_STONE, bevel=0.0015)
    return b


def flower():
    """A flower clump: leaves and three blooms ("paint") with yellow eyes, about 0.02 across."""
    b = Builder()
    b.cyl((0, 0, 0), 0.016, 0.012, STEM, segs=5, dia_top=0.004, smooth=False)
    for x, y, z in ((0.0, 0.016, 0.0), (0.006, 0.011, 0.005), (-0.006, 0.012, -0.004)):
        b.ball((x, y, z), (0.011, 0.006, 0.011), PETAL, segs=6, rings=3)
        b.box((x, y + 0.003, z), (0.003, 0.002, 0.003), FLOWER_EYE)
    return b


def lamp():
    """A garden lamp: base, post ("paint") and a lantern with a glowing globe at 0.118."""
    b = Builder()
    b.cyl((0, 0, 0), 0.018, 0.008, POST_PAINT, segs=8)
    b.cyl((0, 0.008, 0), 0.01, 0.098, POST_PAINT, segs=8, dia_top=0.007)
    b.cyl((0, 0.104, 0), 0.016, 0.004, POST_PAINT, segs=8)
    b.ball((0, 0.118, 0), (0.022, 0.022, 0.022), GLOBE, segs=8, rings=6)
    for a in range(4):
        x, z = math.cos(math.radians(a * 90 + 45)) * 0.008, math.sin(math.radians(a * 90 + 45)) * 0.008
        b.box((x, 0.118, z), (0.0018, 0.026, 0.0018), POST_PAINT)
    b.cyl((0, 0.13, 0), 0.02, 0.004, POST_PAINT, segs=8, dia_top=0.008)
    b.ball((0, 0.136, 0), (0.005, 0.005, 0.005), POST_PAINT, segs=6, rings=4)
    return b


def topiary():
    """A stone planter with a clipped two-ball topiary on a stem (top ball centered at 0.065)."""
    b = Builder()
    b.box((0, 0.009, 0), (0.04, 0.018, 0.04), COPING, bevel=0.002)
    b.box((0, 0.021, 0), (0.044, 0.006, 0.044), COPING, bevel=0.0015)
    b.cyl((0, 0.023, 0), 0.034, 0.002, MULCH, segs=8, smooth=False)
    b.cyl((0, 0.024, 0), 0.005, 0.03, WOOD, segs=6)
    b.ball((0, 0.036, 0), (0.024, 0.02, 0.024), HEDGE, segs=8, rings=6)
    b.ball((0, 0.065, 0), (0.04, 0.04, 0.04), HEDGE, segs=10, rings=7)
    return b


def path_stone():
    """Two flat stepping stones, a 0.06 module along X, 0.06 wide."""
    b = Builder()
    for x, z, w, d, yaw in ((0.015, -0.012, 0.024, 0.026, 8), (0.045, 0.011, 0.026, 0.024, -10)):
        b.box((x, 0.002, z), (w, 0.004, d), PATH, r=rot(0, yaw, 0), bevel=0.0015)
    return b


def flagpole():
    b = Builder()
    b.cyl((0, 0, 0), 0.02, 0.008, COPING, segs=8)
    b.cyl((0, 0.008, 0), 0.008, 0.292, CREAM_POLE, segs=8)
    b.ball((0, 0.304, 0), (0.012, 0.012, 0.012), GOLD, segs=8, rings=6)
    return b


def plaque_frame():
    """The owner plaque: a brass back with a raised rim and rivets around the panel ("paint", the owner's color)."""
    b = Builder()
    b.box((0, 0, 0), (0.2, 0.07, 0.012), BRASS, bevel=0.0015)
    b.box((0, 0, -0.0035), (0.19, 0.06, 0.006), PANEL)
    for y in (-0.033, 0.033):
        b.box((0, y, -0.006), (0.2, 0.004, 0.006), BRASS, bevel=0.001)
    for x in (-0.098, 0.098):
        b.box((x, 0, -0.006), (0.004, 0.07, 0.006), BRASS, bevel=0.001)
    for x in (-0.088, 0.088):
        for y in (-0.023, 0.023):
            b.ball((x, y, -0.0068), (0.005, 0.005, 0.003), BRASS, segs=6, rings=4)
    return b


# ---- delivery crate ----

CRATE_S = 0.5
CRATE_WOOD = C((0.66, 0.47, 0.28), 0.0, 0.2)
CRATE_WOOD2 = C((0.60, 0.42, 0.24), 0.0, 0.2)
CRATE_FRAME = C((0.45, 0.30, 0.17), 0.0, 0.2)
CRATE_CORE = C((0.22, 0.15, 0.09))
CRATE_GOLD = C((1.0, 0.82, 0.25), 0.7, 0.7)
STRAP = mat_name("C", "paint", (1, 1, 1), 0.1, 0.5)


def crate():
    """A 0.5 shipping crate standing on its origin: boards on four sides and the lid, a batten frame, Z braces on the
    sides and back, a strap in the owner's color and a gold $ badge on the front."""
    b = Builder()
    S, h = CRATE_S, CRATE_S / 2
    bt = 0.026  # batten width
    b.box((0, h, 0), (S - 0.016, S - 0.016, S - 0.016), CRATE_CORE)
    # Boards: five per side with dark gaps between them, in two tones; the lid's run front to back.
    n, gap = 5, 0.005
    for side in range(4):
        prev = b.push((0, 0, 0), side * 90)
        for k in range(n):
            y = 0.008 + (k + 0.5) * (S - 0.016) / n
            b.box((0, y, -h + 0.004), (S - 0.016, (S - 0.016) / n - gap, 0.008), CRATE_WOOD if k % 2 else CRATE_WOOD2)
        b.pop(prev)
    for k in range(n):
        x = -h + 0.008 + (k + 0.5) * (S - 0.016) / n
        b.box((x, S - 0.004, 0), ((S - 0.016) / n - gap, 0.008, S - 0.016), CRATE_WOOD if k % 2 else CRATE_WOOD2)
    # Frame: posts up the four corners, rails round the top and bottom of each face, two cleats across the lid.
    for sx in (-1, 1):
        for sz in (-1, 1):
            b.box((sx * (h - bt / 2 + 0.004), h, sz * (h - bt / 2 + 0.004)), (bt, S, bt), CRATE_FRAME, bevel=0.002)
    for side in range(4):
        prev = b.push((0, 0, 0), side * 90)
        for y in (bt / 2, S - bt / 2):
            b.box((0, y, -h - 0.002), (S - 2 * bt, bt, 0.012), CRATE_FRAME, bevel=0.0015)
        if side != 0:
            # A Z brace from bottom left to top right between the rails.
            strut(b, (-h + bt, bt, -h - 0.003), (h - bt, S - bt, -h - 0.003), bt * 0.8, CRATE_FRAME, 0.01)
        # Nail heads at the rail ends.
        for x in (-h + bt * 1.4, h - bt * 1.4):
            for y in (bt / 2, S - bt / 2):
                b.box((x, y, -h - 0.0085), (0.005, 0.005, 0.002), METAL)
        b.pop(prev)
    for z in (-h * 0.92, h * 0.92):
        b.box((0, S + 0.002, z), (S, 0.012, bt), CRATE_FRAME, bevel=0.0015)
    # The strap in the owner's color, with a steel buckle on each side but the front.
    sh = S * 0.16
    b.box((0, h, 0), (S + 0.034, sh, S + 0.034), STRAP)
    for side in (1, 2, 3):
        prev = b.push((0, 0, 0), side * 90)
        b.box((0, h, -h - 0.019), (0.05, sh + 0.012, 0.004), METAL, bevel=0.001)
        b.pop(prev)
    # The badge: a gold-rimmed cream disc across the strap with a gold $.
    fz = -h - 0.017
    b.cyl((0, h, fz), S * 0.36, 0.006, SIGN_WHITE, segs=24, r=rot(-90, 0, 0))
    b.torus((0, h, fz - 0.006), S * 0.18, 0.006, CRATE_GOLD, segs=24, tube_segs=4, r=rot(90, 0, 0))
    r, sw, dz = S * 0.042, S * 0.022, fz - 0.009
    arc(b, (0, h + r, dz), r, 30, 270, 10, sw, CRATE_GOLD)
    arc(b, (0, h - r, dz), r, 90, -150, 10, sw, CRATE_GOLD)
    b.box((0, h, dz), (sw * 0.7, r * 5.6, sw * 0.7), CRATE_GOLD)
    return b


def crate_plank():
    """A loose board from a burst crate, 0.4 x 0.05 x 0.02 and centered, with batten ends and nails."""
    b = Builder()
    b.box((0, 0, 0), (0.4, 0.05, 0.016), CRATE_WOOD, bevel=0.002)
    for x in (-0.18, 0.18):
        b.box((x, 0, -0.011), (0.03, 0.054, 0.006), CRATE_FRAME, bevel=0.0015)
        for y in (-0.014, 0.014):
            b.box((x, y, -0.0148), (0.005, 0.005, 0.002), METAL)
    return b


def build():
    return {
        "SignPost": sign_post(), "SignBoard": sign_board(),
        "Banner": banner(), "RodKnob": rod_knob(), "Chain": chain(), "Padlock": padlock(),
        "ScaffoldBay": scaffold_bay(), "ScaffoldBayBrace": scaffold_bay(True), "ScaffoldEnd": scaffold_end(),
        "ScaffoldTop": scaffold_top(), "ScaffoldFoot": scaffold_foot(), "ScaffoldLadder": scaffold_ladder(),
        "CraneSection": crane_section(), "CraneBase": crane_base(), "CraneTop": crane_top(),
        "GrassTuft": grass_tuft(), "Bush": bush(), "Shrub": shrub(), "Hedge": _hedge(0.036, 0.03),
        "HedgeTall": _hedge(0.06, 0.022), "PicketFence": picket_fence(), "BedEdge": bed_edge(), "Flower": flower(),
        "Lamp": lamp(), "Topiary": topiary(), "PathStone": path_stone(), "Flagpole": flagpole(),
        "PlaqueFrame": plaque_frame(), "Crate": crate(), "CratePlank": crate_plank(),
    }

"""
The colosseum where players roll for turn order (Arena.cs), in Unity coordinates centered on the arena's middle,
its entrance facing -Z (south, toward the board). Two groups in Colosseum.fbx:
    Colosseum     the detailed model for the turn order intro: stepped stone podium, a sand floor with a marble kerb,
                  three tiers of seats with stairways, two storeys of round arches between engaged columns with a
                  vaulted corridor behind, an attic with windows and pilasters, a terracotta frieze, a heavy cornice,
                  gold statues along the top and a temple-front entrance with a pediment.
    ColosseumFar  the same outline at a fraction of the triangles, left on the skyline once the game starts.
The numbers match Arena.cs (FloorY 0.3, floor radius 2.5, wall radius 4.2, wall top 1.55); the pedestals, braziers,
pennants, $ inlay and lawn stay in code.
"""
import math
from city_core import Builder, rot
from city_parts import C, P, GOLD, pediment

FLOOR_Y, FLOOR_R, WALL_R, WALL_TOP = 0.3, 2.5, 4.2, 1.55
STOREY = 0.48

MARBLE = C((0.95, 0.93, 0.88), 0.0, 0.35)
SHADE = C((0.82, 0.79, 0.73), 0.0, 0.25)
SEAT = C((0.88, 0.84, 0.76), 0.0, 0.2)
DEEP = C((0.42, 0.38, 0.34), 0.0, 0.15)
TERRACOTTA = C((0.72, 0.36, 0.22), 0.0, 0.3)
SAND = C((0.92, 0.82, 0.60), 0.0, 0.05)
PODIUM = P("stone", (0.86, 0.83, 0.77))
STATUE = GOLD


def ring_boxes(b, r, y, h, depth, segs, mat, bevel=0.0, offset=0.5, top=None):
    """A ring of boxes (radius r to their middle, from height y, h tall, depth thick) all the way round."""
    width = 2 * math.pi * r / segs * 1.03
    for i in range(segs):
        prev = b.push((0, 0, 0), (i + offset) * 360 / segs)
        b.box((0, y + h / 2, -r), (width, h, depth), mat, top=top, bevel=bevel)
        b.pop(prev)


def arch(b, x, y_spring, z, span, rise, thick, depth, mat, pieces=9):
    """An elliptical arch of voussoirs over an opening span wide and rise tall above y_spring, in the plane z."""
    rx, ry = span / 2 + thick / 2, rise + thick / 2
    pts = [(x + math.cos(math.pi * k / pieces) * rx, y_spring + math.sin(math.pi * k / pieces) * ry) for k in range(pieces + 1)]
    for k in range(pieces):
        (x0, y0), (x1, y1) = pts[k], pts[k + 1]
        length = math.hypot(x1 - x0, y1 - y0) * 1.06
        angle = math.degrees(math.atan2(-(x1 - x0), y1 - y0))
        b.box(((x0 + x1) / 2, (y0 + y1) / 2, z), (thick, length, depth), mat, r=rot(0, 0, angle))


def statue(b, x, y, z, scale=1.0):
    """A gold figure on a little plinth, one arm raised with a wreath."""
    s = scale
    b.box((x, y + 0.03 * s, z), (0.09 * s, 0.06 * s, 0.09 * s), SHADE, bevel=0.004)
    b.cyl((x, y + 0.06 * s, z), 0.06 * s, 0.14 * s, STATUE, segs=10, dia_top=0.04 * s)
    b.ball((x, y + 0.22 * s, z), (0.04 * s, 0.045 * s, 0.04 * s), STATUE, segs=10, rings=8)
    b.box((x + 0.03 * s, y + 0.23 * s, z), (0.014 * s, 0.1 * s, 0.014 * s), STATUE, r=rot(0, 0, -25))
    b.torus((x + 0.055 * s, y + 0.29 * s, z), 0.02 * s, 0.005 * s, STATUE, segs=12, tube_segs=4)
    b.box((x - 0.022 * s, y + 0.16 * s, z), (0.012 * s, 0.07 * s, 0.012 * s), STATUE, r=rot(0, 0, 15))


def detailed():
    b = Builder()
    # ---- podium and floor ----
    b.chunk("Podium")
    for s in range(3):
        b.cyl((0, 0, 0), (WALL_R + 0.6 - s * 0.2) * 2, FLOOR_Y - s * 0.1, PODIUM, segs=72, smooth=False,
              top=MARBLE if s == 2 else None)
    b.chunk("Floor")
    b.cyl((0, 0, 0), FLOOR_R * 2, FLOOR_Y + 0.002, SAND, segs=64, smooth=False)
    b.torus((0, FLOOR_Y + 0.03, 0), FLOOR_R + 0.04, 0.04, MARBLE, segs=64, tube_segs=6)

    # ---- seating: three tiers, a marble lip on each, eight stairways ----
    b.chunk("Seats")
    for t in range(3):
        r = FLOOR_R + 0.35 + t * 0.4
        top = FLOOR_Y + 0.22 + t * 0.24
        ring_boxes(b, r, 0.0, top, 0.42, 64, SEAT if t % 2 == 0 else SHADE, top=SEAT)
        ring_boxes(b, r - 0.19, top, 0.025, 0.06, 64, MARBLE, bevel=0.006)
    for s in range(8):
        prev = b.push((0, 0, 0), s * 45 + 22.5)
        for k in range(6):
            r = FLOOR_R + 0.2 + k * 0.2
            b.box((0, FLOOR_Y + 0.05 + k * 0.12, -r), (0.22, 0.1, 0.2), MARBLE, bevel=0.005)
        b.pop(prev)

    # ---- the outer wall: two storeys of arcades, then the attic ----
    b.chunk("Arcade")
    bays = 40
    bay_w = 2 * math.pi * WALL_R / bays
    pier = 0.07
    opening = bay_w - pier
    for i in range(bays):
        prev = b.push((0, 0, 0), i * 360 / bays)
        for storey in range(2):
            y0 = FLOOR_Y + storey * STOREY
            rise = STOREY * 0.34
            spring = y0 + STOREY - 0.06 - rise - 0.035
            # Pier between arches, an engaged column in front of it, base and capital.
            b.box((-bay_w / 2, y0 + STOREY / 2, -WALL_R), (pier, STOREY, 0.12), MARBLE)
            b.cyl((-bay_w / 2, y0 + 0.02, -WALL_R - 0.05), 0.05, STOREY - 0.07, MARBLE, segs=12)
            b.box((-bay_w / 2, y0 + 0.012, -WALL_R - 0.05), (0.07, 0.024, 0.07), SHADE, bevel=0.004)
            b.box((-bay_w / 2, y0 + STOREY - 0.05, -WALL_R - 0.05), (0.075, 0.02, 0.075), SHADE, bevel=0.004)
            # The arch, with the wall filling the spandrels up to the beam.
            arch(b, 0, spring, -WALL_R, opening, rise, 0.035, 0.12, MARBLE)
            fill_from = spring + rise * 0.6
            b.box((0, (fill_from + y0 + STOREY - 0.03) / 2, -WALL_R + 0.02), (opening, y0 + STOREY - 0.03 - fill_from, 0.08), SHADE)
            # The corridor behind: a vaulted back wall in shadow, and its floor.
            b.box((0, y0 + STOREY / 2, -WALL_R + 0.3), (bay_w * 0.95, STOREY, 0.05), DEEP)
            b.box((0, y0 + 0.005, -WALL_R + 0.15), (bay_w, 0.01, 0.3), SHADE)
        b.pop(prev)
    # Beams over each storey.
    for storey in range(2):
        y = FLOOR_Y + (storey + 1) * STOREY - 0.04
        ring_boxes(b, WALL_R - 0.02, y, 0.05, 0.2, bays, MARBLE, bevel=0.008, offset=0)
        ring_boxes(b, WALL_R + 0.01, y + 0.045, 0.02, 0.16, bays, SHADE, offset=0)

    b.chunk("Attic")
    attic_y = FLOOR_Y + 2 * STOREY + 0.02
    ring_boxes(b, WALL_R - 0.05, attic_y, WALL_TOP - attic_y, 0.18, bays, MARBLE, offset=0)
    for i in range(bays):
        prev = b.push((0, 0, 0), i * 360 / bays)
        # Pilasters on the piers, small square windows between them.
        b.box((-bay_w / 2, (attic_y + WALL_TOP) / 2, -WALL_R - 0.05), (0.05, WALL_TOP - attic_y, 0.02), SHADE)
        if i % 2 == 0:
            b.box((0, attic_y + 0.13, -WALL_R - 0.045), (0.09, 0.07, 0.012), DEEP)
        b.pop(prev)
    ring_boxes(b, WALL_R + 0.05, attic_y + 0.2, 0.05, 0.03, bays, TERRACOTTA, offset=0)
    # The crowning cornice: two stepped rings.
    ring_boxes(b, WALL_R - 0.05, WALL_TOP - 0.01, 0.04, 0.3, bays, MARBLE, bevel=0.008, offset=0)
    ring_boxes(b, WALL_R - 0.04, WALL_TOP + 0.03, 0.025, 0.36, bays, SHADE, bevel=0.006, offset=0)

    # ---- the entrance on the south: a temple front over the arcade ----
    b.chunk("Entrance")
    z = -WALL_R - 0.28
    for k in range(4):
        x = -0.48 + k * 0.32
        b.box((x, FLOOR_Y + 0.02, z), (0.17, 0.04, 0.17), MARBLE, bevel=0.006)
        b.cyl((x, FLOOR_Y + 0.04, z), 0.13, 0.96, MARBLE, segs=16)
        for f in range(8):
            a = f * math.pi / 4
            b.box((x + math.cos(a) * 0.064, FLOOR_Y + 0.52, z + math.sin(a) * 0.064), (0.012, 0.86, 0.012), SHADE)
        b.box((x, FLOOR_Y + 1.02, z), (0.18, 0.05, 0.18), SHADE, bevel=0.008)
    b.box((0, FLOOR_Y + 1.09, z + 0.05), (1.28, 0.1, 0.42), MARBLE, bevel=0.01)
    b.box((0, FLOOR_Y + 1.09, z - 0.165), (1.2, 0.05, 0.01), TERRACOTTA)
    pediment(b, 0, z + 0.05, FLOOR_Y + 1.14, 1.32, 0.3, 0.4, MARBLE)
    b.torus((0, FLOOR_Y + 1.24, z - 0.16), 0.07, 0.012, GOLD, segs=16, tube_segs=6, r=rot(90, 0, 0))
    for k in range(5):
        b.box((0, FLOOR_Y - 0.03 - k * 0.06, z - 0.28 - k * 0.09), (1.3 + k * 0.08, 0.06, 0.18), MARBLE, bevel=0.005)

    # ---- statues along the top and on the pediment ----
    b.chunk("Statues")
    statue(b, 0, FLOOR_Y + 1.44, z + 0.05, 1.3)
    for x in (-0.6, 0.6):
        statue(b, x, FLOOR_Y + 1.14, z + 0.05, 0.9)
    for i in range(10):
        prev = b.push((0, 0, 0), i * 36 + 18)
        statue(b, 0, WALL_TOP + 0.055, -WALL_R + 0.05, 0.9)
        b.pop(prev)
    return b


def far():
    """The skyline stand-in: podium, wall with arch shadows, frieze, cornice, entrance block and seats."""
    b = Builder()
    for s in range(2):
        b.cyl((0, 0, 0), (WALL_R + 0.6 - s * 0.3) * 2, FLOOR_Y - s * 0.15, PODIUM, segs=32, smooth=False)
    b.cyl((0, 0, 0), FLOOR_R * 2, FLOOR_Y + 0.01, SAND, segs=24, smooth=False)
    for t in range(3):
        ring_boxes(b, FLOOR_R + 0.35 + t * 0.4, 0.0, FLOOR_Y + 0.22 + t * 0.24, 0.42, 20, SEAT if t % 2 == 0 else SHADE)
    segs = 24
    ring_boxes(b, WALL_R - 0.05, FLOOR_Y, WALL_TOP - FLOOR_Y, 0.2, segs, MARBLE, offset=0)
    width = 2 * math.pi * WALL_R / segs
    for i in range(segs):
        prev = b.push((0, 0, 0), (i + 0.5) * 360 / segs)
        for storey in range(2):
            y0 = FLOOR_Y + storey * STOREY
            for half in (-0.25, 0.25):
                b.box((half * width, y0 + STOREY * 0.45, -WALL_R - 0.06), (width * 0.32, STOREY * 0.7, 0.01), DEEP)
        b.pop(prev)
    ring_boxes(b, WALL_R + 0.06, FLOOR_Y + 2 * STOREY + 0.22, 0.05, 0.03, segs, TERRACOTTA, offset=0)
    ring_boxes(b, WALL_R - 0.04, WALL_TOP, 0.05, 0.34, segs, SHADE, offset=0)
    z = -WALL_R - 0.28
    b.box((0, FLOOR_Y + 0.55, z), (1.1, 1.1, 0.3), MARBLE)
    pediment(b, 0, z + 0.05, FLOOR_Y + 1.14, 1.32, 0.3, 0.4, MARBLE)
    return b


def build():
    return {"Colosseum": detailed(), "ColosseumFar": far()}

"""
The Deadlock playing pieces (Billy, The Doorman, Viscous) from the user's STL figures.

STLs have no color, so each figure is painted by region: rules in front-view pixel coordinates (an 800 px square
orthographic view from -Y framing the figure's original bounds, px to the right, py down) pick a color per face;
the first rule that matches wins. A rule can paint only faces seen from one direction (nothing between them and that
side), so a gun held across the body does not paint the chest behind it.

Each figure is decimated to token size, turned to face Unity -Z (the picture camera), and exported as
Assets/Resources/Art/Tokens/<Name>.fbx with materials named Tok_RRGGBB_mMM_sSS (metallic, smoothness in percent),
which TokenStudio rebuilds with ModelKit.Lit.

Run headless:  blender -b --factory-startup --python tokens_deadlock.py -- <stl dir> [<preview dir>]
"""
import bpy, bmesh, math, os, sys
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

args = sys.argv[sys.argv.index("--") + 1:]
STL = args[0]
PREVIEW = args[1] if len(args) > 1 else None
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "Art", "Tokens")

# name: (r, g, b, metallic, smoothness)
SKIN = (0.93, 0.76, 0.62, 0.0, 0.35)


def rect(x0, x1, y0, y1, z0=-1e9, z1=1e9):
    """Front-view box; z0..z1 limits depth (pixels from the front view, smaller is nearer that camera)."""
    return lambda px, py, pz: x0 <= px <= x1 and y0 <= py <= y1 and z0 <= pz <= z1


def circle(cx, cy, r):
    return lambda px, py, pz: (px - cx) ** 2 + (py - cy) ** 2 <= r * r


def below(y):
    return lambda px, py, pz: py >= y


def above(y):
    return lambda px, py, pz: py <= y


# Colors from the reference images in Desktop/models (the official Gray World figures and in-game shots).
GOAT = (0.30, 0.18, 0.11, 0.0, 0.35)
HORN = (0.42, 0.27, 0.16, 0.0, 0.45)
MUZZLE = (0.86, 0.80, 0.70, 0.0, 0.3)
LEATHER = (0.24, 0.23, 0.25, 0.0, 0.45)
SHIRT = (0.95, 0.70, 0.12, 0.0, 0.3)
DARK_PANTS = (0.17, 0.12, 0.10, 0.0, 0.3)
SOCKS = (0.86, 0.79, 0.66, 0.0, 0.25)
BROWN_BOOTS = (0.40, 0.23, 0.13, 0.0, 0.4)
WOOD = (0.52, 0.25, 0.12, 0.0, 0.35)
RUST_ORANGE = (0.78, 0.32, 0.12, 0.3, 0.45)
GLOVE_BLACK = (0.10, 0.09, 0.10, 0.0, 0.35)
CRIMSON = (0.52, 0.10, 0.12, 0.0, 0.5)
GOLD = (0.83, 0.62, 0.26, 0.8, 0.65)
GINGER = (0.85, 0.40, 0.17, 0.0, 0.4)
WHITE_GLOVE = (0.94, 0.92, 0.87, 0.0, 0.3)
TROUSERS = (0.20, 0.12, 0.10, 0.0, 0.35)
SHOES = (0.07, 0.05, 0.05, 0.1, 0.75)
GOO = (0.10, 0.62, 0.14, 0.0, 0.92)
GOO_HEAD = (0.16, 0.70, 0.20, 0.0, 0.92)
BLACK = (0.07, 0.07, 0.08, 0.2, 0.5)
STEEL = (0.62, 0.63, 0.66, 0.8, 0.6)

FRONT = Vector((0, -1, 0))   # the view the pixel rules are drawn on
PLUS_X = Vector((1, 0, 0))   # Billy's own front (he faces +X in the STL)
BACK = Vector((0, 1, 0))     # away from the front view

# Each rule: (test, color, seen from): False paints everything in the region; a direction (FRONT, PLUS_X) paints
# only faces turned that way with nothing in front of them; color None removes the faces.
FIGURES = {
    "Billy": dict(
        files=["bILLY-Deadlock.stl"], faces=12000, turn=90.0,
        default=LEATHER,  # charcoal leather jacket
        rules=[
            (below(705), BROWN_BOOTS, False),                    # lace-up boots
            (below(655), SOCKS, False),                          # cream socks over the boots
            (above(125), HORN, False),                           # curled horns
            (rect(0, 336, 220, 335), WOOD, False),               # spiked bat over the shoulder
            (rect(495, 585, 140, 195), WOOD, False),
            (rect(495, 552, 180, 248), GLOVE_BLACK, False),      # gloved hand on the bat
            (rect(468, 545, 108, 238), MUZZLE, PLUS_X),          # pale goat face
            (rect(380, 548, 90, 238), GOAT, False),              # goat head
            (rect(468, 590, 425, 635, z1=256), RUST_ORANGE, FRONT),  # orange SMG, nearer than the leg
            (rect(440, 485, 425, 470, z1=256), GLOVE_BLACK, FRONT),      # gloved hand on the gun
            (rect(470, 535, 238, 395), SHIRT, PLUS_X),           # yellow top under the open jacket
            (below(392), DARK_PANTS, False),                     # dark trousers
        ]),
    "Doorman": dict(
        files=["doorman/obj_1_THE_DOORMAN_V2.stl_B_A.stl"], faces=30000, turn=45.0,
        # Rubble plinth: everything under the knees except the standing shoe (small sculpted faces in its box).
        drop=lambda px, py, pz, area: py > 495 and not (395 <= px <= 490 and 335 <= pz <= 412 and py <= 620 and area < 16),
        default=CRIMSON,  # crimson bellhop jacket
        rules=[
            (rect(395, 490, 505, 625), SHOES, False),            # standing shoe
            (rect(495, 565, 328, 432, 190, 265), SHOES, False),  # raised shoe
            (rect(570, 645, 80, 108, 60, 150), CRIMSON, False),  # pillbox cap crown
            (rect(570, 645, 108, 118, 60, 150), GOLD, False),    # gold cap band
            (rect(570, 645, 112, 160, 110, 150), GINGER, BACK),  # ginger hair at the back of the head
            (rect(582, 598, 112, 145, 60, 135), GINGER, False),  # and swept over the side under the cap
            (rect(570, 645, 118, 170, 60, 128), SKIN, False),    # face and ears
            (rect(690, 745, 78, 160), WHITE_GLOVE, False),       # raised white glove
            (rect(400, 462, 120, 172, 240, 300), WHITE_GLOVE, False),  # fist at the end of the back arm
            # ring of brass keys hanging from the hip, a strip running down and back
            (lambda px, py, pz: 252 <= py <= 325 and abs((pz - 280) - (py - 255) * 0.67) < 11, GOLD, PLUS_X),
            (lambda px, py, pz: py > 250 and px < 680, TROUSERS, False),  # dark brown trousers
        ]),
    "Viscous": dict(
        files=["viscous/obj_1_quant_1.stl"], faces=14000, turn=180.0,
        default=GOO,  # all green goo
        rules=[
            (circle(408, 108, 104), GOO_HEAD, False),            # goo head
            (lambda px, py, pz: py > 165 and circle(408, 108, 114)(px, py, pz), BLACK, False),  # black collar under the head
            (rect(212, 312, 205, 312), BLACK, FRONT),            # black gloves
            (rect(318, 422, 300, 398), BLACK, FRONT),
            (rect(318, 392, 155, 335), STEEL, FRONT),            # silver goo gun
            (rect(222, 478, 222, 290), STEEL, FRONT),
            (below(722), BLACK, False),                          # black boots
        ]),
}


def material(color):
    r, g, b, m, s = color
    name = "Tok_%02X%02X%02X_m%02d_s%02d" % (round(r * 255), round(g * 255), round(b * 255), round(m * 99), round(s * 99))
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (r, g, b, 1.0)
    return mat


def bounds(o):
    vs = [o.matrix_world @ v.co for v in o.data.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    return mn, mx


def build(name, spec):
    bpy.ops.object.select_all(action="DESELECT")
    bpy.ops.wm.stl_import(filepath=os.path.join(STL, spec["files"][0]))
    o = bpy.context.selected_objects[0]
    o.name = name
    bpy.context.view_layer.objects.active = o
    mn, mx = bounds(o)
    center, size = (mn + mx) / 2, max(mx - mn)

    # A display base fused to the figure: removed at full detail, where its big flat faces are easy to tell from the
    # sculpt, so the decimation that follows can't smear it into shards around the feet. Tested per face centre in
    # front-view pixels plus its area in square pixels.
    if "drop" in spec:
        k = 800 / size
        bm = bmesh.new(); bm.from_mesh(o.data)
        doomed = []
        for f in bm.faces:
            p = f.calc_center_median()
            if spec["drop"](400 + (p.x - center.x) * k, 400 - (p.z - center.z) * k, 400 + (p.y - center.y) * k, f.calc_area() * k * k):
                doomed.append(f)
        bmesh.ops.delete(bm, geom=doomed, context="FACES")
        # Bits of the base left inside the kept area come loose once it's gone: keep only the figure's own piece.
        bm.faces.ensure_lookup_table()
        seen, best = set(), []
        for f in bm.faces:
            if f.index in seen: continue
            comp, stack = [], [f]
            seen.add(f.index)
            while stack:
                g = stack.pop(); comp.append(g)
                for e in g.edges:
                    for h in e.link_faces:
                        if h.index not in seen: seen.add(h.index); stack.append(h)
            if len(comp) > len(best): best = comp
        keep = set(f.index for f in best)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index not in keep], context="FACES")
        # Close the openings where the base joined, so the decimation doesn't tear them into strands.
        bmesh.ops.holes_fill(bm, edges=bm.edges, sides=0)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
        bm.to_mesh(o.data); bm.free()

    # Decimate before cutting: collapsing an opened mesh tears it.
    dec = o.modifiers.new("dec", "DECIMATE")
    dec.ratio = min(1.0, spec["faces"] / max(1, len(o.data.polygons)))
    bpy.ops.object.modifier_apply(modifier=dec.name)

    if "cut_below" in spec:
        bm = bmesh.new(); bm.from_mesh(o.data)
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < spec["cut_below"]], context="VERTS")
        bm.to_mesh(o.data); bm.free()

    # Paint.
    bm = bmesh.new(); bm.from_mesh(o.data)
    bm.faces.ensure_lookup_table()
    tree = BVHTree.FromBMesh(bm)
    colors = [spec["default"]] + [r[1] for r in spec["rules"] if r[1] is not None]
    for c in colors:
        if material(c).name not in [m.name for m in o.data.materials]: o.data.materials.append(material(c))
    names = [m.name for m in o.data.materials]
    dropped = []
    for f in bm.faces:
        p = f.calc_center_median()
        px = 400 + (p.x - center.x) * 800 / size
        py = 400 - (p.z - center.z) * 800 / size
        pz = 400 + (p.y - center.y) * 800 / size
        pick = spec["default"]
        for test, color, toward in spec["rules"]:
            if not test(px, py, pz): continue
            if toward:
                if f.normal.dot(toward) < -0.3: continue
                hit, _, _, _ = tree.ray_cast(p + toward * (size * 0.002), toward)
                if hit is not None: continue
            pick = color
            break
        # A rule with no color removes what it covers (the Doorman's display rubble).
        if pick is None: dropped.append(f)
        else: f.material_index = names.index(material(pick).name)
    bmesh.ops.delete(bm, geom=dropped, context="FACES")
    bm.to_mesh(o.data); bm.free()

    # Stand on the origin, then turn to face Blender +Y (Unity -Z after export).
    mn, mx = bounds(o)
    o.data.transform(Matrix.Translation(Vector((-(mn.x + mx.x) / 2, -(mn.y + mx.y) / 2, -mn.z))))
    o.data.transform(Matrix.Rotation(math.radians(spec["turn"]), 4, "Z"))
    for p in o.data.polygons: p.use_smooth = True
    o.data.update()
    o.location = (0, 0, 0)
    return o


def export(o):
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, o.name + ".fbx"), use_selection=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, object_types={"MESH"}, mesh_smooth_type="FACE",
                             use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False,
                             path_mode="STRIP", use_custom_props=False)


def preview(objs):
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.light = "STUDIO"
    sc.display.shading.color_type = "MATERIAL"
    sc.render.resolution_x, sc.render.resolution_y = 1200, 500
    x = 0.0
    for o in objs:
        mn, mx = bounds(o)
        s = 100.0 / (mx.z - mn.z)
        o.scale = (s, s, s)
        o.location = (x, 0, 0)
        x += 110
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = "ORTHO"; cam.data.ortho_scale = 340
    for view, yaw in (("front", 0), ("back", 180)):
        r = math.radians(yaw)
        target = Vector((110, 0, 50))
        cam.location = target + Vector((math.sin(r) * 400, math.cos(r) * 400, 120))
        cam.rotation_euler = (target - cam.location).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(PREVIEW, "tokens_" + view + ".png")
        bpy.ops.render.render(write_still=True)


for o in list(bpy.context.scene.objects): bpy.data.objects.remove(o)
made = []
for name, spec in FIGURES.items():
    o = build(name, spec)
    export(o)
    print(name, "faces", len(o.data.polygons), "materials", len(o.data.materials))
    made.append(o)
if PREVIEW: preview(made)

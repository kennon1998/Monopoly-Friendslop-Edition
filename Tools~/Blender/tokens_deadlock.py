"""
The Deadlock playing pieces (Billy, The Doorman, Viscous) from the user's STL figures.

STLs have no color, so each figure is painted by region: rules in front-view pixel coordinates (an 800 px square
orthographic view from -Y framing the figure's original bounds, px to the right, py down) pick a color per face;
the first rule that matches wins. Rules marked front only paint faces seen from the front (nothing between them and
the camera), so a gun held across the body doesn't paint the chest behind it.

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


def rect(x0, x1, y0, y1):
    return lambda px, py: x0 <= px <= x1 and y0 <= py <= y1


def circle(cx, cy, r):
    return lambda px, py: (px - cx) ** 2 + (py - cy) ** 2 <= r * r


def below(y):
    return lambda px, py: py >= y


def above(y):
    return lambda px, py: py <= y


# Each rule: (test, color, front only)
FIGURES = {
    "Billy": dict(
        files=["bILLY-Deadlock.stl"], faces=12000, turn=90.0,
        default=(0.13, 0.12, 0.13, 0.0, 0.45),  # black leather jacket
        rules=[
            (below(705), (0.92, 0.92, 0.90, 0.0, 0.3), False),           # high-top sneakers
            (below(655), (0.08, 0.08, 0.09, 0.2, 0.4), False),           # boot straps
            (above(125), (0.92, 0.16, 0.55, 0.0, 0.4), False),           # mohawk
            (rect(0, 336, 220, 335), (0.55, 0.37, 0.21, 0.0, 0.3), False),  # spiked bat over the shoulder
            (rect(495, 585, 140, 195), (0.55, 0.37, 0.21, 0.0, 0.3), False),
            (rect(495, 552, 180, 248), SKIN, False),                      # hand on the bat
            (rect(468, 545, 108, 238), SKIN, True),                       # face
            (rect(440, 590, 425, 635), (0.20, 0.21, 0.23, 0.7, 0.5), True),  # SMG
            (rect(392, 482, 378, 472), SKIN, True),                      # forearm, sleeves rolled up
            (below(392), (0.24, 0.31, 0.50, 0.0, 0.25), False),           # jeans
        ]),
    "Doorman": dict(
        files=["doorman/obj_1_THE_DOORMAN_V2.stl_B_A.stl"], faces=20000, turn=45.0, cut_below=17.0,
        default=(0.60, 0.08, 0.10, 0.0, 0.4),  # red bellhop jacket
        rules=[
            (rect(500, 570, 320, 428), (0.06, 0.06, 0.07, 0.1, 0.7), False),  # shoes
            (rect(390, 452, 515, 625), (0.06, 0.06, 0.07, 0.1, 0.7), False),
            (below(545), None, False),                                       # rubble plinth: dropped
            (rect(592, 645, 78, 116), (0.60, 0.08, 0.10, 0.0, 0.4), False),   # pillbox cap
            (rect(596, 650, 112, 172), SKIN, True),                           # face
            (rect(696, 740, 100, 178), (0.95, 0.95, 0.93, 0.0, 0.3), False),  # white gloves
            (rect(452, 502, 66, 118), (0.95, 0.95, 0.93, 0.0, 0.3), False),
            (below(255), (0.10, 0.10, 0.15, 0.0, 0.35), False),               # dark trousers
        ]),
    "Viscous": dict(
        files=["viscous/obj_1_quant_1.stl"], faces=14000, turn=180.0,
        default=(0.78, 0.70, 0.55, 0.0, 0.3),  # tan suit
        rules=[
            (circle(408, 108, 104), (0.38, 0.92, 0.26, 0.0, 0.85), False),     # goo head
            (circle(400, 180, 30), (0.38, 0.92, 0.26, 0.0, 0.85), False),     # goo ball at the collar
            (rect(300, 510, 175, 215), (0.36, 0.37, 0.40, 0.6, 0.5), False),   # collar ring
            (rect(212, 312, 205, 312), (0.36, 0.23, 0.13, 0.0, 0.3), True),  # gloves
            (rect(318, 422, 300, 398), (0.36, 0.23, 0.13, 0.0, 0.3), True),
            (rect(318, 392, 155, 335), (0.45, 0.47, 0.50, 0.7, 0.5), True),   # goo gun
            (rect(222, 478, 222, 290), (0.45, 0.47, 0.50, 0.7, 0.5), True),
            (rect(220, 278, 522, 628), (0.36, 0.23, 0.13, 0.0, 0.3), True),  # knee pads
            (rect(456, 545, 506, 618), (0.36, 0.23, 0.13, 0.0, 0.3), True),
            (below(722), (0.30, 0.20, 0.12, 0.0, 0.3), False),                # boots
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
    toward = Vector((0, -1, 0))
    dropped = []
    for f in bm.faces:
        p = f.calc_center_median()
        px = 400 + (p.x - center.x) * 800 / size
        py = 400 - (p.z - center.z) * 800 / size
        pick = spec["default"]
        for test, color, front in spec["rules"]:
            if not test(px, py): continue
            if front:
                if f.normal.y > 0.3: continue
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

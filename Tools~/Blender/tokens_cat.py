"""
The Cat playing piece from the user's LowPolyCat.blend (a colored low-poly orange tabby built from separate parts).

Every mesh is taken in its first-frame pose, joined into one object, stood on the origin and turned to face Blender +Y
(Unity -Z, the picture camera), then exported as Assets/Resources/Art/Tokens/Cat.fbx. The blend's Principled base
colors become materials named Tok_RRGGBB_mMM_sSS (sRGB hex, metallic and smoothness in percent), the same scheme as
tokens_deadlock.py, which TokenStudio rebuilds with ModelKit.Lit.

Run headless:  blender -b LowPolyCat.blend --python tokens_cat.py
"""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "Art", "Tokens")

# Shine per material: eyes and pupils glossy, fur and nose soft.
FINISH = {"Cat_Eye": (0.0, 0.9), "Cat_Pupil": (0.0, 0.9), "Cat_Pink": (0.0, 0.5)}
DEFAULT_FINISH = (0.0, 0.35)


def srgb(c):
    return 12.92 * c if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055


def token_material(source):
    b = next((n for n in source.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None) if source.use_nodes else None
    r, g, bl = (b.inputs["Base Color"].default_value if b else source.diffuse_color)[:3]
    m, s = FINISH.get(source.name, DEFAULT_FINISH)
    name = "Tok_%02X%02X%02X_m%02d_s%02d" % (round(srgb(r) * 255), round(srgb(g) * 255), round(srgb(bl) * 255), round(m * 99), round(s * 99))
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = (r, g, bl, 1.0)
    return mat


scene = bpy.context.scene
scene.frame_set(scene.frame_start)
deps = bpy.context.evaluated_depsgraph_get()

# Join every posed part into one mesh, keeping each face's material.
bm = bmesh.new()
materials = []
for o in [o for o in scene.objects if o.type == "MESH"]:
    ev = o.evaluated_get(deps)
    part = ev.to_mesh()
    part.transform(o.matrix_world)
    slots = []
    for slot in o.material_slots:
        mat = token_material(slot.material)
        if mat not in materials: materials.append(mat)
        slots.append(materials.index(mat))
    offset = len(bm.faces)
    bm.from_mesh(part)
    bm.faces.ensure_lookup_table()
    for f in bm.faces[offset:]:
        f.material_index = slots[f.material_index] if slots else 0
    ev.to_mesh_clear()

mesh = bpy.data.meshes.new("Cat")
bm.to_mesh(mesh); bm.free()
for mat in materials: mesh.materials.append(mat)

# Stand on the origin, then turn from facing -Y to facing +Y.
vs = [v.co for v in mesh.vertices]
mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
mesh.transform(Matrix.Translation(Vector((-(mn.x + mx.x) / 2, -(mn.y + mx.y) / 2, -mn.z))))
mesh.transform(Matrix.Rotation(math.radians(180), 4, "Z"))
mesh.update()

for o in list(scene.objects): bpy.data.objects.remove(o)
cat = bpy.data.objects.new("Cat", mesh)
scene.collection.objects.link(cat)
bpy.context.view_layer.objects.active = cat
cat.select_set(True)

os.makedirs(OUT, exist_ok=True)
bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, "Cat.fbx"), use_selection=True,
                         apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                         bake_space_transform=True, object_types={"MESH"}, mesh_smooth_type="FACE",
                         use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False,
                         path_mode="STRIP", use_custom_props=False)
print("Cat faces", len(mesh.polygons), "materials", [m.name for m in materials])

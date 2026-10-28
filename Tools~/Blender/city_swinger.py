"""
The web-swinger as one smooth, skinned body (Swinger.fbx, group "Swinger"), replacing the seven rigid Sp_* limbs.

Built in Unity coordinates around the pelvis joint, facing +Z, in a slight A-pose (arms 35 degrees and legs 8 degrees
out from straight down) so the limbs don't fuse to the body: rounded forms for each part are fused with a voxel
remesh, smoothed and reduced, then colored by region (red head, chest panel, shoulders, outer arms, gloves and boots;
blue sides, inner arms and legs; black chest and back emblems; white eye lenses in black rims).

Skinning: an armature in the .blend shows the rig, and every vertex carries its two strongest bones and the first
one's weight in its vertex color (R = bone a, G = bone b, as (index + 0.5) / 16; B = weight of a). CityView.Swinger
rebuilds the skin in Unity with the swing code's own joints as the bones, so the existing animation drives it.
Bone order (must match CityView.SwingerBones): 0 Pelvis, 1 Torso, 2 Head, 3 UpperArm+X, 4 Forearm+X, 5 Thigh+X,
6 Shin+X, 7 UpperArm-X, 8 Forearm-X, 9 Thigh-X, 10 Shin-X.
"""
import math
import bpy, bmesh
from mathutils import Vector, Matrix
import city_core
from city_core import Builder, rot, TO_BLENDER, mat_name

ARM_OUT, LEG_OUT = 35.0, 8.0
RED = mat_name("C", "flat", (0.80, 0.08, 0.10), 0.0, 0.45)
BLUE = mat_name("C", "flat", (0.10, 0.22, 0.62), 0.0, 0.45)
BLACK = mat_name("C", "flat", (0.05, 0.05, 0.07), 0.0, 0.5)
LENS = mat_name("C", "flat", (0.95, 0.97, 1.0), 0.0, 0.9)

# Joints (Unity coordinates, pelvis at the origin), as CityView.BuildSwinger places them.
PELVIS = Vector((0, 0, 0))
TORSO = Vector((0, 0.004, 0))
HEAD = Vector((0, 0.054, 0))
SHOULDER_Y, ELBOW_LEN, HAND_LEN = 0.048, 0.028, 0.03
HIP_Y, KNEE_LEN, FOOT_LEN = -0.004, 0.034, 0.036


def limb_dir(side, angle):
    """Straight down, swung out to the side by angle degrees (Unity Euler(0, 0, side * angle))."""
    a = math.radians(side * angle)
    return Vector((math.sin(a), -math.cos(a), 0))


def joints():
    """Every bone as (name, head, tail) in Unity coordinates, in the order above."""
    bones = [("Pelvis", Vector((0, -0.008, 0)), TORSO), ("Torso", TORSO, Vector((0, 0.048, 0))),
             ("Head", HEAD, Vector((0, 0.082, 0)))]
    per_side = []
    for side in (1, -1):
        sh = Vector((side * 0.019, SHOULDER_Y, 0))
        el = sh + limb_dir(side, ARM_OUT) * ELBOW_LEN
        hand = el + limb_dir(side, ARM_OUT) * HAND_LEN
        hip = Vector((side * 0.009, HIP_Y, 0))
        knee = hip + limb_dir(side, LEG_OUT) * KNEE_LEN
        foot = knee + limb_dir(side, LEG_OUT) * FOOT_LEN
        tag = "+X" if side > 0 else "-X"
        per_side += [("UpperArm" + tag, sh, el), ("Forearm" + tag, el, hand), ("Thigh" + tag, hip, knee), ("Shin" + tag, knee, foot)]
    return bones + per_side


def body():
    """Rounded forms for every part, overlapping so the remesh fuses them into one body."""
    b = Builder()
    m = RED
    # Pelvis, glutes, abdomen, rib cage, chest, shoulder girdle, neck, head.
    b.ball((0, -0.003, 0), (0.025, 0.02, 0.018), m, segs=20, rings=14)
    for sx in (-1, 1):
        b.ball((sx * 0.0065, -0.006, -0.0045), (0.012, 0.013, 0.012), m, segs=16, rings=12)
    b.ball((0, 0.012, 0), (0.024, 0.024, 0.017), m, segs=20, rings=14)
    b.ball((0, 0.029, 0.001), (0.035, 0.027, 0.021), m, segs=20, rings=14)
    for sx in (-1, 1):
        b.ball((sx * 0.0075, 0.035, 0.0055), (0.017, 0.013, 0.012), m, segs=16, rings=12)
    b.ball((0, 0.042, -0.001), (0.046, 0.013, 0.019), m, segs=20, rings=14)
    b.cyl((0, 0.044, 0), 0.0095, 0.014, m, segs=16)
    b.ball((0, 0.066, 0.001), (0.0185, 0.024, 0.021), m, segs=24, rings=18)
    b.ball((0, 0.059, 0.006), (0.013, 0.012, 0.012), m, segs=16, rings=12)
    for side in (1, -1):
        sh = Vector((side * 0.019, SHOULDER_Y, 0))
        arm, leg = limb_dir(side, ARM_OUT), limb_dir(side, LEG_OUT)
        el = sh + arm * ELBOW_LEN
        hip = Vector((side * 0.009, HIP_Y, 0))
        knee = hip + leg * KNEE_LEN
        r_arm, r_leg = rot(0, 0, side * ARM_OUT), rot(0, 0, side * LEG_OUT)
        # Deltoid, biceps / triceps, elbow, forearm, wrist and hand.
        b.ball(tuple(sh + Vector((side * 0.0015, -0.001, 0))), (0.0145, 0.0135, 0.013), m, segs=16, rings=12)
        b.cyl(tuple(el), 0.0082, ELBOW_LEN, m, segs=16, dia_top=0.0105, r=r_arm)
        b.ball(tuple(sh + arm * 0.013 + Vector((0, 0, 0.001))), (0.0108, 0.017, 0.0108), m, segs=16, rings=12, r=r_arm)
        b.ball(tuple(el), (0.0082, 0.0082, 0.0082), m, segs=12, rings=10)
        wrist = el + arm * 0.026
        b.cyl(tuple(wrist), 0.0064, 0.026, m, segs=16, dia_top=0.0082, r=r_arm)
        b.ball(tuple(el + arm * 0.009), (0.0095, 0.015, 0.0092), m, segs=16, rings=12, r=r_arm)
        b.ball(tuple(wrist + arm * 0.004 + Vector((0, 0, 0.001))), (0.0072, 0.011, 0.0056), m, segs=16, rings=12, r=r_arm)
        # Thigh, knee, calf, shin, ankle and foot.
        b.cyl(tuple(knee), 0.0104, KNEE_LEN, m, segs=16, dia_top=0.0145, r=r_leg)
        b.ball(tuple(hip + leg * 0.014 + Vector((0, 0, 0.001))), (0.0138, 0.027, 0.0142), m, segs=16, rings=12, r=r_leg)
        b.ball(tuple(knee), (0.0095, 0.0095, 0.0095), m, segs=12, rings=10)
        ankle = knee + leg * 0.03
        b.cyl(tuple(ankle), 0.0068, 0.03, m, segs=16, dia_top=0.0092, r=r_leg)
        b.ball(tuple(knee + leg * 0.01 + Vector((0, 0, -0.0016))), (0.0106, 0.018, 0.0106), m, segs=16, rings=12, r=r_leg)
        b.ball(tuple(ankle + Vector((0, -0.002, 0.0045))), (0.0084, 0.0065, 0.017), m, segs=16, rings=12, r=r_leg)
    return b


def details():
    """Eye lenses in black rims and the chest and back emblems, kept as their own (unremeshed) pieces."""
    b = Builder()
    for sx in (-1, 1):
        b.ball((sx * 0.0048, 0.0688, 0.0093), (0.0086, 0.0102, 0.0024), BLACK, segs=16, rings=10, r=rot(-8, sx * 24, sx * 28))
        b.ball((sx * 0.0049, 0.0688, 0.0101), (0.0068, 0.0084, 0.0022), LENS, segs=16, rings=10, r=rot(-8, sx * 24, sx * 28))
    for z, flip in ((0.0112, 1), (-0.0099, -1)):
        y = 0.032
        b.ball((0, y, z), (0.0042, 0.0058, 0.0018), BLACK, segs=10, rings=8)
        for k in range(4):
            sx = -1 if k % 2 == 0 else 1
            up = 1 if k < 2 else -1
            b.box((sx * 0.0052, y + up * 0.0018, z), (0.0085, 0.0011, 0.0011), BLACK, r=rot(0, 0, sx * up * 32))
    return b


# Rough radius of the body around each bone, so a point follows the bone whose surface is nearest.
RADII = [0.012, 0.016, 0.011, 0.0055, 0.0045, 0.0068, 0.005, 0.0055, 0.0045, 0.0068, 0.005]


def seg_param(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / ab.length_squared))
    return (a + ab * t - p).length, t


def weights(p, bones):
    """The two bones with the nearest surfaces (only bones on the point's own side), and the first one's share."""
    side = 0 if p.x >= 0 else 1
    allowed = [0, 1, 2] + [3 + 4 * side + k for k in range(4)]
    scored = []
    for i in allowed:
        d, _ = seg_param(p, bones[i][1], bones[i][2])
        scored.append((max(d - RADII[i], 0.0) + 0.0012, i))
    scored.sort()
    (d0, i0), (d1, i1) = scored[0], scored[1]
    w0, w1 = 1.0 / d0 ** 4, 1.0 / d1 ** 4
    share = w0 / (w0 + w1)
    # Clear winners stay rigid: no blending far from a joint.
    if share > 0.85:
        return i0, i0, 1.0
    return i0, i1, share


def classify(p, bones):
    """The suit's color at a point of the fused body (Unity coordinates), by the bone it follows."""
    i, _, _ = weights(p, bones)
    if i == 2:
        return RED
    if i == 1:
        # The red chest panel widens to the shoulders; blue down the sides.
        half = 0.0055 + 0.012 * min(1.0, max(0.0, (p.y - 0.004) / 0.038))
        return RED if abs(p.x) < half or p.y > 0.043 else BLUE
    if i == 0:
        return BLUE
    if i in (3, 7):
        # Upper arm: blue on the underside toward the body, red over the top.
        return BLUE if (abs(p.x) < 0.024 and p.y < 0.036) else RED
    if i in (4, 8):
        return RED
    if i in (5, 9):
        return BLUE
    _, t = seg_param(p, bones[i][1], bones[i][2])
    return RED if t > 0.5 else BLUE


def to_unity(v):
    return Vector((-v.x, v.z, -v.y))


def build_object(voxel=0.0011, target_tris=9000):
    city_core.clear_scene()
    made = city_core.assemble({"Swinger": body(), "SwingerDetails": details()})
    body_obj = next(o for o in made if o.name.startswith("Swinger_"))
    det = [o for o in made if o.name.startswith("SwingerDetails_")]
    empties = [o for o in made if o.type == "EMPTY"]
    for o in empties:
        for c in list(o.children):
            mw = c.matrix_world.copy()
            c.parent = None
            c.matrix_world = mw
    # Fuse, smooth, reduce.
    bpy.context.view_layer.objects.active = body_obj
    for o in bpy.context.selected_objects:
        o.select_set(False)
    body_obj.select_set(True)
    rm = body_obj.modifiers.new("Remesh", "REMESH")
    rm.mode = "VOXEL"
    rm.voxel_size = voxel
    rm.use_smooth_shade = True
    bpy.ops.object.modifier_apply(modifier=rm.name)
    sm = body_obj.modifiers.new("Smooth", "CORRECTIVE_SMOOTH")
    sm.iterations = 6
    sm.smooth_type = "LENGTH_WEIGHTED"
    sm.use_only_smooth = True
    bpy.ops.object.modifier_apply(modifier=sm.name)
    tris = sum(len(p.vertices) - 2 for p in body_obj.data.polygons)
    if tris > target_tris:
        dm = body_obj.modifiers.new("Decimate", "DECIMATE")
        dm.ratio = target_tris / tris
        bpy.ops.object.modifier_apply(modifier=dm.name)
    # Suit colors by region.
    bones = joints()
    me = body_obj.data
    me.materials.clear()
    names = [RED, BLUE, BLACK, LENS]
    for n in names:
        me.materials.append(city_core.get_material(n))
    for poly in me.polygons:
        poly.material_index = names.index(classify(to_unity(poly.center), bones))
        poly.use_smooth = True
    # Join the details in, then remove the empties.
    for o in det:
        o.select_set(True)
    bpy.context.view_layer.objects.active = body_obj
    bpy.ops.object.join()
    for o in empties:
        bpy.data.objects.remove(o, do_unlink=True)
    body_obj.name = "Swinger_Body"
    return body_obj


def skin(obj):
    """Writes the bone weights into the vertex colors (see the module notes) and adds an armature to show the rig."""
    bones = joints()
    me = obj.data
    if "Skin" in me.color_attributes:
        me.color_attributes.remove(me.color_attributes["Skin"])
    col = me.color_attributes.new("Skin", "FLOAT_COLOR", "POINT")
    vg = {}
    for name, _, _ in bones:
        vg[name] = obj.vertex_groups.get(name) or obj.vertex_groups.new(name=name)
    for v in me.vertices:
        p = to_unity(obj.matrix_world @ v.co)
        i0, i1, w0 = weights(p, bones)
        col.data[v.index].color = ((i0 + 0.5) / 16.0, (i1 + 0.5) / 16.0, w0, 1.0)
        vg[bones[i0][0]].add([v.index], w0, "REPLACE")
        if i1 != i0:
            vg[bones[i1][0]].add([v.index], 1.0 - w0, "REPLACE")
    me.color_attributes.active_color = col
    # The rig, for looking at in Blender (Unity drives its own joints).
    arm_data = bpy.data.armatures.new("SwingerRig")
    rig = bpy.data.objects.new("SwingerRig", arm_data)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    parents = {"Torso": "Pelvis", "Head": "Torso", "UpperArm+X": "Torso", "UpperArm-X": "Torso", "Forearm+X": "UpperArm+X",
               "Forearm-X": "UpperArm-X", "Thigh+X": "Pelvis", "Thigh-X": "Pelvis", "Shin+X": "Thigh+X", "Shin-X": "Thigh-X"}
    for name, a, b in bones:
        eb = arm_data.edit_bones.new(name)
        eb.head = TO_BLENDER @ a
        eb.tail = TO_BLENDER @ b
    for name, parent in parents.items():
        arm_data.edit_bones[name].parent = arm_data.edit_bones[parent]
    bpy.ops.object.mode_set(mode="OBJECT")
    mod = obj.modifiers.new("Armature", "ARMATURE")
    mod.object = rig
    return rig


def build_and_export():
    import os
    obj = build_object()
    rig = skin(obj)
    holder = bpy.data.objects.new("Swinger", None)
    bpy.context.scene.collection.objects.link(holder)
    obj.parent = holder
    for o in bpy.context.selected_objects:
        o.select_set(False)
    holder.select_set(True)
    obj.select_set(True)
    bpy.context.view_layer.objects.active = holder
    path = os.path.join(city_core.OUT, "Swinger.fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, object_types={"EMPTY", "MESH"},
                             mesh_smooth_type="FACE", use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False,
                             path_mode="STRIP", use_custom_props=False, colors_type="LINEAR")
    tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
    return path, tris, len(obj.data.vertices), rig

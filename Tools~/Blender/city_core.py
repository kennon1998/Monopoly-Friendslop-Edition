"""
Core of the city model builder: run inside Blender (see build_city.py).

Geometry is written in Unity's local coordinates (y up, a building's front facing -Z, 1 unit = 1 Unity unit) and
converted to Blender's axes on export, so the numbers read like the C# that places them.

Materials are named by role, and CityModels.cs rebuilds each one from its name at runtime with the game's own
textures and tints (so unowned buildings can still fade and mortgaged ones go gray):

    <Kind>_<style>_<RRGGBB>[_m<metallic%>_s<smoothness%>]

    W  wall with windows (BuildingSkins.Wall(style)), one window bay per 0.09 x 0.11 units, snapped to whole bays
    P  plain wall of a style (no windows), same scale, not snapped
    B  brick photo (Bricks086), one copy per 0.7 x 0.35 units
    R  roof covering (BuildingSkins.Roof(style)), one copy per 0.16 units, U along the ridge
    G  glass curtain wall photo (skyscraper_a), 32 x 24 panels per copy, snapped to whole panels
    O  office windows photo (glass_office), 14 x 8 bays per copy, snapped to whole bays
    T  tiled cladding photo (tiled_facade), 7 floors per copy, snapped to whole floors
    C  plain color; style "paint" is replaced by the caller's accent color (a car's paint)
    E  glowing color (lamps, signs)
    A  water (CityModels' animated ripple material), one ripple copy per 0.3 units

UVs are baked so every material can use a tiling of (1, 1) in Unity.
"""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
PROJECT = os.path.normpath(os.path.join(HERE, "..", ".."))
OUT = os.path.join(PROJECT, "Assets", "Resources", "Art", "CityModels")

# Kind -> (copy width, copy height, snap u, snap v, cells per copy u, cells per copy v); sizes are per cell.
KINDS = {
    "W": (0.09, 0.11, True, True, 1, 1),
    "P": (0.09, 0.11, False, False, 1, 1),
    "B": (0.7, 0.35, False, False, 1, 1),
    "R": (0.16, 0.16, False, False, 1, 1),
    "G": (1.3 / 32, 1.3 / 24, True, True, 32, 24),
    "O": (0.09, 0.11, True, True, 14, 8),
    "T": (0.77, 0.11, False, True, 1, 7),
    "A": (0.3, 0.3, False, False, 1, 1),
}

# Rough colors of each texture, only so Blender's viewport preview reads like the game.
PREVIEW = {
    ("W", "brick"): (0.62, 0.3, 0.22), ("P", "brick"): (0.62, 0.3, 0.22), ("B", "photo"): (0.6, 0.28, 0.2),
    ("G", "grid"): (0.35, 0.5, 0.62), ("O", "office"): (0.42, 0.5, 0.58), ("T", "tiled"): (0.62, 0.5, 0.4),
}

# Unity (x, y, z) -> Blender (-x, -z, y); Unity's FBX import maps it back.
TO_BLENDER = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))
TO_UNITY3 = TO_BLENDER.to_3x3().transposed()


def hexc(c):
    return "%02X%02X%02X" % tuple(max(0, min(255, round(v * 255))) for v in c)


def mat_name(kind, style, color=(1, 1, 1), metallic=0.0, smooth=None):
    name = "%s_%s_%s" % (kind, style, hexc(color))
    if smooth is not None or metallic:
        name += "_m%d_s%d" % (round(metallic * 100), round((0.3 if smooth is None else smooth) * 100))
    return name


def get_material(name):
    m = bpy.data.materials.get(name)
    if m is not None:
        return m
    m = bpy.data.materials.new(name)
    kind, style, hx = name.split("_")[:3]
    tint = tuple(int(hx[i:i + 2], 16) / 255 for i in (0, 2, 4))
    base = PREVIEW.get((kind, style), (0.85, 0.85, 0.85) if kind in "WPRT" else (1, 1, 1))
    col = tuple(a * b for a, b in zip(tint, base)) + (1,)
    m.diffuse_color = col
    m.use_nodes = True
    bsdf = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
    if bsdf is not None:
        bsdf.inputs["Base Color"].default_value = col
        if kind == "E":
            for key in ("Emission Color", "Emission"):
                if key in bsdf.inputs:
                    bsdf.inputs[key].default_value = col
                    break
            if "Emission Strength" in bsdf.inputs:
                bsdf.inputs["Emission Strength"].default_value = 2.0
    return m


def rot(x=0.0, y=0.0, z=0.0):
    """Unity's Quaternion.Euler(x, y, z) as a matrix (Z, then X, then Y)."""
    return (Matrix.Rotation(math.radians(y), 4, "Y") @ Matrix.Rotation(math.radians(x), 4, "X")
            @ Matrix.Rotation(math.radians(z), 4, "Z"))


def trs(pos=(0, 0, 0), r=None, scale=(1, 1, 1)):
    m = Matrix.Translation(Vector(pos))
    if r is not None:
        m = m @ r
    return m @ Matrix.Diagonal(Vector(scale).to_4d())


Y_UP = Matrix.Rotation(math.radians(-90), 4, "X")  # Blender primitives run along Z; ours run along Y.


class Chunk:
    """One exported mesh object (one renderer in Unity, one piece when a building crumbles)."""

    def __init__(self):
        self.bm = bmesh.new()
        self.mats = []
        self.smooth = set()

    def slot(self, name):
        if name not in self.mats:
            self.mats.append(name)
        return self.mats.index(name)


class Builder:
    """Collects geometry for one model (one group in an FBX), split into named chunks."""

    def __init__(self):
        self.chunks = {}
        self.current = None
        self.offset = Matrix.Identity(4)
        self.chunk("Body")

    def chunk(self, name):
        if name not in self.chunks:
            self.chunks[name] = Chunk()
        self.current = self.chunks[name]
        return self

    @property
    def bm(self):
        return self.current.bm

    def _faces(self, verts):
        faces = set()
        for v in verts:
            faces.update(v.link_faces)
        return faces

    def _assign(self, faces, mat, smooth=False, side_mat=None, top_mat=None, bottom_mat=None, matrix=None):
        """Assigns materials: top_mat to faces pointing up, bottom_mat down, side_mat/mat the rest."""
        idx = self.current.slot(mat)
        for f in faces:
            n = f.normal
            name = mat
            if top_mat and n.y > 0.7:
                name = top_mat
            elif bottom_mat and n.y < -0.7:
                name = bottom_mat
            elif side_mat and abs(n.y) <= 0.7:
                name = side_mat
            f.material_index = self.current.slot(name) if name != mat else idx
            if smooth:
                self.current.smooth.add(f)

    # ---- primitives (Unity coordinates) ----

    def box(self, center, size, mat, top=None, bottom=None, r=None, bevel=0.0, open_bottom=False):
        m = self.offset @ trs(center, r, size)
        res = bmesh.ops.create_cube(self.bm, size=1.0, matrix=m)
        verts = res["verts"]
        self.bm.normal_update()
        faces = self._faces(verts)
        if open_bottom:
            down = [f for f in faces if f.normal.y < -0.99]
            if down:
                bmesh.ops.delete(self.bm, geom=down, context="FACES_ONLY")
                faces = self._faces(verts)
        if bevel > 0:
            edges = list({e for f in faces for e in f.edges})
            before = set(self.bm.faces) - set(faces)
            bmesh.ops.bevel(self.bm, geom=edges, offset=bevel, segments=1, affect="EDGES", profile=0.5,
                            clamp_overlap=True)
            self.bm.normal_update()
            # bevel replaces the box's own faces too, so take every face that wasn't there before
            faces = {f for f in self.bm.faces if f not in before}
        self.bm.normal_update()
        self._assign(faces, mat, top_mat=top, bottom_mat=bottom)
        return faces

    def block(self, base, w, d, h, mat, top=None, r=None):
        """A box standing on base (x, y, z), no bottom face."""
        x, y, z = base
        return self.box((x, y + h / 2, z), (w, h, d), mat, top=top, r=r, open_bottom=True)

    def cyl(self, base, dia, h, mat, segs=16, top=None, smooth=True, r=None, dia_top=None, cap=True):
        """An upright cylinder (or a cone with dia_top) standing on base."""
        m = self.offset @ Matrix.Translation(Vector(base))
        if r is not None:
            m = m @ r
        m = m @ Matrix.Translation((0, h / 2, 0)) @ Y_UP
        res = bmesh.ops.create_cone(self.bm, cap_ends=cap, cap_tris=False, segments=segs, radius1=dia / 2,
                                    radius2=(dia if dia_top is None else dia_top) / 2, depth=h, matrix=m)
        self.bm.normal_update()
        faces = self._faces(res["verts"])
        self._assign(faces, mat, top_mat=top)
        if smooth:
            # The sides are quads; the caps are the n-gons.
            self.current.smooth.update(f for f in faces if len(f.verts) == 4)
        return faces

    def ball(self, center, size, mat, segs=16, rings=10, r=None, half=False):
        m = self.offset @ trs(center, r, size)
        res = bmesh.ops.create_uvsphere(self.bm, u_segments=segs, v_segments=rings, radius=0.5, matrix=m @ Y_UP)
        verts = res["verts"]
        if half:
            below = [v for v in verts if (self.offset.inverted() @ v.co).y < center[1] - 1e-5]
            bmesh.ops.delete(self.bm, geom=below, context="VERTS")
            verts = [v for v in verts if v.is_valid]
        self.bm.normal_update()
        faces = self._faces(verts)
        self._assign(faces, mat, smooth=True)
        return faces

    def prism(self, points, y0, y1, mat, top=None, bottom_open=True):
        """Extrudes a footprint polygon [(x, z), ...] (counter-clockwise seen from above) from y0 to y1."""
        bm = self.bm
        lo = [bm.verts.new(self.offset @ Vector((x, y0, z))) for x, z in points]
        hi = [bm.verts.new(self.offset @ Vector((x, y1, z))) for x, z in points]
        faces = []
        n = len(points)
        for i in range(n):
            j = (i + 1) % n
            faces.append(bm.faces.new((lo[i], lo[j], hi[j], hi[i])))
        faces.append(bm.faces.new(list(reversed(hi))))
        if not bottom_open:
            faces.append(bm.faces.new(lo))
        bm.normal_update()
        # Make sure the walls face outward whatever the winding was.
        cx = sum(p[0] for p in points) / n
        cz = sum(p[1] for p in points) / n
        center = self.offset @ Vector((cx, (y0 + y1) / 2, cz))
        for f in faces:
            if (f.calc_center_median() - center).dot(f.normal) < 0:
                f.normal_flip()
        self._assign(set(faces), mat, top_mat=top)
        return faces

    def loft(self, bottom, top, y0, y1, mat, cap=None):
        """Walls joining two footprints [(x, z), ...] with the same number of points, at y0 and y1, capped on top."""
        bm = self.bm
        lo = [bm.verts.new(self.offset @ Vector((x, y0, z))) for x, z in bottom]
        hi = [bm.verts.new(self.offset @ Vector((x, y1, z))) for x, z in top]
        n = len(bottom)
        faces = []
        for i in range(n):
            j = (i + 1) % n
            # Split into triangles so twisted sides stay flat.
            faces.append(bm.faces.new((lo[i], lo[j], hi[j])))
            faces.append(bm.faces.new((lo[i], hi[j], hi[i])))
        faces.append(bm.faces.new(list(reversed(hi))))
        bm.normal_update()
        cx = sum(p[0] for p in bottom + top) / (2 * n)
        cz = sum(p[1] for p in bottom + top) / (2 * n)
        center = self.offset @ Vector((cx, (y0 + y1) / 2, cz))
        for f in faces:
            if (f.calc_center_median() - center).dot(f.normal) < 0:
                f.normal_flip()
        self._assign(set(faces), mat, top_mat=cap)
        return faces

    def tube(self, sections, mat, segs=16, sy=1.0):
        """
        A smooth body of revolution along Z through sections [(z, radius, y_center)], closed at both ends
        (a fuselage, a boom). sy squashes it vertically.
        """
        bm = self.bm
        rings = []
        for z, r, yc in sections:
            ring = []
            for i in range(segs):
                a = i / segs * math.tau
                ring.append(bm.verts.new(self.offset @ Vector((math.cos(a) * r, yc + math.sin(a) * r * sy, z))))
            rings.append(ring)
        faces = []
        for k in range(len(rings) - 1):
            a, b2 = rings[k], rings[k + 1]
            for i in range(segs):
                j = (i + 1) % segs
                faces.append(bm.faces.new((a[i], a[j], b2[j], b2[i])))
        caps = [bm.faces.new(rings[0]), bm.faces.new(list(reversed(rings[-1])))]
        bm.normal_update()
        for k, (z, r, yc) in enumerate(sections[:-1]):
            for i in range(segs):
                f = faces[k * segs + i]
                axis = self.offset @ Vector((0, (yc + sections[k + 1][2]) / 2, (z + sections[k + 1][0]) / 2))
                if (f.calc_center_median() - axis).dot(f.normal) < 0:
                    f.normal_flip()
        for f, end in zip(caps, (0, -1)):
            outward = self.offset.to_3x3() @ Vector((0, 0, -1 if sections[end][0] < sections[-1 - end][0] else 1))
            if f.normal.dot(outward) < 0:
                f.normal_flip()
        self._assign(set(faces) | set(caps), mat)
        self.current.smooth.update(faces)
        return faces

    def torus(self, center, radius, tube, mat, segs=24, tube_segs=8, r=None):
        """A ring of radius around center in the XZ plane (turned by r), tube thick."""
        bm = self.bm
        m = self.offset @ trs(center, r)
        rings = []
        for i in range(segs):
            a = i / segs * math.tau
            ring = []
            for j in range(tube_segs):
                t = j / tube_segs * math.tau
                d = radius + math.cos(t) * tube / 2
                ring.append(bm.verts.new(m @ Vector((math.cos(a) * d, math.sin(t) * tube / 2, math.sin(a) * d))))
            rings.append(ring)
        faces = []
        for i in range(segs):
            for j in range(tube_segs):
                a, b2 = rings[i], rings[(i + 1) % segs]
                faces.append(bm.faces.new((a[j], b2[j], b2[(j + 1) % tube_segs], a[(j + 1) % tube_segs])))
        bm.normal_update()
        for f, (i, j) in zip(faces, [(i, j) for i in range(segs) for j in range(tube_segs)]):
            a = i / segs * math.tau
            axis = m @ Vector((math.cos(a) * radius, 0, math.sin(a) * radius))
            if (f.calc_center_median() - axis).dot(f.normal) < 0:
                f.normal_flip()
        self._assign(set(faces), mat, smooth=True)
        return faces

    def poly(self, pts, mat, smooth=False):
        """A single polygon from 3D points (Unity coordinates), facing by its winding (counter-clockwise from the front)."""
        verts = [self.bm.verts.new(self.offset @ Vector(p)) for p in pts]
        f = self.bm.faces.new(verts)
        self.bm.normal_update()
        self._assign({f}, mat, smooth=smooth)
        return f

    def quad_solid(self, corners, thick, mat, outward=None):
        """A slab from four corners in loop order, thickened away from its outer side (toward -outward)."""
        a = [Vector(c) for c in corners]
        n = (a[1] - a[0]).cross(a[2] - a[0]).normalized()
        if outward is not None and n.dot(Vector(outward)) < 0:
            n = -n
        inner = [p - n * thick for p in a]
        bm = self.bm
        vo = [bm.verts.new(self.offset @ p) for p in a]
        vi = [bm.verts.new(self.offset @ p) for p in inner]
        faces = [bm.faces.new(vo), bm.faces.new(list(reversed(vi)))]
        for i in range(4):
            j = (i + 1) % 4
            faces.append(bm.faces.new((vo[j], vo[i], vi[i], vi[j])))
        bm.normal_update()
        center = sum((p for p in a + inner), Vector()) / 8
        center = self.offset @ center
        for f in faces:
            if (f.calc_center_median() - center).dot(f.normal) < 0:
                f.normal_flip()
        self._assign(set(faces), mat)
        return faces

    # ---- placement ----

    def push(self, pos=(0, 0, 0), yaw=0.0):
        """Runs the next calls in a frame moved to pos and turned yaw degrees; returns the previous frame."""
        prev = self.offset
        self.offset = self.offset @ trs(pos, rot(0, yaw, 0))
        return prev

    def pop(self, prev):
        self.offset = prev

    # ---- output ----

    def top(self):
        """Highest point (Unity y) of everything built."""
        best = 0.0
        for c in self.chunks.values():
            for v in c.bm.verts:
                best = max(best, v.co.y)
        return best


def _uv_face(face, layer, kind):
    spec = KINDS.get(kind)
    loops = face.loops
    if spec is None:
        for l in loops:
            l[layer].uv = (0.5, 0.5)
        return
    cu, cv, snap_u, snap_v, per_u, per_v = spec
    n = TO_UNITY3 @ face.normal
    if abs(n.y) > 0.9:
        ua, va = Vector((1, 0, 0)), Vector((0, 0, 1 if n.y > 0 else -1))
    else:
        ua = n.cross(Vector((0, 1, 0))).normalized()
        va = ua.cross(n).normalized()
    pts = [TO_UNITY3 @ l.vert.co for l in loops]
    us = [p.dot(ua) for p in pts]
    vs = [p.dot(va) for p in pts]

    def axis(vals, size, snap, per):
        lo, hi = min(vals), max(vals)
        ext = hi - lo
        if snap and ext > 1e-6:
            count = max(1, round(ext / size))
            return [(v - lo) / ext * count / per for v in vals]
        return [v / size / per for v in vals]

    uu = axis(us, cu, snap_u, per_u)
    vv = axis(vs, cv, snap_v, per_v)
    for l, a, b in zip(loops, uu, vv):
        l[layer].uv = (a, b)


def _finish_chunk(name, chunk):
    bm = chunk.bm
    if not bm.faces:
        return None
    for f in chunk.smooth:
        if f.is_valid:
            f.smooth = True
    bm.transform(TO_BLENDER)
    bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    bm.normal_update()
    # Hard edges where faces meet at a sharp angle; smooth faces blend only across gentle ones.
    for e in bm.edges:
        if len(e.link_faces) == 2:
            a, b = e.link_faces
            if not (a.smooth and b.smooth) or a.normal.angle(b.normal, 0) > math.radians(40):
                e.smooth = False
    layer = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        mname = chunk.mats[f.material_index]
        _uv_face(f, layer, mname.split("_")[0])
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for mname in chunk.mats:
        me.materials.append(get_material(mname))
    ob = bpy.data.objects.new(name, me)
    return ob


def clear_scene():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    for me in list(bpy.data.meshes):
        if me.users == 0:
            bpy.data.meshes.remove(me)


def assemble(groups, collection=None, spacing=None):
    """Turns {group name: Builder} into objects: one empty per group with a mesh object per chunk."""
    coll = collection or bpy.context.scene.collection
    made = []
    for gi, (gname, b) in enumerate(groups.items()):
        empty = bpy.data.objects.new(gname, None)
        coll.objects.link(empty)
        made.append(empty)
        for cname, chunk in b.chunks.items():
            ob = _finish_chunk("%s_%s" % (gname, cname), chunk)
            if ob is None:
                continue
            coll.objects.link(ob)
            ob.parent = empty
            made.append(ob)
        if spacing is not None:
            empty.location = (gi * spacing, 0, 0)
    return made


def export(file_name, groups, preview_spacing=None):
    """Builds the groups into the scene and writes Assets/Resources/Art/CityModels/<file_name>.fbx."""
    clear_scene()
    made = assemble(groups)
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in made:
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, file_name + ".fbx"), use_selection=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, object_types={"EMPTY", "MESH"}, mesh_smooth_type="FACE",
                             use_mesh_modifiers=False, add_leaf_bones=False, bake_anim=False,
                             path_mode="STRIP", use_custom_props=False)
    if preview_spacing is not None:
        for i, o in enumerate([o for o in made if o.parent is None]):
            o.location = (i * preview_spacing, 0, 0)
    return made

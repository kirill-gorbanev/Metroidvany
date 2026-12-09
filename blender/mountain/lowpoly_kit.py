"""Общие кирпичи для моделей «Горы 01» (ep10): low-poly, плоские грани, координаты — КАК В UNITY.

Экспорт FBX как в build_lift_parts.py (axis_forward='-Z', axis_up='Y', bake_space_transform=True): Unity (x, y, z) =
Blender (−x, z, −y). Чтобы не путаться, всё строится в осях Unity через U(): x — вправо, y — вверх, z — вперёд.
Размеры в метрах 1:1.
"""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

OUT = "D:/Metroidvany/MetroidvanyGame/Assets/Location/Mountain/Models/"
RENDERS = "D:/Metroidvany/blender/mountain/renders/"


def U(x, y, z):
    """Точка из осей Unity в оси Blender."""
    return Vector((-x, -z, y))


def Uv(v):
    return U(v[0], v[1], v[2])


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(RENDERS, exist_ok=True)


def mat(name, rgb, rough=0.7, metal=0.0, emit=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*rgb, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if emit > 0:
        for key in ("Emission Color", "Emission"):
            if key in b.inputs:
                b.inputs[key].default_value = (*rgb, 1)
                break
        if "Emission Strength" in b.inputs:
            b.inputs["Emission Strength"].default_value = emit
    m.diffuse_color = (*rgb, 1)
    return m


class Mesh:
    """Набор кусков одной сетки; каждый кусок — свой материал. Координаты — Unity (через U)."""

    def __init__(self, mats):
        self.bm = bmesh.new()
        self.mats = list(mats)

    def _tag(self, verts, mi):
        faces = {f for v in verts for f in v.link_faces}
        for f in faces:
            f.material_index = mi
        return faces

    def frame_box(self, mi, center, ax, ay, az, size, bevel=0.0):
        """Коробка в собственных осях ax/ay/az (Unity-векторы; ортогонализуются) с размерами size вдоль них."""
        bm2 = bmesh.new()
        bmesh.ops.create_cube(bm2, size=1.0)
        bmesh.ops.scale(bm2, vec=Vector(size), verts=list(bm2.verts))
        if bevel > 0:
            bmesh.ops.bevel(bm2, geom=list(bm2.edges), offset=bevel, segments=1, affect='EDGES', profile=0.5,
                            clamp_overlap=True)
        Z = Uv(az).normalized()
        X = Uv(ax)
        X = (X - Z * X.dot(Z)).normalized()
        Y = Z.cross(X)
        if Y.dot(Uv(ay)) < 0:
            Y = -Y
            X = -X
            # сохранить правую тройку: (X, Y, Z) → оба знака сменились
        R = Matrix((X, Y, Z)).transposed().to_4x4()
        bmesh.ops.transform(bm2, matrix=Matrix.Translation(Uv(center)) @ R, verts=list(bm2.verts))
        return self._merge(bm2, mi)

    def box(self, mi, center, size, bevel=0.0):
        """Коробка по осям Unity; size — (x, y, z) Unity."""
        return self.box_raw(mi, center, size, bevel)

    def box_raw(self, mi, center, size, bevel=0.0):
        bm2 = bmesh.new()
        bmesh.ops.create_cube(bm2, size=1.0)
        bmesh.ops.scale(bm2, vec=Vector((size[0], size[2], size[1])), verts=list(bm2.verts))
        if bevel > 0:
            bmesh.ops.bevel(bm2, geom=list(bm2.edges), offset=bevel, segments=1, affect='EDGES', profile=0.5,
                            clamp_overlap=True)
        bmesh.ops.translate(bm2, vec=Uv(center), verts=list(bm2.verts))
        return self._merge(bm2, mi)

    def _merge(self, bm2, mi):
        me = bpy.data.meshes.new("_tmp")
        bm2.to_mesh(me)
        bm2.free()
        n0 = len(self.bm.faces)
        self.bm.from_mesh(me)
        bpy.data.meshes.remove(me)
        self.bm.faces.ensure_lookup_table()
        fs = list(self.bm.faces)[n0:]
        for f in fs:
            f.material_index = mi
        return fs

    def tube(self, mi, p0, p1, r0, r1=None, seg=8, cap=True, rot=0.0):
        """Труба (усечённый конус) от p0 к p1 (Unity), seg граней."""
        r1 = r0 if r1 is None else r1
        a, b = Uv(p0), Uv(p1)
        d = b - a
        L = d.length
        bm2 = bmesh.new()
        bmesh.ops.create_cone(bm2, cap_ends=cap, cap_tris=False, segments=seg, radius1=r0, radius2=r1, depth=L)
        bmesh.ops.rotate(bm2, cent=Vector(), matrix=Matrix.Rotation(rot + math.pi / seg, 4, 'Z'), verts=list(bm2.verts))
        bmesh.ops.translate(bm2, vec=Vector((0, 0, L / 2)), verts=list(bm2.verts))
        q = Vector((0, 0, 1)).rotation_difference(d.normalized())
        bmesh.ops.rotate(bm2, cent=Vector(), matrix=q.to_matrix().to_4x4(), verts=list(bm2.verts))
        bmesh.ops.translate(bm2, vec=a, verts=list(bm2.verts))
        return self._merge(bm2, mi)

    def ball(self, mi, c, r, sub=1, scale=(1, 1, 1)):
        bm2 = bmesh.new()
        bmesh.ops.create_icosphere(bm2, subdivisions=sub, radius=r)
        bmesh.ops.scale(bm2, vec=Vector((scale[0], scale[2], scale[1])), verts=list(bm2.verts))
        bmesh.ops.translate(bm2, vec=Uv(c), verts=list(bm2.verts))
        return self._merge(bm2, mi)

    def uvball(self, mi, c, r, seg=8, rings=5, scale=(1, 1, 1), up=(0, 1, 0)):
        bm2 = bmesh.new()
        bmesh.ops.create_uvsphere(bm2, u_segments=seg, v_segments=rings, radius=r)
        bmesh.ops.scale(bm2, vec=Vector((scale[0], scale[2], scale[1])), verts=list(bm2.verts))
        q = Vector((0, 0, 1)).rotation_difference(Uv(up).normalized())
        bmesh.ops.rotate(bm2, cent=Vector(), matrix=q.to_matrix().to_4x4(), verts=list(bm2.verts))
        bmesh.ops.translate(bm2, vec=Uv(c), verts=list(bm2.verts))
        return self._merge(bm2, mi)

    def dome(self, mi, c, r, up, seg=10, rings=4, squash=1.0):
        """Полусфера (каска) с центром c, макушка в сторону up."""
        bm2 = bmesh.new()
        bmesh.ops.create_uvsphere(bm2, u_segments=seg, v_segments=rings * 2, radius=r)
        kill = [v for v in bm2.verts if v.co.z < -1e-4]
        bmesh.ops.delete(bm2, geom=kill, context='VERTS')
        # закрыть низ
        edges = [e for e in bm2.edges if e.is_boundary]
        if edges:
            bmesh.ops.edgeloop_fill(bm2, edges=edges)
        bmesh.ops.scale(bm2, vec=Vector((1, 1, squash)), verts=list(bm2.verts))
        q = Vector((0, 0, 1)).rotation_difference(Uv(up).normalized())
        bmesh.ops.rotate(bm2, cent=Vector(), matrix=q.to_matrix().to_4x4(), verts=list(bm2.verts))
        bmesh.ops.translate(bm2, vec=Uv(c), verts=list(bm2.verts))
        return self._merge(bm2, mi)

    def ring(self, mi, c, normal, R, r, seg=10, seg2=4):
        """Кольцо-тор (обвязка, моток верёвки): центр c, ось normal, радиус R, толщина r."""
        bm2 = bmesh.new()
        rings = []
        for i in range(seg):
            a = 2 * math.pi * i / seg
            cen = Vector((math.cos(a) * R, math.sin(a) * R, 0))
            out = Vector((math.cos(a), math.sin(a), 0))
            loop = []
            for j in range(seg2):
                b = 2 * math.pi * j / seg2 + math.pi / seg2
                loop.append(bm2.verts.new(cen + out * math.cos(b) * r + Vector((0, 0, 1)) * math.sin(b) * r))
            rings.append(loop)
        for i in range(seg):
            A, B = rings[i], rings[(i + 1) % seg]
            for j in range(seg2):
                bm2.faces.new((A[j], A[(j + 1) % seg2], B[(j + 1) % seg2], B[j]))
        q = Vector((0, 0, 1)).rotation_difference(Uv(normal).normalized())
        bmesh.ops.rotate(bm2, cent=Vector(), matrix=q.to_matrix().to_4x4(), verts=list(bm2.verts))
        bmesh.ops.translate(bm2, vec=Uv(c), verts=list(bm2.verts))
        return self._merge(bm2, mi)

    def hull(self, mi, pts):
        bm2 = bmesh.new()
        vs = [bm2.verts.new(Uv(p)) for p in pts]
        bmesh.ops.convex_hull(bm2, input=vs)
        loose = [v for v in bm2.verts if not v.link_faces]
        bmesh.ops.delete(bm2, geom=loose, context='VERTS')
        bmesh.ops.dissolve_limit(bm2, angle_limit=math.radians(2), verts=list(bm2.verts), edges=list(bm2.edges))
        return self._merge(bm2, mi)

    def build(self, name, origin=(0, 0, 0), parent=None):
        """Сетка в объект; origin — ноль объекта (Unity). Геометрия сдвигается так, чтобы ноль был в origin."""
        bmesh.ops.translate(self.bm, vec=-Uv(origin), verts=list(self.bm.verts))
        bmesh.ops.recalc_face_normals(self.bm, faces=list(self.bm.faces))
        me = bpy.data.meshes.new(name)
        self.bm.to_mesh(me)
        self.bm.free()
        for m in self.mats:
            me.materials.append(m)
        for p in me.polygons:
            p.use_smooth = False
        ob = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(ob)
        ob.location = Uv(origin)
        if parent is not None:
            ob.parent = parent
            ob.matrix_parent_inverse = parent.matrix_world.inverted()
        return ob


def export(objs, filename):
    """Экспорт набора объектов (с детьми) в один FBX — настройки как в build_lift_parts.py."""
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=OUT + filename, use_selection=True, apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', bake_space_transform=True,
                             object_types={'MESH', 'EMPTY'}, add_leaf_bones=False)


def bounds_u(objs):
    """Габариты набора объектов в осях Unity: (min, max)."""
    pts = []
    for o in objs:
        for v in o.data.vertices:
            w = o.matrix_world @ v.co
            pts.append(Vector((-w.x, w.z, -w.y)))
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    return mn, mx


def studio(cam_from_u, target_u, lens=50, res=(1000, 700), ortho=None, bg=(0.55, 0.60, 0.68)):
    sc = bpy.context.scene
    world = bpy.data.worlds.new("Sky")
    world.use_nodes = True
    b = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
    b.inputs["Color"].default_value = (*bg, 1)
    b.inputs["Strength"].default_value = 1.0
    sc.world = world
    sd = bpy.data.lights.new("Sun", 'SUN')
    sd.energy = 4.0
    sun = bpy.data.objects.new("Sun", sd)
    sun.rotation_euler = (math.radians(50), 0, math.radians(-30))
    sc.collection.objects.link(sun)
    cd = bpy.data.cameras.new("Cam")
    cd.lens = lens
    if ortho:
        cd.type = 'ORTHO'
        cd.ortho_scale = ortho
    cam = bpy.data.objects.new("Cam", cd)
    sc.collection.objects.link(cam)
    sc.camera = cam
    for eng in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE", "CYCLES"):
        try:
            sc.render.engine = eng
            break
        except TypeError:
            pass
    sc.render.resolution_x, sc.render.resolution_y = res
    aim(cam, cam_from_u, target_u)
    return cam


def aim(cam, cam_from_u, target_u):
    loc, tgt = Uv(cam_from_u), Uv(target_u)
    cam.location = loc
    cam.rotation_euler = (tgt - loc).to_track_quat('-Z', 'Y').to_euler()


def render(path):
    bpy.context.scene.render.filepath = RENDERS + path
    bpy.ops.render.render(write_still=True)


def ground(size=4.0, rgb=(0.85, 0.88, 0.92), y=0.0):
    m = mat("M_Preview_Ground", rgb, 0.9)
    g = Mesh([m])
    g.box(0, (0, y - 0.01, 0), (size, 0.02, size))
    return g.build("_Ground")

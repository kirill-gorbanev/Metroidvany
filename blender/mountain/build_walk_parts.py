"""Детали тропы из досок «Горы 01»: щит настила из отдельных досок на лагах и деревянная стойка.

Запуск (фоном):  D:/AddData/blender.exe -b --factory-startup -P D:/Metroidvany/blender/mountain/build_walk_parts.py
Выход:  MetroidvanyGame/Assets/Location/Mountain/Plank_Walk.fbx, Wood_Post.fbx, blender/mountain/renders/walk_parts.png

Автор 2026-12-05: «тут подпорки — и нормального размера доски, а то они плоские тупо».
Щит: 0.6 м поперёк тропы, 0.5 м вдоль; четыре доски толщиной 3 см лежат поперёк хода на двух лагах, чуть вразнобой.
Верх досок — на +0.02 от нуля (как у прежнего плоского щита: стыки с подъёмником не меняются).
В Unity: X — поперёк тропы, Z — вдоль, Y — вверх (Blender: x → −X, y → −Z, z → Y).
Стойка: 1 м, ноль — верх, тянется по длине в Unity (стойки и подкосы).
"""
import bpy, bmesh, math, os, random
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = "D:/Metroidvany/MetroidvanyGame/Assets/Location/Mountain/"
os.makedirs(os.path.join(HERE, "renders"), exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(4)


def mat(name, rgb, rough):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*rgb, 1)
    b.inputs["Roughness"].default_value = rough
    m.diffuse_color = (*rgb, 1)
    return m


WOOD = [mat("M_Wood_A", (0.36, 0.24, 0.14), 0.8), mat("M_Wood_B", (0.43, 0.30, 0.18), 0.8),
        mat("M_Wood_C", (0.29, 0.19, 0.11), 0.85), mat("M_Wood_Dark", (0.19, 0.13, 0.08), 0.9)]


def obj(name, parts):
    """parts: (материал, центр, размер, поворот вокруг вертикали в градусах)."""
    bm = bmesh.new()
    for mi, c, s, yaw in parts:
        m = Matrix.Translation(Vector(c)) @ Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Diagonal(Vector((*s, 1)))
        r = bmesh.ops.create_cube(bm, size=1.0, matrix=m)
        for f in {f for v in r["verts"] for f in v.link_faces}:
            f.material_index = mi
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for m in WOOD:
        me.materials.append(m)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


W, L, T = 0.60, 0.50, 0.03
parts = []
pitch = L / 4
for k in range(4):                                    # доски поперёк хода
    y = -L / 2 + pitch * (k + 0.5)
    length = W + random.uniform(-0.02, 0.05)
    parts.append((k % 3, (random.uniform(-0.015, 0.015), y, 0.02 - T / 2 - random.uniform(0.0, 0.004)),
                  (length, pitch - 0.012, T), random.uniform(-1.6, 1.6)))
for x in (-0.20, 0.20):                               # лаги вдоль хода, с запасом на стык
    parts.append((3, (x, 0, 0.02 - T - 0.03), (0.05, L + 0.04, 0.06), 0))
walk = obj("Plank_Walk", parts)
post = obj("Wood_Post", [(3, (0, 0, -0.5), (0.07, 0.07, 1.0), 0)])

# рендер-проверка
world = bpy.data.worlds.new("Sky"); world.use_nodes = True
bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
bg.inputs["Color"].default_value = (0.5, 0.56, 0.65, 1); bg.inputs["Strength"].default_value = 1.0
bpy.context.scene.world = world
sun_d = bpy.data.lights.new("Sun", 'SUN'); sun_d.energy = 4.0
sun = bpy.data.objects.new("Sun", sun_d); sun.rotation_euler = (math.radians(50), 0, math.radians(-30))
bpy.context.scene.collection.objects.link(sun)
cam_d = bpy.data.cameras.new("Cam"); cam_d.lens = 50
cam = bpy.data.objects.new("Cam", cam_d); bpy.context.scene.collection.objects.link(cam)
sc = bpy.context.scene; sc.camera = cam
for eng in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE", "CYCLES"):
    try:
        sc.render.engine = eng
        break
    except TypeError:
        pass
sc.render.resolution_x, sc.render.resolution_y = 1000, 700
post.location = (0.28, 0.2, -0.05)
loc, tgt = Vector((-1.1, -1.2, 0.8)), Vector((0, 0, -0.1))
cam.location = loc; cam.rotation_euler = (tgt - loc).to_track_quat('-Z', 'Y').to_euler()
sc.render.filepath = os.path.join(HERE, "renders", "walk_parts.png")
bpy.ops.render.render(write_still=True)
post.location = (0, 0, 0)

for ob in (walk, post):
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=OUT + ob.name + ".fbx", use_selection=True, apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', bake_space_transform=True)
print("done")

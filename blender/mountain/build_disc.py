"""Круглая плита вертушки зоны динамики «Горы 01».

Запуск (фоном):  D:/AddData/blender.exe -b --factory-startup -P D:/Metroidvany/blender/mountain/build_disc.py
Выход:  MetroidvanyGame/Assets/Location/Mountain/Metal_Disc.fbx, blender/mountain/renders/disc.png

Автор 2026-12-06: «как ты умудрился, чтоб оно рассинхронно было — буквально никак не перелезть». Вертушка была балкой
2.0 × 0.72 м: к соседним площадкам она подходила торцом два раза за оборот, остальное время между ними дыра 0.7 м.
Круглая плита подходит к соседям одинаково при любом угле. Диаметр 1 м (в Unity растягивается под нужный), толщина 0.04,
16 граней; на верху тёмные спицы — чтобы было видно, что она крутится. Стиль: low-poly, плоские грани, без текстур.
"""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = "D:/Metroidvany/MetroidvanyGame/Assets/Location/Mountain/"
os.makedirs(os.path.join(HERE, "renders"), exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)


def mat(name, rgb, rough, metal):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*rgb, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    m.diffuse_color = (*rgb, 1)
    return m


STEEL = mat("M_Lift_Steel", (0.33, 0.36, 0.40), 0.45, 0.9)
DARK = mat("M_Lift_SteelDark", (0.12, 0.13, 0.15), 0.6, 0.9)

N, R, T = 16, 0.5, 0.04
bm = bmesh.new()


def cyl(r, depth, z, mi):
    res = bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=N, radius1=r, radius2=r, depth=depth,
                                matrix=Matrix.Translation(Vector((0, 0, z))))
    for f in {f for v in res["verts"] for f in v.link_faces}:
        f.material_index = mi


def box(c, s, mi, rot=0.0):
    res = bmesh.ops.create_cube(bm, size=1.0, matrix=Matrix.Rotation(rot, 4, 'Z') @ Matrix.Translation(Vector(c)) @ Matrix.Diagonal(Vector((*s, 1))))
    for f in {f for v in res["verts"] for f in v.link_faces}:
        f.material_index = mi


cyl(R, T, 0.0, 0)                                   # плита: верх на +0.02
cyl(R * 0.2, 0.05, -0.045, 1)                       # втулка снизу
for k in range(4):                                  # рёбра снизу и спицы-метки на верху (вровень, не порог: +2 мм)
    a = math.pi * k / 4
    box((0, 0, -0.035), (R * 1.8, 0.05, 0.03), 1, a)
for k in range(8):
    a = 2 * math.pi * k / 8
    box((R * 0.72, 0, 0.0), (R * 0.5, 0.045, T + 0.004), 1, a)
me = bpy.data.meshes.new("Metal_Disc")
bm.to_mesh(me); bm.free()
for m in (STEEL, DARK):
    me.materials.append(m)
disc = bpy.data.objects.new("Metal_Disc", me)
bpy.context.scene.collection.objects.link(disc)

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
sc.render.resolution_x, sc.render.resolution_y = 900, 600
loc, tgt = Vector((-1.2, -1.4, 1.0)), Vector((0, 0, 0))
cam.location = loc; cam.rotation_euler = (tgt - loc).to_track_quat('-Z', 'Y').to_euler()
sc.render.filepath = os.path.join(HERE, "renders", "disc.png")
bpy.ops.render.render(write_still=True)

bpy.ops.object.select_all(action='DESELECT')
disc.select_set(True); bpy.context.view_layer.objects.active = disc
bpy.ops.export_scene.fbx(filepath=OUT + "Metal_Disc.fbx", use_selection=True, apply_scale_options='FBX_SCALE_UNITS',
                         axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', bake_space_transform=True)
print("done")

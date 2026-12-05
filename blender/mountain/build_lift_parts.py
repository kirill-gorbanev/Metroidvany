"""Детали подъёмника «Горы 01»: металлическая площадка с кронштейном под рычаг и сам рычаг.

Запуск (фоном):  D:/AddData/blender.exe -b --factory-startup -P D:/Metroidvany/blender/mountain/build_lift_parts.py
Выход:  MetroidvanyGame/Assets/Location/Mountain/Lift_Platform.fbx, Lift_Lever.fbx, blender/mountain/renders/lift_parts.png

Автор 2026-12-05: «метал + рычаг (не кирка)», «размер меньше втрое». Площадка 0.3 × 0.3 м — одно место тела героя.
Стиль: low-poly, плоские грани, без текстур. Размеры в метрах, 1:1 с Unity.
В Unity (импорт FBX: x → −x, y → z): площадка — центр плиты в нуле, верх на +0.02; кронштейн справа-спереди;
рычаг — ноль в оси качания, стержень вверх.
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
KNOB = mat("M_Lift_Knob", (0.85, 0.28, 0.08), 0.5, 0.0)


def obj(name, parts):
    """parts: (material_index, центр, размер) — коробки; или (material_index, 'ball', центр, радиус)."""
    bm = bmesh.new()
    for p in parts:
        if p[1] == "ball":
            r = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=p[3], matrix=Matrix.Translation(Vector(p[2])))
            faces = {f for v in r["verts"] for f in v.link_faces}
        else:
            r = bmesh.ops.create_cube(bm, size=1.0, matrix=Matrix.Translation(Vector(p[1])) @ Matrix.Diagonal(Vector((*p[2], 1))))
            faces = {f for v in r["verts"] for f in v.link_faces}
        for f in faces:
            f.material_index = p[0]
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for m in (STEEL, DARK, KNOB):
        me.materials.append(m)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


W, T = 0.30, 0.04
BX, BY = -0.21, -0.09          # кронштейн под рычаг (Blender) → в Unity справа-спереди: (+0.21, +0.09)
plat = obj("Lift_Platform", [
    (0, (0, 0, 0), (W, W, T)),                                   # плита
    (1, (0, 0, -0.035), (W * 0.9, 0.03, 0.03)),                  # рёбра снизу
    (1, (0, 0, -0.035), (0.03, W * 0.9, 0.03)),
    (1, (0, W / 2 - 0.012, 0.005), (W, 0.024, T + 0.01)),        # кромки спереди и сзади вровень с плитой (не порог)
    (1, (0, -W / 2 + 0.012, 0.005), (W, 0.024, T + 0.01)),
    (0, (BX, BY, 0), (0.12, 0.12, T)),                           # кронштейн
    (1, (BX, BY, T / 2 + 0.015), (0.07, 0.07, 0.03)),            # опора рычага
])
lever = obj("Lift_Lever", [
    (1, (0, 0, 0), (0.05, 0.03, 0.03)),                          # ось
    (0, (0, 0, 0.09), (0.022, 0.022, 0.18)),                     # стержень
    (2, "ball", (0, 0, 0.20), 0.038),                            # набалдашник
])

# плита фуникулёра зоны динамики: 1 × 1 × 0.04 м, растягивается в Unity под нужный размер (автор: «металлические»)
plate = obj("Metal_Plate", [
    (0, (0, 0, 0), (1.0, 1.0, 0.04)),
    (1, (0, 0, -0.035), (0.9, 0.08, 0.03)),
    (1, (0, 0, -0.035), (0.08, 0.9, 0.03)),
    (1, (0.46, 0, 0.002), (0.08, 1.0, 0.044)),
    (1, (-0.46, 0, 0.002), (0.08, 1.0, 0.044)),
])
plate.location = (3, 0, 0)

# ДЕТАЛИ ФУНИКУЛЁРА (автор 2026-12-05: «на фуникулёр модели не похожи», «линии висят в воздухе — где подпорки и крепления»).
# Подвеска вагонетки: стойка у края плиты со стороны горы, наверху плечо к тросу и зажим на тросе. Ноль — центр плиты,
# трос проходит на высоте HANG над ним. В Unity стойка должна быть со стороны +Z (к горе): Blender y = −0.2.
HANG = 0.80
hanger = obj("Funi_Hanger", [
    (1, (0, -0.20, HANG / 2 + 0.01), (0.03, 0.03, HANG - 0.02)),     # стойка
    (1, (0, -0.10, HANG - 0.02), (0.03, 0.23, 0.03)),                # плечо к тросу
    (0, (0, 0, HANG), (0.12, 0.06, 0.07)),                           # зажим на тросе
    (2, (0.045, 0, HANG + 0.045), (0.04, 0.03, 0.04)),               # ролики
    (2, (-0.045, 0, HANG + 0.045), (0.04, 0.03, 0.04)),
    (0, (0, -0.20, 0.035), (0.08, 0.06, 0.03)),                      # башмак стойки на плите
])
# Столб: 1 м, ноль — верх, тянется по высоте в Unity (опоры троса, мачта, столб вертушки)
pole = obj("Funi_Pole", [
    (1, (0, 0, -0.5), (0.06, 0.06, 1.0)),
])
# Кронштейн опоры: от верха столба (ноль) плечо 0.45 м к тросу, на конце седло троса. В Unity плечо — вдоль +Z.
arm = obj("Funi_Arm", [
    (0, (0, 0, 0.0), (0.10, 0.10, 0.06)),                            # оголовок столба
    (1, (0, -0.225, 0.0), (0.035, 0.45, 0.035)),                     # плечо
    (1, (0, -0.11, -0.10), (0.025, 0.22, 0.025)),                    # подкос (ниже плеча)
    (0, (0, -0.45, 0.0), (0.09, 0.07, 0.07)),                        # седло троса
])
hanger.location = (0, 0, 0.02)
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
lever.location = (BX, BY, T / 2 + 0.03)
lever.rotation_euler = (math.radians(-25), 0, 0)
pole.location = (5, 0, 0); arm.location = (5, 0, 0)
loc, tgt = Vector((-1.3, -1.5, 1.1)), Vector((-0.05, -0.05, 0.4))
cam.location = loc; cam.rotation_euler = (tgt - loc).to_track_quat('-Z', 'Y').to_euler()
sc.render.filepath = os.path.join(HERE, "renders", "lift_parts.png")
bpy.ops.render.render(write_still=True)
lever.location = (0, 0, 0); lever.rotation_euler = (0, 0, 0)

plate.location = (0, 0, 0); hanger.location = (0, 0, 0); pole.location = (0, 0, 0); arm.location = (0, 0, 0)
for ob in (plat, lever, plate, hanger, pole, arm):
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=OUT + ob.name + ".fbx", use_selection=True, apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', bake_space_transform=True)
print("done")

"""Гора со снегом — фон и силуэт локации «Гора 01» (эпизод 9).

Запуск (фоном):  D:/AddData/blender.exe -b --factory-startup -P D:/Metroidvany/blender/mountain/build_mountain.py
Выход:  blender/mountain/mountain.blend, blender/mountain/renders/*.png,
        MetroidvanyGame/Assets/Location/Mountain/Mountain.fbx

Стиль: стилизованный low-poly — плоские грани, без текстур. Камень серо-синий,
снег там, где высоко и не круто (на крутых гранях голый камень). Только декор:
коллайдеров нет, коллизии уровня — серая коробка по MountainLayout.

Размеры одним местом ниже (метры, Blender Z вверх).
"""
import bpy, bmesh, math, os, random
from mathutils import Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
RENDERS = os.path.join(HERE, "renders")
UNITY_DIR = "D:/Metroidvany/MetroidvanyGame/Assets/Location/Mountain/"
os.makedirs(RENDERS, exist_ok=True)
os.makedirs(UNITY_DIR, exist_ok=True)

SIZE = 80.0          # сторона основания
RES = 180            # клеток сетки до упрощения
HEIGHT = 34.0        # высота главного пика
SNOWLINE = 0.30      # доля высоты, выше которой снег
SNOW_SLOPE = 0.38    # normal.z выше — снег держится
DECIMATE = 0.10      # доля граней после упрощения (low-poly)
SEED = 9

random.seed(SEED)
bpy.ops.wm.read_factory_settings(use_empty=True)

# ---------------------------------------------------------------- рельеф
PEAKS = [  # (x, y, высота-доля, радиус)
    (0.0, 4.0, 1.00, 30.0),     # главный пик
    (-17.0, -6.0, 0.62, 17.0),  # левое плечо
    (16.0, -2.0, 0.55, 15.0),   # правое плечо
    (5.0, 20.0, 0.48, 14.0),    # задний зубец
]


def height(x, y):
    h = 0.0
    for px, py, ph, pr in PEAKS:
        d = math.hypot(x - px, y - py) / pr
        h = max(h, ph * max(0.0, 1.0 - d) ** 1.15)
    p = Vector((x * 0.045, y * 0.045, SEED))
    ridge = noise.ridged_multi_fractal(p, 1.0, 2.1, 5, 1.0, 2.0)
    detail = noise.fractal(p * 2.7, 0.6, 2.0, 4)
    h = h * (0.72 + 0.32 * ridge) + 0.05 * detail * h
    return max(0.0, h) * HEIGHT


bm = bmesh.new()
bmesh.ops.create_grid(bm, x_segments=RES, y_segments=RES, size=SIZE * 0.5)
for v in bm.verts:
    v.co.z = height(v.co.x, v.co.y)
me = bpy.data.meshes.new("Mountain")
bm.to_mesh(me)
bm.free()
mt = bpy.data.objects.new("Mountain", me)
bpy.context.scene.collection.objects.link(mt)
bpy.context.view_layer.objects.active = mt
mt.select_set(True)

dec = mt.modifiers.new("lowpoly", 'DECIMATE')
dec.ratio = DECIMATE
dec.use_collapse_triangulate = True
bpy.ops.object.modifier_apply(modifier=dec.name)

# ---------------------------------------------------------------- материалы


def mat(name, rgb, rough):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*rgb, 1)
    b.inputs["Roughness"].default_value = rough
    m.diffuse_color = (*rgb, 1)
    return m


ROCK = mat("M_MountainRock", (0.20, 0.19, 0.20), 0.9)
ROCK_DARK = mat("M_MountainRockDark", (0.08, 0.08, 0.09), 0.95)
SNOW = mat("M_MountainSnow", (0.86, 0.90, 0.95), 0.55)
for m in (ROCK, ROCK_DARK, SNOW):
    me.materials.append(m)

zmax = max(v.co.z for v in me.vertices)
for poly in me.polygons:
    c = poly.center
    n = poly.normal
    k = c.z / zmax + 0.08 * noise.noise(Vector((c.x * 0.3, c.y * 0.3, 1.0)))
    if k > SNOWLINE and n.z > SNOW_SLOPE:
        poly.material_index = 2
    elif n.z > 0.80 and (k < 0.04 or k > SNOWLINE - 0.18):
        poly.material_index = 2          # снежные пятна ниже линии на пологом
    elif n.z < 0.45:
        poly.material_index = 1          # отвесы темнее
    else:
        poly.material_index = 0
    poly.use_smooth = False

# ---------------------------------------------------------------- валуны у подножия (декор)
for i in range(14):
    a = random.uniform(0, math.tau)
    r = random.uniform(SIZE * 0.28, SIZE * 0.44)
    x, y = math.cos(a) * r, math.sin(a) * r
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=random.uniform(0.8, 2.2),
                                          location=(x, y, max(0.0, height(x, y)) + 0.2))
    o = bpy.context.active_object
    o.name = f"Boulder_{i:02d}"
    o.scale = (random.uniform(0.8, 1.4), random.uniform(0.8, 1.4), random.uniform(0.5, 0.9))
    o.rotation_euler = (random.random(), random.random(), random.random() * math.tau)
    for v in o.data.vertices:
        v.co += Vector([random.uniform(-0.15, 0.15) for _ in range(3)])
    o.data.materials.append(ROCK)
    o.data.materials.append(SNOW)
    for p in o.data.polygons:
        p.material_index = 1 if p.normal.z > 0.75 else 0
    o.parent = mt

print("faces", len(me.polygons), "zmax", round(zmax, 2))

# ---------------------------------------------------------------- свет, камера, рендер
world = bpy.data.worlds.new("Sky")
world.use_nodes = True
bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
bg.inputs["Color"].default_value = (0.30, 0.42, 0.62, 1)
bg.inputs["Strength"].default_value = 0.45
bpy.context.scene.world = world

sun_d = bpy.data.lights.new("Sun", 'SUN')
sun_d.energy = 5.5
sun_d.angle = math.radians(3)
sun = bpy.data.objects.new("Sun", sun_d)
sun.rotation_euler = (math.radians(58), 0, math.radians(-40))
bpy.context.scene.collection.objects.link(sun)

cam_d = bpy.data.cameras.new("Cam")
cam_d.lens = 40
cam = bpy.data.objects.new("Cam", cam_d)
bpy.context.scene.collection.objects.link(cam)
bpy.context.scene.camera = cam

sc = bpy.context.scene
for eng in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE", "CYCLES"):
    try:
        sc.render.engine = eng
        break
    except TypeError:
        pass
sc.render.resolution_x, sc.render.resolution_y = 1280, 720
sc.render.film_transparent = False
try:
    sc.view_settings.view_transform = 'AgX'
except TypeError:
    pass


def aim(loc, target):
    cam.location = loc
    cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()


for name, loc in (("01_front", (0, -110, 22)), ("02_three_quarter", (78, -78, 40)), ("03_side", (-110, 10, 18))):
    aim(loc, (0, 2, 12))
    sc.render.filepath = os.path.join(RENDERS, name + ".png")
    bpy.ops.render.render(write_still=True)

bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "mountain.blend"))

# ---------------------------------------------------------------- FBX в Unity
bpy.ops.object.select_all(action='DESELECT')
mt.select_set(True)
for c in mt.children:
    c.select_set(True)
bpy.ops.export_scene.fbx(filepath=UNITY_DIR + "Mountain.fbx", use_selection=True,
                         apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
                         mesh_smooth_type='FACE', bake_space_transform=True)
print("done")

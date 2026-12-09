"""Герой-робот из готового робота Quaternius «QuadShell» (Sci-Fi Essentials Kit, CC0) — разрез под звенья HeroArm2.

Автор 09.12: стиль «как в замках» (готовые текстурные наборы, не самодельный low-poly); выбрал «QuadShell + одна лапа».
Своей геометрии нет: корпус, лапа и текстуры — из набора; скрипт только режет, двигает и масштабирует.

Источник:  assets_ext/SciFiEssentials/glTF/Enemy_QuadShell.gltf (+ Textures/T_Enemies_*.png)
Запуск:    D:/AddData/blender.exe -b --factory-startup -P D:/Metroidvany/blender/mountain/build_robot_from_quadshell.py
Выход:     MetroidvanyGame/Assets/Location/Mountain/Models/Robot_Body.fbx, Robot_UpperArm.fbx, Robot_ForeArm.fbx,
           T_Robot_BaseColor.png, T_Robot_Normal.png, T_Robot_MaskMap.png (маска HDRP из ORM набора), T_Robot_Emissive.png
           blender/mountain/renders/robot_quadshell.png, robot_quadshell_back.png

Как режется (оси — Unity: x вправо, y вверх, z вперёд):
  · масштаб K = 0.30 / ширина корпуса (1.26 м) ≈ 0.238 — корпус ≈ 0.30 × 0.20 × 0.26, ноль — центр рамки корпуса (как центр тела героя);
  · из четырёх лап остаётся передняя правая (Front_*.R): Leg1 — неподвижный пилон корпуса от борта до плеча героя
    (0.20, 0.14, 0), без растяжки; Leg2 — плечевое звено; Leg3 — предплечье, его острый носок — кисть. Три другие лапы убраны, их гнёзда
    на корпусе остались (культи — герой однорукий);
  · пушки на корпусе: левая (Gun.L) убрана, правая (Gun.R) оставлена — один «глаз» спереди;
  · звенья: ноль в суставе, вдоль +Z к следующему суставу, +Y — к мировому верху (как LookRotation в сборщике героя);
  · звенья сжаты поперёк до 0.7 (сечение ±0.022 при коллайдере r 0.02); носок предплечья — в шаре кисти (0.30 ± 0.035);
  · длины героя (0.32 и 0.30 до центра кисти) больше, чем у лапы при масштабе K (≈ 0.10), поэтому звено удлиняется
    СЕРЕДИНОЙ: вершины дальше середины звена сдвигаются вдоль оси — шарниры на концах остаются круглыми, тянутся только
    грани середины (и текстура на них).
"""
import bpy, bmesh, math, os, shutil
import numpy as np
from mathutils import Vector, Matrix

SRC = "D:/Metroidvany/assets_ext/SciFiEssentials/"
OUT = "D:/Metroidvany/MetroidvanyGame/Assets/Location/Mountain/Models/"
REN = "D:/Metroidvany/blender/mountain/renders/"
SHOULDER = Vector((0.20, 0.14, 0.0))
L1, L2, HAND_R = 0.32, 0.30, 0.035
SIDE = "R"                      # правая лапа героя = правая лапа робота (Blender .R — правая у фигуры, смотрящей в −Y)
os.makedirs(OUT, exist_ok=True)
os.makedirs(REN, exist_ok=True)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=SRC + "glTF/Enemy_QuadShell.gltf")
bpy.context.view_layer.update()
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
body_src = bpy.data.objects["QuadShell_Body"]
legs_src = bpy.data.objects["QuadShell_Legs"]
MAT = body_src.data.materials[0]


def to_u(p):
    """Blender (мир, после импорта glTF: −Y вперёд, Z вверх) → Unity."""
    return Vector((-p.x, p.z, -p.y))


def bone_u(name, tail=False):
    b = arm.data.bones[name]
    return to_u(arm.matrix_world @ (b.tail_local if tail else b.head_local))


def pieces(ob):
    """Грани меша по главной кости (большинство вершин грани): {кость: [(вершины грани в Unity-координатах, uv)]}."""
    me = ob.data
    vg = {g.index: g.name for g in ob.vertex_groups}
    dom = []
    for v in me.vertices:
        dom.append(vg[max(v.groups, key=lambda g: g.weight).group] if v.groups else None)
    uvl = me.uv_layers.active.data
    M = ob.matrix_world
    out = {}
    for poly in me.polygons:
        names = [dom[i] for i in poly.vertices]
        key = max(set(names), key=names.count)
        verts = [to_u(M @ me.vertices[i].co) for i in poly.vertices]
        uvs = [tuple(uvl[li].uv) for li in poly.loop_indices]
        out.setdefault(key, []).append((verts, uvs))
    return out


P_body = pieces(body_src)
P_legs = pieces(legs_src)

# центр и масштаб — по рамке корпуса (без пушек)
allv = [v for k, fs in P_body.items() for f in fs for v in f[0]]
mn = Vector([min(v[i] for v in allv) for i in range(3)])
mx = Vector([max(v[i] for v in allv) for i in range(3)])
K = 0.30 / (mx.x - mn.x)
C = (mn + mx) / 2
print("BODY src size", [round(v, 3) for v in (mx - mn)], "K", round(K, 4))


def U(p):
    return (p - C) * K


def frame(a, b):
    """Матрица «звено → мир»: ноль в a, +Z к b, +Y к мировому верху."""
    z = (b - a).normalized()
    up = Vector((0, 1, 0))
    x = up.cross(z)
    if x.length < 1e-4:
        x = Vector((1, 0, 0))
    x.normalize()
    y = z.cross(x)
    R = Matrix((x, y, z)).transposed()
    return R


def link_faces(faces, a, b, new_len=None, tip_at=None, thin=1.0):
    """Грани звена a→b в локальные оси звена. Удлинение серединой: до new_len (сустав b переезжает в new_len) или так,
    чтобы дальний край сетки встал в tip_at. thin — сжатие поперёк (под радиус коллайдера звена)."""
    R = frame(a, b)
    Ri = R.transposed()
    L = (b - a).length
    loc_all = [[Ri @ (U(v) - a) for v in vs] for vs, _ in faces]
    if tip_at is not None:
        d = tip_at - max(p.z for vs in loc_all for p in vs)
    else:
        d = (new_len - L) if new_len is not None else 0.0
    res = []
    for loc, (_, uvs) in zip(loc_all, faces):
        out = []
        for p in loc:
            q = Vector((p.x * thin, p.y * thin, p.z + (d if p.z > L * 0.5 else 0.0)))
            out.append(q)
        res.append((out, uvs))
    return res


def make(name, faces):
    """Объект из граней (локальные Unity-координаты) → Blender-объект в нуле; ноль = (0,0,0) Unity."""
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new("UVMap")
    for vs, uvs in faces:
        bv = [bm.verts.new(Vector((-p.x, -p.z, p.y))) for p in vs]   # Unity → Blender для экспорта
        try:
            f = bm.faces.new(bv)
        except ValueError:
            continue
        for loop, uv in zip(f.loops, uvs):
            loop[uvl].uv = uv
    bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=1e-6)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(MAT)
    for p in me.polygons:
        p.use_smooth = True
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


# суставы лапы (Unity, уже в масштабе K, от центра корпуса)
H1 = U(bone_u(f"Front_Leg1.{SIDE}"))
H2 = U(bone_u(f"Front_Leg2.{SIDE}"))
H3 = U(bone_u(f"Front_Leg3.{SIDE}"))
T3 = U(bone_u(f"Front_Leg3.{SIDE}", tail=True))
print("JOINTS H1", [round(v, 3) for v in H1], "H2", [round(v, 3) for v in H2], "H3", [round(v, 3) for v in H3],
      "T3", [round(v, 3) for v in T3], "lens", round((H2 - H1).length, 3), round((H3 - H2).length, 3), round((T3 - H3).length, 3))

# ---- КОРПУС: тело без левой пушки + пилон (Leg1), повёрнутый от гнезда к плечу героя ----
body_faces = []
for key, fs in P_body.items():
    if key == "Gun.L":
        continue
    for vs, uvs in fs:
        body_faces.append(([U(v) for v in vs], uvs))
# пилон: бедро лапы (Leg1) без растяжки — от борта корпуса вверх-наружу, конец ровно в плече героя
pdir = (SHOULDER - Vector((0.10, 0.04, 0.0))).normalized()
P0 = SHOULDER - pdir * (H2 - H1).length
pyl = link_faces(P_legs[f"Front_Leg1.{SIDE}"], H1, H2)
Rp = frame(P0, SHOULDER)
for loc, uvs in pyl:
    body_faces.append(([Rp @ p + P0 for p in loc], uvs))
ob_body = make("Robot_Body", body_faces)

# ---- ЗВЕНЬЯ ----
THIN = 0.7          # сечение лапы ±0.031 → ±0.022 при коллайдере звена r 0.02
ob_up = make("Robot_UpperArm", link_faces(P_legs[f"Front_Leg2.{SIDE}"], H2, H3, new_len=L1, thin=THIN))
ob_fo = make("Robot_ForeArm", link_faces(P_legs[f"Front_Leg3.{SIDE}"], H3, T3, tip_at=L2 + HAND_R * 0.85, thin=THIN))

# убрать исходник
for o in list(bpy.data.objects):
    if o not in (ob_body, ob_up, ob_fo):
        bpy.data.objects.remove(o, do_unlink=True)


def bounds(ob):
    vs = [Vector((-v.co.x, v.co.z, -v.co.y)) for v in ob.data.vertices]
    a = Vector([min(v[i] for v in vs) for i in range(3)])
    b = Vector([max(v[i] for v in vs) for i in range(3)])
    return a, b


for ob in (ob_body, ob_up, ob_fo):
    a, b = bounds(ob)
    print("PART", ob.name, "min", [round(v, 3) for v in a], "max", [round(v, 3) for v in b], "faces", len(ob.data.polygons))

# ---- ТЕКСТУРЫ: копии набора + маска HDRP (R металл, G AO, B деталь, A гладкость) из ORM (R AO, G шероховатость, B металл) ----
T = SRC + "Textures/"
shutil.copyfile(T + "T_Enemies_BaseColor.png", OUT + "T_Robot_BaseColor.png")
shutil.copyfile(T + "T_Enemies_Normal.png", OUT + "T_Robot_Normal.png")
shutil.copyfile(T + "T_Enemies_Emissive.png", OUT + "T_Robot_Emissive.png")
orm = bpy.data.images.load(T + "T_Enemies_ORM.png")
orm.colorspace_settings.name = 'Non-Color'
w, h = orm.size
px = np.empty(w * h * 4, dtype=np.float32)
orm.pixels.foreach_get(px)
px = px.reshape(-1, 4)
mask = np.stack([px[:, 2], px[:, 0], np.zeros(len(px), np.float32), 1.0 - px[:, 1]], axis=1).ravel()
mi = bpy.data.images.new("T_Robot_MaskMap", w, h, alpha=True, float_buffer=False)
mi.colorspace_settings.name = 'Non-Color'
mi.pixels.foreach_set(mask)
mi.filepath_raw = OUT + "T_Robot_MaskMap.png"
mi.file_format = 'PNG'
mi.save()
# материал FBX указывает на копии
for n in MAT.node_tree.nodes:
    if n.type == 'TEX_IMAGE' and n.image:
        nm = n.image.name
        if "BaseColor" in nm:
            n.image.filepath = OUT + "T_Robot_BaseColor.png"
        elif "Normal" in nm:
            n.image.filepath = OUT + "T_Robot_Normal.png"
MAT.name = "M_Robot"

# ---- ЭКСПОРТ ----
for ob in (ob_body, ob_up, ob_fo):
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.export_scene.fbx(filepath=OUT + ob.name + ".fbx", use_selection=True, apply_scale_options='FBX_SCALE_UNITS',
                             axis_forward='-Z', axis_up='Y', mesh_smooth_type='FACE', bake_space_transform=True,
                             object_types={'MESH'}, path_mode='STRIP', add_leaf_bones=False)

# ---- РЕНДЕР-ПРОВЕРКА в позе покоя героя (как HeroArm2Builder: тело на 0.10, кисть на полу в 0.42 впереди плеча) ----
def Bv(p):
    return Vector((-p.x, -p.z, p.y))


Bc = Vector((0, 0.10, 0))
S_ = Bc + SHOULDER
Hd = Vector((S_.x, HAND_R, S_.z + 0.42))
dist = (Hd - S_).length
dirv = (Hd - S_).normalized()
a_ = (L1 * L1 - L2 * L2 + dist * dist) / (2 * dist)
hh = math.sqrt(max(0.0, L1 * L1 - a_ * a_))
pole = Vector((1, 0.7, 0)).normalized()
perp = (pole - dirv * pole.dot(dirv)).normalized()
E_ = S_ + dirv * a_ + perp * hh


def place(ob, pos, to):
    R = frame(pos, to)                                 # Unity-оси звена в мире Unity
    Mx, My, Mz = R.col[0], R.col[1], R.col[2]
    Rb = Matrix((-Bv(Mx), -Bv(Mz), Bv(My))).transposed()
    ob.matrix_world = Matrix.Translation(Bv(pos)) @ Rb.to_4x4()


ob_body.location = Bv(Bc)
place(ob_up, S_, E_)
place(ob_fo, E_, Hd)
gm = bpy.data.materials.new("G"); gm.use_nodes = True
next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.85, 0.88, 0.92, 1)
bpy.ops.mesh.primitive_plane_add(size=3)
bpy.context.active_object.data.materials.append(gm)
sc = bpy.context.scene
world = bpy.data.worlds.new("W"); world.use_nodes = True; sc.world = world
next(n for n in world.node_tree.nodes if n.type == "BACKGROUND").inputs["Color"].default_value = (0.55, 0.6, 0.68, 1)
sd = bpy.data.lights.new("S", 'SUN'); sd.energy = 4
s = bpy.data.objects.new("S", sd); s.rotation_euler = (math.radians(50), 0, math.radians(-30)); sc.collection.objects.link(s)
cd = bpy.data.cameras.new("C"); cd.lens = 45
cam = bpy.data.objects.new("C", cd); sc.collection.objects.link(cam); sc.camera = cam
for e in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE", "CYCLES"):
    try:
        sc.render.engine = e
        break
    except TypeError:
        pass
sc.render.resolution_x, sc.render.resolution_y = 1000, 700


def shot(frm, tgt, f):
    cam.location = Bv(Vector(frm))
    cam.rotation_euler = (Bv(Vector(tgt)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = REN + f
    bpy.ops.render.render(write_still=True)


shot((0.75, 0.55, 0.85), (0.12, 0.12, 0.12), "robot_quadshell.png")
shot((0.05, 0.75, -0.95), (0.1, 0.12, 0.15), "robot_quadshell_back.png")
shot((0.9, 0.25, 0.0), (0.1, 0.12, 0.1), "robot_quadshell_side.png")
print("done")

"""Пострадавший альпинист (ep10): лежит на спине, экипировка — каска, рюкзак, обвязка, верёвка, ботинки. Части под рэгдолл.

Запуск (фоном):  D:/AddData/blender.exe -b --factory-startup -P D:/Metroidvany/blender/mountain/build_climber.py
Выход:  MetroidvanyGame/Assets/Location/Mountain/Models/Climber_Lying.fbx, blender/mountain/renders/climber.png, climber_top.png

Размер — под нынешнего альпиниста (MountainBuilder.PlaceClimber): модель человека приводится к росту ClimberHeight = 0.85 м
и укладывается; длина лёжа ≈ 0.85 м, коробка-коллайдер считается по рисунку. Строим человека 1.75 м и сжимаем в K = 0.85/1.75.
Оси (Unity): лежит вдоль +X (голова в +X, longAlongX = true), лицом вверх (+Y), левая рука — в +Z. Ноль файла — под тазом
на земле. Низ модели — y = 0.

Части — отдельные сетки с нулём в своём суставе, без поворотов (поза «впечена» в сетку). В FBX они лежат ПЛОСКО под корнем
«Climber» (ноль файла — на земле под тазом); дерево костей для рэгдолла (TREE ниже) собирается в Unity:
    Pelvis (центр таза)
      ├ Torso (поясница)  ├ Head (шея)
      │                   ├ UpperArm_L / _R (плечи) → ForeArm_L / _R (локти; кисть в предплечье)
      ├ Thigh_L / _R (тазобедренные) → Shin_L / _R (колени; ботинок в голени)
Экипировка вклеена в части: каска с очками — в голове, рюкзак со скаткой и бухта верёвки на груди — в торсе,
обвязка (пояс и ножные обхваты) — в тазе и бёдрах, ботинки с кошками-рантами — в голенях.
"""
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector, Matrix
from lowpoly_kit import U, Uv, reset, mat, Mesh, export, studio, aim, render, ground, bounds_u

reset()
K = 0.85 / 1.75

SKIN = mat("M_Climber_Skin", (0.86, 0.64, 0.50), 0.8)
JACKET = mat("M_Climber_Jacket", (0.80, 0.12, 0.10), 0.7)          # красная куртка — читается на снегу
JACKET2 = mat("M_Climber_JacketDark", (0.30, 0.06, 0.06), 0.7)
PANTS = mat("M_Climber_Pants", (0.16, 0.20, 0.30), 0.8)
BOOT = mat("M_Climber_Boot", (0.24, 0.16, 0.10), 0.7)
SOLE = mat("M_Climber_Sole", (0.06, 0.06, 0.06), 0.9)
HELMET = mat("M_Climber_Helmet", (0.95, 0.72, 0.10), 0.45)
PACK = mat("M_Climber_Pack", (0.18, 0.38, 0.30), 0.8)
ROPE = mat("M_Climber_Rope", (0.15, 0.55, 0.85), 0.8)
HARNESS = mat("M_Climber_Harness", (0.95, 0.45, 0.08), 0.7)
METAL = mat("M_Climber_Metal", (0.55, 0.57, 0.60), 0.35, 0.9)
GLOVE = mat("M_Climber_Glove", (0.10, 0.10, 0.12), 0.8)
MATS = (SKIN, JACKET, JACKET2, PANTS, BOOT, SOLE, HELMET, PACK, ROPE, HARNESS, METAL, GLOVE)
(SK, JK, JD, PT, BT, SL, HM, PK, RP, HN, MT, GL) = range(len(MATS))

V = lambda *a: Vector(a)

# ---------- суставы (м, рост 1.75, до сжатия) ----------
J = {
    "pelvis": V(0.00, 0.13, 0.00),
    "waist": V(0.12, 0.15, 0.00),
    "neck": V(0.56, 0.24, 0.00),
    "head": V(0.67, 0.20, 0.00),        # центр головы (голова чуть запрокинута на рюкзаке)
    "sh_L": V(0.48, 0.24, 0.20), "el_L": V(0.27, 0.15, 0.35), "wr_L": V(0.25, 0.27, 0.10),   # левая — на животе
    "sh_R": V(0.48, 0.22, -0.20), "el_R": V(0.37, 0.07, -0.47), "wr_R": V(0.12, 0.05, -0.55),  # правая — в сторону
    "hip_L": V(0.00, 0.12, 0.10), "kn_L": V(-0.32, 0.40, 0.17), "an_L": V(-0.60, 0.10, 0.21),  # левая нога согнута
    "hip_R": V(0.00, 0.12, -0.10), "kn_R": V(-0.43, 0.10, -0.15), "an_R": V(-0.86, 0.08, -0.19),  # правая прямая
}


def side_axis(a, b, hint):
    """Ось, перпендикулярная a→b и близкая к hint."""
    d = (b - a).normalized()
    h = Vector(hint)
    return (h - d * h.dot(d)).normalized()


def limb(m, mi, a, b, r0, r1, seg=8):
    m.tube(mi, a, b, r0, r1, seg=seg)
    m.ball(mi, a, r0 * 0.98, sub=1)


parts = {}

# ---------- ТАЗ (ноль — центр таза) ----------
m = Mesh(MATS)
p = J["pelvis"]
m.frame_box(PT, p + V(0.03, 0.0, 0), (1, 0.05, 0), (0, 1, 0), (0, 0, 1), (0.22, 0.18, 0.32), bevel=0.04)
# обвязка: пояс и пряжка
m.frame_box(HN, p + V(0.10, 0.0, 0), (1, 0.05, 0), (0, 1, 0), (0, 0, 1), (0.06, 0.20, 0.34), bevel=0.02)
m.frame_box(MT, p + V(0.10, 0.105, 0), (1, 0, 0), (0, 1, 0), (0, 0, 1), (0.05, 0.02, 0.06), bevel=0.006)
m.ring(MT, p + V(0.06, 0.11, 0.04), (0, 0, 1), 0.025, 0.006, seg=8)               # карабин
m.ring(MT, p + V(0.06, 0.11, -0.05), (0, 0, 1), 0.022, 0.006, seg=8)
parts["Pelvis"] = (m, p)

# ---------- ТОРС (ноль — поясница) с рюкзаком и верёвкой ----------
m = Mesh(MATS)
w, n = J["waist"], J["neck"]
ax = (n - w).normalized()
mid = (w + n) / 2
upv = side_axis(w, n, (0, 1, 0))
m.frame_box(JK, mid, ax, upv, upv.cross(ax), (0.48, 0.22, 0.38), bevel=0.06)          # куртка
m.frame_box(JD, w + ax * 0.03, ax, upv, upv.cross(ax), (0.07, 0.20, 0.36), bevel=0.02)  # низ куртки
m.frame_box(JD, n - ax * 0.02 + upv * 0.03, ax, upv, upv.cross(ax), (0.08, 0.14, 0.18), bevel=0.03)  # воротник
m.tube(JD, n - ax * 0.24 + upv * 0.11 + V(0, 0, 0.001), n - ax * 0.02 + upv * 0.11, 0.008, 0.008, seg=4)  # молния
# рюкзак — под спиной (−up), скатка-коврик у верха
pk = mid - upv * 0.19 + ax * 0.02
m.frame_box(PK, pk, ax, upv, upv.cross(ax), (0.50, 0.16, 0.34), bevel=0.05)
m.frame_box(PK, pk + upv.cross(ax) * 0.19 - ax * 0.04, ax, upv, upv.cross(ax), (0.24, 0.10, 0.06), bevel=0.02)  # боковой карман
m.tube(JD, pk + ax * 0.30 + V(0, 0, -0.22), pk + ax * 0.30 + V(0, 0, 0.22), 0.07, 0.07, seg=8)   # скатка
for z in (-0.12, 0.12):                                                       # лямки на плечах
    m.frame_box(PK, n - ax * 0.10 + upv * 0.105 + V(0, 0, z), ax, upv, upv.cross(ax), (0.22, 0.02, 0.05), bevel=0.006)
# верёвка: бухта на груди (два витка) и конец к обвязке
m.ring(RP, mid + upv * 0.125 - ax * 0.04, upv, 0.095, 0.019, seg=12, seg2=5)
m.ring(RP, mid + upv * 0.150 - ax * 0.03 + V(0, 0, 0.012), upv, 0.075, 0.017, seg=12, seg2=5)
m.tube(RP, mid + upv * 0.12 - ax * 0.13, w + upv * 0.10, 0.015, 0.015, seg=5)
parts["Torso"] = (m, w)

# ---------- ГОЛОВА (ноль — шея) с каской ----------
m = Mesh(MATS)
h = J["head"]
hup = (h - n).normalized()         # «макушка» — от шеи через центр головы
crown = (hup * 0.7 + V(1, 0, 0) * 0.3).normalized()
m.tube(SK, n, h - hup * 0.04, 0.06, 0.06, seg=8)                                     # шея
m.uvball(SK, h, 0.105, seg=10, rings=6, scale=(1.0, 1.0, 1.0))                       # голова
m.ball(SK, h + V(0.02, 0.10, 0), 0.025, sub=1)                                       # нос (лицо вверх)
m.dome(HM, h + crown * 0.015, 0.128, crown, seg=12, rings=3, squash=0.95)            # каска
m.ring(HM, h + crown * 0.012, crown, 0.128, 0.010, seg=12, seg2=4)                   # край каски
# очки на каске (налобные)
goggle = h + crown * 0.06 + V(0, 0.09, 0)
m.frame_box(GL, goggle, (0, 0, 1), crown, V(0, 1, 0), (0.17, 0.05, 0.03), bevel=0.01)
m.frame_box(MT, goggle + V(0, 0.016, 0.04), (0, 0, 1), crown, V(0, 1, 0), (0.06, 0.035, 0.01))
m.frame_box(MT, goggle + V(0, 0.016, -0.04), (0, 0, 1), crown, V(0, 1, 0), (0.06, 0.035, 0.01))
m.box(SK, h + V(-0.0, 0.0, 0.11), (0.05, 0.06, 0.03))                                # уши
m.box(SK, h + V(-0.0, 0.0, -0.11), (0.05, 0.06, 0.03))
parts["Head"] = (m, n)

# ---------- РУКИ ----------
for s, zs in (("L", 1), ("R", -1)):
    sh, el, wr = J["sh_" + s], J["el_" + s], J["wr_" + s]
    m = Mesh(MATS)
    limb(m, JK, sh, el, 0.060, 0.050)
    m.ball(JK, sh, 0.07, sub=1)                                                          # плечо куртки
    parts["UpperArm_" + s] = (m, sh)
    m = Mesh(MATS)
    limb(m, JK, el, wr, 0.050, 0.045)
    d = (wr - el).normalized()
    m.tube(JD, wr - d * 0.05, wr, 0.050, 0.050, seg=8)                                   # манжета
    m.frame_box(GL, wr + d * 0.07, d, side_axis(el, wr, (0, 1, 0)), d.cross(side_axis(el, wr, (0, 1, 0))), (0.14, 0.05, 0.10), bevel=0.02)  # перчатка
    m.frame_box(GL, wr + d * 0.04 + side_axis(el, wr, (0, 1, 0)) * 0.03 + d.cross(side_axis(el, wr, (0, 1, 0))) * 0.05 * zs,
                d, side_axis(el, wr, (0, 1, 0)), d.cross(side_axis(el, wr, (0, 1, 0))), (0.07, 0.03, 0.03), bevel=0.01)  # большой палец
    parts["ForeArm_" + s] = (m, el)

# ---------- НОГИ ----------
for s, zs in (("L", 1), ("R", -1)):
    hp, kn, an = J["hip_" + s], J["kn_" + s], J["an_" + s]
    m = Mesh(MATS)
    limb(m, PT, hp, kn, 0.085, 0.062)
    # ножной обхват обвязки
    d = (kn - hp).normalized()
    m.ring(HN, hp + d * 0.08, d, 0.085, 0.012, seg=10, seg2=4)
    parts["Thigh_" + s] = (m, hp)
    m = Mesh(MATS)
    limb(m, PT, kn, an, 0.062, 0.052)
    d = (an - kn).normalized()
    toe = side_axis(kn, an, (0.15 * 0 + 0.0, 1, 0.25 * zs))                             # носок — вверх и чуть наружу
    lat = d.cross(toe).normalized()
    m.frame_box(BT, an - d * 0.06, d, toe, lat, (0.14, 0.14, 0.13), bevel=0.025)                       # голенище
    m.frame_box(BT, an + d * 0.035 + toe * 0.07, d, toe, lat, (0.10, 0.27, 0.12), bevel=0.03)          # стопа
    m.frame_box(SL, an + d * 0.09 + toe * 0.07, d, toe, lat, (0.025, 0.28, 0.125), bevel=0.008)        # подошва
    m.frame_box(HN, an - d * 0.11, d, toe, lat, (0.025, 0.145, 0.135), bevel=0.006)                    # кант
    parts["Shin_" + s] = (m, kn)

# ---------- В объекты: сжатие K, иерархия, ноль модели на земле ----------
for key, (mm, o) in parts.items():
    bmesh_scale = Matrix.Diagonal(Vector((K, K, K, 1)))
    import bmesh
    bmesh.ops.transform(mm.bm, matrix=bmesh_scale, verts=list(mm.bm.verts))
objs = {}
for key, (mm, o) in parts.items():
    objs[key] = mm.build("Climber_" + key, origin=tuple(o * K))
# низ всей модели — на y = 0; ноль корня — под тазом
bpy.context.view_layer.update()
mn, mx = bounds_u(list(objs.values()))
shift = Vector((-J["pelvis"].x * K, -mn.y, -J["pelvis"].z * K))
for o in objs.values():
    o.location += Uv(shift)
# В FBX части ПЛОСКО — прямые дети корня «Climber». Вложенность глубже одного уровня экспорт с bake_space_transform портит
# (проверено обратным импортом: у внуков меняются местами оси y/z). Дерево костей для рэгдолла — TREE, собирается в Unity
# (SetParent(parent, worldPositionStays: true)); у частей нет поворотов, так что перестановка ничего не сдвигает.
TREE = {"Pelvis": None, "Torso": "Pelvis", "Head": "Torso", "UpperArm_L": "Torso", "UpperArm_R": "Torso",
        "ForeArm_L": "UpperArm_L", "ForeArm_R": "UpperArm_R", "Thigh_L": "Pelvis", "Thigh_R": "Pelvis",
        "Shin_L": "Thigh_L", "Shin_R": "Thigh_R"}
rootE = bpy.data.objects.new("Climber", None)
bpy.context.scene.collection.objects.link(rootE)
bpy.context.view_layer.update()
for key, o in objs.items():
    w_ = o.matrix_world.copy(); o.parent = rootE; o.matrix_world = w_
    o.name = key
bpy.context.view_layer.update()
mn, mx = bounds_u(list(objs.values()))
print("CLIMBER size (Unity x, y, z):", tuple(round(v, 3) for v in (mx - mn)), "min", tuple(round(v, 3) for v in mn))
for k_, o in objs.items():
    wpos = o.matrix_world.translation
    print("JOINT", o.name, tuple(round(v, 3) for v in (-wpos.x, wpos.z, -wpos.y)))
export([rootE] + list(objs.values()), "Climber_Lying.fbx")

ground(3.0, (0.86, 0.89, 0.93))
cam = studio((0.75, 0.75, 0.95), (0.0, 0.08, 0.0), lens=50)
render("climber.png")
aim(cam, (0.0, 1.6, 0.001), (0.0, 0.0, 0.0))
render("climber_top.png")
print("done")

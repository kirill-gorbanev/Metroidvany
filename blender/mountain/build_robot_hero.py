"""Герой-робот (ep10): корпус, плечевое звено, предплечье, кисть — отдельные FBX под звенья HeroArm2 без смены коллайдеров.

Запуск (фоном):  D:/AddData/blender.exe -b --factory-startup -P D:/Metroidvany/blender/mountain/build_robot_hero.py
Выход:  MetroidvanyGame/Assets/Location/Mountain/Models/Robot_Body.fbx, Robot_UpperArm.fbx, Robot_ForeArm.fbx, Robot_Hand.fbx
        blender/mountain/renders/robot_hero.png, robot_hero_side.png

Пропорции — как у нынешнего героя (HeroArm2Builder, Arm2Body, Arm2Intent):
  · тело: три капсулы вдоль +Z (r 0.085, длина 0.3): нижние в x ±0.065, y −0.015; верхняя в x 0, y +0.015 → габарит 0.3 × 0.2 × 0.3;
    ноль корпуса — центр тела (в префабе он на 0.10 над полом). Корпус = выпуклая оболочка этих капсул (не вылезает за коллайдер),
    сверху навешаны мелкие детали (глаз, «ухо»-антенна, пластины) — не толще 1.5 см.
  · плечо: (0.20, 0.14, 0) от центра тела; на корпусе — пилон и шаровой узел r 0.03 (как сфера-коллайдер плеча).
  · звенья: ноль в суставе, звено вдоль +Z (как Link() в сборщике: LookRotation на следующий сустав), «вверх» — +Y.
    плечевое 0.32 м (коллайдер r 0.02), предплечье 0.30 м (r 0.02), кисть — шар r 0.035 на конце предплечья.
  · кисть — отдельный FBX, ноль в центре шара: ставится в (0, 0, 0.30) предплечья.
Герой по описанию автора: один глаз, одно ухо, одна рука, без ног, следы ожогов — у робота: один объектив, один датчик-«ухо»
слева, подпалины на краске.
"""
import sys, os, math, random
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector
from lowpoly_kit import U, Uv, reset, mat, Mesh, export, studio, aim, render, ground, bounds_u

reset()
random.seed(7)

PAINT = mat("M_Robot_Paint", (0.80, 0.46, 0.17), 0.55, 0.15)      # тёплая облупленная краска (цвет нынешнего героя)
STEEL = mat("M_Robot_Steel", (0.42, 0.44, 0.47), 0.40, 0.85)
DARK = mat("M_Robot_Dark", (0.10, 0.10, 0.11), 0.65, 0.6)
SCORCH = mat("M_Robot_Scorch", (0.05, 0.04, 0.035), 0.9, 0.0)     # подпалины
EYE = mat("M_Robot_Eye", (0.45, 0.85, 1.0), 0.2, 0.0, emit=3.0)
MATS = (PAINT, STEEL, DARK, SCORCH, EYE)
P, S, D, B, E = range(5)

R, L, SX, LOWY, TOPY = 0.085, 0.30, 0.065, -0.015, 0.015
SHOULDER = (0.20, 0.14, 0.0)
L1, L2, HAND_R, ARM_R = 0.32, 0.30, 0.035, 0.02


def capsule_pts(cx, cy, r, half, ring=10, lat=3):
    pts = []
    for zc, sgn in ((half - r, 1), (-(half - r), -1)):
        for k in range(lat + 1):
            th = (math.pi / 2) * k / lat                    # 0 — экватор, pi/2 — полюс
            rr, dz = r * math.cos(th), r * math.sin(th) * sgn
            n = ring if k < lat else 1
            for i in range(n):
                a = 2 * math.pi * (i + 0.5) / ring
                pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a), zc + dz))
    return pts


# ---------------- КОРПУС ----------------
body = Mesh(MATS)
shell = 0.992                                              # чуть внутри коллайдера
pts = []
for cx, cy in ((-SX, LOWY), (SX, LOWY), (0.0, TOPY)):
    pts += [(x * shell, y * shell, z * shell) for x, y, z in capsule_pts(cx, cy, R, L / 2)]
faces = body.hull(P, pts)
# низ корпуса — тёмное «брюхо», часть граней — подпалины
side = []
for f in faces:
    n = f.normal  # Blender; Unity y = Blender z
    if n.z < -0.55:
        f.material_index = D
    elif -0.2 < n.z < 0.6:
        side.append(f)
# подпалины: три мелкие грани борта (не пятнистость по всему корпусу)
side.sort(key=lambda f: f.calc_area())
for f in random.sample(side[:len(side) // 2], 3):
    f.material_index = B
# лицевая панель и ОДИН объектив (спереди: +Z; там же было «лицо» героя (0, 0.06, 0.1))
body.frame_box(D, (0, 0.045, 0.125), (1, 0, 0), (0, 1, 0.35), (0, -0.35, 1), (0.13, 0.075, 0.03), bevel=0.008)
body.tube(S, (0.0, 0.05, 0.128), (0.0, 0.05, 0.150), 0.030, 0.028, seg=10)
body.tube(E, (0.0, 0.05, 0.150), (0.0, 0.05, 0.154), 0.022, 0.020, seg=10)
# ОДНО «ухо»: датчик-тарелка слева сверху
body.tube(S, (-0.06, 0.085, -0.03), (-0.085, 0.125, -0.04), 0.008, 0.006, seg=6)
body.tube(D, (-0.088, 0.128, -0.041), (-0.098, 0.140, -0.044), 0.022, 0.026, seg=8)
# спинной люк и болты
body.frame_box(S, (0, 0.092, -0.04), (1, 0, 0), (0, 1, 0), (0, 0, 1), (0.08, 0.012, 0.11), bevel=0.004)
for x in (-0.03, 0.03):
    for z in (-0.085, 0.005):
        body.ball(D, (x, 0.099, z), 0.006, sub=1)
# ПЛЕЧО: пилон из корпуса и шаровой узел r 0.03 в (0.2, 0.14, 0)
body.tube(S, (0.10, 0.05, 0.0), (0.18, 0.122, 0.0), 0.022, 0.017, seg=6)
body.tube(S, (0.10, 0.05, 0.04), (0.17, 0.10, 0.03), 0.010, 0.010, seg=6)      # подкос
body.tube(S, (0.10, 0.05, -0.04), (0.17, 0.10, -0.03), 0.010, 0.010, seg=6)
body.ball(STEEL and S, SHOULDER, 0.030, sub=2)
body.tube(D, (0.17, 0.11, 0.0), (0.186, 0.126, 0.0), 0.024, 0.024, seg=8)        # обойма узла
ob_body = body.build("Robot_Body", origin=(0, 0, 0))

# ---------------- ПЛЕЧЕВОЕ ЗВЕНО: ноль в плече, вдоль +Z до локтя (0.32) ----------------
up = Mesh(MATS)
up.tube(S, (0, 0, 0.018), (0, 0, 0.05), 0.016, 0.018, seg=8)               # шейка у плеча (внутри сферы корпуса)
up.frame_box(P, (0, 0, 0.17), (1, 0, 0), (0, 1, 0), (0, 0, 1), (0.030, 0.034, 0.22), bevel=0.006)  # балка
up.tube(S, (0, -0.010, 0.07), (0, -0.010, 0.27), 0.006, 0.006, seg=6)      # гидроцилиндр снизу
up.tube(D, (0, 0, 0.045), (0, 0, 0.062), 0.020, 0.020, seg=8)              # обоймы
up.tube(D, (0, 0, 0.270), (0, 0, 0.290), 0.020, 0.020, seg=8)
# вилка локтя: две щеки по бокам оси локтя
for x in (-0.016, 0.016):
    up.frame_box(S, (x, 0, 0.305), (1, 0, 0), (0, 1, 0), (0, 0, 1), (0.006, 0.030, 0.045), bevel=0.003)
ob_up = up.build("Robot_UpperArm", origin=(0, 0, 0))

# ---------------- ПРЕДПЛЕЧЬЕ: ноль в локте, вдоль +Z до центра кисти (0.30) ----------------
fo = Mesh(MATS)
fo.tube(S, (-0.013, 0, 0), (0.013, 0, 0), 0.017, 0.017, seg=8)             # ось локтя (между щеками вилки)
fo.tube(P, (0, 0, 0.015), (0, 0, 0.245), 0.017, 0.014, seg=8)              # трубка
fo.frame_box(P, (0, 0.006, 0.12), (1, 0, 0), (0, 1, 0), (0, 0, 1), (0.026, 0.018, 0.12), bevel=0.004)  # кожух мотора
fo.tube(D, (0, 0, 0.245), (0, 0, 0.262), 0.019, 0.019, seg=8)              # запястье
for f in fo.tube(B, (0, 0, 0.180), (0, 0, 0.200), 0.0175, 0.0168, seg=8):  # пятно копоти
    pass
ob_fo = fo.build("Robot_ForeArm", origin=(0, 0, 0))

# ---------------- КИСТЬ: ноль в центре шара r 0.035 ----------------
ha = Mesh(MATS)
ha.ball(S, (0, 0, -0.004), 0.026, sub=1)                                    # ладонь-узел
ha.tube(D, (0, 0, -0.034), (0, 0, -0.022), 0.016, 0.020, seg=8)             # переход к запястью
# три пальца-когтя, концы внутри r 0.035
for k in range(3):
    a = 2 * math.pi * k / 3 + math.pi / 2
    dx, dy = math.cos(a), math.sin(a)
    root = (dx * 0.016, dy * 0.016, 0.006)
    mid = (dx * 0.024, dy * 0.024, 0.020)
    tip = (dx * 0.012, dy * 0.012, 0.031)
    ha.tube(P, root, mid, 0.0065, 0.0055, seg=5)
    ha.tube(D, mid, tip, 0.0055, 0.0025, seg=5)
ob_ha = ha.build("Robot_Hand", origin=(0, 0, 0))

for o, n in ((ob_body, "Robot_Body.fbx"), (ob_up, "Robot_UpperArm.fbx"), (ob_fo, "Robot_ForeArm.fbx"), (ob_ha, "Robot_Hand.fbx")):
    export([o], n)
    mn, mx = bounds_u([o])
    print("EXPORT", n, "min", tuple(round(v, 3) for v in mn), "max", tuple(round(v, 3) for v in mx))

# ---------------- РЕНДЕР-ПРОВЕРКА: поза покоя как в сборщике ----------------
# тело — центр на 0.10 над полом; кисть на полу в 0.42 впереди плеча, локоть вбок-вверх (Arm2Arm.elbowPole)
Bc = Vector((0, 0.10, 0))
S_ = Bc + Vector(SHOULDER)
Hd = Vector((S_.x, HAND_R, S_.z + 0.42))
d = (Hd - S_).length
dirv = (Hd - S_).normalized()
a = (L1 * L1 - L2 * L2 + d * d) / (2 * d)
h = math.sqrt(max(0.0, L1 * L1 - a * a))
pole = Vector((1, 0.7, 0)).normalized()
perp = (pole - dirv * pole.dot(dirv)).normalized()
E_ = S_ + dirv * a + perp * h


def place(ob, pos, to):
    """Положить звено: ноль в pos, +Z (Unity) на to, +Y — вверх (как LookRotation)."""
    fwd = (to - pos).normalized()
    right = Vector((0, 1, 0)).cross(fwd).normalized()      # Unity: x = up × z
    upv = fwd.cross(right)
    # Unity-базис → Blender: столбцы = образы осей x, y, z
    from mathutils import Matrix
    Mx, My, Mz = Uv(right), Uv(upv), Uv(fwd)
    # объект в Blender: локальный Blender-базис (bx, by, bz) = Unity (−x, −z, y)
    R = Matrix((-Mx, -Mz, My)).transposed()
    ob.matrix_world = Matrix.Translation(Uv(pos)) @ R.to_4x4()


ob_body.location = Uv(Bc)
place(ob_up, S_, E_)
place(ob_fo, E_, Hd)
ob_ha.matrix_world = ob_fo.matrix_world.copy()
from mathutils import Matrix
ob_ha.matrix_world = ob_fo.matrix_world @ Matrix.Translation(U(0, 0, L2))
ground(2.0, (0.80, 0.82, 0.86))
cam = studio((0.75, 0.55, 0.85), (0.12, 0.12, 0.12), lens=45)
render("robot_hero.png")
aim(cam, (-0.25, 0.45, -0.85), (0.1, 0.12, 0.1))
render("robot_hero_back.png")
print("done")

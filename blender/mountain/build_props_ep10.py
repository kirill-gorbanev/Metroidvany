"""Мелочи «Горы 01» (ep10): флажок-сейв вместо цилиндра и куба; коричневый вариант камней-зацепов.

Запуск (фоном):  D:/AddData/blender.exe -b --factory-startup -P D:/Metroidvany/blender/mountain/build_props_ep10.py
Выход:  MetroidvanyGame/Assets/Location/Mountain/Models/Flag_Save.fbx, T_GrabRock_Brown.png, blender/mountain/renders/props_ep10.png

ФЛАЖОК — вешка горной тропы: кол из пирамидки камней, на верху треугольный вымпел с изломом «на ветру».
  Габарит как у прежнего (древко 0.6 м, полотнище ≈ 0.2 × 0.14 справа от древка на высоте 0.5). Ноль — у земли под древком.
  Две сетки в одном FBX: Flag_Pole (кол + камни; ноль в нуле файла) и Flag_Cloth (вымпел; ноль — на древке в точке крепления
  (0, 0.5, 0), чтобы потом можно было качать). PfCheckpoint меняет материал ТОЛЬКО вымпелу (cp.post = рендерер Flag_Cloth).
КАМНИ — модели остаются готовые (Kits/Extra/Models/Stone1–3, материал EX_Stone с текстурой Stone.png); делаю коричневую
  перекраску текстуры: тёплый охристо-коричневый, светлее скалы и темнее снега — читается и там, и там.
"""
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bpy, colorsys
from mathutils import Vector
from lowpoly_kit import U, Uv, reset, mat, Mesh, export, studio, aim, render, ground, bounds_u, OUT

reset()

# ---------------- ФЛАЖОК ----------------
WOOD = mat("M_Flag_Wood", (0.42, 0.28, 0.16), 0.8)
STONE = mat("M_Flag_Stone", (0.36, 0.34, 0.33), 0.9)
CLOTH = mat("M_Flag_Cloth", (0.95, 0.35, 0.10), 0.8)
METAL = mat("M_Flag_Metal", (0.5, 0.52, 0.55), 0.4, 0.9)

pole = Mesh((WOOD, STONE, METAL))
pole.tube(0, (0, -0.04, 0), (0, 0.60, 0), 0.016, 0.013, seg=6)                    # кол (низ утоплен)
pole.tube(0, (0, 0.60, 0), (0, 0.625, 0), 0.013, 0.004, seg=6)                    # заострённый верх
pole.tube(2, (0, 0.555, 0), (0, 0.575, 0), 0.017, 0.017, seg=6)                   # хомуты вымпела
pole.tube(2, (0, 0.425, 0), (0, 0.445, 0), 0.017, 0.017, seg=6)
# пирамидка камней у основания (тур)
for (x, y, z, r, sx, sy, sz) in ((0.05, 0.025, 0.02, 0.045, 1.1, 0.7, 1.0), (-0.045, 0.022, 0.035, 0.04, 1.0, 0.65, 1.2),
                                 (0.0, 0.02, -0.05, 0.042, 1.2, 0.6, 1.0), (0.015, 0.065, 0.0, 0.035, 1.0, 0.7, 1.0),
                                 (-0.03, 0.06, -0.02, 0.028, 1.0, 0.8, 1.0)):
    pole.ball(1, (x, y, z), r, sub=1, scale=(sx, sy, sz))
ob_pole = pole.build("Flag_Pole", origin=(0, 0, 0))

cl = Mesh((CLOTH,))
# вымпел: треугольник 0.22 × 0.14 с двумя изломами по длине, толщина 0.008 (видно с обеих сторон, без двусторонних материалов)
xs = [0.012, 0.085, 0.16, 0.235]
zs = [0.0, 0.018, -0.012, 0.010]
top, bot, tipy = 0.57, 0.43, 0.505
import bmesh
bm = cl.bm
T = 0.004
rows = []
for i, (x, z) in enumerate(zip(xs, zs)):
    f = x / xs[-1]
    yt = top + (tipy - top) * f ** 1.0 * (1 if i == len(xs) - 1 else 0.85)
    yb = bot + (tipy - bot) * f ** 1.0 * (1 if i == len(xs) - 1 else 0.85)
    if i == len(xs) - 1:
        yt = yb = tipy
    rows.append([bm.verts.new(U(x, yt, z + T)), bm.verts.new(U(x, yb, z + T)), bm.verts.new(U(x, yb, z - T)), bm.verts.new(U(x, yt, z - T))])
for i in range(len(rows) - 1):
    A, B = rows[i], rows[i + 1]
    for j in range(4):
        try:
            bm.faces.new((A[j], A[(j + 1) % 4], B[(j + 1) % 4], B[j]))
        except ValueError:
            pass
bm.faces.new(rows[0])
bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=1e-5)
ob_cloth = cl.build("Flag_Cloth", origin=(0, 0.5, 0))

root = bpy.data.objects.new("Flag_Save", None)
bpy.context.scene.collection.objects.link(root)
bpy.context.view_layer.update()
for o in (ob_pole, ob_cloth):
    w = o.matrix_world.copy(); o.parent = root; o.matrix_world = w
bpy.context.view_layer.update()
mn, mx = bounds_u([ob_pole, ob_cloth])
print("FLAG bounds min", tuple(round(v, 3) for v in mn), "max", tuple(round(v, 3) for v in mx))
export([root, ob_pole, ob_cloth], "Flag_Save.fbx")

# ---------------- КОРИЧНЕВАЯ ТЕКСТУРА КАМНЯ ----------------
SRC = "D:/Metroidvany/MetroidvanyGame/Assets/Kits/Extra/Textures/Stone.png"
img = bpy.data.images.load(SRC)
w_, h_ = img.size
px = list(img.pixels)
lum = []
for i in range(0, len(px), 4):
    lum.append(0.2126 * px[i] + 0.7152 * px[i + 1] + 0.0722 * px[i + 2])
lo, hi = sorted(lum)[len(lum) // 50], sorted(lum)[-len(lum) // 50]
print("STONE src", w_, h_, "lum p2..p98", round(lo, 3), round(hi, 3))
# тон: охра-коричневый; яркость по исходной светотени в диапазон 0.20…0.55 (линейно в sRGB-пространстве пикселей)
out = px[:]
for k, L in enumerate(lum):
    t = min(1.0, max(0.0, (L - lo) / max(1e-4, hi - lo)))
    v = 0.20 + 0.36 * t
    r, g, b = colorsys.hsv_to_rgb(0.075, 0.55 - 0.15 * t, v)
    out[4 * k:4 * k + 3] = (r, g, b)
brown = bpy.data.images.new("T_GrabRock_Brown", w_, h_, alpha=True)
brown.pixels = out
brown.filepath_raw = OUT + "T_GrabRock_Brown.png"
brown.file_format = 'PNG'
brown.save()
print("BROWN saved", OUT + "T_GrabRock_Brown.png")

# рендер-проверка: флажок + коричневый и прежний камень на тёмной скале и на снегу
for name, tex, x in (("M_Stone_Brown", brown, 0.55), ("M_Stone_Old", img, 0.95)):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = tex
    m.node_tree.links.new(t.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.9
    for zrow, under in ((-0.25, (0.17, 0.17, 0.20)), (0.25, (0.93, 0.95, 0.98))):
        before = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath="D:/Metroidvany/MetroidvanyGame/Assets/Kits/Extra/Models/Stone1.fbx")
        new = [o for o in bpy.data.objects if o not in before]
        for o in new:
            if "LOD0" not in o.name and o.type == 'MESH':
                bpy.data.objects.remove(o)
                continue
            if o.type == 'MESH':
                o.data.materials.clear(); o.data.materials.append(m)
                o.parent = None
                bpy.context.view_layer.update()
                o.scale = o.scale * (0.25 / max(o.dimensions))
                bpy.context.view_layer.update()
                ws = [o.matrix_world @ Vector(c) for c in o.bound_box]
                cen = sum(ws, Vector()) / 8
                lowz = min(v.z for v in ws)
                o.location += Uv((x, 0.0, zrow)) - Vector((cen.x, cen.y, lowz))
for zrow, under in ((-0.25, (0.17, 0.17, 0.20)), (0.25, (0.93, 0.95, 0.98))):
    pm = mat("M_Under_%s" % zrow, under, 0.9)
    pad = Mesh((pm,)); pad.box(0, (0.6, -0.005, zrow), (1.3, 0.01, 0.45)); pad.build("_pad")
ground(4.0, (0.5, 0.5, 0.5), y=-0.012)
cam = studio((0.35, 1.0, 1.25), (0.5, 0.15, 0.0), lens=35)
render("props_ep10.png")
print("done")

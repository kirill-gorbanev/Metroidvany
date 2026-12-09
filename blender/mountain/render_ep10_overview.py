"""Общий рендер-проверка моделей ep10 в одном масштабе: импорт готовых FBX из Models/ (так их увидит Unity).

Запуск (фоном, после build_robot_hero.py, build_climber.py, build_props_ep10.py):
  D:/AddData/blender.exe -b --factory-startup -P D:/Metroidvany/blender/mountain/render_ep10_overview.py
Выход: blender/mountain/renders/ep10_overview.png
"""
import sys, os, math
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector, Matrix
from lowpoly_kit import U, Uv, reset, studio, render, ground, OUT

reset()


def imp(fname, at_u, yaw=0.0):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=OUT + fname, axis_forward='-Z', axis_up='Y')
    new = [o for o in bpy.data.objects if o not in before]
    roots = [o for o in new if o.parent is None]
    for r in roots:
        r.matrix_world = Matrix.Translation(Uv(at_u)) @ Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Translation(-r.matrix_world.translation) @ r.matrix_world
    return new


# робот в позе покоя: только корпус + звенья вытянуты вперёд (на полу), чтобы сравнить масштаб
imp("Robot_Body.fbx", (0.0, 0.10, 0.0))
up = imp("Robot_UpperArm.fbx", (0.20, 0.24, 0.0))
fo = imp("Robot_ForeArm.fbx", (0.20, 0.24, 0.32))
ha = imp("Robot_Hand.fbx", (0.20, 0.24, 0.62))
imp("Climber_Lying.fbx", (0.9, 0.0, 0.1), yaw=0)
imp("Flag_Save.fbx", (-0.5, 0.0, 0.3))
ground(4.0, (0.86, 0.89, 0.93))
cam = studio((0.2, 1.0, 1.9), (0.25, 0.1, 0.1), lens=35, res=(1200, 700))
render("ep10_overview.png")
print("done")

# Альпинист из готовой модели «Traveler» (maxpanysh, Sketchfab, CC BY 4.0; концепт Gastón Pacheco) — своей геометрии нет.
# Делает: чистый деформ-скелет без IK-костей (стопы на голенях), позу «лежит ничком» как позу покоя,
# рост стоя 0.85 м (MountainBuilder.ClimberHeight), FBX со скелетом + текстуры HDRP в Assets/Location/Mountain/Models,
# проверку повторным импортом, таблицу сегментов рэгдолла (метры Unity) и рендеры.
# Запуск: blender -b --factory-startup assets_ext/Traveler/source/Sketchfab_2021_07_15_17_10_08.blend -P <этот файл>
import bpy, math, shutil, json
import numpy as np
from mathutils import Vector, Matrix

ROOT = "D:/Metroidvany/"
TEX = ROOT + "assets_ext/Traveler/textures/"
OUT = ROOT + "MetroidvanyGame/Assets/Location/Mountain/Models/"
REN = ROOT + "blender/mountain/renders/"
HEIGHT = 0.85

arm = bpy.data.objects["metarig"]; man = bpy.data.objects["Man"]
sc = bpy.context.scene

def activate(o):
    if bpy.context.object and bpy.context.object.mode != 'OBJECT': bpy.ops.object.mode_set(mode='OBJECT')
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o

# ---- 1. без анимации, позы и сглаживания
if arm.animation_data: arm.animation_data_clear()
for pb in arm.pose.bones:
    pb.matrix_basis = Matrix.Identity(4)
    for c in list(pb.constraints): print('constraint', pb.name, c.type); pb.constraints.remove(c)
for m in list(man.modifiers):
    if m.type == 'SUBSURF': man.modifiers.remove(m)
print("shape keys:", bool(man.data.shape_keys))
for o in list(bpy.data.objects):
    if o not in (arm, man): bpy.data.objects.remove(o)
# в исходнике меш в сантиметрах (масштаб 0.01), скелет с масштабом 0.616 — запечь оба в метры
mw = man.matrix_world.copy(); man.parent = None; man.matrix_world = mw
for o in (arm, man):
    activate(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
man.parent = arm; man.matrix_parent_inverse = arm.matrix_world.inverted()
def rng(tag):
    dg = bpy.context.evaluated_depsgraph_get(); e = man.evaluated_get(dg).to_mesh()
    q = np.array([tuple(man.matrix_world @ v.co) for v in e.vertices]); print("RANGE", tag, q.min(0).round(3), q.max(0).round(3))
rng("start")
S = HEIGHT / man.dimensions.z            # рост стоя в позе покоя исходника (с рюкзаком), до укладки

# ---- 2. веса убираемых костей — в оставшиеся; сами кости — долой
MERGE = {"shinIK.L": "shin.L", "shinIK.R": "shin.R", "thighIK.L": "thigh.L", "thighIK.R": "thigh.R",
         "forearmIK.L": "forearm.L", "forearmIK.R": "forearm.R", "upper_armIK.L": "upper_arm.L",
         "upper_armIK.R": "upper_arm.R", "ALL": "HIPS", "teapot": "spine.003", "water": "spine.003"}
vg = man.vertex_groups
for src, dst in MERGE.items():
    g = vg.get(src)
    if not g: continue
    d = vg.get(dst) or vg.new(name=dst); n = 0
    for v in man.data.vertices:
        for e in v.groups:
            if e.group == g.index and e.weight > 0:
                d.add([v.index], e.weight, 'ADD'); n += 1
    print("merge", src, "->", dst, n); vg.remove(g)
activate(arm); bpy.ops.object.mode_set(mode='EDIT')
eb = arm.data.edit_bones
for s in "LR":
    eb["foot." + s].use_connect = False; eb["foot." + s].parent = eb["shin." + s]
eb["HIPS"].parent = None
for name in MERGE:
    if name in eb: eb.remove(eb[name])
bpy.ops.object.mode_set(mode='OBJECT')

rng("bones cleaned")
# ---- 3. поза: руки вдоль тела чуть вперёд, локти согнуты, ноги чуть врозь (лицо смотрит в −Y)
activate(arm); bpy.ops.object.mode_set(mode='POSE')
def rot_world(name, axis, deg):
    pb = arm.pose.bones[name]; h = pb.head.copy()
    R = Matrix.Translation(h) @ Matrix.Rotation(math.radians(deg), 4, Vector(axis).normalized()) @ Matrix.Translation(-h)
    pb.matrix = R @ pb.matrix; bpy.context.view_layer.update()
rot_world("upper_arm.L", (0, 1, 0), -55)                 # левая — вытянута за голову (лёжа: вперёд по земле)
rot_world("upper_arm.R", (0, 1, 0), -62)                 # правая — вдоль тела
for s, sg in (("L", 1), ("R", -1)):
    rot_world("upper_arm." + s, (1, 0, 0), -8)           # чуть к груди (лёжа: к земле)
    fo = arm.pose.bones["forearm." + s]; d = (fo.tail - fo.head).normalized()
    rot_world("forearm." + s, d.cross(Vector((0, -1, 0))), 20)
    rot_world("thigh." + s, (0, 1, 0), -7 * sg)
bpy.ops.object.mode_set(mode='OBJECT')
rng("pose live")
for pb in arm.pose.bones:
    if pb.matrix_basis != Matrix.Identity(4): print('POSED', pb.name, [round(x,3) for x in pb.matrix_basis.to_euler()], [round(x,3) for x in pb.matrix_basis.to_translation()], [round(x,3) for x in pb.matrix_basis.to_scale()])
mod = next(m for m in man.modifiers if m.type == 'ARMATURE')
activate(man); bpy.ops.object.modifier_apply(modifier=mod.name)
activate(arm); bpy.ops.object.mode_set(mode='POSE'); bpy.ops.pose.armature_apply(selected=False); bpy.ops.object.mode_set(mode='OBJECT')
rng("posed")

# ---- 4. ничком (лицо вниз, рюкзак вверх), рост стоя 0.85 м, всё запечь в данные
mw = man.matrix_world.copy(); man.parent = None; man.matrix_world = mw
def bake(M):
    for o in (arm, man):
        o.matrix_world = M @ o.matrix_world
        activate(o); bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
bake(Matrix.Rotation(math.radians(90), 4, 'X') @ Matrix.Scale(S, 4))
pts = np.array([tuple(v.co) for v in man.data.vertices]); lo, hi = pts.min(0), pts.max(0); c = (lo + hi) / 2
bake(Matrix.Translation((-c[0], -c[1], -lo[2])))
m2 = man.modifiers.new("Armature", 'ARMATURE'); m2.object = arm
man.parent = arm; man.matrix_parent_inverse = Matrix.Identity(4)
arm.name = "Climber"; arm.data.name = "ClimberRig"; man.name = "Climber_Body"; man.data.name = "Climber_Body"
pts = np.array([tuple(v.co) for v in man.data.vertices]); lo, hi = pts.min(0), pts.max(0)
print("bbox blender", lo.round(3), hi.round(3), "scale", round(S, 4))

# ---- 5. текстуры: копии + маска HDRP (R металл, G AO=1, B 0, A гладкость = 1 − шероховатость)
for k in ("BaseColor", "Normal"):
    shutil.copyfile(TEX + "Traveler_%s.jpg" % k, OUT + "T_Climber_%s.jpg" % k)
def load(n):
    im = bpy.data.images.load(TEX + n); im.colorspace_settings.name = 'Non-Color'
    a = np.empty(im.size[0] * im.size[1] * 4, np.float32); im.pixels.foreach_get(a); return im.size, a.reshape(-1, 4)
(w, h), met = load("Traveler_Metallic.jpg"); (w2, h2), rough = load("Traveler_Roughness.jpg")
assert (w, h) == (w2, h2)
mask = np.stack([met[:, 0], np.ones(len(met), np.float32), np.zeros(len(met), np.float32), 1.0 - rough[:, 0]], 1).ravel()
mi = bpy.data.images.new("T_Climber_MaskMap", w, h, alpha=True); mi.colorspace_settings.name = 'Non-Color'
mi.pixels.foreach_set(mask); mi.filepath_raw = OUT + "T_Climber_MaskMap.png"; mi.file_format = 'PNG'; mi.save()
mat = man.data.materials[0]; mat.name = "M_Climber"
print("blend", getattr(mat, "blend_method", None)); mat.blend_method = "OPAQUE"
for n in mat.node_tree.nodes:
    if n.type == "BSDF_PRINCIPLED": n.inputs["Alpha"].default_value = 1.0; [mat.node_tree.links.remove(l) for l in list(n.inputs["Alpha"].links)]
for n in mat.node_tree.nodes:
    if n.type == 'TEX_IMAGE' and n.image:
        for k in ("BaseColor", "Normal"):
            if k in n.image.name or k in n.image.filepath: n.image.filepath = OUT + "T_Climber_%s.jpg" % k

# ---- 6. экспорт: скелет + меш одним FBX
activate(man); arm.select_set(True); bpy.context.view_layer.objects.active = arm
FBX = OUT + "Climber_Traveler.fbx"
bpy.ops.export_scene.fbx(filepath=FBX, use_selection=True, object_types={'ARMATURE', 'MESH'},
                         apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
                         bake_space_transform=False, mesh_smooth_type='FACE', add_leaf_bones=False,
                         primary_bone_axis='Y', secondary_bone_axis='X', armature_nodetype='NULL',
                         bake_anim=False, path_mode='STRIP')

# ---- 7. таблица рэгдолла (метры Unity: x = −x, y = z, z = −y Блендера)
def U(p): return [round(-p[0], 3), round(p[2], 3), round(-p[1], 3)]
W = {g.name: np.zeros(len(man.data.vertices)) for g in man.vertex_groups}
names = {g.index: g.name for g in man.vertex_groups}
for v in man.data.vertices:
    for e in v.groups: W[names[e.group]][v.index] = e.weight
def verts_of(groups):
    tot = sum(W[g] for g in groups if g in W)
    other = np.max(np.stack([W[g] for g in W if g not in groups]), 0)
    return pts[(tot > 0.4) & (tot >= other)]
B = arm.data.bones
def seg(bone, groups, end):
    h = Vector(B[bone].head_local); t = Vector(B[end].head_local) if end in B else Vector(B[bone].tail_local)
    P = verts_of(groups); ax = (t - h); L = ax.length; ax.normalize()
    r = [ (Vector(p) - h - ax * max(0.0, min(L, (Vector(p) - h).dot(ax)))).length for p in P ]
    return dict(head=U(h), tail=U(t), length=round(L, 3), radius=round(float(np.percentile(r, 70)), 3), verts=len(P))
def box(groups):
    P = verts_of(groups); a, b = np.percentile(P, 4, 0), np.percentile(P, 96, 0)   # без торчащей палки и хвостов
    ua, ub = np.array(U(a)), np.array(U(b))
    return dict(center=list(np.round((ua + ub) / 2, 3)), size=list(np.round(np.abs(ub - ua), 3)), verts=len(P))
rag = {"pelvis HIPS": box(["HIPS", "spine.001"]),
       "chest spine.003 (с рюкзаком)": box(["spine.002", "spine.003"]),
       "head HEAD": seg("HEAD", ["HEAD"], "-")}
for s in "LR":
    rag["upper_arm." + s] = seg("upper_arm." + s, ["upper_arm." + s], "forearm." + s)
    rag["forearm." + s + " (+кисть)"] = seg("forearm." + s, ["forearm." + s, "hand." + s] + [b.name for b in B if b.name.endswith("." + s) and b.name.split(".")[0] in ("thumb", "palm", "f_middle")], "hand." + s)
    rag["thigh." + s] = seg("thigh." + s, ["thigh." + s], "shin." + s)
    rag["shin." + s + " (+стопа)"] = seg("shin." + s, ["shin." + s, "foot." + s, "toe." + s], "foot." + s)
rag["_bones"] = {b.name: dict(parent=b.parent.name if b.parent else None, head=U(b.head_local), tail=U(b.tail_local)) for b in B}
ua, ub = np.array(U(lo)), np.array(U(hi)); rag["_bbox_unity"] = dict(min=list(np.minimum(ua, ub)), max=list(np.maximum(ua, ub)))
json.dump(rag, open(REN + "climber_ragdoll.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("RAG", json.dumps({k: v for k, v in rag.items() if k != "_bones"}, ensure_ascii=False))

# ---- 8. проверка повторным импортом: кости и меш на тех же местах
heads = {b.name: Vector(b.head_local) for b in B}; ref_lo, ref_hi = lo.copy(), hi.copy()
keep = set(bpy.data.objects)
bpy.ops.import_scene.fbx(filepath=FBX)
new = [o for o in bpy.data.objects if o not in keep]
na = next(o for o in new if o.type == 'ARMATURE'); nm = next(o for o in new if o.type == 'MESH')
bpy.context.view_layer.update()
err = max((na.matrix_world @ b.head_local - heads[b.name]).length for b in na.data.bones)
dg = bpy.context.evaluated_depsgraph_get(); me = nm.evaluated_get(dg).to_mesh()
q = np.array([tuple(nm.matrix_world @ v.co) for v in me.vertices])
print("REIMPORT bones", len(na.data.bones), "max bone err", round(err, 5), "bbox err", round(float(max(np.abs(q.min(0) - ref_lo).max(), np.abs(q.max(0) - ref_hi).max())), 5))
for o in new: bpy.data.objects.remove(o)

# ---- 9. рендер: лежит на снегу, рядом коробка тела героя 0.3 × 0.2 × 0.3 для масштаба
gm = bpy.data.materials.new("G"); gm.use_nodes = True
next(n for n in gm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.85, 0.88, 0.92, 1)
bpy.ops.mesh.primitive_plane_add(size=4); bpy.context.active_object.data.materials.append(gm)
hm = bpy.data.materials.new("H"); hm.use_nodes = True
next(n for n in hm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.25, 0.3, 0.35, 1)
bpy.ops.mesh.primitive_cube_add(size=1, location=(0.55, 0.2, 0.1)); hb = bpy.context.active_object
hb.scale = (0.3, 0.3, 0.2); hb.data.materials.append(hm)
world = bpy.data.worlds.new("W"); world.use_nodes = True; sc.world = world
next(n for n in world.node_tree.nodes if n.type == "BACKGROUND").inputs["Color"].default_value = (0.55, 0.6, 0.68, 1)
sd = bpy.data.lights.new("S", 'SUN'); sd.energy = 4
s = bpy.data.objects.new("S", sd); s.rotation_euler = (math.radians(50), 0, math.radians(-30)); sc.collection.objects.link(s)
cd = bpy.data.cameras.new("C"); cd.lens = 40
cam = bpy.data.objects.new("C", cd); sc.collection.objects.link(cam); sc.camera = cam
for e in ("BLENDER_EEVEE_NEXT", "BLENDER_EEVEE", "CYCLES"):
    try: sc.render.engine = e; break
    except TypeError: pass
sc.render.resolution_x, sc.render.resolution_y = 1000, 700
def shot(frm, tgt, f):
    cam.location = Vector(frm); cam.rotation_euler = (Vector(tgt) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = REN + f; bpy.ops.render.render(write_still=True)
shot((1.3, -1.1, 0.9), (0.05, 0, 0.12), "climber_traveler.png")
shot((-1.5, 0.2, 0.35), (0, 0, 0.15), "climber_traveler_side.png")
shot((0.0, -0.01, 2.0), (0, 0, 0), "climber_traveler_top.png")
print("done")

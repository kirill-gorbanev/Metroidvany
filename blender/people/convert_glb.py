"""GLB -> FBX (с текстурами) для людей vinish.dev (CC BY 4.0, assets_ext/VinishPeople).
Запуск: D:/AddData/blender.exe -b --factory-startup -P D:/Metroidvany/blender/people/convert_glb.py -- <in.glb> <out.fbx>"""
import bpy, sys
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=a[0])
import os, json
tex_dir = os.path.join(os.path.dirname(a[1]), 'Textures'); os.makedirs(tex_dir, exist_ok=True)
mapping = {}
for m in bpy.data.materials:
    if not m.use_nodes: continue
    bsdf = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if not bsdf: continue
    d = {'color': list(bsdf.inputs['Base Color'].default_value), 'rough': bsdf.inputs['Roughness'].default_value, 'metal': bsdf.inputs['Metallic'].default_value}
    for key, slot in (('base', 'Base Color'), ('normal', 'Normal')):
        l = bsdf.inputs[slot].links
        node = l[0].from_node if l else None
        if node and node.type == 'MIX' and key == 'base':      # glTF: множитель цвета × текстура
            mix = node
            for i in (6, 7):
                ll = mix.inputs[i].links
                if ll and ll[0].from_node.type == 'TEX_IMAGE': node = ll[0].from_node
                elif not ll: d['tint'] = list(mix.inputs[i].default_value)
        if node and node.type == 'NORMAL_MAP' and node.inputs['Color'].links: node = node.inputs['Color'].links[0].from_node
        if node and node.type == 'TEX_IMAGE' and node.image:
            img = node.image; fn = (img.name.replace(' ', '_').replace('.', '_') + '.png'); img.filepath_raw = os.path.join(tex_dir, fn); img.file_format = 'PNG'; img.save(); d[key] = fn
    mapping[m.name] = d
body = next((o for o in bpy.data.objects if o.type == 'MESH' and not o.name.startswith('Icosphere')), None)
open(a[1] + '.slots.txt', 'w').write(chr(10).join(sl.material.name for sl in body.material_slots))     # порядок слотов материалов меша
json.dump(mapping, open(a[1] + '.mats.json', 'w'), ensure_ascii=False, indent=1)
for o in list(bpy.data.objects):
    if o.name.startswith('Icosphere'): bpy.data.objects.remove(o, do_unlink=True)    # заглушка из glTF-экспорта автора модели
arm = next((o for o in bpy.data.objects if o.type == 'ARMATURE'), None)
act = bpy.data.actions.get('Idle')
if arm and act:
    arm.animation_data_create(); arm.animation_data.action = act
    bpy.context.scene.frame_start = int(act.frame_range[0]); bpy.context.scene.frame_end = int(act.frame_range[1])
bpy.ops.export_scene.fbx(filepath=a[1], path_mode='STRIP', embed_textures=False, bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0.0, add_leaf_bones=False,
                         apply_scale_options='FBX_SCALE_ALL', object_types={'ARMATURE', 'MESH'})
print('OK', a[1])

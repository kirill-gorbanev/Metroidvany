import bpy, sys
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath="D:/Metroidvany/assets_ext/VinishPeople/doctor.glb")
arm = next(o for o in bpy.data.objects if o.type=='ARMATURE')
print('ANIMDATA', arm.animation_data, [ (a.name, len(a.fcurves), a.frame_range[:]) for a in bpy.data.actions])
print('BONES', [b.name for b in arm.data.bones][:5], 'fc paths', [fc.data_path for fc in bpy.data.actions['Idle'].fcurves][:4])

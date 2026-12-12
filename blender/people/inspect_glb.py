import bpy, sys
a = sys.argv[sys.argv.index('--') + 1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=a[0])
for o in bpy.data.objects:
    print('OBJ', o.name, o.type, [ (c.name, c.domain, c.data_type) for c in o.data.color_attributes] if o.type=='MESH' else '')
for m in bpy.data.materials:
    bs = next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'), None)
    if bs:
        l = bs.inputs['Base Color'].links
        print('MAT', m.name, 'link', l[0].from_node.type if l else None, list(bs.inputs['Base Color'].default_value))
print('ACTIONS', [(x.name, x.frame_range[:]) for x in bpy.data.actions])

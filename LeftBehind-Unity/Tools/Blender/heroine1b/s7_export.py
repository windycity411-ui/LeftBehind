import bpy, math
bpy.ops.wm.open_mainfile(filepath='/home/claude/h1b/h1b_s5.blend')
arm=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]
body=bpy.data.objects['CH_Heroine1B']
arm.name='Armature'
arm.rotation_euler=(arm.rotation_euler.x,arm.rotation_euler.y,arm.rotation_euler.z+math.pi)
bpy.context.view_layer.update()
for o in bpy.context.scene.objects: o.select_set(o.type in ('ARMATURE','MESH'))
bpy.ops.export_scene.fbx(filepath='/home/claude/h1b/CH_Heroine1B.fbx', use_selection=True, object_types={'ARMATURE','MESH'},
    add_leaf_bones=False, bake_anim=False, path_mode='STRIP', mesh_smooth_type='FACE', apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', armature_nodetype='NULL', use_armature_deform_only=False)
bpy.ops.wm.save_as_mainfile(filepath='/home/claude/h1b/CH_Heroine1B.blend')
print('mats',[m.name for m in body.data.materials])

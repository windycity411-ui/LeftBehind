import bpy, numpy as np
bpy.ops.wm.open_mainfile(filepath='/home/claude/h1b/h1b_s1.blend')
o=bpy.data.objects['CH_Heroine1B']; bpy.context.view_layer.objects.active=o; o.select_set(True)
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.mesh.quads_convert_to_tris()
bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.004)
bpy.ops.object.mode_set(mode='OBJECT')
me=o.data; me.calc_loop_triangles() if hasattr(me,'calc_loop_triangles') else None
uv=me.uv_layers.active.data
P=[];N=[];U=[]
for p in me.polygons:
    for li in p.loop_indices:
        l=me.loops[li]; P.append(me.vertices[l.vertex_index].co[:]); N.append(l.normal[:] if hasattr(l,'normal') else me.vertices[l.vertex_index].normal[:]); U.append(uv[li].uv[:])
np.savez('tri.npz',P=np.array(P,np.float32).reshape(-1,3,3),N=np.array(N,np.float32).reshape(-1,3,3),U=np.array(U,np.float32).reshape(-1,3,2))
print('tris',len(me.polygons))
bpy.ops.wm.save_as_mainfile(filepath='/home/claude/h1b/h1b_s2.blend')

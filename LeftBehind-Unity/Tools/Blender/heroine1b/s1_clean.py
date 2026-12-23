import bpy, bmesh, sys
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath='/mnt/user-data/uploads/Codex/Hunyuan3D/output/B_00001_.glb')
ob=[o for o in bpy.context.scene.objects if o.type=='MESH'][0]
bpy.context.view_layer.objects.active=ob; ob.select_set(True)
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
bm=bmesh.new(); bm.from_mesh(ob.data)
bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5)
# islands
faces=set(bm.faces); islands=[]
while faces:
    f=faces.pop(); st=[f]; isl=[f]
    while st:
        g=st.pop()
        for e in g.edges:
            for h in e.link_faces:
                if h in faces: faces.remove(h); st.append(h); isl.append(h)
    islands.append(isl)
islands.sort(key=len,reverse=True)
print('islands',[len(i) for i in islands[:8]], len(islands))
keep_min=max(200,len(islands[0])*0.002)
dead=[f for isl in islands if len(isl)<keep_min for f in isl]
bmesh.ops.delete(bm,geom=dead,context='FACES')
bm.to_mesh(ob.data); bm.free()
# scale: make height 1.55m, feet at z=0, center x/y
import mathutils
vs=[v.co for v in ob.data.vertices]
mn=mathutils.Vector([min(v[i] for v in vs) for i in range(3)]); mx=mathutils.Vector([max(v[i] for v in vs) for i in range(3)])
s=1.55/(mx.z-mn.z)
for v in ob.data.vertices:
    v.co=mathutils.Vector(((v.co.x-(mn.x+mx.x)/2)*s,(v.co.y-(mn.y+mx.y)/2)*s,(v.co.z-mn.z)*s))
m=ob.modifiers.new('dec','DECIMATE'); m.ratio=16000/len(ob.data.polygons)
bpy.ops.object.modifier_apply(modifier='dec')
bpy.ops.object.shade_smooth()
print('faces',len(ob.data.polygons),'verts',len(ob.data.vertices))
ob.name='CH_Heroine1B'; ob.data.name='CH_Heroine1B'
bpy.ops.wm.save_as_mainfile(filepath='/home/claude/h1b/h1b_s1.blend')

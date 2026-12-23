import bpy, math, mathutils, sys
bpy.ops.wm.open_mainfile(filepath='/home/claude/h1b/h1b_s2.blend')
o=bpy.data.objects['CH_Heroine1B']
img=bpy.data.images.load('/home/claude/h1b/CH_Heroine1B_albedo.png'); img.pack()
mat=bpy.data.materials.new('M_Heroine1B'); mat.use_nodes=True
nt=mat.node_tree; bsdf=nt.nodes['Principled BSDF']; bsdf.inputs['Roughness'].default_value=0.9
tx=nt.nodes.new('ShaderNodeTexImage'); tx.image=img; nt.links.new(tx.outputs['Color'],bsdf.inputs['Base Color'])
o.data.materials.clear(); o.data.materials.append(mat)
bpy.ops.wm.save_as_mainfile(filepath='/home/claude/h1b/h1b_s4.blend')
if len(sys.argv)>1 and sys.argv[-1]=='render':
    sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=16
    sc.render.resolution_x=450; sc.render.resolution_y=600
    w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[1].default_value=1.0
    w.node_tree.nodes['Background'].inputs[0].default_value=(0.9,0.9,0.88,1)
    cam=bpy.data.objects.new('cam',bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera=cam
    cam.data.type='ORTHO'; cam.data.ortho_scale=1.75
    sun=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN')); sun.data.energy=2; sc.collection.objects.link(sun)
    c=mathutils.Vector((0,0,0.78))
    for name,ang in [('front',0),('side',90),('back',180),('q',35),('q2',-35)]:
        a=math.radians(ang)
        cam.location=c+mathutils.Vector((math.sin(a)*4,-math.cos(a)*4,0)); cam.rotation_euler=(math.radians(90),0,a)
        sun.rotation_euler=(math.radians(50),0,a-math.radians(20))
        sc.render.filepath=f'/home/claude/h1b/col_{name}.png'; bpy.ops.render.render(write_still=True)

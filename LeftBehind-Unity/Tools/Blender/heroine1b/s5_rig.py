import bpy, math, mathutils, json
from mathutils import Vector, Matrix
bpy.ops.wm.open_mainfile(filepath='/home/claude/h1b/h1b_s4.blend')
body=bpy.data.objects['CH_Heroine1B']
# rotate mesh to Quaternius frame (face +Y)
# Rotate the mesh data itself (transform_apply silently did nothing here, leaving the mesh facing the wrong way).
body.data.transform(Matrix.Rotation(math.pi,4,'Z'))
XMN,XR,H=-0.463,0.927,1.548; YMX,YR=0.219,0.445
def J(fx,fy,sx):
    x=XMN+(fx-256)/510*XR; z=(951-fy)/874*H; y=YMX-(sx-368)/244*YR
    return Vector((-x,-y,z))   # 180 deg about Z
P={
 'pelvis':((511,540,520),(511,520,522)),
 'spine_01':((511,520,522),(511,445,520)),'spine_02':((511,445,520),(511,375,522)),
 'spine_03':((511,375,522),(511,250,530)),'neck_01':((511,250,530),(511,215,540)),'Head':((511,215,540),(511,100,545)),
 'thigh_r':((468,560,525),(462,735,530)),'calf_r':((462,735,530),(452,900,515)),'foot_r':((452,900,515),(448,935,575)),'ball_r':((448,935,575),(447,940,610)),
 'thigh_l':((554,560,525),(560,735,530)),'calf_l':((560,735,530),(572,900,515)),'foot_l':((572,900,515),(576,935,575)),'ball_l':((576,935,575),(577,940,610)),
 'clavicle_r':((503,282,525),(440,290,528)),'upperarm_r':((440,290,528),(368,392,530)),'lowerarm_r':((368,392,530),(300,492,535)),'hand_r':((300,492,535),(272,550,540)),
 'clavicle_l':((519,282,525),(582,290,528)),'upperarm_l':((582,290,528),(655,392,530)),'lowerarm_l':((655,392,530),(722,492,535)),'hand_l':((722,492,535),(752,550,540)),
}
bpy.ops.import_scene.fbx(filepath='/home/claude/cc/src/UBC/Base Characters/Unity/Superhero_Female_FullBody.fbx')
arm=[o for o in bpy.context.scene.objects if o.type=='ARMATURE'][0]
sh=None
for o in list(bpy.context.scene.objects):
    if o.type=='MESH' and o!=body:
        if o.name.startswith('Superhero_Female') and sh is None: sh=o
        else: bpy.data.objects.remove(o,do_unlink=True)
print('sh',sh.name, 'parent', sh.parent.name if sh.parent else None)
inv=arm.matrix_world.inverted()
bpy.context.view_layer.objects.active=arm; bpy.ops.object.mode_set(mode='EDIT')
eb=arm.data.edit_bones
for b in eb: b.use_connect=False
old={b.name:(b.head.copy(),b.tail.copy(),b.matrix.copy()) for b in eb}
for n,(h,t) in P.items():
    b=eb[n]; b.head=inv@J(*h); b.tail=inv@J(*t)
# leaf ball bones follow ball direction
for s in 'lr':
    bl=eb['ball_leaf_'+s]; ball=eb['ball_'+s]; d=ball.tail-ball.head
    bl.head=ball.tail.copy(); bl.tail=ball.tail+d
    # fingers: rigid transform of hand
    h=eb['hand_'+s]; oh,ot,om=old['hand_'+s]
    # build frames
    def frame(head,tail,ref):
        y=(tail-head).normalized(); x=ref.cross(y).normalized(); z=x.cross(y)
        return Matrix((x,y,z)).transposed()
    ref=Vector((0,0,1)) if False else (om.to_3x3()@Vector((0,0,1)))
    F0=frame(oh,ot,ref)
    # new frame: keep palm normal close to rotated ref
    F1=frame(h.head,h.tail,ref)
    sc=(h.tail-h.head).length/(ot-oh).length
    R=F1@F0.inverted()
    for b in eb:
        if b.parent and (b.name.endswith('_'+s)) and any(k in b.name for k in ('index','middle','ring','pinky','thumb')):
            bh,bt,_=old[b.name]
            b.head=h.head+R@((bh-oh)*sc); b.tail=h.head+R@((bt-oh)*sc)
# root at origin
eb['root'].head=Vector((0,0,0)); eb['root'].tail=inv@Vector((0,0,0.1))*0+Vector((0,0.1,0))
for n in P:
    b=eb[n]
    if b.parent and b.parent.name in P and (b.head-b.parent.tail).length<1e-3: b.use_connect=False
bpy.ops.object.mode_set(mode='OBJECT')
# skin
body.select_set(True); arm.select_set(True); bpy.context.view_layer.objects.active=arm
bpy.ops.object.parent_set(type='ARMATURE_AUTO')
# Move the weighted mesh into the original Quaternius body object (keeps its FBX parenting, like build_survivor).
bpy.context.view_layer.update()
newdata=body.data.copy()
newdata.transform(sh.matrix_world.inverted()@body.matrix_world)
sh.vertex_groups.clear()
for g in body.vertex_groups: sh.vertex_groups.new(name=g.name)
old=sh.data; sh.data=newdata; bpy.data.meshes.remove(old)
if not any(m.type=='ARMATURE' for m in sh.modifiers):
    md=sh.modifiers.new('Armature','ARMATURE'); md.object=arm
for m in sh.modifiers:
    if m.type=='ARMATURE': m.object=arm
bpy.data.objects.remove(body,do_unlink=True)
sh.name='CH_Heroine1B'; sh.data.name='CH_Heroine1B'
body=sh
vg=[g.name for g in body.vertex_groups]
empty=[g.name for g in body.vertex_groups if not any(g.index in [x.group for x in v.groups] for v in body.data.vertices[:])]
print('groups',len(vg))
w=sum(1 for v in body.data.vertices if len(v.groups)==0)
print('unweighted verts',w,'of',len(body.data.vertices))
bpy.ops.wm.save_as_mainfile(filepath='/home/claude/h1b/h1b_s5.blend')

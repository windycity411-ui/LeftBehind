# Run: blender -b -P build_survivor.py  (or python with the bpy module)
# Builds one combined survivor FBX per base body: body + hair set + outfit parts, all on one skeleton.
import bpy, bmesh, sys, os, math
from mathutils import Vector
from mathutils.bvhtree import BVHTree

SRC = os.environ.get('LB_UBC_SRC', 'UBC')  # unzipped 'Universal Base Characters[Standard]' folder
OUT = os.environ.get('LB_SURVIVOR_OUT', 'out')
os.makedirs(OUT, exist_ok=True)
HAIR_DIR = SRC + '/Hairstyles/Rigged to Head Bone/FBX (Unity)'

BODIES = {
    'Female': ('Superhero_Female_FullBody.fbx', ['Hair_Long', 'Hair_Buns', 'Hair_SimpleParted', 'Hair_BuzzedFemale']),
    'Male':   ('Superhero_Male_FullBody.fbx',   ['Hair_SimpleParted', 'Hair_Buzzed', 'Hair_Long', 'Hair_Beard']),
}

def log(*a):
    print('[LB]', *a, flush=True)

def import_fbx(path):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    return [o for o in bpy.data.objects if o not in before]

def world_bone_head(arm, name):
    return arm.matrix_world @ arm.data.bones[name].head_local

def dominant_bone(obj):
    names = {g.index: g.name for g in obj.vertex_groups}
    dom = []
    for v in obj.data.vertices:
        best, bw = None, 0.0
        for g in v.groups:
            if g.weight > bw:
                best, bw = names.get(g.group), g.weight
        dom.append(best or '')
    return dom

def make_piece(body, arm, name, keep_vert, offset, smooth_iters, mat, thickness=0.006):
    piece = body.copy(); piece.data = body.data.copy(); piece.name = name; piece.data.name = name
    bpy.context.collection.objects.link(piece)
    bm = bmesh.new(); bm.from_mesh(piece.data)
    bm.verts.ensure_lookup_table()
    drop = [f for f in bm.faces if not all(keep_vert[v.index] for v in f.verts)]
    bmesh.ops.delete(bm, geom=drop, context='FACES')
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context='VERTS')
    bm.to_mesh(piece.data); bm.free(); piece.data.update()
    arm_mods = [m for m in piece.modifiers if m.type == 'ARMATURE']
    for m in arm_mods: m.show_viewport = False
    piece.data.materials.clear(); piece.data.materials.append(mat)
    for p in piece.data.polygons: p.material_index = 0
    if len(piece.data.vertices) == 0:
        raise RuntimeError('empty piece ' + name)
    # Push out along normals, smooth away muscle detail, then enforce clearance from the body.
    mw = piece.matrix_world
    me = piece.data
    for v in me.vertices:
        v.co = v.co + v.normal * offset
    me.update()
    if smooth_iters:
        m = piece.modifiers.new('sm', 'SMOOTH')
        m.iterations = smooth_iters; m.factor = 0.6
        apply_mod(piece, m)
        me = piece.data
    # Clearance: body BVH in body local space (piece shares body transform).
    deps = bpy.context.evaluated_depsgraph_get()
    bvh = BVHTree.FromObject(body, deps)
    pushed = 0
    for v in me.vertices:
        loc, nrm, idx, dist = bvh.find_nearest(v.co)
        if loc is None: continue
        d = v.co - loc
        side = d.dot(nrm)
        minc = offset * 0.6
        if side < minc:
            v.co = loc + nrm * minc
            pushed += 1
        elif d.length > offset * 2.5:
            v.co = loc + nrm * offset
            pushed += 1
    me.update()
    if thickness > 0:
        s = piece.modifiers.new('solid', 'SOLIDIFY')
        s.thickness = thickness; s.offset = 1.0; s.use_rim = True; s.use_even_offset = False
        apply_mod(piece, s)
        me = piece.data
    for m in piece.modifiers:
        if m.type == 'ARMATURE': m.show_viewport = True
    log(name, 'verts', len(me.vertices), 'faces', len(me.polygons), 'pushed', pushed)
    return piece


def apply_mod(obj, mod):
    obj.data.update(); obj.update_tag()
    bpy.context.view_layer.update()
    deps = bpy.context.evaluated_depsgraph_get()
    deps.update()
    ev = obj.evaluated_get(deps)
    newme = bpy.data.meshes.new_from_object(ev, preserve_all_data_layers=True, depsgraph=deps)
    old = obj.data
    others = [m for m in obj.modifiers if m != mod]
    obj.modifiers.remove(mod)
    obj.data = newme
    newme.name = old.name
    bpy.data.meshes.remove(old)

def cloth_mat(name):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    return m

def build(key):
    body_file, hairs = BODIES[key]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    objs = import_fbx(SRC + '/Base Characters/Unity/' + body_file)
    arm = [o for o in objs if o.type == 'ARMATURE'][0]
    body = [o for o in objs if o.type == 'MESH' and o.name.lower().startswith('superhero')][0]
    body.name = 'Body'; body.data.name = 'Body'
    for o in objs:
        if o.type == 'MESH' and o.name.startswith('Eyebrows'):
            o.name = 'Eyebrows'
        if o.type == 'MESH' and o.name.startswith('Eyes'):
            o.name = 'Eyes'
    B = lambda n: world_bone_head(arm, n)
    # body verts in world space for region tests (body matrix flips x/y; use world coords)
    bw = body.matrix_world
    wco = [bw @ v.co for v in body.data.vertices]
    dom = dominant_bone(body)
    neckZ = B('neck_01').z + 0.005
    waistZ = B('spine_01').z - 0.03
    hipZ = B('pelvis').z - 0.07
    kneeZ = B('calf_l').z
    ankleZ = B('foot_l').z + 0.06
    upX = abs(B('upperarm_l').x); elX = abs(B('lowerarm_l').x); wrX = abs(B('hand_l').x)
    log(key, 'neck', neckZ, 'waist', waistZ, 'hip', hipZ, 'knee', kneeZ, 'ankle', ankleZ, 'up', upX, 'el', elX, 'wr', wrX)
    armish = lambda d: d.startswith(('upperarm', 'lowerarm', 'hand', 'index', 'middle', 'ring', 'pinky', 'thumb'))
    headish = lambda d: d == 'Head'
    def top(hem, sleeveX):
        def f(i):
            p, d = wco[i], dom[i]
            if armish(d):
                return d.startswith(('upperarm', 'lowerarm')) and abs(p.x) <= sleeveX
            if headish(d): return False
            if d == 'neck_01': return p.z <= neckZ + 0.025
            return p.z >= hem
        return f
    def bottom(lowZ, topZ):
        return lambda i: (not armish(dom[i])) and lowZ <= wco[i].z <= topZ
    def shoes(i):
        return wco[i].z <= ankleZ
    sel = lambda f: [f(i) for i in range(len(wco))]
    parts = [
        ('Top_Tee',       sel(top(B('pelvis').z - 0.04, upX + 0.45 * (elX - upX))), 0.020, 25, 'MI_Cloth_Top'),
        ('Top_Jacket',    sel(top(B('pelvis').z - 0.035, wrX - 0.035)),               0.032, 30, 'MI_Cloth_Top'),
        ('Bottom_Pants',  sel(bottom(ankleZ - 0.01, waistZ + 0.04)),              0.016, 15, 'MI_Cloth_Bottom'),
        ('Bottom_Shorts', sel(bottom(kneeZ + 0.07, waistZ + 0.04)),               0.016, 15, 'MI_Cloth_Bottom'),
        ('Shoes_Sneakers', sel(shoes),                                     0.014, 6,  'MI_Shoes'),
    ]
    built = []
    for name, keep, off, it, mname in parts:
        built.append(make_piece(body, arm, name, keep, off, it, cloth_mat(mname)))
    # Hair: import each, move mesh so its Head-bone offset matches this body, rebind to our armature.
    headT = B('Head')
    for h in hairs:
        hobjs = import_fbx(HAIR_DIR + '/' + h + '.fbx')
        harm = [o for o in hobjs if o.type == 'ARMATURE'][0]
        hmesh = [o for o in hobjs if o.type == 'MESH'][0]
        delta = headT - world_bone_head(harm, 'Head')
        mwh = hmesh.matrix_world.copy()
        hmesh.parent = None
        hmesh.matrix_world = mwh
        hmesh.location = hmesh.location + delta
        bpy.context.view_layer.objects.active = hmesh
        for o in bpy.context.selected_objects: o.select_set(False)
        hmesh.select_set(True)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        for m in list(hmesh.modifiers): hmesh.modifiers.remove(m)
        hmesh.parent = arm
        hmesh.matrix_parent_inverse = arm.matrix_world.inverted()
        md = hmesh.modifiers.new('Armature', 'ARMATURE'); md.object = arm
        hmesh.name = h; hmesh.data.name = h
        bpy.data.objects.remove(harm, do_unlink=True)
        log('hair', h, 'delta', tuple(round(x, 4) for x in delta))
    # Quaternius' Unity FBX imports with the armature turned 180 deg about Z, which makes the model face -Z in Unity.
    # Turn it back (children follow) so the survivor faces +Z like every Unity humanoid.
    arm.rotation_euler = (arm.rotation_euler.x, arm.rotation_euler.y, arm.rotation_euler.z + math.pi)
    bpy.context.view_layer.update()
    # Export everything on this armature.
    for o in bpy.context.scene.objects: o.select_set(o.type in ('ARMATURE', 'MESH'))
    out = f'{OUT}/LB_Survivor_{key}.fbx'
    bpy.ops.export_scene.fbx(filepath=out, use_selection=True, object_types={'ARMATURE', 'MESH'},
                             add_leaf_bones=False, bake_anim=False, path_mode='STRIP',
                             mesh_smooth_type='FACE', apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
                             axis_forward='-Z', axis_up='Y', armature_nodetype='NULL', use_armature_deform_only=False)
    bpy.ops.wm.save_as_mainfile(filepath=f'{OUT}/LB_Survivor_{key}.blend')
    log('exported', out, [o.name for o in bpy.context.scene.objects if o.type == 'MESH'])

for k in (sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else BODIES.keys()):
    build(k)

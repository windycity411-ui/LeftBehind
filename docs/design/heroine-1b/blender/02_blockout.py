"""
CH_Heroine Phase 2 Blockout (LeftBehind 1-B Anime-Watercolor Low-Poly)
Coordinate convention: metres, Z up, facing -Y, origin at floor midpoint (z = 0).
Run via:
  blender --background --python build/02_blockout.py -- --master CH_Heroine_master.blend
"""
import argparse
import math
import os
import sys

import bmesh
import bpy
from mathutils import Euler, Matrix, Vector

PHASE = "02_blockout"
OWNER_TAG = "phase:" + PHASE


# ---------------------------------------------------------------------------
# Measured constants from CH_Heroine/asset-brief.md (ref/turnaround.jpg)
# ---------------------------------------------------------------------------
TOTAL_HEIGHT = 1.56
HEAD_CENTER_Z = 1.435        # chin ~1.305, crown+hair ~1.56
HEAD_RADIUS = 0.112          # width ~0.19, depth ~0.21
NECK_BOT_Z = 1.245
NECK_TOP_Z = 1.325
SHOULDER_Z = 1.225
SHOULDER_X = 0.175           # sleeve joint center
ELBOW_X = 0.305              # A-pose ~28 deg out
ELBOW_Z = 1.045
WRIST_X = 0.435
WRIST_Z = 0.865
TORSO_BOT_Z = 0.815          # jacket hem
TORSO_TOP_Z = 1.245
CROTCH_Z = 0.770
HIP_X = 0.082
KNEE_Z = 0.425
ANKLE_Z = 0.092
SOLE_Z = 0.0                 # planted flat on ground


def argv_after_dashes():
    a = sys.argv
    return a[a.index("--") + 1:] if "--" in a else []


def col(name):
    c = bpy.data.collections.get(name)
    if c is None:
        c = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(c)
    return c


def clear_owned(tag=OWNER_TAG):
    for ob in [o for o in list(bpy.data.objects) if o.get("owner") == tag]:
        data = ob.data
        bpy.data.objects.remove(ob, do_unlink=True)
        if data is not None and data.users == 0:
            if isinstance(data, bpy.types.Mesh):
                bpy.data.meshes.remove(data)


def own(ob):
    ob["owner"] = OWNER_TAG
    return ob


def make_mat(name, rgba, roughness=0.88, metallic=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    if bpy.app.version < (5, 0, 0) and not m.use_nodes:
        m.use_nodes = True
    m.diffuse_color = rgba
    bsdf = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
    if bsdf:
        bsdf.inputs["Base Color"].default_value = rgba
        bsdf.inputs["Roughness"].default_value = roughness
        bsdf.inputs["Metallic"].default_value = metallic
    return m


def assign_mat(ob, mat):
    if ob.data.materials:
        ob.data.materials[0] = mat
    else:
        ob.data.materials.append(mat)
    return ob


def finalize_mesh(name, bm, collection="LOW", mat=None, flat=True):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        f.smooth = not flat
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    col(collection).objects.link(ob)
    own(ob)
    if mat is not None:
        assign_mat(ob, mat)
    return ob


def add_ellipsoid(name, center, radii, u=14, v=9, mat=None, flat=True):
    bm = bmesh.new()
    bmesh.ops.create_uvsphere(bm, u_segments=u, v_segments=v, radius=1.0)
    bmesh.ops.scale(bm, vec=radii, verts=bm.verts)
    bmesh.ops.translate(bm, vec=center, verts=bm.verts)
    return finalize_mesh(name, bm, mat=mat, flat=flat)


def add_tapered_tube(name, p0, p1, r0, r1, segs=10, mat=None, scale_y0=1.0, scale_y1=1.0, flat=True):
    p0, p1 = Vector(p0), Vector(p1)
    axis = p1 - p0
    length = axis.length
    bm = bmesh.new()
    ring0, ring1 = [], []
    for i in range(segs):
        ang = 2.0 * math.pi * i / segs
        ca, sa = math.cos(ang), math.sin(ang)
        ring0.append(bm.verts.new((ca * r0, sa * r0 * scale_y0, 0.0)))
        ring1.append(bm.verts.new((ca * r1, sa * r1 * scale_y1, length)))
    for i in range(segs):
        ni = (i + 1) % segs
        bm.faces.new((ring0[i], ring0[ni], ring1[ni], ring1[i]))
    bm.faces.new(list(reversed(ring0)))
    bm.faces.new(ring1)
    quat = Vector((0, 0, 1)).rotation_difference(axis.normalized())
    bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=quat.to_matrix(), verts=bm.verts)
    bmesh.ops.translate(bm, vec=p0, verts=bm.verts)
    return finalize_mesh(name, bm, mat=mat, flat=flat)


def add_lofted_rings(name, rings_pts, mat=None, cap_bottom=True, cap_top=True, flat=True):
    bm = bmesh.new()
    rings = []
    for pts in rings_pts:
        rings.append([bm.verts.new(Vector(p)) for p in pts])
    n = len(rings[0])
    for a, b in zip(rings, rings[1:]):
        for i in range(n):
            ni = (i + 1) % n
            bm.faces.new((a[i], a[ni], b[ni], b[i]))
    if cap_bottom:
        bm.faces.new(list(reversed(rings[0])))
    if cap_top:
        bm.faces.new(rings[-1])
    return finalize_mesh(name, bm, mat=mat, flat=flat)


def ellipse_ring(cx, cy, cz, rx, ry, segs=12, pinch_front=0.0):
    pts = []
    for i in range(segs):
        ang = 2.0 * math.pi * i / segs
        x = cx + math.cos(ang) * rx
        y = cy + math.sin(ang) * ry
        if pinch_front > 0.0 and y < cy:
            y -= pinch_front * (1.0 - abs(math.cos(ang)))
        pts.append((x, y, cz))
    return pts


def add_box(name, center, size, rot_deg=(0, 0, 0), mat=None, bevel_w=0.0, flat=True):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    if bevel_w > 0.0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel_w, segments=1,
                        affect='EDGES', clamp_overlap=True)
    if any(rot_deg):
        rmat = Euler([math.radians(a) for a in rot_deg]).to_matrix()
        bmesh.ops.rotate(bm, cent=(0, 0, 0), matrix=rmat, verts=bm.verts)
    bmesh.ops.translate(bm, vec=center, verts=bm.verts)
    return finalize_mesh(name, bm, mat=mat, flat=flat)


def add_star(name, center, outer_r=0.026, inner_r=0.011, depth=0.010, mat=None):
    bm = bmesh.new()
    front_v, back_v = [], []
    for i in range(10):
        ang = math.radians(90 + i * 36)
        r = outer_r if i % 2 == 0 else inner_r
        x = math.cos(ang) * r
        z = math.sin(ang) * r
        front_v.append(bm.verts.new((x, -depth * 0.5, z)))
        back_v.append(bm.verts.new((x, depth * 0.5, z)))
    for i in range(10):
        ni = (i + 1) % 10
        bm.faces.new((front_v[i], front_v[ni], back_v[ni], back_v[i]))
    bm.faces.new(front_v)
    bm.faces.new(list(reversed(back_v)))
    bmesh.ops.translate(bm, vec=center, verts=bm.verts)
    return finalize_mesh(name, bm, mat=mat, flat=True)


def build_heroine():
    # Palette matching 1-B anime-watercolor low-poly
    m_skin = make_mat("M_LB_Skin", (0.93, 0.77, 0.67, 1.0), 0.84)
    m_blush = make_mat("M_LB_Blush", (0.90, 0.56, 0.52, 1.0), 0.88)
    m_eye = make_mat("M_LB_Eye", (0.16, 0.11, 0.09, 1.0), 0.35)
    m_hair = make_mat("M_LB_Hair", (0.17, 0.13, 0.11, 1.0), 0.80)
    m_yellow = make_mat("M_LB_Yellow", (0.92, 0.73, 0.22, 1.0), 0.58)
    m_jacket = make_mat("M_LB_Jacket", (0.39, 0.43, 0.24, 1.0), 0.90)
    m_hoodie = make_mat("M_LB_Hoodie", (0.67, 0.62, 0.55, 1.0), 0.94)
    m_pants = make_mat("M_LB_Pants", (0.30, 0.26, 0.23, 1.0), 0.92)
    m_shoe = make_mat("M_LB_Shoe", (0.86, 0.82, 0.75, 1.0), 0.86)
    m_sole = make_mat("M_LB_Sole", (0.70, 0.66, 0.60, 1.0), 0.90)
    m_bag = make_mat("M_LB_Backpack", (0.43, 0.19, 0.22, 1.0), 0.90)
    m_strap = make_mat("M_LB_Strap", (0.35, 0.15, 0.18, 1.0), 0.90)

    # 1. Head & Neck
    head_rings = [
        ellipse_ring(0, -0.010, 1.305, 0.036, 0.042, 12),          # chin
        ellipse_ring(0, -0.004, 1.345, 0.072, 0.082, 12),          # jaw
        ellipse_ring(0, 0.000, 1.400, 0.089, 0.098, 12),           # cheeks
        ellipse_ring(0, 0.005, 1.462, 0.093, 0.104, 12),           # forehead
        ellipse_ring(0, 0.010, 1.525, 0.076, 0.086, 12),           # upper cranium
        ellipse_ring(0, 0.012, 1.552, 0.034, 0.038, 12),           # crown
    ]
    add_lofted_rings("CH_Heroine_Head_LOD0", head_rings, mat=m_skin)
    add_tapered_tube("CH_Heroine_Neck_LOD0", (0, 0.004, NECK_BOT_Z), (0, 0.004, NECK_TOP_Z),
                     0.047, 0.042, segs=10, mat=m_skin)

    # Ears
    for side, sx in (("L", 1), ("R", -1)):
        add_ellipsoid(f"CH_Heroine_Ear_{side}_LOD0", (sx * 0.090, 0.012, 1.408),
                      (0.015, 0.022, 0.030), u=8, v=6, mat=m_skin)

    # Eyes (facing -Y) + soft blush patches
    for side, sx in (("L", 1), ("R", -1)):
        add_ellipsoid(f"CH_Heroine_Eye_{side}_LOD0", (sx * 0.036, -0.092, 1.408),
                      (0.016, 0.009, 0.019), u=10, v=6, mat=m_eye)
        add_ellipsoid(f"CH_Heroine_Blush_{side}_LOD0", (sx * 0.052, -0.082, 1.380),
                      (0.019, 0.005, 0.010), u=8, v=5, mat=m_blush)

    # 2. Hair cap, bangs, low ponytail & yellow hair clip (character right = -X)
    hair_rings = [
        ellipse_ring(0, 0.025, 1.365, 0.092, 0.094, 12),
        ellipse_ring(0, 0.018, 1.425, 0.106, 0.110, 12),
        ellipse_ring(0, 0.012, 1.488, 0.109, 0.116, 12),
        ellipse_ring(0, 0.012, 1.540, 0.088, 0.095, 12),
        ellipse_ring(0, 0.014, 1.565, 0.038, 0.042, 12),
    ]
    add_lofted_rings("CH_Heroine_Hair_LOD0", hair_rings, mat=m_hair)
    # Side locks framing face
    for side, sx in (("L", 1), ("R", -1)):
        add_tapered_tube(f"CH_Heroine_SideLock_{side}_LOD0",
                         (sx * 0.086, -0.036, 1.462), (sx * 0.082, -0.052, 1.335),
                         0.024, 0.009, segs=6, mat=m_hair)
    # Wispy front bangs across forehead
    for idx, bx in enumerate((-0.056, -0.024, 0.006, 0.036, 0.062)):
        add_tapered_tube(f"CH_Heroine_Bang_{idx}_LOD0",
                         (bx * 0.90, -0.072, 1.500), (bx * 1.02, -0.101, 1.434 + (idx % 2) * 0.010),
                         0.023, 0.008, segs=6, mat=m_hair)
    # Low messy ponytail (+Y back) — continuous connected volume
    add_tapered_tube("CH_Heroine_PonytailBase_LOD0",
                     (0.0, 0.102, 1.392), (0.0, 0.178, 1.345),
                     0.038, 0.044, segs=8, mat=m_hair)
    add_tapered_tube("CH_Heroine_PonytailTip_LOD0",
                     (0.0, 0.170, 1.352), (0.0, 0.212, 1.248),
                     0.044, 0.012, segs=8, mat=m_hair)
    # Yellow hair clip on character's RIGHT side (-X, viewer's left in front view)
    add_box("CH_Heroine_HairClip_LOD0", (-0.095, -0.048, 1.468), (0.014, 0.010, 0.042),
            rot_deg=(18, -12, -22), mat=m_yellow, bevel_w=0.002)

    # 3. Hoodie (core inner torso + resting hood behind neck)
    hoodie_rings = [
        ellipse_ring(0, 0.000, TORSO_BOT_Z - 0.008, 0.125, 0.092, 12),
        ellipse_ring(0, -0.004, 0.960, 0.132, 0.098, 12),
        ellipse_ring(0, -0.006, 1.125, 0.145, 0.106, 12),
        ellipse_ring(0, 0.004, TORSO_TOP_Z, 0.112, 0.082, 12),
    ]
    add_lofted_rings("CH_Heroine_Hoodie_LOD0", hoodie_rings, mat=m_hoodie)
    # Hood resting around back of neck/shoulders
    hood_rings = [
        ellipse_ring(0, 0.038, 1.215, 0.132, 0.092, 12),
        ellipse_ring(0, 0.056, 1.268, 0.118, 0.086, 12),
        ellipse_ring(0, 0.052, 1.312, 0.072, 0.056, 12),
    ]
    add_lofted_rings("CH_Heroine_Hood_LOD0", hood_rings, mat=m_hoodie)

    # 4. Olive Jacket (open front left/right shells + back + collar + sleeves + cuffs)
    add_box("CH_Heroine_JacketBack_LOD0", (0.0, 0.062, 1.032), (0.312, 0.106, 0.422),
            mat=m_jacket, bevel_w=0.034)
    for side, sx in (("L", 1), ("R", -1)):
        add_box(f"CH_Heroine_JacketFront_{side}_LOD0", (sx * 0.110, -0.034, 1.028),
                (0.120, 0.132, 0.415), rot_deg=(0, 0, sx * 4), mat=m_jacket, bevel_w=0.030)
        # Jacket shoulder mass
        add_ellipsoid(f"CH_Heroine_Shoulder_{side}_LOD0", (sx * SHOULDER_X, 0.010, SHOULDER_Z - 0.020),
                      (0.068, 0.074, 0.062), u=10, v=6, mat=m_jacket)
        # Upper sleeve
        add_tapered_tube(f"CH_Heroine_UpperSleeve_{side}_LOD0",
                         (sx * SHOULDER_X, 0.010, SHOULDER_Z - 0.025),
                         (sx * ELBOW_X, 0.008, ELBOW_Z),
                         0.066, 0.056, segs=10, mat=m_jacket)
        # Forearm sleeve
        add_tapered_tube(f"CH_Heroine_LowerSleeve_{side}_LOD0",
                         (sx * ELBOW_X, 0.008, ELBOW_Z),
                         (sx * WRIST_X, -0.006, WRIST_Z + 0.024),
                         0.056, 0.044, segs=10, mat=m_jacket)
        # Ribbed cuff
        add_tapered_tube(f"CH_Heroine_Cuff_{side}_LOD0",
                         (sx * (WRIST_X - 0.012), -0.005, WRIST_Z + 0.032),
                         (sx * WRIST_X, -0.008, WRIST_Z - 0.006),
                         0.046, 0.038, segs=10, mat=m_jacket)
        # Hand blockout (palm + thumb)
        hx, hy, hz = sx * (WRIST_X + 0.026), -0.014, WRIST_Z - 0.052
        add_box(f"CH_Heroine_Hand_{side}_LOD0", (hx, hy, hz), (0.046, 0.032, 0.088),
                rot_deg=(0, sx * -26, 0), mat=m_skin, bevel_w=0.008)
        add_box(f"CH_Heroine_Thumb_{side}_LOD0", (sx * (WRIST_X + 0.006), -0.030, WRIST_Z - 0.036),
                (0.020, 0.018, 0.042), rot_deg=(-18, sx * -10, 0), mat=m_skin, bevel_w=0.005)

    # Jacket collar
    collar_rings = [
        ellipse_ring(0, 0.004, 1.220, 0.132, 0.100, 12),
        ellipse_ring(0, 0.008, 1.268, 0.126, 0.096, 12),
    ]
    add_lofted_rings("CH_Heroine_Collar_LOD0", collar_rings, mat=m_jacket)

    # 5. Loose Straight-Leg Trousers
    pelvis_rings = [
        ellipse_ring(0, 0.000, CROTCH_Z - 0.025, 0.155, 0.108, 12),
        ellipse_ring(0, 0.000, TORSO_BOT_Z + 0.020, 0.148, 0.104, 12),
    ]
    add_lofted_rings("CH_Heroine_Pelvis_LOD0", pelvis_rings, mat=m_pants)
    for side, sx in (("L", 1), ("R", -1)):
        add_tapered_tube(f"CH_Heroine_Thigh_{side}_LOD0",
                         (sx * HIP_X, 0.000, CROTCH_Z),
                         (sx * (HIP_X + 0.006), -0.006, KNEE_Z),
                         0.088, 0.080, segs=10, mat=m_pants, scale_y0=1.08, scale_y1=1.04)
        add_tapered_tube(f"CH_Heroine_Shin_{side}_LOD0",
                         (sx * (HIP_X + 0.006), -0.006, KNEE_Z),
                         (sx * (HIP_X + 0.008), -0.004, ANKLE_Z),
                         0.080, 0.072, segs=10, mat=m_pants, scale_y0=1.04, scale_y1=1.02)

    # 6. Cream Low-Top Sneakers (flat on z = 0)
    for side, sx in (("L", 1), ("R", -1)):
        fx = sx * (HIP_X + 0.008)
        # Sole
        add_box(f"CH_Heroine_Sole_{side}_LOD0", (fx, -0.042, 0.016),
                (0.096, 0.228, 0.032), mat=m_sole, bevel_w=0.006)
        # Upper shoe body
        add_box(f"CH_Heroine_Sneaker_{side}_LOD0", (fx, -0.036, 0.060),
                (0.088, 0.210, 0.066), mat=m_shoe, bevel_w=0.014)

    # 7. Burgundy Backpack + Front Pocket + Straps + Yellow Star Charm (separate detachable group)
    add_box("CH_Heroine_Backpack_LOD0", (0.0, 0.175, 1.035), (0.268, 0.142, 0.365),
            mat=m_bag, bevel_w=0.032)
    add_box("CH_Heroine_BackpackPocket_LOD0", (0.0, 0.248, 0.945), (0.205, 0.048, 0.145),
            mat=m_bag, bevel_w=0.016)
    # Shoulder straps wrapping over jacket shoulders
    for side, sx in (("L", 1), ("R", -1)):
        add_box(f"CH_Heroine_StrapFront_{side}_LOD0", (sx * 0.105, -0.042, 1.125),
                (0.042, 0.022, 0.240), rot_deg=(12, 0, sx * 4), mat=m_strap, bevel_w=0.005)
        add_box(f"CH_Heroine_StrapTop_{side}_LOD0", (sx * 0.105, 0.042, 1.242),
                (0.042, 0.165, 0.024), mat=m_strap, bevel_w=0.005)
    # Yellow star charm hanging bottom-right from back (+X from behind = +X world right = viewer's right in back view)
    add_star("CH_Heroine_StarCharm_LOD0", (0.095, 0.278, 0.915), outer_r=0.026, inner_r=0.011,
             depth=0.010, mat=m_yellow)

    # 8. Simple humanoid bone-origin placeholders in SOCKETS (for quick reference)
    for sname, loc in (
        ("SOCKET_backpack", (0.0, 0.110, 1.06)),
        ("SOCKET_hand_L", (WRIST_X + 0.026, -0.014, WRIST_Z - 0.052)),
        ("SOCKET_hand_R", (-(WRIST_X + 0.026), -0.014, WRIST_Z - 0.052)),
    ):
        em = bpy.data.objects.new(sname, None)
        em.empty_display_type = "ARROWS"
        em.empty_display_size = 0.06
        em.location = loc
        col("SOCKETS").objects.link(em)
        own(em)


def report_stats():
    total_verts = 0
    total_tris = 0
    objs = list(col("LOW").objects)
    for ob in objs:
        if ob.type == "MESH":
            total_verts += len(ob.data.vertices)
            total_tris += sum(max(0, len(p.vertices) - 2) for p in ob.data.polygons)
    print(f"[{PHASE}] Objects: {len(objs)}, Verts: {total_verts}, Tris: {total_tris}")


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("--master", required=True)
    args = p.parse_args(argv_after_dashes())
    master_path = os.path.abspath(args.master)
    if os.path.exists(master_path):
        bpy.ops.wm.open_mainfile(filepath=master_path)
    # Remove default Blender startup objects if still present
    for default_name in ("Cube", "Light", "Camera"):
        ob = bpy.data.objects.get(default_name)
        if ob is not None and ob.get("owner") is None:
            bpy.data.objects.remove(ob, do_unlink=True)
    clear_owned()
    build_heroine()
    report_stats()
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=master_path)
    print(f"[{PHASE}] Saved {master_path}")

"""Blender Python generator for LeftBehind 202동 Pilot (5F Greybox + UCX Collision + Rooftop Props).

Usage:
  blender --background --python blender_build_pilot_202.py -- --out "./export_pilot_202"

Conventions (UE 5.9 compatible):
  - Common origin (0, 0, 0) = 1F main entrance threshold floor center
  - +X = inward (into building), +Y = right, +Z = up
  - Scene unit = meters (1.0 m = 100 cm = 100 uu in UE 5.9)
  - Exports separate FBX per module with UCX_<MeshName>_* simple box collision hulls.
"""
import os
import sys
import bpy
from mathutils import Vector

PALETTE = {
    "M_LB_CreamWall":    (0.894, 0.855, 0.769, 1.0),
    "M_LB_AgedConcrete": (0.604, 0.620, 0.612, 1.0),
    "M_LB_ShadowSlate":  (0.376, 0.475, 0.537, 1.0),
    "M_LB_RustSlate":    (0.361, 0.325, 0.306, 1.0),
    "M_LB_LeafOlive":    (0.467, 0.596, 0.369, 1.0),
    "M_LB_DeepFoliage":  (0.290, 0.400, 0.267, 1.0),
    "M_LB_Terracotta":   (0.722, 0.420, 0.263, 1.0),
    "M_LB_TarpOrange":   (0.851, 0.478, 0.243, 1.0),
    "M_LB_JacketOchre":  (0.894, 0.675, 0.275, 1.0),
    "M_LB_WaterBlue":    (0.357, 0.510, 0.620, 1.0),
    "M_LB_CoralRed":     (0.788, 0.310, 0.267, 1.0),
    "M_LB_SignOffWhite": (0.949, 0.937, 0.914, 1.0),
}


def get_out_dir():
    argv = sys.argv
    if "--" in argv:
        args = argv[argv.index("--") + 1:]
        if "--out" in args:
            idx = args.index("--out")
            if idx + 1 < len(args):
                return os.path.abspath(args[idx + 1])
    return os.path.abspath("./export_pilot_202")


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1.0


def ensure_materials():
    mats = {}
    for name, rgba in PALETTE.items():
        mat = bpy.data.materials.new(name=name)
        mat.use_nodes = True
        bsdf = mat.node_tree.nodes.get("Principled BSDF")
        if bsdf:
            bsdf.inputs["Base Color"].default_value = rgba
            bsdf.inputs["Roughness"].default_value = 0.85
            bsdf.inputs["Metallic"].default_value = 0.0
        mats[name] = mat
    return mats


def make_box_cm(name, x0, y0, z0, x1, y1, z1, mat=None):
    # Convert cm -> m
    mn = Vector((min(x0, x1) / 100.0, min(y0, y1) / 100.0, min(z0, z1) / 100.0))
    mx = Vector((max(x0, x1) / 100.0, max(y0, y1) / 100.0, max(z0, z1) / 100.0))
    size = mx - mn
    center = (mn + mx) * 0.5
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if mat is not None:
        obj.data.materials.append(mat)
    return obj


def wall_y_boxes(x0, x1, y_start, y_end, z_start, z_end, openings, mat_key):
    boxes = []
    if not openings:
        return [(x0, y_start, z_start, x1, y_end, z_end, mat_key)]
    cur_y = y_start
    for op in sorted(openings, key=lambda o: o[0]):
        oy0, oy1, oz0, oz1 = op
        if oy0 > cur_y:
            boxes.append((x0, cur_y, z_start, x1, oy0, z_end, mat_key))
        if oz0 > z_start:
            boxes.append((x0, oy0, z_start, x1, oy1, oz0, mat_key))
        if oz1 < z_end:
            boxes.append((x0, oy0, oz1, x1, oy1, z_end, mat_key))
        cur_y = oy1
    if cur_y < y_end:
        boxes.append((x0, cur_y, z_start, x1, y_end, z_end, mat_key))
    return boxes


def wall_x_boxes(y0, y1, x_start, x_end, z_start, z_end, openings, mat_key):
    boxes = []
    if not openings:
        return [(x_start, y0, z_start, x_end, y1, z_end, mat_key)]
    cur_x = x_start
    for op in sorted(openings, key=lambda o: o[0]):
        ox0, ox1, oz0, oz1 = op
        if ox0 > cur_x:
            boxes.append((cur_x, y0, z_start, ox0, y1, z_end, mat_key))
        if oz0 > z_start:
            boxes.append((ox0, y0, z_start, ox1, y1, oz0, mat_key))
        if oz1 < z_end:
            boxes.append((ox0, y0, oz1, ox1, y1, z_end, mat_key))
        cur_x = ox1
    if cur_x < x_end:
        boxes.append((cur_x, y0, z_start, x_end, y1, z_end, mat_key))
    return boxes


def build_and_export_module(mesh_name, box_specs, mats, out_dir, with_ucx=True):
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)

    visual_objs = []
    ucx_objs = []
    for idx, (x0, y0, z0, x1, y1, z1, mkey) in enumerate(box_specs):
        v = make_box_cm(f"{mesh_name}_part_{idx:02d}", x0, y0, z0, x1, y1, z1, mats[mkey])
        visual_objs.append(v)
        if with_ucx:
            c = make_box_cm(f"UCX_{mesh_name}_{idx:02d}", x0, y0, z0, x1, y1, z1, None)
            ucx_objs.append(c)

    bpy.ops.object.select_all(action="DESELECT")
    for o in visual_objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = visual_objs[0]
    if len(visual_objs) > 1:
        bpy.ops.object.join()
    main_obj = bpy.context.active_object
    main_obj.name = mesh_name
    bpy.context.scene.cursor.location = (0.0, 0.0, 0.0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")

    bpy.ops.object.select_all(action="DESELECT")
    main_obj.select_set(True)
    for c in ucx_objs:
        c.select_set(True)

    fbx_path = os.path.join(out_dir, f"{mesh_name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=fbx_path,
        use_selection=True,
        apply_unit_scale=True,
        axis_forward="X",
        axis_up="Z",
        mesh_smooth_type="FACE",
        add_leaf_bones=False,
    )


def main():
    out_dir = get_out_dir()
    os.makedirs(out_dir, exist_ok=True)
    reset_scene()
    mats = ensure_materials()

    modules = {
        "SM_Ref_Cube_100cm": [(-50, -50, 0, 50, 50, 100, "M_LB_JacketOchre")],
        "SM_202_1F_Body": (
            [(0, -800, -20, 560, 800, 0, "M_LB_AgedConcrete")]
            + wall_y_boxes(0, 20, -800, 800, 0, 280, [(-560, -380, 90, 220), (-75, 75, 0, 230), (380, 560, 90, 220)], "M_LB_CreamWall")
            + wall_y_boxes(540, 560, -800, 800, 0, 280, [(-580, -360, 90, 220), (360, 580, 90, 220)], "M_LB_CreamWall")
            + [(20, -800, 0, 540, -780, 280, "M_LB_CreamWall"), (20, 780, 0, 540, 800, 280, "M_LB_CreamWall")]
            + wall_x_boxes(-180, -160, 20, 540, 0, 280, [(35, 155, 0, 220)], "M_LB_AgedConcrete")
            + wall_x_boxes(160, 180, 20, 540, 0, 280, [(35, 155, 0, 220)], "M_LB_AgedConcrete")
            + [(390, 300, 0, 480, 540, 88, "M_LB_ShadowSlate")]
        ),
        "SM_202_1F_Canopy": [
            (-150, -220, 250, 0, 220, 270, "M_LB_ShadowSlate"),
            (-154, -224, 252, -150, 224, 268, "M_LB_JacketOchre"),
        ],
        "SM_202_FloorSlab": [
            (0, -800, -20, 560, -160, 0, "M_LB_AgedConcrete"),
            (0, 160, -20, 560, 800, 0, "M_LB_AgedConcrete"),
            (0, -160, -20, 180, 160, 0, "M_LB_AgedConcrete"),
            (540, -160, -20, 560, 160, 0, "M_LB_AgedConcrete"),
        ],
        "SM_202_Roof_Slab": [
            (0, -800, -20, 560, -160, 0, "M_LB_AgedConcrete"),
            (0, 160, -20, 560, 800, 0, "M_LB_AgedConcrete"),
            (0, -160, -20, 180, 160, 0, "M_LB_AgedConcrete"),
            (540, -160, -20, 560, 160, 0, "M_LB_AgedConcrete"),
        ],
        "SM_202_Roof_Parapet": [
            (0, -800, 0, 20, -180, 110, "M_LB_CreamWall"),
            (0, 180, 0, 20, 800, 110, "M_LB_CreamWall"),
            (540, -800, 0, 560, -180, 110, "M_LB_CreamWall"),
            (540, 180, 0, 560, 800, 110, "M_LB_CreamWall"),
            (20, -800, 0, 540, -780, 110, "M_LB_CreamWall"),
            (20, 780, 0, 540, 800, 110, "M_LB_CreamWall"),
        ],
        "SM_202_Roof_Penthouse": (
            [(0, -180, 0, 20, 180, 270, "M_LB_CreamWall"), (540, -180, 0, 560, 180, 270, "M_LB_CreamWall")]
            + wall_x_boxes(-180, -160, 20, 540, 0, 270, [(35, 155, 0, 220)], "M_LB_CreamWall")
            + wall_x_boxes(160, 180, 20, 540, 0, 270, [(35, 155, 0, 220)], "M_LB_CreamWall")
            + [(-8, -188, 270, 568, 188, 288, "M_LB_AgedConcrete"), (280, -75, 288, 430, 75, 410, "M_LB_WaterBlue")]
        ),
        "SM_Prop_TerracottaPot": [
            (-17, -17, 0, 17, 17, 24, "M_LB_Terracotta"),
            (-21, -21, 24, 21, 21, 32, "M_LB_Terracotta"),
            (-17, -17, 29, 17, 17, 33, "M_LB_RustSlate"),
            (-3, -3, 33, 3, 3, 72, "M_LB_DeepFoliage"),
            (-18, -14, 42, 18, 14, 58, "M_LB_LeafOlive"),
            (10, 6, 45, 18, 14, 53, "M_LB_CoralRed"),
            (-16, -8, 52, -8, 0, 60, "M_LB_CoralRed"),
        ],
        "SM_Prop_WateringCan": [
            (-13, -11, 0, 13, 11, 28, "M_LB_WaterBlue"),
            (13, -3, 8, 30, 3, 24, "M_LB_WaterBlue"),
            (28, -6, 20, 35, 6, 30, "M_LB_ShadowSlate"),
            (-20, -3, 10, -13, 3, 34, "M_LB_WaterBlue"),
            (-16, -3, 32, 8, 3, 37, "M_LB_WaterBlue"),
        ],
        "SM_Prop_HarvestCrate": [
            (-32, -22, 0, 32, 22, 4, "M_LB_Terracotta"),
            (-32, -22, 4, -28, 22, 32, "M_LB_Terracotta"),
            (28, -22, 4, 32, 22, 32, "M_LB_Terracotta"),
            (-28, -22, 4, 28, -18, 32, "M_LB_Terracotta"),
            (-28, 18, 4, 28, 22, 32, "M_LB_Terracotta"),
            (-24, -14, 4, 24, 14, 22, "M_LB_LeafOlive"),
            (8, -6, 18, 18, 4, 26, "M_LB_CoralRed"),
        ],
    }

    # Add TypFloor & Stair_Flight
    typ_boxes = (
        wall_y_boxes(0, 20, -800, 800, 0, 280, [(-560, -380, 90, 220), (-70, 70, 100, 220), (380, 560, 90, 220)], "M_LB_CreamWall")
        + wall_y_boxes(540, 560, -800, 800, 0, 280, [(-580, -340, 0, 215), (340, 580, 0, 215)], "M_LB_CreamWall")
        + [(20, -800, 0, 540, -780, 280, "M_LB_CreamWall"), (20, 780, 0, 540, 800, 280, "M_LB_CreamWall")]
        + wall_x_boxes(-180, -160, 20, 540, 0, 280, [(35, 155, 0, 220)], "M_LB_AgedConcrete")
        + wall_x_boxes(160, 180, 20, 540, 0, 280, [(35, 155, 0, 220)], "M_LB_AgedConcrete")
        + [
            (560, -780, -20, 640, -180, 0, "M_LB_AgedConcrete"),
            (628, -780, 0, 640, -180, 105, "M_LB_CreamWall"),
            (560, 180, -20, 640, 780, 0, "M_LB_AgedConcrete"),
            (628, 180, 0, 640, 780, 105, "M_LB_CreamWall"),
        ]
    )
    modules["SM_202_TypFloor_Body"] = typ_boxes

    stair_boxes = []
    for i in range(8):
        x0 = 180 + i * 28
        zt = (i + 1) * 18.75
        stair_boxes.append((x0, -160, max(0, zt - 24), x0 + 28, -15, zt, "M_LB_AgedConcrete"))
    stair_boxes.append((404, -160, 132, 540, 160, 150, "M_LB_AgedConcrete"))
    for i in range(8):
        x1 = 404 - i * 28
        zt = 150 + (i + 1) * 18.75
        stair_boxes.append((x1 - 28, 15, zt - 24, x1, 160, zt, "M_LB_AgedConcrete"))
    stair_boxes.append((180, -12, 20, 404, 12, 240, "M_LB_ShadowSlate"))
    modules["SM_202_Stair_Flight"] = stair_boxes

    for name, specs in modules.items():
        build_and_export_module(name, specs, mats, out_dir, with_ucx=True)
    print(f"[LB Art Pilot 202] Exported {len(modules)} FBX modules to {out_dir}")


if __name__ == "__main__":
    main()

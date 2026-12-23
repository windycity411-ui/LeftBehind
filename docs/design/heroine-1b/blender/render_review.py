"""
Render clean 4-view review images (front, right side, back, 3/4) + export GLB preview.
Uses Blender Workbench engine (fast, zero GPU requirement, crisp flat low-poly look).
"""
import argparse
import math
import os
import sys

import bpy
from mathutils import Vector


def argv_after_dashes():
    a = sys.argv
    return a[a.index("--") + 1:] if "--" in a else []


def setup_workbench(scene, width=768, height=1024):
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x = width
    scene.render.resolution_y = height
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "MATERIAL"
    scene.display.shading.show_object_outline = True
    scene.display.shading.object_outline_color = (0.20, 0.17, 0.15)
    scene.display.shading.show_cavity = True
    scene.display.shading.cavity_type = "BOTH"
    scene.display.shading.cavity_ridge_factor = 0.6
    scene.display.shading.cavity_valley_factor = 0.8
    if scene.world is None:
        scene.world = bpy.data.worlds.new("ReviewWorld")
    scene.world.color = (0.91, 0.91, 0.89)
    scene.render.film_transparent = False


def make_camera(name, loc, target, ortho=True, ortho_scale=1.90, lens=50.0):
    cam_data = bpy.data.cameras.new(name)
    cam_data.type = "ORTHO" if ortho else "PERSP"
    cam_data.ortho_scale = ortho_scale
    cam_data.lens = lens
    cam_ob = bpy.data.objects.new(name, cam_data)
    bpy.context.scene.collection.objects.link(cam_ob)
    cam_ob.location = Vector(loc)
    direction = Vector(target) - cam_ob.location
    cam_ob.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    return cam_ob


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--master", required=True)
    p.add_argument("--out", required=True)
    p.add_argument("--glb", default="")
    args = p.parse_args(argv_after_dashes())

    os.makedirs(args.out, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=os.path.abspath(args.master))
    scene = bpy.context.scene
    setup_workbench(scene)

    target = (0.0, 0.04, 0.78)
    views = [
        ("front", (0.0, -3.5, 0.78), True, 1.85, 50.0),
        ("side", (-3.5, 0.04, 0.78), True, 1.85, 50.0),
        ("back", (0.0, 3.5, 0.78), True, 1.85, 50.0),
        ("threequarter", (-2.2, -2.6, 1.25), False, 1.85, 45.0),
    ]

    for name, loc, ortho, scale, lens in views:
        cam = make_camera(f"_CAM_{name}", loc, target, ortho=ortho, ortho_scale=scale, lens=lens)
        scene.camera = cam
        out_path = os.path.join(args.out, f"blockout_{name}.png")
        scene.render.filepath = out_path
        bpy.ops.render.render(write_still=True)
        print(f"[render_review] Rendered {out_path}")

    if args.glb:
        os.makedirs(os.path.dirname(os.path.abspath(args.glb)), exist_ok=True)
        bpy.ops.object.select_all(action="DESELECT")
        low_col = bpy.data.collections.get("LOW")
        if low_col:
            for ob in low_col.objects:
                if ob.type == "MESH":
                    ob.select_set(True)
        bpy.ops.export_scene.gltf(
            filepath=os.path.abspath(args.glb),
            export_format="GLB",
            use_selection=True,
            export_apply=True,
            export_yup=True,
        )
        print(f"[render_review] Exported {args.glb}")


if __name__ == "__main__":
    main()

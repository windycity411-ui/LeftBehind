"""Build a non-destructive, flat OSM blockout in a dedicated Unreal level.
Run via Unreal Python console. Requires fetch_osm.py output beside this file.
"""
import json
import math
from pathlib import Path
import sys
import unreal

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
from osm_coordinates import to_unreal_xy

LEVEL = "/Game/Maps/LB_Bongdam_Blockout"
TAG = "LB_OSM_GENERATED"

def number(value, default):
    try:
        n = float(str(value).strip().removesuffix(" m"))
        return n if math.isfinite(n) and n > 0 else default
    except (ValueError, TypeError):
        return default

def build(source):
    data = json.loads(Path(source).read_text(encoding="utf-8-sig"))
    origin = data["origin"]
    size = float(data["size_m"])
    if not 0 < size <= 4000:
        raise ValueError("Invalid map size")
    def xy(p):
        return to_unreal_xy(p["lat"], p["lon"], origin["lat"], origin["lon"])
    plans = []
    skipped = 0
    for e in data["osm"]["elements"]:
        tags = e.get("tags", {})
        if e["type"] != "way":
            skipped += 1
            continue
        points = [xy(p) for p in e.get("geometry", [])]
        if len(points) < 2:
            continue
        if "building" in tags and tags["building"] != "no":
            if len(points) < 4 or points[0] != points[-1]:
                skipped += 1
                continue
            xs, ys = zip(*points)
            w, d = max(xs)-min(xs), max(ys)-min(ys)
            h = min(200, number(tags.get("height"), number(tags.get("building:levels"), 3)*3))*100
            if min(w,d) > 10:
                plans.append(("Building_"+str(e["id"]), (min(xs)+max(xs))/2,
                              (min(ys)+max(ys))/2, h/2, w,d,h,0))
        elif "highway" in tags and tags["highway"] not in ("proposed","construction","steps"):
            kind = tags["highway"]
            width = min(30,number(tags.get("width"), 2 if kind in ("footway","path","cycleway") else 6))*100
            for i, ((x1,y1),(x2,y2)) in enumerate(zip(points,points[1:])):
                dx,dy=x2-x1,y2-y1
                length=math.hypot(dx,dy)
                if length > 1:
                    plans.append((f"Road_{e['id']}_{i}",(x1+x2)/2,(y1+y2)/2,2,
                                  length+width/2,width,4,math.degrees(math.atan2(dy,dx))))
    if not plans:
        raise ValueError("No usable OSM geometry")
    if len(plans)>20000:
        raise ValueError("Actor limit exceeded")
    cube=unreal.load_asset("/Engine/BasicShapes/Cube.Cube")
    if not cube:
        raise RuntimeError("Engine cube missing")
    level=unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
    if unreal.EditorAssetLibrary.does_asset_exist(LEVEL):
        raise RuntimeError("Target level already exists; no overwrite performed")
    if not level.new_level(LEVEL):
        raise RuntimeError("Could not create dedicated level")
    sub=unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    def block(label,x,y,z,w,d,h,yaw):
        a=sub.spawn_actor_from_object(cube,unreal.Vector(x,y,z),unreal.Rotator(0,0,yaw))
        if not a:
            raise RuntimeError("Spawn failed: "+label)
        a.set_actor_label("OSM_"+label)
        a.set_editor_property("tags",[unreal.Name(TAG)])
        a.set_actor_scale3d(unreal.Vector(w/100,d/100,h/100))
        return a
    block("Ground",0,0,-50,size*100,size*100,100,0)
    for plan in plans:
        block(*plan)
    unreal.log(f"[LB OSM] {len(plans)} blocks; {skipped} unsupported elements. Flat terrain, bounding-box buildings. Review before saving. © OpenStreetMap contributors")

if __name__ == "__main__":
    build(ROOT / "bongdam_osm.json")

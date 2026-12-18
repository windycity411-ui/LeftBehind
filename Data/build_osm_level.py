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

def build(source, regenerate=False, landmark_way_id=None):
    data = json.loads(Path(source).read_text(encoding="utf-8-sig"))
    origin = data["origin"]
    size = float(data["size_m"])
    if not 0 < size <= 4000:
        raise ValueError("Invalid map size")
    def xy(p):
        return to_unreal_xy(p["lat"], p["lon"], origin["lat"], origin["lon"])
    # Identify the landmark by explicit name/address, never by nearest building alone.
    def landmark(tags):
        names = [str(tags.get(k,"")).replace(" ","").lower() for k in ("name","name:ko","name:en")]
        return any(n in ("어반센터프라자","어반센터플라자","urbancenterplaza") for n in names) or (
            tags.get("addr:housenumber") == "55" and "상리2길" in tags.get("addr:street","").replace(" ",""))
    candidates=[e["id"] for e in data["osm"]["elements"] if e["type"]=="way" and e.get("tags",{}).get("building") not in (None,"no") and landmark(e.get("tags",{}))]
    if landmark_way_id is None and any(e["type"]=="way" and e["id"]==1230235028 for e in data["osm"]["elements"]):
        landmark_way_id=1230235028
    if landmark_way_id is not None:
        candidates=[e["id"] for e in data["osm"]["elements"] if e["type"]=="way" and e["id"]==landmark_way_id and e.get("tags",{}).get("building") not in (None,"no")]
    if len(candidates)!=1:
        raise ValueError("Urban Center Plaza footprint not uniquely identified; verify OSM tags before building")
    landmark_id=candidates[0]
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
            if e["id"] == landmark_id:
                h=8*350  # provisional 3.5 m per floor, 28 m total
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
    if not any(p[0]=="Building_"+str(landmark_id) for p in plans):
        raise ValueError("Landmark footprint is unusable")
    ids = [p[0] for p in plans if p[0].startswith("Building_")]
    if len(set(ids)) != len(ids):
        raise ValueError("Duplicate building WayId before level generation")
    if not plans:
        raise ValueError("No usable OSM geometry")
    if len(plans)>20000:
        raise ValueError("Actor limit exceeded")
    cube=unreal.load_asset("/Engine/BasicShapes/Cube.Cube")
    if not cube:
        raise RuntimeError("Engine cube missing")
    level=unreal.get_editor_subsystem(unreal.LevelEditorSubsystem)
    sub=unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    if unreal.EditorAssetLibrary.does_asset_exist(LEVEL):
        if not regenerate:
            raise RuntimeError("Target exists; explicit regenerate=True required")
        world=unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world()
        if world.get_path_name().split('.')[0] != LEVEL:
            raise RuntimeError("Open the dedicated target level manually first")
    elif not level.new_level(LEVEL):
        raise RuntimeError("Could not create dedicated level")
    old=[a for a in sub.get_all_level_actors() if a.get_actor_label().startswith('OSM_') and unreal.Name(TAG) in a.get_editor_property('tags')]
    created=[]
    def mark(a,label):
        if not a:
            raise RuntimeError('Spawn failed: '+label)
        created.append(a)
        a.set_actor_label('OSM_'+label)
        actor_tags = [unreal.Name(TAG)]
        if label.startswith("Building_"):
            actor_tags.append(unreal.Name("LB_WAY_" + label[9:]))
        a.set_editor_property('tags', actor_tags)
        return a
    def block(label,x,y,z,w,d,h,yaw):
        a=sub.spawn_actor_from_object(cube,unreal.Vector(x,y,z),unreal.Rotator(0,0,yaw))
        mark(a,label)
        a.set_actor_scale3d(unreal.Vector(w/100,d/100,h/100))
        return a
    # Choose a provisional road-side start near the origin, outside building boxes.
    buildings=[p for p in plans if p[0].startswith("Building_")]
    roads=sorted((p for p in plans if p[0].startswith("Road_")),key=lambda p: math.hypot(p[1],p[2]))
    start=None
    for p in roads:
        _,x,y,_,_,w,_,yaw=p
        for side in (-1,1):
            offset=side*(w/2+150)
            sx=x-math.sin(math.radians(yaw))*offset
            sy=y+math.cos(math.radians(yaw))*offset
            if max(abs(sx),abs(sy))<size*50-200 and not any(abs(sx-b[1])<b[4]/2+100 and abs(sy-b[2])<b[5]/2+100 for b in buildings):
                start=(sx,sy,yaw)
                break
        if start:
            break
    if start is None:
        raise RuntimeError("No safe provisional player start")
    zone_class=unreal.load_class(None,"/Script/LeftBehind.ZoneVolume")
    if not zone_class:
        raise RuntimeError("ZoneVolume class unavailable; compile project first")
    try:
        block("Ground",0,0,-50,size*100,size*100,100,0)
        for plan in plans:
            block(*plan)
        # Tagged lighting participates in the same rollback/rebuild lifecycle.
        sun=mark(sub.spawn_actor_from_class(unreal.DirectionalLight,unreal.Vector(0,0,1000),unreal.Rotator(roll=0,pitch=-45,yaw=-35)),"Sun")
        sun_comp=sun.get_component_by_class(unreal.DirectionalLightComponent)
        sun_comp.set_editor_property("intensity", 10.0)
        sun_comp.set_editor_property("atmosphere_sun_light",True)
        sun_comp.set_editor_property("mobility",unreal.ComponentMobility.MOVABLE)
        mark(sub.spawn_actor_from_class(unreal.SkyAtmosphere,unreal.Vector(0,0,0),unreal.Rotator()),"Atmosphere")
        sky=mark(sub.spawn_actor_from_class(unreal.SkyLight,unreal.Vector(0,0,500),unreal.Rotator()),"SkyLight")
        sky_comp=sky.get_component_by_class(unreal.SkyLightComponent)
        sky_comp.set_editor_property("mobility",unreal.ComponentMobility.MOVABLE)
        sky_comp.set_editor_property("real_time_capture",True)
        sky_comp.set_editor_property("intensity",1.0)
        sx,sy,yaw=start
        mark(sub.spawn_actor_from_class(unreal.PlayerStart,unreal.Vector(sx,sy,120),unreal.Rotator(0,0,yaw)),"PlayerStart")
        nav=mark(sub.spawn_actor_from_class(unreal.NavMeshBoundsVolume,unreal.Vector(0,0,500),unreal.Rotator()),"Navigation")
        # Brush dimensions depend on editor defaults; verify bounds before building navigation.
        _,extent=nav.get_actor_bounds(False)
        if min(extent.x,extent.y,extent.z)<=0:
            raise RuntimeError("NavMesh volume brush has no usable bounds")
        nav.set_actor_scale3d(unreal.Vector(size*50/extent.x,size*50/extent.y,1000/extent.z))
        for b in buildings:
            _,x,y,_,w,d,_,_=b
            zone=mark(sub.spawn_actor_from_class(zone_class,unreal.Vector(x,y,150),unreal.Rotator()),"Zone_"+b[0])
            zone.set_editor_property("zone_id",unreal.Name("OSM_"+b[0]))
            zone.set_editor_property("zone_name","건물 "+b[0])
            zone.set_editor_property("description","건물 외부 탐색 구역 (임시)")
            zone.set_editor_property("indoor",False)
            box=zone.get_component_by_class(unreal.BoxComponent)
            if not box:
                raise RuntimeError("ZoneVolume box missing")
            box.set_box_extent(unreal.Vector(w/2+200,d/2+200,200),True)
    except Exception:
        for actor in reversed(created):
            sub.destroy_actor(actor)
        raise
    for actor in old:
        if not sub.destroy_actor(actor):
            raise RuntimeError("Old generated actor removal failed; inspect level before saving")
    unreal.log(f"[LB OSM] {len(plans)} blocks; {skipped} unsupported elements. Flat terrain, bounding-box buildings. Review before saving. © OpenStreetMap contributors")

if __name__ == "__main__":
    build(ROOT / "bongdam_osm.json")

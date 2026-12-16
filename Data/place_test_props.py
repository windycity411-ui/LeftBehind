"""Place a repeatable test kit in the currently open UE editor level.
Run after C++ build and DataTable import. Review and save manually.
Existing tagged test actors are reused, not deleted (stable actor names).
"""
import math
import unreal

TAG = "LB_TEST_PROPS"
PREFIX = "TEST_"
SPECS = [
    ("Workbench", "LBWorkbenchActor", {}, 500, -350),
    ("BuildStation", "LBBuildStation", {}, 500, 0),
    ("CropPlot", "LBCropPlot", {}, 500, 350),
    ("WeldingTextbook", "RelicActor", {"relic_id": "WeldingTextbook"}, 200, -350),
    ("FarmDiary", "RelicActor", {"relic_id": "FarmDiary"}, 200, 350),
    ("ScrapWood", "ItemPickupActor", {"item_id": "ScrapWood", "count": 8}, 800, -350),
    ("VegetableSeeds", "ItemPickupActor", {"item_id": "VegetableSeeds", "count": 3}, 800, 350),
]

def place_test_props():
    sub = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    world = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world()
    actors = sub.get_all_level_actors()
    starts = [a for a in actors if isinstance(a, unreal.PlayerStart)]
    if not starts:
        raise RuntimeError("No PlayerStart in open level")
    start = next((a for a in starts if a.get_actor_label() == "OSM_PlayerStart"), starts[0])
    base = start.get_actor_location()
    fwd = start.get_actor_forward_vector()
    right = start.get_actor_right_vector()
    classes = {}
    for _, cls, _, _, _ in SPECS:
        classes[cls] = unreal.load_class(None, "/Script/LeftBehind." + cls)
        if not classes[cls]:
            raise RuntimeError("Build C++ first: " + cls)
    existing = {}
    obstacles = []
    rejected = {"ground": 0, "obstacle": 0, "spacing": 0}
    for a in actors:
        label = a.get_actor_label()
        if label.startswith(PREFIX) and unreal.Name(TAG) in a.get_editor_property("tags"):
            if label in existing:
                raise RuntimeError("Duplicate tagged test actor: " + label)
            existing[label] = a
        elif label.startswith(("OSM_Building_", "OSM_Road_")) or isinstance(a, unreal.StaticMeshActor):
            if label == "OSM_Ground":
                continue
            origin, extent = a.get_actor_bounds(True)
            obstacles.append((origin, extent, label))
        elif isinstance(a, unreal.InteractableActor):
            origin, extent = a.get_actor_bounds(True)
            obstacles.append((origin, extent, label))
    ignored = list(existing.values())
    reserved = []
    def safe(loc, z, radius):
        for o, e, label in obstacles:
            if abs(loc.x-o.x) >= e.x+radius or abs(loc.y-o.y) >= e.y+radius:
                continue
            # Supporting floor below the prop is not a wall. OSM roads remain excluded.
            if not label.startswith(("OSM_Building_", "OSM_Road_")) and o.z+e.z <= z+2:
                continue
            if label.startswith(("OSM_Building_", "OSM_Road_")) or (o.z-e.z < z+300 and o.z+e.z > z+2):
                rejected["obstacle"] += 1
                return False
        if not all(math.hypot(loc.x-p.x, loc.y-p.y) >= radius+r for p,r in reserved):
            rejected["spacing"] += 1
            return False
        return True
    def floor(loc):
        hit = unreal.SystemLibrary.line_trace_single(
            world, unreal.Vector(loc.x,loc.y,base.z+100),
            unreal.Vector(loc.x,loc.y,base.z-1000),
            unreal.TraceTypeQuery.ECC_VISIBILITY, False, ignored,
            unreal.DrawDebugTrace.NONE, True)
        if not hit:
            return None
        t = hit.to_tuple()
        if not t[0]:
            return None
        # HitResult fields are not editor properties in UE Python; use to_tuple()
        # (blocking_hit, initial_overlap, time, distance, location, impact_point, normal, impact_normal, ...)
        point = t[5]
        normal = t[7]
        if normal.z < 0.85 or abs(point.z-base.z) > 350:
            return None
        return point.z
    plan = []
    for name, cls, props, f, r in SPECS:
        label = PREFIX+name
        old = existing.get(label)
        if old:
            if old.get_class() != classes[cls]:
                raise RuntimeError("Wrong class for "+label)
            o,e = old.get_actor_bounds(False)
            reserved.append((o,max(100,e.x,e.y)))
    for name, cls, props, f, r in SPECS:
        label = PREFIX+name
        if label in existing:
            unreal.log("[LB TEST] reuse "+label)
            continue
        if any(a.get_actor_label()==label for a in actors):
            raise RuntimeError("Untagged label collision: "+label)
        candidates = [(f,r)]
        # Search a full grid, nearest preferred position first (up to 60 m).
        offsets = [(df,dr) for df in range(-6000,6001,300) for dr in range(-6000,6001,300)]
        offsets.sort(key=lambda p: p[0]*p[0]+p[1]*p[1])
        candidates.extend((f+df,r+dr) for df,dr in offsets if df or dr)
        for cf,cr in candidates:
            loc=base+fwd*cf+right*cr
            if math.hypot(loc.x-base.x,loc.y-base.y)<200:
                continue
            z=floor(loc)
            if z is None:
                rejected["ground"] += 1
                continue
            if not safe(loc,z,150):
                continue
            reserved.append((loc,150))
            plan.append((label,cls,props,loc,z))
            break
        else:
            raise RuntimeError("No safe test location for "+label+"; rejected="+str(rejected)+"; inspect ground collision and PlayerStart")
    created=[]
    try:
        for label,cls,props,loc,z in plan:
            a=sub.spawn_actor_from_class(classes[cls],unreal.Vector(loc.x,loc.y,z+100),start.get_actor_rotation())
            if not a:
                raise RuntimeError("Spawn failed: "+label)
            created.append(a)
            for k,v in props.items():
                a.set_editor_property(k,v)
            o,e=a.get_actor_bounds(False)
            if max(e.x,e.y)>150:
                raise RuntimeError("Unexpected actor footprint: "+label)
            cur=a.get_actor_location()
            a.set_actor_location(unreal.Vector(cur.x,cur.y,cur.z+z-(o.z-e.z)+1),False,False)
            a.set_actor_label(label)
            a.set_editor_property("tags",[unreal.Name(TAG)])
            unreal.log("[LB TEST] placed "+label)
    except Exception:
        for a in reversed(created):
            sub.destroy_actor(a)
        raise
    unreal.log("[LB TEST] complete: %d new, %d reused. Review before manual save." % (len(created),len(existing)))

if __name__ == "__main__":
    place_test_props()

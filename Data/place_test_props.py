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
            # Large thin generic floors are handled by the ground trace.
            if not label.startswith(("OSM_Building_", "OSM_Road_")) and extent.z <= 25 and min(extent.x, extent.y) >= 500:
                continue
            obstacles.append((origin, extent))
        elif isinstance(a, unreal.InteractableActor):
            origin, extent = a.get_actor_bounds(True)
            obstacles.append((origin, extent))
    ignored = list(existing.values())
    reserved = []
    def safe(loc, radius):
        for o, e in obstacles:
            if abs(loc.x-o.x) < e.x+radius and abs(loc.y-o.y) < e.y+radius:
                return False
        return all(math.hypot(loc.x-p.x, loc.y-p.y) >= radius+r for p,r in reserved)
    def floor(loc):
        hit = unreal.SystemLibrary.line_trace_single(
            world, unreal.Vector(loc.x,loc.y,base.z+100),
            unreal.Vector(loc.x,loc.y,base.z-1000),
            unreal.TraceTypeQuery.ECC_VISIBILITY, False, ignored,
            unreal.DrawDebugTrace.NONE, True)
        if not hit:
            return None
        t = hit.to_tuple()
        if not t[0] or abs(t[4].z-(base.z-90)) > 150:
            return None
        return t[4].z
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
        for d in range(300,3001,300):
            candidates.extend((f+df,r+dr) for df,dr in [(d,0),(-d,0),(0,d),(0,-d),(d,d),(d,-d),(-d,d),(-d,-d)])
        for cf,cr in candidates:
            loc=base+fwd*cf+right*cr
            if math.hypot(loc.x-base.x,loc.y-base.y)<200 or not safe(loc,150):
                continue
            z=floor(loc)
            if z is None:
                continue
            reserved.append((loc,150))
            plan.append((label,cls,props,loc,z))
            break
        else:
            raise RuntimeError("No safe test location for "+label+"; move PlayerStart to open ground")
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

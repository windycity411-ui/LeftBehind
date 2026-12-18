"""Run preview first in a copied editor level. No automatic save."""
import re

def plan(actors, selected):
    owners = {}
    changes = []
    selected = list(selected)
    if not selected:
        raise ValueError("Select original OSM building boxes first")
    for actor in actors:
        tags = [str(t) for t in actor.get_editor_property("tags")]
        ids = [t.upper() for t in tags if t.upper().startswith("LB_WAY_")]
        if len(ids)>1:
            raise ValueError("Multiple IDs on "+actor.get_actor_label())
        if actor in selected:
            match = re.fullmatch(r"OSM_Building_([1-9][0-9]*)",actor.get_actor_label())
            if not match or "LB_OSM_GENERATED" not in tags:
                raise ValueError("Not an original OSM building: "+actor.get_actor_label())
            key = "LB_WAY_"+match.group(1)
            if ids and ids != [key]:
                raise ValueError("Label and ID disagree: "+key)
            if not ids:
                changes.append((actor,key))
                ids = [key]
        for key in ids:
            if key in owners:
                raise ValueError("Duplicate "+key)
            owners[key] = actor
    return changes

def run(apply=False):
    import unreal
    sub = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    changes = plan(sub.get_all_level_actors(),sub.get_selected_level_actors())
    for actor,key in changes:
        unreal.log(actor.get_actor_label()+" -> "+key)
    if apply and changes:
        with unreal.ScopedEditorTransaction("LeftBehind building IDs"):
            for actor,key in changes:
                actor.modify()
                actor.set_editor_property("tags",list(actor.get_editor_property("tags"))+[unreal.Name(key)])
    return len(changes)

if __name__ == "__main__":
    run()

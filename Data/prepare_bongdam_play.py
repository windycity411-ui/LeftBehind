"""Run in UE editor with Bongdam level open. Does not regenerate or save level."""
from pathlib import Path
import sys
import unreal

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
from place_test_props import place_test_props, SPECS, TAG

def prepare():
    world = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world()
    if world.get_path_name().split(".")[0] != "/Game/Maps/LB_Bongdam_Blockout":
        raise RuntimeError("Open /Game/Maps/LB_Bongdam_Blockout first; save other levels manually.")
    sub = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
    actors = sub.get_all_level_actors()
    starts = [a for a in actors if isinstance(a, unreal.PlayerStart)]
    if not starts:
        raise RuntimeError("Bongdam PlayerStart missing")
    for name in ("Skills", "Items", "Relics", "Recipes", "Objectives"):
        if not unreal.load_asset("/Game/Data/DT_" + name):
            raise RuntimeError("Import DataTables first: DT_" + name)
    if not unreal.load_class(None, "/Game/ThirdPerson/Blueprints/BP_ThirdPersonGameMode.BP_ThirdPersonGameMode_C"):
        raise RuntimeError("ThirdPerson GameMode asset missing")
    place_test_props()
    actors = sub.get_all_level_actors()
    labels = {a.get_actor_label() for a in actors if unreal.Name(TAG) in a.get_editor_property("tags")}
    missing = ["TEST_" + spec[0] for spec in SPECS if "TEST_" + spec[0] not in labels]
    if missing:
        raise RuntimeError("Missing test props: " + str(missing))
    unreal.log("[LB BONGDAM] Seven test props ready. Review World Settings GameMode, PlayerStart clearance and save level manually. Play from Default Player Start.")
    for a in actors:
        if a.get_actor_label() in labels:
            unreal.log("[LB BONGDAM] %s: %s" % (a.get_actor_label(), a.get_actor_location()))

if __name__ == "__main__":
    prepare()

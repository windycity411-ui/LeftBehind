import unreal
sub = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
for a in sub.get_all_level_actors():
    l = a.get_actor_label()
    if a.actor_has_tag("LB_OSM_GENERATED") or isinstance(a, (unreal.InteractableActor, unreal.ZoneVolume, unreal.PlayerStart)):
        loc = a.get_actor_location()
        o, e = a.get_actor_bounds(False)
        unreal.log("[LB base] %s bottom=%.2f tags=%s" % (l,o.z-e.z,a.get_editor_property("tags")))
        unreal.log("[LBW] %s | %s | loc=(%.0f,%.0f,%.0f) ext=(%.0f,%.0f,%.0f) hidden=%s" % (l, a.get_class().get_name(), loc.x, loc.y, loc.z, e.x, e.y, e.z, a.is_hidden_ed()))

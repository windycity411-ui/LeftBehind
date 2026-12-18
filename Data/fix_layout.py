# 위치 바로잡기: 바닥 아래로 떨어진 물건과 공중에 뜬 모닥불 정리
import unreal
sub = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
world = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world()
actors = {a.get_actor_label(): a for a in sub.get_all_level_actors()}

LAYOUT = {
    "모닥불": (250, -600),
    "잠자리": (500, -750),
    "유물_엄마레시피수첩": (300, -800),
    "아이템_라면": (200, -850),
    "아이템_채소": (450, -450),
    "발전기": (1200, -550),
    "유물_전기기사수첩": (1000, -750),
    "아이템_휘발유": (850, -300),
    "유물_엄마영상": (1350, -350),
}

def floor_at(x, y, ignore):
    hit = unreal.SystemLibrary.line_trace_single(world, unreal.Vector(x, y, 1500), unreal.Vector(x, y, -2000),
        unreal.TraceTypeQuery.ECC_VISIBILITY, False, ignore, unreal.DrawDebugTrace.NONE, True)
    t = hit.to_tuple() if hit else None
    return t[4].z if t and t[0] else 0.0

for label, (x, y) in LAYOUT.items():
    a = actors.get(label)
    if not a:
        unreal.log("[LBF] missing " + label)
        continue
    # Ignore the selected object during the trace without moving it first.
    fz = floor_at(x, y, [a])
    origin, ext = a.get_actor_bounds(True)
    if ext.z <= 0:
        origin, ext = a.get_actor_bounds(False)  # 충돌 있는 부분만 (불빛 제외)
    cur = a.get_actor_location()
    bottom = origin.z - ext.z
    a.set_actor_location(unreal.Vector(x, y, cur.z + (fz - bottom) + 1), False, False)
    unreal.log("[LBF] %s -> (%.0f, %.0f, %.0f) floor=%.0f" % (label, x, y, a.get_actor_location().z, fz))

z = actors.get("구역_우리집")
if z:
    z.set_actor_location(unreal.Vector(400, -600, 302), False, False)
unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).save_current_level()
unreal.log("[LBF] DONE")

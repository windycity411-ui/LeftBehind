# 회색 상자 → 메가스캔 모델 교체 + 폐허 장식 배치
import unreal
log = unreal.log
sub = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
world = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world()

# 이름으로 스태틱 메시 찾기
ar = unreal.AssetRegistryHelpers.get_asset_registry()
flt = unreal.ARFilter(class_paths=[unreal.TopLevelAssetPath("/Script/Engine", "StaticMesh")],
                      package_paths=["/Game/DerelictCorridor", "/Game/MilitaryTrench", "/Game/MS"], recursive_paths=True)
MESHES = {str(a.asset_name): a for a in ar.get_assets(flt)}
log("[LBD] static meshes found: %d" % len(MESHES))

def mesh(name):
    a = MESHES.get(name)
    return a.get_asset() if a else None

def floor_at(x, y, ignore):
    hit = unreal.SystemLibrary.line_trace_single(world, unreal.Vector(x, y, 1500), unreal.Vector(x, y, -2000),
        unreal.TraceTypeQuery.ECC_VISIBILITY, False, ignore, unreal.DrawDebugTrace.NONE, True)
    t = hit.to_tuple() if hit else None
    return t[4].z if t and t[0] else 0.0

def settle(actor, comp):
    loc = actor.get_actor_location()
    fz = floor_at(loc.x, loc.y, [actor])
    origin, extent = unreal.SystemLibrary.get_component_bounds(comp)[:2]
    bottom = origin.z - extent.z
    actor.set_actor_location(unreal.Vector(loc.x, loc.y, loc.z + (fz - bottom) + 1), False, False)

# ── 1. 상호작용 물건 교체 ──
SWAP = {
    "유물_할아버지공구함": "SM_Ind_OW_Equipment_Toolbox_Metal_Green_01",
    "모닥불": "SM_Ind_Storage_Barrel_Metal_Rust_01",
    "발전기": "SM_Urb_Road_Cabinet_Electric_Metal_01",
    "잠자리": "SM_Mil_Trench_Cloth_Sandbag_Canvas_Torn_01",
    "아이템_자전거체인": "SM_Mil_Trench_Storage_Box_Metal_S",
    "아이템_휘발유": "SM_Mil_Trench_Storage_Box_Metal_S",
    "아이템_라면": "SM_Mil_Trench_Storage_Box_Wood_S",
    "아이템_채소": "SM_Mil_Trench_Storage_Box_Wood_S",
}
actors = {a.get_actor_label(): a for a in sub.get_all_level_actors()}
for label, mname in SWAP.items():
    a = actors.get(label)
    m = mesh(mname)
    if not a or not m:
        log("[LBD] skip %s (actor=%s mesh=%s)" % (label, bool(a), bool(m)))
        continue
    comp = a.get_component_by_class(unreal.StaticMeshComponent)
    comp.set_static_mesh(m)
    comp.set_relative_scale3d(unreal.Vector(1, 1, 1))
    comp.set_collision_response_to_channel(unreal.CollisionChannel.ECC_VISIBILITY, unreal.CollisionResponseType.ECR_BLOCK)
    # 모닥불 불빛 높이 조정
    light = a.get_component_by_class(unreal.PointLightComponent)
    if light:
        light.set_relative_location(unreal.Vector(0, 0, 110), False, False)
    settle(a, comp)
    log("[LBD] swapped %s -> %s" % (label, mname))

# ── 2. 폐허 장식 (다시 실행하면 지우고 새로 배치) ──
for a in sub.get_all_level_actors():
    if a.get_actor_label().startswith("장식_"):
        sub.destroy_actor(a)

DRESS = [
    # (메시, x, y, yaw, 라벨)
    ("SM_Concrete_Rubble_Pile_ujriaadga_01_N1", 650, 350, 0, "잔해1"),
    ("SM_Concrete_Rubble_Pile_ujriaadga_02_N1", 1100, 250, 40, "잔해2"),
    ("SM_Concrete_Rubble_Pile_ujriaadga_03_N1", -300, 300, 120, "잔해3"),
    ("SM_Cement_Rubble_rinet_01_N1", 900, -150, 75, "잔해4"),
    ("SM_Mil_Trench_Storage_Crate_Wood_Worn_01_A", 750, -50, 15, "상자1"),
    ("SM_Mil_Trench_Storage_Crate_Wood_Worn_02_A", 800, 80, -20, "상자2"),
    ("SM_Mil_Trench_Storage_Crate_Wood_M_01", 1400, -700, 5, "상자3"),
    ("SM_Old_Wooden_Crate_vkgrchzga_01_N1", 150, -950, 30, "상자4"),
    ("SM_Wooden_Barrel_tmgmfeefa_00_N1", 350, -500, 0, "나무통"),
    ("SM_Mil_Trench_Equipment_Sandbag_Canvas_Stack_01", 650, -900, 90, "모래주머니1"),
    ("SM_Mil_Trench_Equipment_Sandbag_Canvas_Stack_02", 700, -250, 0, "모래주머니2"),
    ("SM_Mil_Trench_Wire_Barbed_Set_A", 1600, 200, 90, "철조망1"),
    ("SM_Mil_Trench_Wire_Barbed_Set_C", -600, 100, 0, "철조망2"),
    ("SM_Urb_Street_ElectricalBox_Metal_Worn_01", 1100, -900, 180, "전기함1"),
    ("SM_Ind_Aba_Box_Electric_Metal_Worn_02", 1450, -450, 90, "전기함2"),
    ("SM_Ind_Ware_Furn_Table_Wood_Worn_01_A", 450, -700, 10, "탁자"),
    ("SM_Res_Furn_Chair_Metal_Armless_01", 420, -620, 200, "의자"),
    ("SM_Ind_Mine_Tool_Shovel_Old_01", 520, -880, 60, "삽"),
]
placed = 0
for mname, x, y, yaw, label in DRESS:
    m = mesh(mname)
    if not m:
        log("[LBD] missing mesh " + mname)
        continue
    a = sub.spawn_actor_from_object(m, unreal.Vector(x, y, 500), unreal.Rotator(0, 0, yaw))
    a.set_actor_label("장식_" + label)
    settle(a, a.get_component_by_class(unreal.StaticMeshComponent))
    placed += 1
log("[LBD] dressing placed: %d" % placed)

unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).save_current_level()
log("[LBD] DONE")

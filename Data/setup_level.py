# LeftBehind - 데이터 테이블 가져오기 + 테스트 레벨 배치
import unreal

PROJ = "C:/UnrealProjects/LeftBehind/Data/"
log = unreal.log

# ── 1. 데이터 테이블 가져오기 ──
def import_table(csv_name, asset_name, struct_path):
    struct = unreal.load_object(None, struct_path)
    task = unreal.AssetImportTask()
    task.filename = PROJ + csv_name
    task.destination_path = "/Game/Data"
    task.destination_name = asset_name
    task.automated = True
    task.replace_existing = True
    task.save = True
    factory = unreal.CSVImportFactory()
    settings = factory.get_editor_property("automated_import_settings")
    settings.set_editor_property("import_row_struct", struct)
    settings.set_editor_property("import_type", unreal.CSVImportType.ECSV_DATA_TABLE)
    task.factory = factory
    unreal.AssetToolsHelpers.get_asset_tools().import_asset_tasks([task])
    log("[LB] imported %s -> %s" % (csv_name, task.imported_object_paths))

import_table("DT_Skills.csv", "DT_Skills", "/Script/LeftBehind.SkillRow")
import_table("DT_Items.csv", "DT_Items", "/Script/LeftBehind.ItemRow")
import_table("DT_Relics.csv", "DT_Relics", "/Script/LeftBehind.RelicRow")
import_table("DT_Recipes.csv", "DT_Recipes", "/Script/LeftBehind.RecipeRow")
import_table("DT_Objectives.csv", "DT_Objectives", "/Script/LeftBehind.ObjectiveRow")

# ── 2. 레벨 배치 ──
actors_sub = unreal.get_editor_subsystem(unreal.EditorActorSubsystem)
all_actors = actors_sub.get_all_level_actors()

# 기존 '수리만 되는' 상자 제거 (자전거로 교체)
for a in all_actors:
    if a.get_class() == unreal.RepairableActor.static_class():
        log("[LB] remove old RepairableActor " + a.get_actor_label())
        actors_sub.destroy_actor(a)

# 기준 위치: 플레이어 시작점
start = None
for a in actors_sub.get_all_level_actors():
    if isinstance(a, unreal.PlayerStart):
        start = a
        break
base = start.get_actor_location() if start else unreal.Vector(0, 0, 100)
fwd = start.get_actor_forward_vector() if start else unreal.Vector(1, 0, 0)
right = start.get_actor_right_vector() if start else unreal.Vector(0, 1, 0)
world = unreal.get_editor_subsystem(unreal.UnrealEditorSubsystem).get_editor_world()

def floor_z(loc):
    s = unreal.Vector(loc.x, loc.y, loc.z + 200)
    e = unreal.Vector(loc.x, loc.y, loc.z - 1000)
    hit = unreal.SystemLibrary.line_trace_single(world, s, e, unreal.TraceTypeQuery.ECC_VISIBILITY,
                                                 False, [], unreal.DrawDebugTrace.NONE, True)
    if hit:
        t = hit.to_tuple()
        # to_tuple: (blocking_hit, initial_overlap, time, distance, location, impact_point, ...)
        if t[0]:
            return t[4].z
    return base.z - 90

def place(cls, offset_f, offset_r, label, props=None):
    loc = base + fwd * offset_f + right * offset_r
    actor = actors_sub.spawn_actor_from_class(cls, loc, start.get_actor_rotation() if start else unreal.Rotator())
    if props:
        for k, v in props.items():
            actor.set_editor_property(k, v)
    # 바닥에 올려놓기
    fz = floor_z(loc)
    origin, extent = actor.get_actor_bounds(True)
    if extent.z <= 0:
        origin, extent = actor.get_actor_bounds(False)
    cur = actor.get_actor_location()
    actor.set_actor_location(unreal.Vector(cur.x, cur.y, cur.z + (fz - (origin.z - extent.z)) + 1), False, False)
    actor.set_actor_label(label)
    log("[LB] placed " + label)
    return actor

# 이미 배치된 것은 살리고, 없는 것만 채움
level = actors_sub.get_all_level_actors()
relics = [a for a in level if isinstance(a, unreal.RelicActor)]
blank = [a for a in relics if str(a.get_editor_property("relic_id")) in ("None", "")]
ids = [str(a.get_editor_property("relic_id")) for a in relics]

if not blank and "BikeManual" not in ids:
    place(unreal.RelicActor, 300, -150, "유물_자전거매뉴얼", {"relic_id": "BikeManual"})
elif blank:
    blank[0].set_actor_label("유물_자전거매뉴얼")

if "GrandpaToolbox" not in ids:
    if len(blank) >= 2:
        blank[1].set_editor_property("relic_id", "GrandpaToolbox")
        blank[1].set_actor_label("유물_할아버지공구함")
        log("[LB] set 2nd relic -> GrandpaToolbox")
    else:
        place(unreal.RelicActor, 300, 150, "유물_할아버지공구함", {"relic_id": "GrandpaToolbox"})

if not any(isinstance(a, unreal.ItemPickupActor) for a in level):
    place(unreal.ItemPickupActor, 450, 250, "아이템_자전거체인", {"item_id": "BikeChain", "count": 1})

bikes = [a for a in level if isinstance(a, unreal.BicycleActor)]
if bikes:
    bikes[0].set_actor_label("고장난_자전거")
else:
    place(unreal.BicycleActor, 600, 0, "고장난_자전거")

# ── 2단계 이후 테스트 배치 (같은 이름이 이미 있으면 건너뜀) ──
labels = set(a.get_actor_label() for a in actors_sub.get_all_level_actors())

def ensure(cls, f, r, label, props=None):
    if label in labels:
        log("[LB] skip (exists) " + label)
        return None
    a = place(cls, f, r, label, props)
    labels.add(label)
    return a

def ensure_zone(f, r, label, props, extent):
    if label in labels:
        return
    loc = base + fwd * f + right * r
    z = actors_sub.spawn_actor_from_class(unreal.ZoneVolume, loc, unreal.Rotator())
    for k, v in props.items():
        z.set_editor_property(k, v)
    box = z.get_component_by_class(unreal.BoxComponent)
    box.set_box_extent(extent)
    z.set_actor_label(label)
    labels.add(label)
    log("[LB] zone " + label)

# 구역
ensure_zone(0, -500, "구역_우리집", {"zone_id": "Home", "zone_name": "우리 집 마당", "description": "현관문이 열려 있다. 아무도 닫지 않았다.", "indoor": True}, unreal.Vector(350, 350, 400))
ensure_zone(750, 0, "구역_정비소거리", {"zone_id": "Garage", "zone_name": "봉담 정비소 거리", "description": "셔터가 반쯤 내려간 가게들. 아직 기름 냄새가 남아 있다.", "indoor": False}, unreal.Vector(500, 700, 400))
ensure_zone(1200, -500, "구역_발전소옆", {"zone_id": "PowerShed", "zone_name": "버려진 창고", "description": "녹슨 발전기와 전선 뭉치가 굴러다닌다.", "indoor": True}, unreal.Vector(400, 400, 400))

# 요리·잠
ensure(unreal.CampfireActor, 200, -650, "모닥불")
ensure(unreal.BedActor, -150, -450, "잠자리")
ensure(unreal.RelicActor, 300, -800, "유물_엄마레시피수첩", {"relic_id": "RecipeNotebook"})
ensure(unreal.ItemPickupActor, 100, -350, "아이템_라면", {"item_id": "InstantNoodles", "count": 1})
ensure(unreal.ItemPickupActor, 400, -450, "아이템_채소", {"item_id": "Vegetables", "count": 2})

# 전력
ensure(unreal.GeneratorActor, 1250, -500, "발전기")
ensure(unreal.RelicActor, 1050, -700, "유물_전기기사수첩", {"relic_id": "ElectricianNote"})
ensure(unreal.ItemPickupActor, 950, 500, "아이템_휘발유", {"item_id": "Gasoline", "count": 1})
ensure(unreal.RelicActor, 1350, -250, "유물_엄마영상", {"relic_id": "MomVideo"})

# 동료
ensure(unreal.CompanionActor, -500, 600, "동료_민지")

unreal.get_editor_subsystem(unreal.LevelEditorSubsystem).save_current_level()
unreal.EditorAssetLibrary.save_directory("/Game/Data")
log("[LB] SETUP DONE")

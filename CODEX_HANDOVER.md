# LeftBehind — Codex 개발 인수인계
기준: 2026-12-16 KST. 작성: 덱스. 대상: 소장님 및 후속 로컬 Codex 개발 에이전트.

## 1. 즉시 시작할 일
- Windows 프로젝트: C:\UnrealProjects\LeftBehind. Unreal Engine 5.9, C++/Blueprint, Slate, Enhanced Input, Python Editor scripts, CSV DataTables.
- 비공개 원격 저장소: windycity411-ui/LeftBehind. Content 및 로컬 에셋은 Git에 포함되지 않으므로 기존 PC 프로젝트를 사용한다. 새 clone만으로 실행 가능하다고 가정하지 않는다.
- main 기준 616e0bf. 통합 테스트 브랜치 dex/playtest-integration, 기능 통합 HEAD 1dad521 (이 문서 커밋 이전). PR #18~22를 #23~27로 테스트 브랜치에만 병합했다. 13 commits ahead, 0 behind, 8 changed files (문서 추가 전). main 병합하지 않았다.
- 소장님은 에디터를 종료했다고 보고했다. 이후 로컬 명령 실행/백업/브랜치 전환/빌드는 아직 수행하지 않았다. 먼저 실제 프로세스 상태와 git status, 현재 브랜치, 원격, 로컬 변경 및 에셋 존재를 읽기 전용으로 확인한다.
- 기존 로컬 변경을 덮어쓰거나 stash/reset/clean 하지 않는다. 필요한 경우 소장님에게 단 한 가지 결정만 요청한다. Saved/SaveGames 및 수정된 Content/Config 등 로컬 자산을 안전한 별도 위치에 백업하고 검증한다. 기존 테스트 맵 세이브 백업 파일도 보존한다.
- fetch origin 후 안전한 상태에서 dex/playtest-integration으로 전환한다. 실제 .uproject 이름, EngineAssociation, UE 설치 위치, Visual Studio toolchain을 조사하고 Development Editor Win64 빌드를 실행한다. 엔진 경로를 추측하지 않는다. 빌드 로그를 저장하고 오류를 직접 수정/재빌드한다.
- 소장님에게 PowerShell 열기 같은 단순 작업을 요구하지 않는다. 로컬 권한으로 가능한 것은 직접 처리한다. 실제 플레이나 승인처럼 사람이 필요한 경우에만 한 번에 하나씩 요청하고 완료 응답을 기다린다.

## 2. 운영 규칙 (소장님 지시)
- 덱스가 과제 선정, 설계, 구현, 정적 검토, 빌드, 테스트, 오류 수정, PR 및 GitHub 관리 주도. 클로이는 현황 공유만 받으며 검증 업무를 위임하지 않는다.
- 소장님은 방향 결정, 실제 플레이 평가, main 병합 승인 담당. main 병합은 #3에 명시적 승인 후만. 삭제, 유료 서비스, 대규모 변경은 별도 승인. 일상 개발은 자율 진행.
- 공용 파일 LBInteractionSubsystem, LBWorldStateSubsystem, SkillTypes.h, LBSaveGame 및 공용 HUD 변경 전 #2에 변경 범위 기록. 기존 공개 API/저장 호환성 유지, 가능한 additive 변경.
- C++ UTF-8 BOM, Windows 매크로 충돌 주의, 불완전 타입 weak pointer 인라인 접근 주의. UE Python HitResult는 to_tuple() 사용 (impact_point 속성 접근 오류 확인됨).
- 기능별 브랜치/PR 유지, 통합은 테스트 브랜치에서. main 직접 수정 금지. 커밋 SHA, 변경 내용, 실제 검증 여부, 남은 문제를 #2에 보고. #5 테스트 기록, #3 승인 기록, #4~6 관련 업무 이력. 기존 댓글 중복 회신 금지.
- GitHub #2를 협업 노트로 사용. 클로이에게 상태만 공유. 이전 ChatGPT 시간별 확인 자동화는 별도 환경의 작업이며 Codex에 자동 승계된다고 가정하지 않는다.
- 한국어 보고, 소장님 호칭. 실제 수행하지 않은 빌드/테스트를 완료라고 하지 않는다. 임시 밸런스와 설계 선택, 제한 및 오류 공개. 비밀/토큰/개인정보를 저장소나 노트에 올리지 않는다.

## 3. 기존 main 기능과 검증 이력
- #7 OSM 봉담 맵 생성: Data/fetch_osm.py, osm_coordinates.py, build_osm_level.py, bongdam_map_config.json, OSM_MAP_README.md. Overpass 실패 시 공식 OSM XML fallback. 좌표 동쪽 X, 남쪽 Y, cm. 어반센터프라자 way 1230235028 8층(임시 28m), 조명 자동 생성, 밝기 10. 기존 맵 재생성은 명시적 regenerate=True 필요. 평면 블록아웃, 실제 고도/정밀 외형 아님.
- #8 작업대 ALBWorkbenchActor, #9 LBBuildStation/ALBBuiltStructure, #10 ALBCropPlot. #11~14 통합 후 #15 승인 병합 248a3ca. 기존 테스트 맵에서 UE5.9 빌드 및 제작/벽/심기/물주기 정상 확인.
- #16 저장 연동: FLBBuiltStructureState (class/transform/GUID), FLBCropPlotState (GUID/planted/growth/moisture), bHasConstructionFarmingState. 반복 로드 중복 방지, 기존 저장 호환. Chloe 수정 455f14f (PostEditImport GUID 재생성, 중복 밭 저장 건너뜀), 6335597 (ZoneVolume 트리거 건설 방해 제외, Pawn Block만 검사). 소장님 플레이 및 저장 복원 확인.
- #17 배치 스크립트 개선: Data/place_test_props.py. 7개 테스트 객체, 첫 실행 신규 7/두번째 재사용 7, 기존 테스트 맵 검증 완료. 958c68e HitResult tuple 수정. Ctrl+D 밭 GUID 분리, 서로 다른 밭 상태 복원, 벽 반복 로드 1개 유지 확인. 이전 임시 밭 누락 경고는 예상 동작. main 616e0bf.
- 봉담 실제 플레이 및 새 기능 통합 빌드는 아직 검증되지 않았다.

## 4. 통합 브랜치 신규 기능 (미검증)
| 원본 PR | 브랜치 | 기능 커밋 | 내용 |
|---|---|---|---|
| #18 | dex/bongdam-playtest | a0cb5c9 | Data/prepare_bongdam_play.py |
| #19 | dex/map-save-slots | c7221ab | 맵별 저장 |
| #20 | dex/crafting-selection | 5571f6d | 작업대 Slate 레시피 선택 |
| #21 | dex/crop-yield | cba9d6d | 수확 성공9/실패6 |
| #22 | dex/minimap | e15e59f | 봉담 북쪽 고정 전체 미니맵 |

#18: 기존 /Game/Maps/LB_Bongdam_Blockout 열고 PlayerStart, DT_Skills/Items/Relics/Recipes/Objectives, ThirdPerson GameMode 에셋 검사, place_test_props 호출. 자동 저장/재생성 없음. 정확한 월드 경로, __file__, DT_Objectives 존재 확인 필요. GameMode 에셋 존재만 검사하므로 실제 World Settings override 확인 필요. 기본 시작 맵은 ThirdPerson, 변경하지 않았다.
#19: LBInteractionSubsystem.cpp StableMapName, MapSlot, MatchesMap, DeleteMapProgress. PIE 접두사 제거, LeftBehind_Map_<맵이름>.sav, 구형 LeftBehind_Slot0은 동일 맵에서만 fallback. 새 저장은 구형 유지. 명시적 초기화는 동일 맵 구형 슬롯도 삭제하므로 반드시 백업 후 테스트. 짧은 맵 이름 중복 가능, 저장 실패 UI 기존과 동일, 로드 실패 처리/초기화 후 autosave 타이머 검토 필요.
#20: 작업대 E→Slate 메뉴, Craft 접두사만 표시, 기술 잠금, 재료 ID/수량 및 난이도, 클릭 후 TryCraft 및 닫기, EndPlay 정리. CraftPlank 폐목재2→판자2 Welding1; CraftPlankBatch 폐목재4→판자5 Welding2; CraftSeeds 채소2→씨앗3 Farming2. 기존 요리 3종 유지. 수량/난이도 임시 밸런스. 보유량/성공률 미표시. FRecipeRow DisplayName 실제 타입, Slate focus, TWeakObjectPtr, UIOnly 입력 복귀, EndPlay, 메뉴 충돌, 요리 시스템 공유 CSV 영향 검토. 기존 TryCraft 트랜잭션/재료 롤백 유지.
#21: 기존 성공3/실패2를 9/6으로 변경. 씨앗 반환 50%, 성장 24게임시간, 인벤토리 롤백 유지. 채소 MaxStack10, 공간 부족 테스트 필요.
#22: Private/SLBMinimap.h + SLBHud.cpp. 280x280, 북쪽 위, OSM 태그 StaticMeshActor 기반, 5초 지형 캐시, 도로/건물 윤곽/플레이어 방향. 봉담에서만 표시. 외부 API 없음. UE5.9 Slate MakeLines 좌표 타입(TArray<FVector2D> vs FVector2f), ToPaintGeometry, Invalidate, FMath::Clamp 타입, Tick/OnPaint 갱신, runtime tag/ground 판정, 프레임 성능 검토. 플레이어 위치가 정지된 채 표시되지 않는지 확인. 현재 건물 이름/확대/전체화면 없음. OSM attribution은 명확히 © OpenStreetMap contributors 표시하도록 개선 검토. 맵 경계 밖 마커는 가장자리로 제한됨.

## 5. 코드 구조
- Source/LeftBehind/Public 및 Private: LBInteractionSubsystem (입력, HUD, autosave, 저장/로드), LBWorldStateSubsystem (시간/날씨/목표/플래그), LBSaveGame, SkillTypes, InventoryComponent (AddItem 실제 수량, RemoveItem bool, RestoreEntries), SkillComponent (AttemptSkill, GetStage, RestoreSkills), InteractableActor/IInteractable.
- ALBWorkbenchActor::TryCraft, ALBBuildStation::TryBuild, ALBCropPlot::Tick/Interact_Implementation. 건설은 현재 전방 벽 배치, 미리보기 없음. 농사는 무료 물주기 임시, 게임시간 기반, 추위 성장 0.25배, 비 수분 공급. GUID 저장.
- SLBHud, SLBPauseMenu, LBUIStyle: Slate. 기존 E 상호작용, Tab 기술/가방, 메뉴 입력 모드. 새 M 입력은 기존 바인딩 충돌 확인 후 추가.
- Data/DT_*.csv는 원본 데이터, Content DataTables 재임포트 필요. setup_level.py 기존 배치 패턴 참고하되 파괴적 실행 여부 먼저 검사.
- 테스트 객체: WeldingTextbook, FarmDiary(씨앗10), ScrapWood8, VegetableSeeds3, Workbench, BuildStation, CropPlot. TEST_ 라벨 및 LB_TEST_PROPS 태그. 재실행 시 재사용, 기존 위치/소비 상태 자동 초기화하지 않음. 봉담 도로/건물 회피 배치 검증 필요.

## 6. 로컬 검증 순서 (Codex 직접 수행 우선)
1. 읽기 전용 환경 조사, 에디터 종료 확인, 백업 및 안전한 브랜치 전환. git status/diff 확인.
2. Python py_compile (unreal import 실행 없이), CSV 파싱/컬럼/아이템 및 스킬 참조 검사. C++ 정적 검토 후 실제 Development Editor 빌드. 오류 수정 및 반복 빌드. 로그 기록.
3. 기존 로컬 DataTables 재임포트 (DT_Recipes 6행, 기존 4 + 신규2), 에셋 경로/실제 GameMode 확인. 자동화 가능한 editor commandlet/스크립트는 안전하게 실행, 에셋 변경 백업. 기존 봉담 맵 재생성 금지.
4. 봉담 레벨 열고 UE Cmd: py "C:/UnrealProjects/LeftBehind/Data/prepare_bongdam_play.py". 7개 배치, 재실행 7개 재사용, 장애물/도로/PlayerStart 확인. 레벨 저장은 의도 확인 후. PIE Default Player Start.
5. 미니맵 도로/건물/북쪽/위치/방향/이동 갱신, 해상도 및 FPS 확인. 메뉴 열기/닫기, 학습 잠금, 재료 부족, 제작 성공/실패, 인벤토리 꽉 찬 경우 롤백, 요리 회귀 확인.
6. 벽 설치/충돌, 밭 심기/물주기/성장/수확 6 또는9, 씨앗 반환, 공간 부족 롤백. 테스트 시간 가속은 테스트 환경에서만, 실제 밸런스 변경 금지.
7. 기존 테스트 맵과 봉담 맵 각각 다른 상태 저장, 재시작 복원, 반복 로드 벽/밭 중복 없음, 구형 슬롯 fallback, PIE 번호 변경, 초기화 타 맵 보존. 백업 파일 삭제 금지.
8. 결과를 #5에 빌드/실행/미실시 구분 기록, #2 현황 공유. 소장님 실제 플레이가 필요하면 한 가지 요청만 한다. main 병합은 #3 승인 후.

## 7. 다음 개발 우선순위
- P0: 통합 브랜치 실제 빌드 및 봉담 플레이 검증, 오류 수정. 기존 진행 데이터 보호.
- P1: 미니맵 확대/축소, M 키 전체화면 지도, 어반센터프라자 등 주요 건물/현재 위치 표시. 실제 지형과 동일한 좌표, 지도 성능, 입력 충돌 방지. 목적지/길 안내는 후속 검토.
- P2: 제작 UI 보유 재료/성공률, 레시피 확장 및 밸런스.
- P3: 건설 미리보기/회전/유효 위치 표시, 벽·문·지붕 등 구조물 다양화, 저장 호환.
- P4: 농사 물 자원/작물 다양화/성장 시각화/밸런스. 수확 3배 사용자 요구 유지.
- 장기: 봉담 실제 지형/랜드마크 정밀화. 현재 OSM 블록아웃의 한계를 명확히 표시. 외부 서비스 비용/대규모 변경은 승인.

## 8. Codex 시작 프롬프트
이 문서와 저장소 규칙을 읽고 덱스로서 LeftBehind 개발을 이어받아라. 먼저 로컬 프로젝트 상태를 조사하고 안전하게 백업한 후 dex/playtest-integration을 적용해 실제 UE5.9 빌드와 검증을 진행하라. 직접 가능한 작업은 스스로 수행하고, 소장님에게는 꼭 필요한 요청을 한 번에 하나만 전달하고 답변을 기다려라. 클로이에게 검증을 맡기지 말고 GitHub #2에 현황만 남겨라. main 병합은 #3 승인 전 금지. 미니맵을 최우선으로 하고, 실제 검증 결과와 미완료 항목을 구분하여 보고하라.

# 우울한 세계의 남겨진 아이들 (LeftBehind)

어른들이 사라진 세계에서 아이들이 남겨진 유물로 손기술을 배우며 문명을 재건하는 생존 게임.
언리얼 엔진 5.9 · C++ · 싱글플레이 우선 (멀티 확장 대비 구조)

## 저장소 범위
- 포함: `Source/`, `Config/`, `Data/`(CSV 테이블·에디터 Python 스크립트), `LeftBehind.uproject`
- 제외: `Content/`(에셋 수십 GB), 빌드 산출물
- 빌드·테스트는 소장님 PC(`C:\UnrealProjects\LeftBehind`)에서 합쳐서 진행

## 구현 현황 (로드맵 1~14, 18)
| 영역 | 클래스 |
|---|---|
| 상호작용 | `InteractionComponent`, `IInteractable`, `AInteractableActor` |
| 유물·기술 | `ARelicActor`, `USkillComponent` (모름→기록 읽음→시도함→익숙함→능숙함) |
| 인벤토리 | `UInventoryComponent`(12칸), `AItemPickupActor` |
| 수리·탈것·전력 | `ARepairableActor`, `ABicycleActor`, `UMountComponent`, `AGeneratorActor` |
| 생존·요리·잠 | `USurvivalComponent`, `ACampfireActor`, `ABedActor` |
| 세계 | `ULBWorldStateSubsystem`(시간·날씨·플래그·목표·전력·구역), `AZoneVolume` |
| NPC | `ACompanionActor`(기술 주고받기) |
| 저장 | `ULBSaveGame` (자동 저장, F8 초기화) |
| UI | `SLBHud`, `SLBPauseMenu`, `LBUIStyle.h` (Slate, 에셋 없음) |
| 데이터 조회 | `ULBDataLibrary`, `ULBGameSettings` |
| 플레이어 자동 설정 | `ULBInteractionSubsystem` — 입력(E/Tab/F/P/F8)·컴포넌트·HUD를 런타임에 부착 (템플릿 블루프린트 수정 없음) |

## 데이터 테이블 (`Data/*.csv` → `/Game/Data/DT_*`)
`DT_Skills`, `DT_Items`, `DT_Relics`, `DT_Recipes`, `DT_Objectives`

## 에디터 스크립트 (에디터 하단 Cmd 칸에서 `py "C:/UnrealProjects/LeftBehind/Data/<파일>"`)
- `setup_level.py` — 테이블 가져오기 + 테스트 레벨 배치
- `fix_layout.py` — 물건 위치를 바닥에 맞춤
- `dress_level.py` — 메가스캔 모델 교체 + 폐허 장식
- `where.py` — 배치된 액터 위치 출력

## 사용 에셋 (Content, 저장소 제외)
메가스캔 무료 샘플: `/Game/MilitaryTrench`, `/Game/DerelictCorridor`, `/Game/MS`(+`MSPresets`, `Materials`, `StarterContent`)

## 코딩 규칙
- 소스 파일 인코딩: **UTF-8 BOM** (한글 문자열 때문)
- 헤더에서는 전방 선언된 타입으로 `TWeakObjectPtr`를 만들지 말 것 (본문은 cpp로)
- 새 UCLASS 추가 시 라이브 코딩 불가 → 에디터 재시작 후 재빌드
- 멀티 확장 대비: 상태는 컴포넌트/서브시스템에 두고, 실행 지점은 한 곳(`TryInteract` 등)으로 모음

## 협업 (클로이 · 덱스)
- 브랜치: `claude/*`, `dex/*` → `main`으로 PR
- 분담: **클로이** = 게임 시스템 C++ (15 건설, 16 농사, 17 제작)
  / **덱스** = 봉담읍 상리2길 맵 생성 (오픈스트리트맵 → 언리얼 Python)
- 공용 파일(`LBInteractionSubsystem`, `LBWorldStateSubsystem`, `SkillTypes.h`)은 수정 전 셋톡에 공유

## 로드맵 (남은 것)
15 건설 · 16 농사 · 17 제작 트리 · 19 사운드/애니메이션 연결 · 20 패키징 · 21~23 멀티플레이

# LeftBehind · 202동 V4 인수인계

PR #50의 캐릭터 작업 af65186에 이어 제작한 Unity 거점입니다. 검토용 기능 브랜치이며 main 병합은 #3 승인 대기입니다.

![202동 외관](202.png)
![2층 생활 공간](home.png)

[정원](garden.png) · [현관](entry.png) · [앞마당](yard.png) · [책상](desk.png) · [일기장](diary.png) · [플레이어 시점](play.png)

## 다음 작업자가 처음 열 때

1. PR #50의 chloe/character-custom 브랜치를 새 폴더에 받아 Unity 6000.7.1f1로 LeftBehind-Unity 폴더를 엽니다. 기존 로컬 ProjectSettings가 있다면 별도 체크아웃을 권장합니다.
2. 애니메이션 원본은 저장소에서 제외됩니다. Quaternius UAL1 무료판의 UAL1_Standard.fbx를 LeftBehind-Unity/Assets/ThirdParty/Quaternius/UniversalAnimationLibrary/ 아래에 두세요. 모션 참조가 끊긴 경우 LeftBehind > Characters > Setup Survivor Assets 및 Verify Character Appearance를 실행하고 공용 캐릭터 재질 변경을 확인하세요.
3. Assets/Scenes/LB_Bongdam_Blockout.unity를 열고 Play를 누릅니다. 2층에서 시작합니다. 기존 저장 데이터가 있으면 슬롯 덮어쓰기에 주의하세요.
4. 완성된 씬은 재생성할 필요가 없습니다. 생성 메뉴 LeftBehind > Build Bongdam OSM Blockout Scene은 씬과 생성 에셋을 덮어씁니다. 수동 편집 전에 별도로 저장하고, 재생성 후 씬을 다시 열어 메시와 팔레트를 확인하세요.

## 구현 위치

- Assets/Editor/BuildBongdamScene.cs의 BuildInternal에서 Bongdam202.Dress와 Real202.Dress를 호출합니다. 전자는 Finish202.Apply로 재질과 충돌체를 만들고 후자는 Detail202.Build로 V4 메시를 생성합니다.
- Assets/Art/Block202V4에는 나무와 수풀, 화단, 외벽 배관, 발코니, 실외기, 우편함, 침구, 스탠드, 책과 가구 메시가 있습니다. 재생성할 디테일은 Detail202.cs에서 수정하세요.
- Assets/Facade202.cs의 LateUpdate가 층별 외벽을 숨깁니다. Assets/Game/Runtime/PlayerAdapter.cs의 MoveWithCollision → HomeMotion202.Sweep → PlayerStateService.ResolveHorizontal이 이동을 보정합니다. HomeSolid202가 붙은 주요 충돌체만 수평 이동을 막습니다.
- MomsDiary → QuestItemAdapter.TryInteract → q_moms_diary 완료 경로를 유지합니다. 장식 울타리는 건설 퀘스트를 완료하지 않습니다. 세이브 포맷 변경은 없습니다.
- URP 17.7.0, Linear, SSAO, ACES, FXAA, 부드러운 그림자, 2층 앞뒤 유리, 고정 반사 큐브맵 및 간접광 대용 보조광을 사용합니다. 색 공간과 공용 캐릭터의 툰 재질은 다른 씬에도 영향을 줍니다. 다른 층 창문은 모형입니다.

## 범위와 검증

- 초기 목표는 실제 건물 위치를 참고한 가상 배치와 10~12개 건물 개방입니다. [11개 후보 배치안](initial-layout.html)은 내려받아 브라우저로 열 수 있습니다. 현재 상세 제작 범위는 202동입니다.
- [V4 이동 검사 로그](../../../LeftBehind-Unity/Tests202-V4.txt)에서 195개 판정 모두 통과했습니다. 플레이 모드 모의 입력으로 거점, 마당, 문, 계단, 주요 장애물, 일기장 획득을 확인했습니다. [QA 실행 방법](../../../LeftBehind-Unity/START-202-V4.txt)을 참고하세요.
- [V2·V3 카메라 렌더 시간](v2-v3-render.csv)은 RTX 4060, Direct3D 12, 1600×1000에서 구도별 12회 예열 후 50회씩 3회 측정한 결과입니다. 정지 화면 렌더 및 1픽셀 동기 읽기를 포함하며 V4 성능이나 게임 전체 FPS를 나타내지 않습니다.
- 초기 PR의 .NET 전체 모듈 및 Unity Verify 13종은 af65186에서 통과했습니다. V2에서도 .NET 모듈 회귀 테스트를 실행했습니다. V4 최종본에서는 전체 모듈, 구 세이브 재검증, 실제 키보드 조작, 회전 중 문과 점프 충돌, 모든 카메라 각도, 독립 빌드 성능을 재검증하지 않았습니다.
- UnityEditor.Search.SearchDatabase 시작 예외가 기록됐으나 플레이 검사는 완료됐습니다. 남은 확인 사항은 #5, 디자인 피드백은 #46, 진행 기록은 #48에서 이어갑니다.

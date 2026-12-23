# 202동 가로수길과 공동 텃밭

[설치·조작 안내](../../../LeftBehind-Unity/START-Garden.txt) · [검사 로그](../../../LeftBehind-Unity/GardenLane-Tests.txt) · [재현용 테스트](../../../LeftBehind-Unity/TestSources/LaneCheck.cs.txt) · [202동 기본 작업본](../202-v4/README.md)

Unity 6000.7.1f1에서 LeftBehind-Unity를 열고 Assets/Scenes/LB_202_GardenLane.unity를 실행합니다. 기존 LB_Bongdam_Blockout 씬과 저장 슬롯을 분리했습니다. 원본 슬롯은 자동 이전하지 않습니다. 캐릭터 애니메이션 원본은 PR #50 안내에 따라 로컬에 배치하세요.

![단지 입구](crossing.png)

[도로와 가로수](road.png) · [성장 중](FarmYoung.png) · [수확기](FarmMature.png) · [수확 후](FarmHarvested.png)

![공동 텃밭 수확기](FarmMature.png)

## 동작과 구현

울타리 안에서 노란 테두리와 번호를 확인하세요. E로 채소, Shift+E로 밭벼를 심고 성숙하면 E로 수확합니다. 저장은 F5, 불러오기는 F9입니다. 토마토와 잎채소는 모두 기존 채소 아이템입니다.

- Lane202.RunBuild → Garden → AddPlot에서 8개 구획을 생성합니다. 생성 메뉴는 별도 씬과 생성 에셋을 덮어쓰므로 수동 수정본은 보존하세요.
- CropPlotAdapter.Use → CropPlotService.Plant / Harvest로 씨앗과 수확물을 처리합니다. GameSession.StepSimulation이 성장을 진행하고 GardenBed202.Sync가 표시를 갱신합니다.
- GameSession.CaptureState / ApplyValidatedState는 구획별 고정 ID를 사용합니다. 기존 세이브 형식은 유지합니다.
- Lane202.Collision과 HomeMotion202.Sweep에서 도로와 텃밭 주변 이동을 처리합니다. 작은 장식과 물뿌리개, 호스는 통과 가능합니다.

## 검증 범위

Unity 플레이 모드에서 모의 입력으로 기존 202동 195건, 가로수길과 텃밭 동선 132건, 재배와 저장 47건이 통과했습니다. .NET 전체 모듈 검사도 통과했습니다. 키보드 실조작과 점프 중 충돌, 프로세스 재시작 후 복원은 검증하지 않았습니다. Unity 검색 인덱스 시작 예외 후 검사는 완료됐습니다.

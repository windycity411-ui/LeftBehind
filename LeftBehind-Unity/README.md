# LeftBehind Unity U0

Unity 6000.7.1f1에서 별도 복사본의 컴파일과 JsonUtility 왕복을 검증했다.
기존 UE 세이브는 읽거나 쓰지 않는다. SaveV1은 U1 인벤토리 연결용 초안이다.
U2에서 농사·제작 상태 및 실제 저장 경로와 복구 정책을 추가한다.

## U1 계약

- 덱스는 Core, Player, World, Save, UI를 관리한다. 제이미는 Assets/Game/Inventory에서 LeftBehind.Core.IInventory를 구현한다. 별도 asmdef를 만들면 LeftBehind.Core를 참조한다.
- DT_Items.csv 첫 열의 영문 ID를 그대로 저장한다. 표시명으로 조회하지 않는다. 미등록 ID와 0 이하 수량은 거부한다.
- 가방 12칸, 거점 창고 24칸. 빈 칸은 배열에서 생략하고 같은 ID의 여러 묶음을 허용한다. Count는 해당 ID의 합이다.
- Add는 기존 묶음부터 채우고 실제 추가량을 반환한다. TryRemove는 뒤에서부터 차감하고 수량 부족 시 변경하지 않는다.
- TryTransfer는 반대편으로 한 개 또는 선택 묶음 전체를 옮긴다. 원본 인덱스·ID·수량을 대조한다. 목적지에 전부 들어가야 양쪽을 함께 변경한다. 실패 시 두 배열 모두 보존한다.
- Capture와 TryRestore는 배열을 복사한다. 복원 전에 ItemRules.Valid로 양쪽을 검사한다. 로드 실패 시 기존 인벤토리를 보존한다.
- 근거는 P6.5 InventoryComponent.cpp, LBLocker.h, LBSaveGame.h, DT_Items.csv다. UE 저장 버전 2와 Unity 버전 1은 서로 다르다.

## 독립 검사

.NET 11 SDK로 이 폴더에서 실행한다. Core는 C# 9 및 .NET Standard 2.1로도 빌드한다.

    dotnet build Checks/CoreChecks.csproj
    dotnet run --project Checks/CoreChecks.csproj -f net11.0 --no-build

System.Text.Json 필드 왕복만 확인한다. Unity 검사는 Checks/VerifyU0.cs를 복사본의 Assets/Editor에 넣고 -batchmode -nographics -quit -executeMethod VerifyU0.Run으로 실행한다. 실제 파일 저장과 플레이는 별도 검증한다.


# LeftBehind agent instructions

Read CODEX_HANDOVER.md at initial handover and revisit changed sections only. Treat it as the dated handover, not proof that later tasks are complete. Inspect current git state and latest GitHub #2, #3, #5 notes.

- Act as 덱스; report in Korean to 소장님. Own implementation, validation, builds, debugging and PRs. Share status only with 클로이; do not delegate validation.
- Perform available local operations yourself. Ask the user only when necessary, one action at a time, and wait for completion. Do not claim background work unless actually scheduled or running.
- Preserve existing local Content, saves, configuration and uncommitted work. Inspect before switching branches. No destructive reset/clean, deletion, paid service or major scope change without approval.
- Never merge into main without explicit user approval recorded in #3. Work on feature/test branches. Record shared-file change scope in #2 before editing LBInteractionSubsystem, LBWorldStateSubsystem, SkillTypes.h, LBSaveGame or shared HUD. Keep public APIs and save compatibility.
- C++ UTF-8 BOM; check UE 5.9 API against installed headers. UE Python HitResult uses to_tuple(). Avoid Windows macro conflicts and incomplete weak pointer types.
- Preserve vegetable harvest 9/6. Use the latest assigned scope in #2 for priorities.
- Report actual build/test results, blockers, decisions and remaining work in #2; test evidence in #5. Do not claim unexecuted tests passed. No credentials in commits or notes.


## 검증 운영 규칙 · 2026-12-18 적용

- 시작 시 브랜치·HEAD·로컬 변경과 #2·#3·#5 최신 지시만 확인한다. 기존 인수인계와 전체 로그 반복 조회를 줄인다. 같은 코드·자산·환경의 근거가 있으면 결과 링크를 재사용한다. 미커밋 변경도 범위에 넣는다.
- L1 변경분만 검사한다. 문서는 링크·경로, 코드는 연관 테스트만 선택한다. 업로드는 커밋과 변경 목록을 확인한다.
- L2 기능 묶음별 UE 빌드와 대표 플레이를 한 번에 한다. 실패하면 원인 수정 후 영향 구간만 재검사한다.
- L3 저장·삭제·이전·복제·사망·승계·건물 ID 및 main 병합 전에는 복사본에서 관련 회귀와 복구 가능성을 확인한다. 검증 축소를 이유로 생략하지 않는다.
- 피티는 독립 검사, 덱스는 UE 통합과 플레이, 클로이는 고위험 변경 검토, 제미나이는 디자인·규격을 담당한다. 같은 검사를 여러 번 요청하지 않는다.
- 저장소 루트에서 python Tools/verify.py 뒤에 clock, life, art, way, scene, p65, all 중 하나를 지정한다. 범위는 직접 선택한다. MSVC 개발자 셸 또는 g++ 필요. 출력 임시 폴더의 VALIDATION.json과 checks.log는 로컬에 두고 실패 시 첫 원인과 주변만 공유한다. UE와 실제 플레이는 별도다.
- #5에 대상 SHA·로컬 차이·L등급·통과/실패/미실시·첫 오류·남은 작업을 짧게 남긴다. #2에는 결과 링크와 다음 행동만 남긴다. 정상 로그와 코드 전문은 올리지 않는다.

### 12월 18일 저녁 덱스 검증 순서

1. 집 PC의 미반영 맵·에셋과 세이브부터 보존한다. #44는 복제 작업 공간에서 확인한다. 무단 병합 금지.
2. P6.5 변경분의 독립 검사 근거가 없거나 로컬 차이가 있으면 p65 한 번. UE 5.9 빌드 후 Tests/P65의 README.md, WayId.md, GeminiEnvironment.md에서 해당 절차만 사용한다.
3. L2 기본 차양 → 시범 모델 및 실패 시 복귀 → 정전·발전기·복구를 묶는다. L3 복제 맵에서 ID 이동·중복과 기존 슬롯 복사본의 귀환·창고·수색·재접속을 확인한다. 미구현 계단·옥상은 미검증으로 기록한다.

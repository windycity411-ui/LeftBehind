# LeftBehind 작업자 공통 규칙 (Unity)

프로젝트는 `LeftBehind-Unity/`(Unity 6000.7.1f1)만 사용한다. 언리얼 버전은 브랜치 `archive/ue5-final`에 보존되어 있으며 더 이상 수정하지 않는다.

- 보고는 한국어로 소장님께. 진행 노트는 #48, 협의는 #2, 검증 근거는 #5, 아트는 #46.
- **main 병합은 소장님의 명시 승인(#3 기록) 후에만.** 작업은 기능 브랜치에서.
- 기존 세이브 호환 유지(SaveDataV2 additive 필드, 원자 복원·사전 검증). 저장 형식 변경 시 버전 갱신.
- 완료 기준(DoD): 게임 연결 + 저장/불러오기(구 세이브 포함) + 최소 UI + 단계별 테스트(`AllModulesTests`, `Verify*`) + `.meta` 커밋.
- 완료 보고에는 ① 실제 호출 경로(파일:함수) ② 실행한 테스트와 결과 ③ 하지 않은 것을 반드시 적는다. 실행하지 않은 테스트를 통과로 쓰지 않는다.
- 로컬 에셋·세이브·설정·미커밋 작업 보존. 파괴적 정리·삭제·유료 서비스·큰 범위 변경은 사전 승인.
- 실제 지명·상호·로고 사용 금지(가상 명칭). 자격 증명은 커밋·노트에 남기지 않는다.
- `ProjectSettings/`와 `Assets/Settings/`(URP)는 저장소에 포함됨(2026-12-23). 개인 설정 변경은 커밋하지 않는다.
- `LB_Bongdam_Blockout`·`LB_202_GardenLane` 씬은 손으로 다듬은 완성본이다. 씬 재생성 메뉴는 그 수정을 덮어쓰므로 필요할 때만 쓴다.
- 외부 무료 팩 원본은 `Assets/ThirdParty/`(git 제외)에 각자 둔다. 캐릭터 애니메이션: `Assets/ThirdParty/Quaternius/UniversalAnimationLibrary/UAL1_Standard.fbx`.
- 캐릭터: `LeftBehind/Characters/Setup Survivor Assets` → `Verify Character Appearance`. 유니티 휴머노이드는 +Z를 바라봐야 한다(Verify가 검사).

# 아트 작업 기준

- 창호·가구·음식·차량 등 보유 에셋부터 조합하고 부족한 형태만 제작한다. 도시 외곽은 실측 대비 약 30%를 목표로 한다. 문·계단·가구는 캐릭터 기준이며 모든 오브젝트에 일괄 축소를 적용하지 않는다. 제이미의 공용 12색과 무광에 가까운 표면을 따른다. 실제 지명·상호·로고를 노출하지 않는다.
- 202동 시범안은 폭 16m, 깊이 6.4m, 층고 3m의 5층이다. 현행 플레이 기준은 3개 진입 층, 층고 4.4m이다. 문턱 원점, 진입 방향, 복귀·창고·수색·계단 좌표, WayId 및 슬롯을 보호한다. 설계안과 현재 충돌 규격을 구분한다.
- 검색 예시 — 편의점은 식품과 진열대를 개별 검색한다. 저층부 창호는 window, doorframe, 계단은 stairs, 실외기는 detail-ac를 검색한다. 검색 결과의 태그는 이름 기반 후보이며 직접 형상과 축척을 확인한다.
- blender-skill은 kajisho5/blender-skill @ 66499f34952003fe5ab794c0886d300caebf76fa. Blender 실행 파일을 BLENDER 변수로 지정하고 scripts/info.py 모델경로 --compact 로 먼저 검사한다. 출력물은 별도 폴더에 보관하고 다시 읽어 확인한다.
- kevinpbuckley/unreal-engine-skills @ acb94992f1a16f0888628fb54791d84663805ea9 의 skills/core 아래 ue-importing-content, ue-asset-management, ue-master-material-authoring, ue-control-rig-and-ik를 각각 반입·참조·공용 머티리얼·리타기팅 지침으로 사용한다. UE 플러그인이 아니다.
- UE 5.9 반입은 복제 프로젝트에서 축·단위·UV·콜라이더·카메라·E/B 상호작용과 재접속을 검증한다. 저장과 건물 ID 관련 변경은 L3 검증한다. main 병합과 유료 구매에는 소장님 승인이 필요하다.
- 로컬 원본은 Toolkit과 나란한 Incoming 아래에 있다. 다른 PC는 같은 원본 ZIP을 준비하고 Toolkit 구조로 추출해야 미리보기 이외의 실제 모델을 쓸 수 있다. 로컬 인덱스와 검색 스크립트만으로 외부 파일을 자동 다운로드하지 않는다.

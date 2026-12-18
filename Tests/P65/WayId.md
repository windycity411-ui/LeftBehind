# 건물 ID 시험 · PR #44

신규 생성기는 원본 건물 박스에 LB_WAY_숫자 태그를 추가한다. 기존 LB_OSM_GENERATED 태그도 유지한다. 실내 5곳은 등록된 ID가 우선이며 ID가 없는 옛 박스만 좌표로 찾는다. 중복은 해당 실내 생성을 건너뛰고 원본을 남긴다.

1. 덱스 로컬 변경을 백업하고 복제 프로젝트에서 기존 레벨 이름 LB_Bongdam_Blockout을 유지한다. 맵 재생성은 필요 없다.
2. 이동 전에 원본 OSM_Building_1230233406 박스만 선택한다. UE Python 콘솔에서 아래 두 줄로 미리 본다.

~~~python
import runpy, unreal
preview = runpy.run_path(unreal.Paths.project_dir()+"Data/tag_existing_buildings.py")["run"]
preview()
~~~

3. 로그에 202동 → LB_WAY_1230233406 대응을 확인하고 선택을 유지한 채 preview(apply=True)를 실행한다. 재실행한 preview()는 0이어야 한다. 자동 저장하지 않는다.
4. 복제본에서 회전·크기를 유지하고 XY만 이동해 실내 5곳, 새 출입구, B 귀환, 창고, 수색, 지도와 복제 저장을 확인한다. 중복 태그 시험에서 202동만 실내 생성을 건너뛰는지 확인한다. 시험 후 복제본을 폐기하거나 변경을 되돌린다.
5. 이 단계는 실내 대상 선택만 바꾼다. 임의 회전·축소, 기존 월드 저장 위치와 대피 구역 자동 이전, 옥상은 아직 지원하지 않는다. 실제 UE 검증 전 원본에 적용하지 않는다.

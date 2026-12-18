# LEFT BEHIND | 제미나이 아트디렉터 가이드
2026-12-18 · 봉담 시범 구역 · UE 5.9 · 싱글플레이

**첫 작업은 캐릭터 1명과 202동 옥상 텃밭을 한 장면에 놓았을 때 비율과 분위기를 검토하는 일이다.** 다음 주 합류 시 먼저 후보와 작업 계획을 보고한다.

![최종 기준 그림 · 노란 재킷의 생존자와 봉담 옥상](./bongdam-survivor-village.png)

[원본 PNG](./bongdam-survivor-village.png) · [선정 기준 #37](./ART_DIRECTION.md) · [클로이의 후보 검토](https://github.com/windycity411-ui/LeftBehind/issues/2#issuecomment-7794297313) · [도구 비교 #40](https://github.com/windycity411-ui/LeftBehind/pull/40) · [로드맵 #42](https://github.com/windycity411-ui/LeftBehind/pull/42) · [진행 현황 #43](https://github.com/windycity411-ui/LeftBehind/pull/43)

## 제작 전 202동 호환성 시험

**현재 단계는 규격 검토다.** 색·실루엣과 소품 후보는 먼저 검토한다. 건물 양산 전에 무채색 모형으로 한 동의 왕복 동선을 확인한다.

### 1. 덱스가 기준 맵 확인

집 PC의 미반영 작업을 백업하고 기준 커밋, 레벨, 캐릭터 캡슐 크기, 계단 통과 조건, 카메라 거리와 기존 출입구 월드 좌표를 기록한다. 복제 맵과 복제 세이브를 사용한다.

[원격 LBInterior.cpp](https://github.com/windycity411-ui/LeftBehind/blob/pt/p6-variable-clock/Source/LeftBehind/Private/LBInterior.cpp) 기준으로 LB_OSM_GENERATED 태그와 중심 XY(축별 허용차 1cm)로 원본 박스를 찾는다. 원본 메시를 벽과 바닥에도 재사용하므로 이 박스의 메시를 직접 교체하지 않는다. 실내 깊이 1080, 폭 1200, 높이 440cm가 고정되어 있다.

|건물|WayId|안쪽 회전각|입구 측면 오프셋 cm|기존 생성 조건 cm|
|---|---|---|---|---|
|202동|1230233406|0°|-300|폭 > 1800, 깊이 > 1080|
|어반센터프라자|1230235028|180°|1640|폭 > 4480, 깊이 > 1080|

이는 기존 코드의 제한이다. 축소 후에는 WayId로 건물을 찾고 별도 출입구 기준점과 층별 실내 영역을 읽도록 연결 방식을 바꾼다. 기존 저장 키와 물자 이름을 유지한다. 대응 정보가 없는 건물은 기존 경로를 유지한다.

### 2. 제미나이 시범 납품 규격안

- 202동 한 동만 제작한다. 1층 출입구 바닥 중앙을 공통 원점으로 정한다. UE에서 +X는 실내 방향, +Z는 위, 100단위는 1m로 확인한다. 1m 기준 큐브를 별도 제출한다.
- 1층, 반복층, 계단, 옥상, 난간, 옥탑을 분리한다. 각 층의 바닥 높이와 수평 치수, 문 유효 폭·높이, 계단 폭과 단차를 cm로 제출한다. 건물 축소율을 문과 계단에 일괄 적용하지 않는다.
- 기준점 이름 제안은 Entry, Return, Supply, Locker, Bed, Visitor, Book, RoofEntry다. 기준점별 층과 로컬 XYZ, 회전각을 표로 동봉한다. 기존 게임이 이 이름을 자동 인식하지는 않는다.
- 작업 원본과 시험용 FBX, 치수표, 충돌 형상과 재질 목록을 별도 폴더에 묶는다. 캐릭터는 기존 플레이어에 맞춘 시험용 스케일과 걷기 동작부터 검증한다.

### 3. 통합 합격 조건

- 기존 박스와 새 건물이 이중으로 표시되거나 보이지 않는 벽이 생기지 않는다. 플레이어가 거리 → 1층 → 계단 → 옥상 → 거리로 왕복한다.
- 위층 가림, 난간 충돌, NPC 이동 경로, 옥상 화분 배치 가능 영역을 확인한다. 미구현 기능은 미검증으로 표시한다.
- 미니맵 발견과 방문, B 귀환, E 창고, 수색과 취침을 확인한다. 기존 슬롯 복사본과 신규 슬롯에서 재접속 후 물자 중복·유실과 벽 안 스폰이 없어야 한다.
- 통과 후 어반센터프라자에 같은 절차를 적용한다. 실패하면 원본 경로로 복귀하고 치수표와 실패 화면을 남긴다.

## 어떤 모습을 살릴까

- **B 캐릭터와 배경** — 부드러운 스타일라이즈드 3D. 머리와 옷은 큰 덩어리로 잡는다. 등 뒤에서 재킷, 배낭, 손에 든 도구가 구분되어야 한다. 노란 재킷은 첫 비교용이다.
- **C 생활 소품** — 단순한 면과 색으로 화분, 물뿌리개, 수확 상자의 쓰임을 보여준다. 캐릭터와 같은 빛과 접지 그림자를 적용한다.
- **봉담** — 한글 간판, 동 번호, 발코니, 빛바랜 외벽을 살린다. 방치된 골목의 덩굴과 주민이 관리하는 옥상 작물을 대비시킨다. 따뜻한 햇빛과 푸른 그늘을 함께 쓴다.
- 시범 팔레트 제안은 재킷 황토색 #E4AC46, 잎 녹색 #77985E, 외벽 크림색 #E4DAC4, 그림자 청회색 #607989이다. 원본에서 추출한 값은 아니다.
- [캐릭터와 거리](https://github.com/windycity411-ui/LeftBehind/blob/98a7878e208c3f11e7e9051ff3a865eb78265eed/docs/design/references/the-cube-1-1024x576.webp)와 [도시 공동체](https://github.com/windycity411-ui/LeftBehind/blob/98a7878e208c3f11e7e9051ff3a865eb78265eed/docs/design/references/the-cube-4-1024x576.webp)는 #34 내부 참고 자료다. 시점과 생활감만 참고하고 외부 공유, 복제, 게임 삽입은 하지 않는다. 크기와 화풍은 이 가이드와 #37을 우선한다.

## 에셋 후보와 비교 순서

아래는 제작사 페이지로 연결되는 후보 목록이다. 모델 파일은 동봉하지 않았다. 무료판에 포함된 파일과 사용 조건을 먼저 확인한다.

|순서|후보|확인할 점|
|---|---|---|
|1|[Quaternius Universal Base Characters](https://quaternius.com/packs/universalbasecharacters.html)|일반형과 청소년형 체형, 헤어, 배낭과 재킷 조합 비교. 기본 모델에 의상과 가방이 포함되는지 별도 확인|
|2|[Universal Animation Library](https://quaternius.com/packs/universalanimationlibrary.html) · [Library 2](https://quaternius.com/packs/universalanimationlibrary2.html)|걷기·달리기·물건 줍기·농사 후보 확인. UE 리타기팅 후 발 미끄러짐과 손 위치 검사|
|3|[Kenney Furniture Kit](https://kenney.nl/assets/furniture-kit) · [Survival Kit](https://kenney.nl/assets/survival-kit)|실내 가구와 생존 소품을 먼저 비교하고 없는 농기구는 별도 제작|
|4|[Quaternius Downtown City MegaKit](https://quaternius.com/packs/downtowncitymegakit.html)|창호와 외벽 모듈 참고. 한국식 저층 상가에 맞춰 재구성|
|5|Kenney City Kit [상업](https://kenney.nl/assets/city-kit-commercial) · [주택](https://kenney.nl/assets/city-kit-suburban) · [산업](https://kenney.nl/assets/city-kit-industrial) · [Car Kit](https://kenney.nl/assets/car-kit)|거리 배경과 차량의 면 밀도 및 색 통일|
|6|[한국 다세대 주택](https://sketchfab.com/3d-models/korean-multi-family-housing-lowpoly-90edbd3d21d74288876bb812a0ebd164) · [구축 아파트](https://www.fab.com/listings/aeb3373c-f625-4d7d-bd21-0870fa388de6)|발코니·입면 비율 참고. 실제 반입 전 저작자 표시와 비용 확인|

개별 주소가 바뀌면 [Kenney 목록](https://kenney.nl/assets)에서 팩 이름으로 검색한다. Polyfork와 Sand3D는 #40 검토 후보이며 Polyspoon은 조건 확인 전 보류한다.

## 건물 제작 기준

1. 실제 봉담의 랜드마크와 도로 연결 관계를 유지한다. 외곽 가로·세로는 각각 실제의 1/3 이하를 목표로 한다. 출입문과 계단은 캐릭터 기준을 유지한다. 공간이 부족하면 방 수를 줄인다.
2. 아파트는 4~5층, 일반 상가는 2~3층으로 계획한다. 202동은 5층, 어반센터프라자는 3층으로 시범 비교한다.
3. 실외 → 출입구 → 계단 → 최상층 → 옥상까지 끊기지 않는 경로를 설계한다. 바닥·외벽·천장·계단·옥상·난간·옥탑을 분리해 위층 숨김과 NPC 이동을 시험한다.
4. 옥상에는 텃밭·태양광·빗물 수집·가구를 둘 빈 공간을 확보한다. 기존 건물 ID, 입구, 물자, 지도 좌표는 덱스와 대조한다.

## 첫 보고와 작업 경계

- 첫 보고에 후보별 채택·보류 근거, 무료판 범위, 빠진 의상과 소품, 예상 수정 작업을 적는다. 확인하지 못한 항목은 미확인으로 남긴다.
- 시범 제작 시 3인칭 낮·야간, 옥상 위에서 본 배치, 계단 단면을 제출한다. 플레이 거리에서 물뿌리개와 수확 상자가 구분되는지 확인한다. UE에서 검증한 항목과 Blender 미리보기를 구분한다.
- 반입할 때 팩명, 원작자, 원본 URL, 판본, 라이선스 파일, 수정 내용, 표시 문구, 재배포 가능 여부를 기록한다. 유료 구매는 소장님 승인 후 진행한다.
- 별도 작업 사본과 아트 브랜치를 사용한다. 덱스 로컬 변경 확인 전 기존 맵·에셋을 덮어쓰지 않는다. 게임 통합은 덱스와 조율한다.

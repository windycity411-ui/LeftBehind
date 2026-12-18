# LeftBehind 에셋 출처 및 라이선스 대장 (`ASSET_SOURCES.md`)

최종 갱신: 2026-12-18 · 담당: 제이미(제미나이)

## 운영 원칙
1. **무료 CC0 우선**: 외부 에셋은 상업 이용·수정이 자유로운 `CC0 1.0` 팩을 우선 채택하고, 반입 시 원본 폴더(`Content/ThirdParty/<Vendor>/<PackName>/`)에 라이선스 사본을 동봉한다.
2. **출처 표기(`CC BY`) 관리**: `CC BY` 에셋을 실제 게임에 임포트할 경우 본 문서의 **표시 문구** 열을 인게임 크레딧과 배포 문서에 반드시 반영한다.
3. **유료 구매 및 실사 금지**: 유료 팩 구매는 소장님 사전 승인 전 진행하지 않는다. 실사(Photoreal PBR) 에셋 및 저작권 미확인 레퍼런스는 비율·디테일 참고만 허용하며 프로젝트 반입을 금지한다.

---

## 1. 채택·검증 대상 외부 에셋 (CC0 / 조건부 무료)

| 구분 | 팩 / 에셋명 | 원작자 | 원본 URL | 판본 / 상태 | 라이선스 | 표시 문구 (크레딧) | 재배포·수정 조건 | 무료판 범위·누락 및 수정 계획 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 캐릭터 | Universal Base Characters | Quaternius | https://quaternius.com/packs/universalbasecharacters.html | Free판 (반입 검증 대기) | CC0 1.0 | 표기 불필요 | 상업 사용·수정 가능 (원본 팩 단독 재판매 금지) | 남녀×히어로/일반/십대 6체형, 헤어 20종. **배낭·재킷 분리 메시 포함 여부는 원본 파일 열람 전 미확인** → 미포함 시 소켓 부착용 로우폴리 별도 제작 |
| 애니메이션 | Universal Animation Library 1 & 2 | Quaternius | https://quaternius.com/packs/universalanimationlibrary.html / https://quaternius.com/packs/universalanimationlibrary2.html | Free GLB (반입 검증 대기) | CC0 1.0 | 표기 불필요 | 상업 사용·수정 가능 | 합계 250+ 동작(UAL2 농사·생존 포함). UE 5.9 IK Retargeter 1회 설정 후 발 미끄러짐·손 위치 검증 필요 |
| 실내·생존 소품 | Furniture Kit / Survival Kit | Kenney | https://kenney.nl/assets/furniture-kit / https://kenney.nl/assets/survival-kit | 최신 공개판 (검증 대기) | CC0 1.0 | 표기 불필요 | 상업 사용·수정 가능 | 가구 140종·생존 소품 80종. 단색 톤이 강하므로 `ART_DIRECTION.md` 공용 12색 팔레트 머티리얼로 치환. 누락된 한국형 농기구는 자체 제작 |
| 도시·차량 소품 | City Kit (Commercial / Suburban / Industrial) · Car Kit | Kenney | https://kenney.nl/assets/city-kit-commercial 외 3종 | 최신 공개판 (검증 대기) | CC0 1.0 | 표기 불필요 | 상업 사용·수정 가능 | 거리 소품·차량 면 밀도 비교 후 공용 12색 팔레트 머티리얼 적용 |
| 배경 창호 참고 | Downtown City MegaKit (Free) | Quaternius | https://quaternius.com/packs/downtowncitymegakit.html | Free판 (참고·부분 활용) | CC0 1.0 | 표기 불필요 | 상업 사용·수정 가능 | 무료판은 전체의 60~70%(창문 실내 셰이더·마모·단순 충돌은 `$15` Source판 전용 → 유료 구매 보류, 창호 모듈 비율 참고 중심) |
| 다세대 참고 후보 | Korean_multi-family housing lowpoly | clon6767 | https://sketchfab.com/3d-models/korean-multi-family-housing-lowpoly-90edbd3d21d74288876bb812a0ebd164 | 미반입 (비율 참고 후보) | **CC BY 4.0** | `"Korean_multi-family housing lowpoly" by clon6767 (Sketchfab), licensed under CC BY 4.0` | 출처·변경 여부 표기 필수 | 712 tris. 실제 `Content/` 반입 시 크레딧 등록 필수(현재는 비율 참고만 수행) |

---

## 2. 제작 보조 도구 (`#40` 검토 확정)

| 도구명 | 용도 | 라이선스 / 조건 | 채택 상태 |
| --- | --- | --- | --- |
| Blender + Python (`blender_build_pilot_202.py`) | 한국식 아파트(`202동`)·상가(`어반센터프라자`) 모듈 및 누락 소품 직접 제작 | GPL (도구) / 산출물 FBX·GLB·OBJ 자체 저작권 | **주력 채택** (비용 0원) |
| Sand3D | Blender Python → GLB 보조 생성 | Apache-2.0 | **보조 채택** (UE 5.9 임포트 규격 검수 병행) |
| Polyfork | 로우폴리 소품 검색·색상 조정 | 에셋별 상이 (`CC BY 4.0` 확인분만 허용) | **조건부 보조** (독점 라이선스 에셋 반입 금지) |
| Polyspoon | 절차적 모델링 | 출처·라이선스 미확인 | **보류** (조건 확인 전 사용 금지) |

---

## 3. 자체 제작 에셋 (`Content/LBArt/` 예정)

| 묶음명 | 포함 에셋 | 제작자 | 라이선스 | 상태 |
| --- | --- | --- | --- | --- |
| `Pilot202_Greybox_v1` | `SM_Ref_Cube_100cm`, `SM_202_1F_Body`, `SM_202_1F_Canopy`, `SM_202_TypFloor_Body`, `SM_202_FloorSlab`, `SM_202_Stair_Flight`, `SM_202_Roof_Slab`, `SM_202_Roof_Parapet`, `SM_202_Roof_Penthouse` | 제이미(제미나이) | 프로젝트 자체 저작물 | 시범 규격 완료 (`PILOT_202_SPEC.md`, UE 5.9 동선 검증 대기) |
| `Pilot202_RooftopProps_v1` | `SM_Prop_TerracottaPot`, `SM_Prop_WateringCan`, `SM_Prop_HarvestCrate`, `SM_Ref_CharProxy_176cm` | 제이미(제미나이) | 프로젝트 자체 저작물 | 시범 모델 생성 완료 (3인칭 플레이 거리 가독성 검증 대기) |

---

## 4. 내부 참고 전용(반입 금지) 및 단계적 제거 목록

- **반입·배포 금지 (비율·시점 내부 참고 전용)**
  - `docs/design/references/the-cube-1-1024x576.webp`, `the-cube-4-1024x576.webp` (`#34` 내부 기획 참고 전용, 외부 공유·복제·게임 삽입 금지)
  - Fab 한국 배경 팩 (`ELVIS Old korean apartment pack 01`, `DanStudios Korean Residential Alley`, `Seoul Streets 3D Pack`): 실사 화풍 충돌 및 유료 항목이므로 이미지·비율 참고로만 한정
- **단계적 제거 대상 (로컬 `Content/` 기존 실사 샘플)**
  - `/Game/MilitaryTrench`, `/Game/DerelictCorridor`, `/Game/MS` (`MSPresets`, `Megascans` 계열): B+C 스타일 에셋으로 대체 완료되는 구역부터 순차 제거 (덱스 로컬 레벨 참조 확인 후 안전 교체)

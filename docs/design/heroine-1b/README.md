# LeftBehind 주인공(1-B) 수채화 로우폴리 & Unity URP 셰이더 (#50)

초창기 영상 캐릭터(`LeftBehind-Wide.png` / `LeftBehind-Wide-3D.png`)를 기준으로 스타일 3종 비교 → `1-B(애니메이션 + 수채화 감성 로우폴리)` 확정 → 3면 턴어라운드/가방 분리 본체 제작 → Blender 5.3 Phase 2 블록아웃 → Unity URP 수채화 셰이더 및 테스트 씬 도구까지 정리했습니다.

---

## 1. 스타일 비교 (정면 단독 A-포즈)

| 1번: 후보정 로우폴리 | 1-B번: 애니메이션 + 수채화 로우폴리 |
|---|---|
| ![1번](character_type1_lowpoly.jpg) | ![1-B번](character_type1b_anime_watercolor.jpg) |

| 2번: 3D 애니메이션 | 3번: 세미리얼 PBR |
|---|---|
| ![2번](character_type2_3d_anime.jpg) | ![3번](character_type3_semireal_pbr.jpg) |

---

## 2. 모델링용 레퍼런스 (`1-B` 채택안)

- **3면 턴어라운드 (정면 / 우측면 / 후면):**
  ![1-B 턴어라운드](character_type1b_turnaround.jpg)
- **가방 분리 본체 (리깅·웨이트 작업용):**
  ![1-B 가방 분리 본체](character_type1b_no_backpack.jpg)

---

## 3. Blender 5.3 Phase 2 블록아웃 (`CH_Heroine`)

- **규격:** 키 `1.56 m`, Z-up / `-Y` 정면, 발바닥 `z = 0` 접지
- **폴리곤:** `53 Objects` / `1,412 Verts` / `2,612 Tris`
- **파일:** `blender/CH_Heroine_master.blend`, `blender/CH_Heroine_blockout.glb`, `blender/02_blockout.py`, `blender/render_review.py`

| 정면 | 우측면 | 후면 | 쿼터뷰 |
|---|---|---|---|
| ![정면](blockout_front.png) | ![측면](blockout_side.png) | ![후면](blockout_back.png) | ![쿼터뷰](blockout_threequarter.png) |

### Phase 3 전 보정 예정 항목
1. **가방 별 장식 위치:** 후면 기준 왼쪽 하단(`+X`) → 턴어라운드 기준 우측 하단(`-X`)으로 이동
2. **앞쪽 백팩 스트랩 노출:** `StrapFront`를 `-Y` 방향으로 `0.02~0.03 m` 전방 오프셋
3. **골반–허벅지 상단 턱:** 전환 폭 정리
4. **신발 윗부분–밑창 간격:** `Sneaker` 하단을 `Sole`과 살짝 겹치게 하향 조정
5. **손목–소매 연결 & 앞머리 정리**

---

## 4. Unity URP 수채화 셰이더 패키지

위치: `LeftBehind-Unity/Assets/Game/Rendering/` (기존 파일 수정 없음)

- `LB_WatercolorLowPoly.shader` (`LeftBehind/URP/Watercolor Low-Poly`)
- `Textures/LB_WatercolorPaper_512.png` (512×512 seamless Cold-Press 수채화지 입자)
- `Editor/LBWatercolorMaterialTool.cs` (원클릭 프리셋/일괄 변환/테스트 씬 생성)
- `Preview/CH_Heroine_blockout.fbx` (Unity 축 `-Z forward / Y up`)
- `README.md` (세부 설정 가이드)

### Unity 실행 방법
상단 메뉴 **`LeftBehind → Rendering → 3. Open CH_Heroine Watercolor Test Scene`** 클릭.

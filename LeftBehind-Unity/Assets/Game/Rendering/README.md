# LeftBehind URP 수채화 로우폴리 셰이더 (`1-B` 톤)

`LeftBehind-Unity`(Unity 6000.7.1f1 / URP)에서 **1-B번(애니메이션 + 수채화 감성 로우폴리)** 룩을 재현하기 위한 추가 폴더입니다. 기존 스크립트나 에셋은 건드리지 않습니다.

## 구성 파일
- `LB_WatercolorLowPoly.shader` — `LeftBehind/URP/Watercolor Low-Poly`
  - **ForwardLit:** 소프트 툰 램프 + 쿨톤 그림자 워시(`_ShadowTint`) + 프레넬 물감 테두리(`_EdgeDarken`) + Screen/UV 수채화지 입자(`_PaperTex`) + 하단 먼지 그라데이션(`_DustColor`) + Fog
  - **GraphiteOutline:** 얇은 흑연/갈색 Inverted Hull 외곽선 (`SRPDefaultUnlit`, `_OutlineWidth = 0`이면 끔)
  - **ShadowCaster / DepthOnly / DepthNormals:** URP 실시간 그림자 및 SSAO 호환
- `Textures/LB_WatercolorPaper_512.png` — 타일링 가능한 무봉(seamless) Cold-Press 수채화지 입자 텍스처
- `Editor/LBWatercolorMaterialTool.cs` — 원클릭 프리셋 머티리얼 생성 + 선택 오브젝트 일괄 변환 유틸리티 (원본 머티리얼 보존, Undo 지원)

## 빠른 적용 방법 (권장)
1. Unity 상단 메뉴 **`LeftBehind → Rendering → 3. Open CH_Heroine Watercolor Test Scene`** 실행 (즉시 미리보기 씬 생성)
   - `Preview/CH_Heroine_blockout.fbx`를 불러와 모든 파츠의 원래 색상을 유지한 채 `LB_WatercolorLowPoly.shader` + 수채화지 입자 + 얇은 흑연 외곽선을 적용한 `Preview/LB_WatercolorTestScene.unity`를 엽니다.
2. 기존 씬 프리셋 생성: **`LeftBehind → Rendering → 1. Setup Watercolor Paper & Preset Materials`** 실행
   - `LB_WatercolorPaper_512.png`를 자동으로 Linear(sRGB 해제) / Repeat / 무압축으로 설정하고, `Materials/Mat_LB_Watercolor_Character.mat` 및 `Mat_LB_Watercolor_World.mat`를 생성합니다.
3. Hierarchy에서 덱스 맵(건물/도로/프롭 루트) 또는 캐릭터를 선택한 뒤 **`LeftBehind → Rendering → 2. Convert Selected Renderers to Watercolor`** 실행
   - 기존 `_BaseColor` / `_BaseMap` 텍스처를 그대로 유지한 복제 머티리얼(`Materials/Converted/WC_*.mat`)을 만들어 교체합니다. **원본 머티리얼은 수정하지 않으며 Ctrl+Z로 되돌릴 수 있습니다.**

## 수동 적용 방법
1. Unity 에디터에서 Material을 새로 만들고 Shader를 `LeftBehind/URP/Watercolor Low-Poly`로 지정합니다.
2. `Paper Grain Texture` 슬롯에 `Textures/LB_WatercolorPaper_512.png`를 연결합니다.
   - 텍스처 임포트 설정: **sRGB 해제(Linear)**, **Wrap Mode = Repeat**.
3. 권장 시작값:
   - **캐릭터용:** `Ramp Center = 0.08`, `Ramp Softness = 0.28`, `Paper Strength = 0.12`, `Dust Strength = 0.28`, `Outline Width = 0.0035`, `Use World Y = Off`
   - **건물/도로/프롭용:** `Outline Width = 0.0` (또는 `0.002`), `Use World Y = On`, `Dust Start Y = 0`, `Dust End Y = 1.8`, `Paper Strength = 0.10`
4. **URP Volume 추천:**
   - **SSAO** (Renderer Feature): Intensity `0.45 ~ 0.65`, Radius `0.3 ~ 0.5`
   - **Tonemapping:** `ACES`
   - **Split Toning:** Shadows 차분한 슬레이트 블루(약간), Highlights 아주 옅은 웜 아이보리

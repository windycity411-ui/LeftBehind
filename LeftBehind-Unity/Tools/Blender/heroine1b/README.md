# 1-B 주인공 모델 파이프라인 (클로이, 2026-12-23)

설정화 `docs/design/heroine-1b/character_type1b_turnaround.jpg` → 3D 모델.

1. `generate.py` — 소장님 PC의 ComfyUI 포터블 + Hunyuan3D-2mv(텐센트, 로컬·무료)로 정면/좌/뒤/우 4장 → 형태 GLB. 좌우 배치 A/B 두 안을 만들고 B안 채택.
2. `s1_clean.py` — 정리, 높이 1.55m·발바닥 z=0, 약 2.7만 삼각형으로 축소.
3. `s2_uv.py` — 삼각화 + Smart UV.
4. `s3_proj.py` + `rast.c` — 4방향 설정화를 가려짐(깊이) 검사와 함께 투영해 2048 텍스처 베이크. 배경 흰색 번짐 방지 포함.
5. `s4_mat.py` — 재질 연결(미리보기 렌더 옵션).
6. `s5_rig.py` — Quaternius Superhero_Female 뼈대를 설정화 관절 위치에 맞춰 옮기고 자동 가중치.
7. `s7_export.py` — survivor와 같은 규칙(+π 회전, -Z forward/Y up)으로 FBX 내보내기 → 유니티에서 +Z.

유니티: `LeftBehind/Characters/Setup Heroine 1B (Protagonist)` → 휴머노이드 아바타, LB_Toon 재질, 모델 세트의 `protagonistModel` 지정.
스크립트 경로는 작업 컨테이너 기준(/home/claude/...)이라 다시 돌릴 때 경로를 맞춰야 함.

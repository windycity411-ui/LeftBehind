---
name: leftbehind-assets
description: Search and reuse LeftBehind’s local Kenney and Quaternius asset packs, find animation clips, compare preview dimensions, and stage Blender or UE candidates with textures and licenses. Use for LeftBehind art requests, including Korean searches for existing props, architecture, characters and animation.
---

# LeftBehind 에셋 활용

- 먼저 기존 라이브러리에서 후보를 찾는다. 같은 PC에서는 `%USERPROFILE%\Documents\Codex\LeftBehind-Assets\Toolkit\Catalog.html`을 연다. 다른 위치는 환경 변수 LB_ASSETS에 Toolkit 경로를 지정한다.
- Python 3.10 이상에서 이 스킬 폴더 기준으로 `python scripts/find.py 창문 --limit 8`, `python scripts/find.py --pack furniture bed`, `python scripts/find.py walk --json`을 실행한다. 검색어는 AND 조건이다. 별도 설치본은 references/assets.json으로 검색할 수 있다.
- 정확한 ID를 선택해 `python scripts/find.py <ID> --stage <새 작업 폴더>`로 GLB 또는 glTF와 외부 버퍼·텍스처·라이선스를 함께 복사한다. 같은 ID의 기존 폴더는 덮어쓰지 않는다. 실제 파일은 Toolkit/library에 있어야 한다. 모델별 FBX 경로는 목록의 fbx 필드로 확인한다. FBX의 재질은 별도 확인한다.
- 렌더는 형태 비교용이다. size는 Blender 임포트 직후 축 정렬 경계 상자 XYZ(m), tris는 임포트한 메시의 삼각형 수다. 애니메이션은 파일별 정지 화면이며 clips에서 동작을 찾는다. 원본 ZIP과 library를 보존한다.
- 소장님과 제이미에게 후보 ID, 용도, 수정할 부분, 라이선스와 검증 범위를 알려준다. 실제 채택 시 ASSET_SOURCES.md에 기록한다. 프로젝트별 기준과 도구 버전은 references/workflow.md를 확인한다.

# LeftBehind · 제이미와 덱스의 공용 에셋 목록

## 바로 보기
- 이 폴더의 Preview.html은 13개 팩의 축소 미리보기를 내장한다. GitHub에서 Download raw file로 저장해 웹 브라우저로 열면 오프라인에서 검색 및 찜이 가능하다. HTML 파일은 GitHub 코드 뷰에서 실행되지 않는다.
- 소장님 PC에서는 파일 탐색기에 `%USERPROFILE%\Documents\Codex\LeftBehind-Assets\Toolkit`을 입력하고 Catalog.html을 연다. 이쪽은 고해상도 썸네일 및 library 상대 경로를 사용한다.
- 창문, 실외기, 계단, 침대, 식품, Walk_Formal_Loop를 검색하거나 팩 필터를 사용한다. 상세 화면에서 ID를 복사한다. 찜은 브라우저에만 저장되므로 협의 시 ID를 공유한다.
- 962개 GLB/glTF 파일을 기준으로 한다. 같은 모델의 변형·애니메이션 파일을 포함하므로 고유 모델 수와 다르다. FBX는 이름이 일치하는 후보 경로다. 지오메트리나 머티리얼의 동등성을 뜻하지 않는다.
- 로컬 원본은 Incoming에 보존했다. library의 캐릭터 두 파일에서 누락된 눈·머리 노멀맵 이름은 같은 폴더 PNG의 별칭 복사본으로 맞췄다. 별도 PC에서는 소장님 PC Toolkit/library 사본이 있어야 실제 모델을 꺼낼 수 있다.

## 스킬
같은 PC 공용 경로는 `%USERPROFILE%\.agents\skills`이다. 새로운 세션에서 목록을 새로 읽거나 leftbehind-assets/SKILL.md를 직접 참고한다. 다른 PC에서는 이 폴더의 leftbehind-assets만 복사해도 Python 3.10 이상으로 카탈로그 검색이 가능하다. 폴더명과 SKILL.md가 중복될 때는 기존 사본을 확인한다.

```powershell
python leftbehind-assets/scripts/find.py 창문 --pack modular --limit 4
python leftbehind-assets/scripts/find.py walk --json
python leftbehind-assets/scripts/find.py 9201a68f343e --stage ./Review
```

마지막 명령은 library가 있는 PC에서 사용한다. 외부 파일을 포함하는 glTF는 이 명령으로 복사해야 텍스처·버퍼·라이선스를 함께 가져온다. 경로가 다르면 환경 변수 LB_ASSETS에 library 상위 Toolkit 폴더를 지정한다.

- [Blender 스킬](https://github.com/kajisho5/blender-skill/tree/66499f34952003fe5ab794c0886d300caebf76fa)에서 Blender 5.3.1 환경 진단, 202동 GLB 분석, 창호 검사 확인. Codex용 로컬 설명을 단축하고 version을 metadata로 옮겼다. 선택 도구 gltf-transform, ktx는 미설치.
- [UE 5.9 스킬](https://github.com/kevinpbuckley/unreal-engine-skills/tree/acb94992f1a16f0888628fb54791d84663805ea9/skills/core) 중 ue-importing-content, ue-asset-management, ue-master-material-authoring, ue-control-rig-and-ik를 사용한다. UE 에디터 플러그인 설치나 실제 반입 검증은 포함하지 않는다.
- 출처는 Kenney 9팩과 Quaternius Standard 4팩이다. 각 파일의 license 필드는 해당 팩에서 확인한 CC0 문서 경로다. 모델·원본 ZIP과 제3자 스킬 본문은 이 브랜치에 포함하지 않는다. [팩별 목록](https://github.com/windycity411-ui/LeftBehind/issues/46#issuecomment-7837649890)

# 테루 이미지 작업 안내

페이지를 넘기는 손그림 이야기 게임의 이미지 작업용 문서임. 이 문서와 `samples/`만 보고 작업을 시작할 수 있게 정리함. 전체 컨셉은 [#54](https://github.com/windycity411-ui/LeftBehind/issues/54)에 있음. 효과음은 [SOUND.md](SOUND.md)를 봄.

## 1. 한눈에 보기

- 아이 **테루**가 어른이 떠난 집에서 혼자 밥 짓는 법을 배우고, 더 작은 아이 **민지**를 돌보게 되는 이야기임
- 평소 화면은 흑백 손그림이며 **움직임**. 중요한 장면에서 화면을 문지르면 색이 있는 수채화로 바뀌고 **멈춤**
- 화풍은 소장님이 좋다고 하신 방향이며 **최종 확정은 아님**

## 2. 샘플

![표정표](samples/expressions.png)

| 장면 | 움직임 | 내용 |
|---|---|---|
| 1장 조용한 집 | ![1장](samples/ch01_quiet_house.gif) | 창문 쪽으로 걸어가 올려다보고 돌아옴 |
| 6장 첫 밥 | ![6장](samples/ch06_first_rice.gif) | 냄비 앞을 서성임. 연기가 나면 물러나 바라보다가 고개를 푹 숙이고 느리게 돌아감 |
| 8장 밥상 | ![8장](samples/ch08_table.gif) | 민지가 찡그림. 테루가 눈을 살짝 내리깖. 민지가 그걸 보고 다시 먹음. 둘이 웃음 |

**12장 가족사진.** 1챕터에서는 눈물이 고이듯 흐려짐. 문지르면 눈물을 닦은 것처럼 잠깐 또렷해졌다가 다시 흐려짐. 챕터가 지날수록 덜 흐려지고, 마지막 챕터에서는 선명하게 보임.

| 1챕터: 흐려짐 | 1챕터: 닦으면 잠깐 보임 | 마지막 챕터 |
|---|---|---|
| ![흐려짐](samples/ch12_photo_1_tears.jpg) | ![닦음](samples/ch12_photo_2_wiped.jpg) | ![선명](samples/ch12_photo_3_last.jpg) |

흐림은 프로그램에서 입히는 효과임. **회화 이미지는 흐리게 만들지 않고 선명하게 저장함.** 사진 속 인형 가족은 예시이며, 실제로는 플레이어의 사진이 들어감.

| 파일 | 용도 |
|---|---|
| `samples/teru_room_jamie.png` | **화풍 기준.** 제이미가 그린 원본 |
| `samples/expressions.png` | 테루와 민지의 표정 기준 |
| `samples/ch*.png` | 장면별 정지 화면 |
| `samples/layers/` | 원본에서 오려낸 머리(눈 없음), 몸통, 빈 방. 시험용이라 빈 방 바닥에 메운 자국이 있음 |

냄비, 밥상, 밥그릇, 리본, 표정은 움직임을 보려고 임시로 그린 것임. **새 그림으로 바꿔야 할 대상**이며 똑같이 따라 그릴 필요는 없음.

## 3. 지켜야 할 것

- 테루: 둥근 머리, 점 두 개로 된 눈, 종 모양 천 몸통, 물결 밑단, 목에 짙은 끈과 작은 매듭. 코·머리카락·팔·다리 없음
- 입은 찡그릴 때처럼 꼭 필요한 순간에만 그림
- 민지: 테루와 같은 모양, 더 작은 크기, **머리에 리본**
- 바닥에 서 있음. **매달린 모습이나 줄은 그리지 않음**
- 표정은 과하지 않게 함. 눈물, 땀방울, 과장된 입 모양은 쓰지 않음
- 손그림은 흑백만 사용함. 색은 회화에만 나옴
- 엄마는 손과 소매만 나옴. 엄마와 아이의 얼굴은 그리지 않음
- 그림 안에 글자, 로고, 실제 상호를 넣지 않음. 기존 캐릭터와 닮은 모습도 피함

## 4. 작업 순서

**1차만 먼저 진행함.** 결과를 소장님이 보신 뒤 2차로 넘어감.

| 순서 | 파일 | 함께 넣을 참고 그림 |
|---|---|---|
| 1-1 | `teru_ref.png` 테루와 민지 표정표 | `teru_room_jamie.png`, `expressions.png` |
| 1-2 | `p04_doodle.png` 책상과 덮인 일기장 | `teru_room_jamie.png` |
| 1-3 | `p04_paint.png` 같은 책상의 수채화, 펼쳐진 일기장 | 방금 만든 `p04_doodle.png` |
| 2차 | 6장 부엌, 8장 밥상, 나머지 장 | 확정된 `teru_ref.png`와 해당 `ch*.png` |

- 가로 4:3, 2048×1536 이상, PNG. 도구가 4:3을 지원하지 않으면 더 넓게 만들고 양옆을 여백으로 비움
- 같은 장의 손그림과 회화는 **구도와 물건 위치가 같아야** 함. 문지를 때 두 그림이 겹쳐 보이기 때문임
- 손그림은 배경, 캐릭터, 움직이는 물건을 **따로** 저장함(캐릭터와 물건은 투명 배경). 회화는 한 장으로 저장함

## 5. 프롬프트

참고 그림을 함께 첨부하고 아래 문장을 그대로 사용함.

**1-1. 표정표**

```
Use the attached drawing as the exact style and character reference. Draw a character sheet on plain white paper, same black ink line and light grey watercolor wash, black and white only.
Top row, the larger doll: standing upright on the ground, round blank head, two small dot eyes, short bell-shaped cloth body with a wavy hem, a dark cord tied at the neck with a small knot. Five versions: eyes open; eyes closed; eyes gently lowered, looking down; head bowed low in disappointment with eyes lowered; softly smiling eyes.
Bottom row, a smaller doll of the same shape wearing a grey ribbon bow on top of its head. Five versions: eyes open; eyes closed; face scrunched up at a bad taste; looking sideways; softly smiling eyes.
Expressions are subtle. No nose, no hair, no arms, no legs, no tears, no strings, not hanging. No text, no labels.
```

**1-2. 4장 손그림**

```
Use the attached drawing as the exact style reference. A quiet empty room seen from the front, 4:3 landscape. A simple wooden desk in the center, a small bookshelf with a few plain books, a small picture frame with nothing visible inside, and one CLOSED diary lying in the middle of the desk. Slightly wobbly black ink line, soft light grey watercolor wash, irregular wash edges on the floor, textured white paper, lots of empty white space. Black and white only. No characters, no people, no text.
```

**1-3. 4장 회화**

```
Repaint the attached drawing as a delicate transparent watercolor. Keep exactly the same composition: the desk, bookshelf, frame and diary stay in the same positions and at the same size. The only change is that the diary is now OPEN, with faint unreadable pencil lines on its pages. Warm morning light from the side, soft wet-in-wet washes, visible paper grain, muted cream, honey yellow, soft olive and faded brick colors, unpainted white paper at the edges. A modest Korean home. The picture frame stays blurred. No people, no readable text.
```

**2차 공통: 손그림 장면**

```
Use the attached character sheet and scene as references. Same characters, same black ink line and light grey watercolor wash, black and white only, 4:3 landscape, lots of empty white space. [장면 설명]. Subtle expressions. No text, no strings, no tears.
```

- 6장: `The doll stands a step away from a small pot on a portable stove, dark smoke curling up, its head bowed low in disappointment`
- 8장: `Two dolls sit across a low round table with two bowls of burnt rice. The smaller one with the ribbon scrunches up its face; the larger one quietly lowers its eyes`

## 6. 올리는 방법

- 위치: 완성본은 `docs/design/teru/`, 작업 브랜치에서 PR
- 사용한 도구를 `SOURCES.md`에 기록함
- 결과는 #54에 댓글로 알림. main 병합은 #3에 소장님 승인이 기록된 뒤 진행함

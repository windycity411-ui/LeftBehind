# 테루 효과음 작업 안내

테루 이야기 12장에 들어갈 효과음 목록임. **지피티(피티)** 작업용이며, 이 문서만 보고 시작할 수 있게 정리함. 전체 컨셉은 [#54](https://github.com/windycity411-ui/LeftBehind/issues/54)에 있음.

## 1. 원칙

- **손그림은 작고 가까운 소리, 회화는 따뜻한 집의 소리.** 회화는 그림이 멈춰 있고 소리만 흐름
- **엄마의 목소리는 넣지 않음.** 대신 엄마의 글씨가 나올 때마다 같은 연필 소리가 남. 12장에서는 이 소리만 듣고도 엄마인 줄 알게 됨
- **이불 소리는 하나를 두 번 씀.** 10장에서 테루가 민지를 덮어줄 때와 엄마가 아이를 덮어주던 회화에서 똑같은 소리가 남
- **12장 가족사진이 나오면 모든 소리를 끔.** 3초 동안 고요하다가 연필 소리만 나고 그대로 끝남
- 2장에서 바랜 액자를 문지를 때는 문지르는 소리만 남
- 배경음악과 사람 목소리는 넣지 않음

## 2. 1차: 먼저 만들 소리 9종

공통 소리와 이미 움직임이 나온 6·8장의 소리임. 소장님이 들어 보신 뒤 2차로 넘어감.

| 파일 | 장 | 언제 | 길이 | 재생 |
|---|---|---|---|---|
| `sfx_page_turn` | 공통 | 다음 장으로 넘길 때 | 0.8초 | 한 번 |
| `sfx_rub_loop` | 공통 | 화면을 문지르는 동안 | 4초 | 반복 |
| `sfx_step_01~03` | 공통 | 테루가 한 걸음 뛸 때 | 0.2초씩 3개 | 한 번 |
| `sfx_pencil_mom` | 4·8·10·11·12장 | 엄마의 글씨가 나타날 때 | 3초 | 한 번 |
| `sfx_pot_boil` | 6·9장 | 밥이 끓는 동안 | 6초 | 반복 |
| `sfx_rice_burn` | 6장 | 검은 연기가 날 때 | 2초 | 한 번 |
| `sfx_cloth_sink` | 6장 | 테루가 고개를 푹 숙일 때 | 0.8초 | 한 번 |
| `sfx_burnt_bite` | 8장 | 탄 밥을 씹을 때 | 0.6초 | 한 번 |
| `sfx_spoon_bowl_01~02` | 8·9·12장 | 숟가락이 그릇에 닿을 때 | 0.4초씩 2개 | 한 번 |

## 3. 2차: 나머지 12종

| 파일 | 장 | 언제 | 길이 | 재생 |
|---|---|---|---|---|
| `amb_quiet_house` | 1·2·3장 | 빈 집이 보이는 동안 | 20초 | 반복 |
| `sfx_door_creak` | 3장 | 엄마 방 문을 살짝 열 때 | 1.5초 | 한 번 |
| `amb_mom_morning` | 4장 회화 | 책상 그림이 열리면 | 20초 | 반복 |
| `sfx_breaker_on` | 5장 | 두꺼비집을 올릴 때 | 0.4초 | 한 번 |
| `sfx_bulb_on` | 5장 | 노란 전구가 켜질 때 | 1.5초 | 한 번 |
| `sfx_knock_small` | 7장 | 민지가 문을 두드릴 때 | 1초 | 한 번 |
| `amb_mom_dinner` | 8장 회화 | 저녁상 그림이 열리면 | 20초 | 반복 |
| `sfx_bowl_down` | 8장 회화 | 엄마의 손이 밥그릇을 놓을 때 | 0.5초 | 한 번 |
| `amb_night` | 10장 | 밤 장면 동안 | 20초 | 반복 |
| `sfx_blanket_kick` | 10장 | 민지가 이불을 걷어찰 때 | 0.6초 | 한 번 |
| `sfx_blanket_pull` | 10장 손그림·회화 | 이불을 덮어줄 때 | 1.5초 | 한 번 |
| `sfx_pencil_teru` | 11장 | 테루가 첫 줄을 쓸 때 | 4초 | 한 번 |

9장은 새로 만들지 않고 냄비 소리와 숟가락 소리를 다시 씀.

## 4. 프롬프트

모든 소리에 아래 **공통 문장**을 붙이고, 그 뒤에 소리별 문장을 붙임. 한 번에 한 소리씩 만듦. 길이는 위 표를 따름.

**공통 문장**

```
Realistic, small, intimate foley recording. Warm and natural, recorded close in a quiet room. No music, no melody, no voices, no cinematic boom, no reverb tail, no cartoon effects.
```

**1차**

```
sfx_page_turn: A single thick paper page of an old picture diary turned slowly by hand, close and soft.
sfx_rub_loop: A fingertip gently rubbing textured watercolor paper in slow circles, dry and soft, even level so it loops.
sfx_step_01~03: One tiny light footstep of a small cloth doll landing on an old wooden floor, soft fabric thump, very quiet.
sfx_pencil_mom: An adult writing one short line with a pencil on paper, calm, steady, neat strokes, close.
sfx_pot_boil: A small pot of rice simmering on a portable gas stove, gentle bubbling, the lid rattling lightly.
sfx_rice_burn: Rice scorching at the bottom of a pot, a dry sizzle that rises a little and dies away, small and domestic, not alarming.
sfx_cloth_sink: A small piece of soft cloth sinking down and settling on a wooden floor, a tiny tired rustle, no voice, no breath.
sfx_burnt_bite: One small crunchy bite of burnt rice crust, dry and light, slightly funny, close.
sfx_spoon_bowl_01~02: A metal spoon lightly touching a ceramic rice bowl once, small and clear.
```

**2차**

```
amb_quiet_house: Room tone of an empty old apartment in the early morning, a faint wall clock ticking in another room, nothing else.
sfx_door_creak: An old wooden interior door opened slowly just a little, one small gentle creak, not scary.
amb_mom_morning: Warm quiet morning at home, a few sparrows outside the window, faint distant kitchen sounds from another room, no voices.
sfx_breaker_on: One firm mechanical click of an old household circuit breaker lever switched up.
sfx_bulb_on: An old incandescent bulb coming on with a soft tiny electrical hum that settles into silence.
sfx_knock_small: A small child knocking shyly on an apartment door, two light knocks.
amb_mom_dinner: A warm family kitchen in the evening, a stew bubbling quietly, a knife tapping softly on a wooden chopping board in the distance, no voices.
sfx_bowl_down: A full ceramic bowl of rice set down gently on a wooden table by a careful hand.
amb_night: Quiet summer night heard from inside a bedroom, soft crickets far outside, very calm.
sfx_blanket_kick: A sleeping child kicking off a light cotton blanket, one quick soft fabric rustle.
sfx_blanket_pull: A light cotton blanket pulled up slowly and tucked in gently, soft slow fabric sound.
sfx_pencil_teru: A small child writing slowly with a short pencil, clumsy uneven strokes with little pauses, close.
```

## 5. 도구

- 지피티의 **소리 생성 기능**(OpenAI 2026-12-24 발표)을 사용함. 효과음, 배경 소리, 연주곡을 만들 수 있음
- 유료 요금제(Go 이상)의 웹·데스크톱에서 순차 제공 중임. 챗GPT에서는 **워크(Work)에서 높은 추론 수준**으로, 코덱스에서는 바로 요청함. 인스턴트에서는 되지 않음
- 최대 길이, 저장 형식, 사용량 차감 기준은 발표 자료에서 확인하지 못함. 첫 소리를 만든 뒤 #56에 알려 주기 바람

## 6. 규격

- WAV, 44.1kHz 이상. 짧은 소리는 모노, 배경 소리(`amb_`)는 스테레오. WAV가 안 되면 가장 좋은 음질로 저장함
- 소리마다 **후보 2개**를 만들고 파일 이름 끝에 `_a`, `_b`를 붙임
- 앞뒤 무음, 길이, 반복 이음매, 음량은 클로이가 맞춤. 길이가 표와 달라도 그대로 올리면 됨
- 위치: `docs/design/teru/audio/`, 작업 브랜치에서 PR
- 사용한 도구와 이용 조건을 `SOURCES.md`에 기록함. 요금제 외에 **추가 비용이 들면 먼저 소장님께 확인함**
- 기존 음원이나 다른 게임·영화의 소리를 흉내 내지 않음

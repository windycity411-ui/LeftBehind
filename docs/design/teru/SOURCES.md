# 테루 1차 테스트 자산 · 피티

소장님 지시로 #56 추천안만 적용 후보로 선정. 재생용 이름에서 A/B 접미사를 생략함. WAV 48 kHz 16-bit mono. OpenAI Sound 생성 후 모노 변환. 음량과 반복 이음매는 화면 테스트 후 조정.

|게임용|원본 후보|
|---|---|
|audio/sfx_page_turn.wav|sfx_page_turn_a.wav|
|audio/sfx_rub_loop.wav|sfx_rub_loop_b.wav|
|audio/sfx_step_01.wav|sfx_step_01_a.wav|
|audio/sfx_step_02.wav|sfx_step_02_b.wav|
|audio/sfx_step_03.wav|sfx_step_03_a.wav|
|audio/sfx_pencil_mom.wav|sfx_pencil_mom_a.wav|
|audio/sfx_pot_boil.wav|sfx_pot_boil_b.wav|
|audio/sfx_rice_burn.wav|sfx_rice_burn_a.wav|
|audio/sfx_cloth_sink.wav|sfx_cloth_sink_b.wav|
|audio/sfx_burnt_bite.wav|sfx_burnt_bite_a.wav|
|audio/sfx_spoon_bowl_01.wav|sfx_spoon_bowl_01_a.wav|
|audio/sfx_spoon_bowl_02.wav|sfx_spoon_bowl_02_b.wav|

## #54 4장 모바일 가로 시안

소장님 지시로 기존 4:3 대신 약 20:9 가로 전체 화면 기준. 두 PNG 모두 1870×841 원본. OpenAI 이미지 생성으로 제이미의 방 그림을 참고해 흑백 장면 제작 후 동일 구도로 수채화 변환. 문구는 별도 표시.
두 그림에 동일한 중앙 기준 cover 변환을 적용하고 같은 UV 좌표로 문지르기 마스크를 처리. 16:9에서는 좌우 각 약 10%가 잘림. 개별 축 늘이기 금지. 노치 안전 영역 안에 UI 배치. 기기별 테스트 전이며 실제 적용 시 책상 윤곽이 흔들리는지 확인.

생성물 이용은 해당 계정의 [OpenAI 이용약관](https://openai.com/policies/terms-of-use/) 및 입력 자료의 권리 조건을 따름. 외부 음원 사용 없음.


## 문밖과 앞 챕터 임시 효과음 교체 · #64

2026-12-25 · 피티 · OpenAI Sound로 생성한 생활음과 환경음. 외부 음원 사용 없음. [OpenAI 이용약관](https://openai.com/policies/terms-of-use/) 적용. FFmpeg와 Python wave·audioop으로 채널 변환, 레벨 조정, 컷 편집. 누룽지는 두 테이크를 세 입으로 편집했고 테루의 연필은 중간에 쉼을 넣었습니다. 환경음은 저역을 정리하고 아침 소리의 충격음을 같은 테이크의 다른 구간으로 교체했습니다.

48 kHz 16-bit PCM WAV. 장면별 음량과 반복 연결은 시험판에서 조정합니다. 테루가 우는 순간과 첫 이 회화에는 소리를 넣지 않습니다.

| 파일 | 길이 | 채널 |
|---|---:|---|
| audio/sfx_tooth_pop.wav | 0.3초 | 모노 |
| audio/sfx_nurungji_crunch.wav | 1.2초 | 모노 |
| audio/sfx_string_untie.wav | 1초 | 모노 |
| audio/sfx_paper_drop.wav | 0.4초 | 모노 |
| audio/sfx_paper_unfold.wav | 1.2초 | 모노 |
| audio/sfx_blanket_drag.wav | 2.5초 | 모노 |
| audio/sfx_door_sneak.wav | 2초 | 모노 |
| audio/amb_spring_night.wav | 20초 | 스테레오 |
| audio/sfx_pillow_slide.wav | 0.8초 | 모노 |
| audio/amb_spring_morning.wav | 20초 | 스테레오 |
| audio/sfx_knock_small.wav | 1초 | 모노 |
| audio/sfx_breaker_on.wav | 0.4초 | 모노 |
| audio/sfx_pencil_teru.wav | 4초 | 모노 |

# 136: 광대가 말할 때 낮고 거친 목소리가 난다

**What to build:** 사용자 "광대가 말 할 때 나는 소리를 좀 더 낮은 소리로 어울리게" (2026-12-03).

**Blocked by:** 없음

**Status:** done

## 전 (확인한 사실)
- 인트로·튜토리얼 글자 소리 = 클릭음을 높이 0.75로(`PlayVoice`), 게임 중 말풍선 = 클릭음 원래 높이(`PlayClick`).

## 결정 (사용자)
- AI가 `tools/make_sfx.py voice`로 후보 3개(A 130Hz 콧소리 "음", B 95Hz 거친 "웅", C 170→120Hz 떨어지는 "웅") + 대사 속도 미리듣기 4개(지금 소리 포함) → 사용자 **B** 고름. 이어서 "약간 에코가 있는 느낌, 조금 더 둔탁했으면" → D(짧고 먹먹)·E(더 둔탁 80Hz) → "B와 D 사이, 높이는 B에 가깝게" → **F**(0.075초, 감쇠 48, 높은 소리는 B보다 조금만 더 깎음)로 최종.

## 바꾼 것 (AI 작성, Scripts 직접 — 4장 예외)
- `Audio/Sounds/voice.wav` = 후보 F (처음 B → F로 교체).
- `AudioManager`: `clownVoiceClip` 칸 + `PlayClownVoice(scale, pitch)` (전용 클립을 목소리 재생기로, 비어 있으면 전처럼 `PlayVoice`). 복권 결과음은 광대 목소리가 아니라 그대로 `PlayVoice`.
- `IntroStory`·`TutorialGuide`: `PlayVoice` → `PlayClownVoice`. GameScene `voicePitch` 0.75 → 1(소리 자체가 이미 낮음).
- `ClownSpeechView`: 말풍선 소리 `PlayClick` → `PlayClownVoice(soundVolume, 1)`.
- GameScene(MCP): `clownVoiceClip` 연결. 저장 때 Pixel Perfect Camera가 바꾼 카메라 rect는 (0,0,1,1)로 되돌림. `ChartLinesView` 135 칸 기본값(끔)이 같이 저장됨.

## 확인
- MCP Play: GameScene에서 `PlayClownVoice` → 목소리 재생기 재생 중, 높이 1, 오류 없음.
- **직접 확인 필요:** 스피커로 인트로·튜토리얼·말풍선 소리 크기·어울림.

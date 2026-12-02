# draft 136 — 광대 전용 목소리 (줄별 설명)

전체 diff: `scripts.diff`. AI가 작성해 Scripts에 직접 씀(CLAUDE.md 4장 예외, 사용자 지시).

| 바뀐 줄 | 왜 |
|---|---|
| `AudioManager` `[SerializeField] AudioClip clownVoiceClip;` | 광대 목소리 전용 소리 칸(voice.wav). 클릭음과 따로 두어 버튼 소리는 그대로 |
| `PlayClownVoice(scale, pitch)` 첫 줄 | 클립이나 목소리 재생기가 비어 있으면 전과 같은 `PlayVoice`(클릭음)로 대신 → 연결을 빠뜨려도 소리는 남 |
| `if (masterVolume <= 0f) return;` | 소리 꺼짐이면 아무것도 안 함 |
| `voiceSource.pitch = pitch;` | 글자마다 높낮이를 ±5% 흔들어 말처럼(목소리 재생기만 바뀌어 다른 효과음엔 영향 없음) |
| `voiceSource.PlayOneShot(clownVoiceClip, masterVolume * scale);` | 전체·효과음 크기 × 이 자리의 크기로 한 번 |
| `IntroStory`·`TutorialGuide` `PlayVoice` → `PlayClownVoice` | 글자 소리를 새 목소리로. 복권(`LotteryPopupView`)은 광대 말이 아니라 그대로 |
| `ClownSpeechView` `PlayClick` → `PlayClownVoice(soundVolume, 1f)` | 게임 중 말풍선도 같은 목소리(한 번, 원래 높이) |
| (씬) `voicePitch` 0.75 → 1 | 전 클릭음을 낮추던 값. 새 소리는 이미 낮아서 원래 높이로 |

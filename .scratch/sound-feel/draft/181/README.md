# Ticket 181 — 광대 목소리 크게·낮게, 음악 기본 크기 낮춤

코드는 AI가 작성해 Scripts에 직접 썼다(사용자 지시). 면담 대비 설명.

## AudioManager.cs
```csharp
voiceSource.pitch = pitch * ClownVoicePitchScale;
voiceSource.PlayOneShot(clownVoiceClip, masterVolume * scale * ClownVoiceGain);
...
const float ClownVoiceGain = 2.4f;
const float ClownVoicePitchScale = 0.8f;
```
- `PlayClownVoice`는 인트로·튜토리얼·에필로그·게임 중 말풍선이 모두 부르는 한 곳이다. 여기에 곱하면 호출하는 곳을 하나씩 안 고쳐도 모두 바뀐다.
- `PlayOneShot`의 두 번째 값은 그 소리만의 크기 배율이다. 1을 넘겨도 되어서 2.4를 곱할 수 있다. 너무 크면 소리가 찌그러진다.
- 피치를 낮추면 재생 속도도 느려져서 소리가 길고 늘어진다. 0.8은 시험값이다.

## GameSettings.cs
- `DefaultMusic` 6 → 10. `PlayerPrefs.GetInt(키, 기본값)`은 저장된 값이 없을 때만 기본값을 돌려준다. 그래서 처음 켠 컴퓨터에만 적용된다.

## MusicPlayer (Scene 값)
- `musicBase` 0.35 → 0.147. 실제 음악 크기 = 전체 × 음악 × `musicBase` × (공개 중 줄임). 음악 100%의 절대 크기를 낮춘 것이다.

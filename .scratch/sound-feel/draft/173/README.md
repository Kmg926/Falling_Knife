# draft 173: 타이틀 곡 + 게임 곡 번갈아

`MusicPlayer.cs`, `TitleMenu.cs`. 전체 diff `173.diff`(커밋 `1273583` 대비). `*.before.cs` = 바꾸기 전.

| 줄 | 왜 |
|---|---|
| `moreClips` | xjj9 다음에 차례로 한 번씩 틀 곡(Gi-i). 배열이라 곡을 더 넣기 쉬움 |
| `titleClip`, `titleScene` | 타이틀에서만 틀 곡과 그 씬 이름. 곡이 비어 있으면 전처럼 타이틀도 게임 곡 |
| `switchFadeSeconds` | 곡을 바꿀 때 줄이고 키우는 시간(0.8초) |
| `sources` (두 개) | 하나가 트는 동안 다른 하나에 다음 곡을 미리 예약해 두려고. 한 개면 앞 곡을 멈춰야 다음 곡을 넣을 수 있어 빈틈이 생김 |
| `order`, `nextIndex`, `nextSource`, `nextStart` | 트는 순서 목록, 다음 곡 번호, 다음 곡을 맡을 소리, 다음 곡이 시작할 오디오 시각 |
| `ScheduleAhead = 1.0` | 앞 곡이 끝나기 1초 전에 예약 — 프레임이 늦어도 제때 시작 |
| `Update` 첫 줄 | 오디오 시각(`AudioSettings.dspTime`)이 예약 시점에 닿으면 `ScheduleNext` |
| `Play` | 타이틀이면 목록 = [타이틀 곡], 아니면 [인트로, 루프, moreClips…]. 0.1초 뒤 첫 곡 예약 |
| `ScheduleNext` | 곡을 `nextStart`에 예약(`PlayScheduled`), 그다음 시작 = 이 곡 시작 + 길이(샘플 수 ÷ 샘플률). 목록 끝이면 처음으로, 소리는 번갈아 |
| `OnSceneLoaded`의 `want != titleNow` | 타이틀 ↔ 게임이 바뀔 때만 `Switch`. 게임 → 게임(다시하기)은 그대로 |
| `Switch` | `titleNow`를 먼저 바꾸고, `fade`를 0까지 줄임 → 두 소리 멈춤 → 새 목록으로 `Play` → `fade`를 1까지. `unscaledDeltaTime`이라 일시정지 중에도 진행 |
| `ApplyVolume`의 `* fade` | 곡을 바꾸는 동안 크기 비율 |
| `NowClip`, `IsTitleMusic` | 테스트용: 지금 들리는 곡, 타이틀 곡 중인가 |
| `TitleMenu.credits` | CC-BY 조건(제작자·라이선스·출처 표기) |

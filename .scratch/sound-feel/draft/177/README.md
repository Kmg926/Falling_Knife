# draft 177: 곡이 끝나면 페이드 아웃 → 쉼 → 페이드 인

`MusicPlayer.cs`만. diff `177.diff`(`MusicPlayer.before.cs` 대비). 처음 고침(4초 겹치기)은 사용자 지적("중간에 바뀌게 하지 말고")으로 바꿈.

| 줄 | 왜 |
|---|---|
| `fadeOutSeconds = 3`, `songGapSeconds = 0.5`, `fadeInSeconds = 2` | 앞 곡 끝을 줄이는 시간, 두 곡 사이 쉬는 시간, 새 곡을 키우는 시간. Inspector에서 조정 |
| `songStart` 목록 | `order`와 같은 순서로 "이 조각이 새 곡의 시작인가". 같은 곡의 인트로 → 루프는 줄이면 곡이 끊겨 들려서 바로 붙임 |
| `gain[2]` | 소리 두 개마다 곱하는 크기 비율 |
| `started` | 목록의 첫 곡은 줄일 앞 곡이 없음 |
| `crossing`, `crossIn`, `outFrom/outTo`, `inFrom/inTo` | 곡을 바꾸는 중인지, 새 곡 소리 번호, 줄이는 구간, 키우는 구간(오디오 시각) |
| `Update`의 `+ fadeOutSeconds` | 앞 곡의 줄이기가 시작되기 전에 다음 곡과 구간을 미리 정해 둬야 해서 그만큼 일찍 예약 |
| `Play`의 `Add(…, true/false)` | 목록을 만들며 새 곡 표시. 타이틀 곡은 같은 곡 반복이라 false |
| `ScheduleNext`의 `cross` | 새 곡이면 시작 = 앞 곡 끝 + 0.5초. 줄이는 구간 = 앞 곡 끝 3초 전 ~ 끝, 키우는 구간 = 시작 ~ 시작 + 2초. 새 곡은 크기 0에서 |
| `TickCrossfade` | 각 구간에서 지금 위치(0~1)를 구해 앞 곡 `cos(k·π/2)`, 새 곡 `sin(k·π/2)` — 끝·처음이 부드럽게. 키우기가 끝나면 앞 소리 비율을 1로 되돌림(다음에 다시 쓰므로) |
| `Progress` | 구간 안 위치를 0~1로. 구간 길이가 0이면 바로 1 |
| `ApplyVolume`의 `* gain[i]` | 소리마다 비율을 곱함 |

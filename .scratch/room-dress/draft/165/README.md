# 165 — 차례를 알리는 벽 스포트라이트

새 파일 `TurnSpotView.cs`, `UIManager.cs` 2줄(`165.diff`). 규칙·판정 코드는 바꾸지 않았다.

## 코드: 왜 이렇게 동작하나
| 줄 | 이유 |
|---|---|
| `Refresh`에서 `playerHalted && !game.Player.IsHalted` | 건너뛰기는 `PassTurn` 안에서 한 번에 끝나서 화면에는 "광대 차례"가 잠깐도 나타나지 않는다. 정지는 건너뛸 때만 풀리므로, 정지였다가 풀린 순간을 건너뛴 순간으로 본다. |
| `game.Player == player` | 라운드가 바뀌면 `Participant`가 새로 만들어져 정지도 사라진다. 같은 사람일 때만 비교해야 새 라운드를 건너뛰기로 잘못 보지 않는다. |
| `sputter` 배열 + `step` | 지난 시간을 한 칸 길이(0.07초)로 나눈 값이 배열의 몇 번째 밝기인지가 된다. 배열 끝을 넘으면 지직거림이 끝난다. |
| `steady` | 시작 스토리·라운드 끝·지직거리는 동안에는 두 조명 모두 목표가 꺼짐이다. |
| `Mathf.MoveTowards(now, 목표, deltaTime / seconds)` | 밝기가 정해진 시간에 걸쳐 일정하게 변한다. 일시정지면 `deltaTime`이 0이라 같이 멈춘다. |
| `Mathf.Max(0.01f, …)` | Inspector에서 0을 넣어도 0으로 나누지 않게 한다. |
| `Show`의 `c.a = light` | 켜진 렌즈와 빛을 한 장에 그려서 투명도 하나가 조명 밝기가 된다. |
| `Awake`에서 0 | 첫 `Refresh` 전에 켜진 채로 보이지 않게 한다. |

## Scene (MCP)
- `PlayArt`에 `TurnSpotView`, 그 아래 `SpotMine`(−68, 40)·`SpotClown`(70, 40): 순서 −3(보드 −4 앞, 광대 0 뒤). 숫자와 칸은 UI라 빛이 덮지 않는다.
- `PlayArt/Terminal` 밝기 0.65 → 1.

## 그림
- 빛: `python tools/make_art_spot.py`. 조명 자리와 방향은 `make_art_room.py`의 `SPOTS` 하나를 같이 쓴다.
- 방: 조명 몸통이 `room.png`에 그려져 있어 `make_art_room.py`의 A안을 다시 만들었다. 조명 말고는 같다.

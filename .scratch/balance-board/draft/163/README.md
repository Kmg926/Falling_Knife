# 163 — 전자 화면 보드, 어두운 방, 부드러운 전등 빛

바뀐 줄: `163.diff` (`BalanceView.cs`, `ResultPanel.cs`). 규칙·판정 코드는 바꾸지 않았다.

## 코드: 왜 이렇게 동작하나
| 줄 | 이유 |
|---|---|
| `bootAt = Time.time` (`who != lastWho`) | 라운드가 바뀌면 `Participant`가 새로 만들어진다. 그때를 "화면이 켜지기 시작한 때"로 적어 둔다. |
| `booted = (int)((now - bootAt) / bootStep)` | 켜진 뒤 지난 시간을 칸 간격(0.07초)으로 나누면 지금까지 켜진 칸 수가 된다. 코루틴 없이 매 프레임 계산한다. |
| `bootStep > 0f ? … : cells.Length` | Inspector에서 0을 넣으면 0으로 나누게 된다. 그때는 연출 없이 다 켠다. |
| `i < b && i < booted ? cellOn : cellOff` | 남은 잔고이면서 이미 켜진 칸만 빛난다. 0번 칸이 맨 아래라 아래부터 차오른다. |
| `if (game.IsIntro) bootAt = now` | 시작 스토리 동안 보드는 투명하게 숨어 있다. 시작 시각을 계속 미뤄야 스토리가 끝나고 보일 때 켜진다. |
| `this.game = game` | `Draw`가 매 프레임 `IsIntro`를 읽으려고 기억한다. 값을 바꾸지는 않는다. |
| `ResultPanel.roomDim` 0.35 | 방 자체가 어두워져서 막을 얇게 했다. |

## Scene (MCP)
- 보드 글자·숫자·칸 그림을 전자 화면용으로 교체. 나 = 파랑, 광대 = 빨강.
- 방·테이블·모니터의 `SpriteRenderer.color`를 낮춤. 그림이 조명을 받지 않는 재질이라 Global Light로는 어두워지지 않는다. 마지막 값은 `room-dress/draft/164`.

## 그림
- 보드: `python tools/make_art_wall.py screen`
- 전등 빛: `python tools/make_art_lamp_soft.py draft` → A안을 `Sprites/Play/`에 복사. 점무늬 원본은 `.scratch/art/drafts/lamp/dots/`.

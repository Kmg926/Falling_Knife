# 158 — 벽 실적 보드

바뀐 줄: `158.diff` (`BalanceView.cs`, `ClownSpeechView.cs`). 규칙·판정 코드는 바꾸지 않았다.

## 코드: 왜 이렇게 동작하나
| 줄 | 이유 |
|---|---|
| `barHeight` 24, `LayOutCells(cap)` | 시작 잔고가 판·라운드마다 달라서(튜토리얼 5·4, 최대 10) 같은 막대 높이를 그 수로 나눠 칸 높이를 정한다. |
| `Mathf.Floor(barHeight * 2f / cap) / 2f` | 그림 1도트가 0.5칸이다. 0.5 단위로 내려야 칸 경계가 도트 사이에 걸려 흐려지지 않는다. |
| `barBottom + (0, step * i)` | 0번 칸이 맨 아래다. 잔고가 줄면 위 칸부터 꺼져 막대가 낮아진다. |
| `if (cap == laidOut) return` | `Draw`는 매 프레임 돈다. 시작 잔고가 바뀔 때만 다시 배치한다. |
| `if (laidOut < 0)`에서 자리 기억 | Awake에 두면 다른 스크립트의 Awake가 `Refresh`를 먼저 부를 때 자리가 (0, 0)으로 남는다. 처음 배치할 때 기억하면 순서와 상관없다. |
| `tensShift` 2.5 | "1"은 칸 오른쪽 획만 있어서 일의 자리를 조금 밀어야 "10"이 가운데에 온다. |
| `downColor`·`upColor` | 바탕이 검정에서 밝은 보드로 바뀌어 글자 색을 어둡게 했다. |

| `ClownSpeechView`: `wrapped`, `fit` | 두 줄 대사의 틀 폭을 줄바꿈한 글의 실제 폭에 맞춘다. 전에는 화면 끝까지 넓어져서, 위로 올린 말풍선이 톱니 단추를 덮었다. |

깜빡임, "▼n"/"▲n", 위험, 정지 코드는 112·117 그대로다.

## Scene (MCP)
- `PlayArt/WallBoardMine`(−96, 55)·`WallBoardClown`(34, 55): 순서 −4(시세 선 −5 앞, 전등 빛 −1·광대 0 뒤). 방 조명을 받는다.
- `HUD/ShakeRoot/PlayerBalance`·`ClownBalance`: 이름·숫자·칸을 보드 위로 옮김. 칸은 Image Type Sliced, Pixels Per Unit Multiplier 100(세로로만 늘어남).
- `HUD/ShakeRoot/BalanceBoard`(전광판 몸통) 지움. 그림 파일 `Sprites/Board/board-*.png`는 남아 있지만 쓰지 않는다.
- `ResultPanel.hideOnResult`: 전광판 대신 보드 2장.
- `HUD/Tutorial/MyBalanceArea`(64, −37)·`ClownBalanceArea`(194, −37) 62×46. 복권 회복 강조도 같은 칸을 쓴다.
- `ClownSpeech/Bubble/Box`: (134, −36), 기준점 오른쪽 아래(두 줄이면 위로 늘어남). 왼쪽 보드 바로 위.
- `TurnBanner`: y 116 → 96(보드 숫자를 덮지 않게 아래로).

## 그림
`python tools/make_art_wall.py game`, 규칙 1쪽은 `python tools/make_rules_screen.py`. 시안은 `.scratch/art/drafts/hd/wall/`.

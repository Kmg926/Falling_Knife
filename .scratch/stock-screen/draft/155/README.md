# draft/155 — 확대 모니터를 테이블 모니터와 같은 모양으로

> 코드는 AI가 작성해 Scripts에 직접 반영(stock-screen 방식). 바뀐 줄 전체는 `155.diff`. 판정(`GameManager`)은 바뀌지 않았다.

| `MonitorZoomPanel` | 왜 |
|---|---|
| `terminal.Last` | "직전" 캔들은 테이블 모니터(`TerminalView`)가 이미 기억한다. 따로 기억하면 둘이 어긋날 수 있어 그 값을 읽는다 |
| `lastGroup.SetActive(last.HasValue)` | 라운드 첫 차례에는 직전이 없으므로 캔들과 글자를 함께 숨긴다 |
| `IsMonitorOpen && !wasOpen` | `Refresh`는 매수·매도를 바꿀 때도 불린다. 지난번에 닫혀 있었을 때만 켜지는 연출을 한다 |
| `PowerOn` / `SetShutter` | 화면 위·아래 절반을 덮은 검은 판의 높이를 줄여 가운데에서 펼쳐지게 한다. 판은 클릭을 받지 않아(Raycast Target 끔) 연출 중에도 버튼이 눌린다 |

| `ZoomPriceLine`(새 파일) | 왜 |
|---|---|
| `GameManager`를 읽지 않음 | 꾸밈 선이 덱이나 결과를 알려 주면 안 된다 |
| `HeightAt(step + x)` | 같은 번호는 늘 같은 높이다. `step`이 1 늘면 모든 값이 한 칸 왼쪽으로 가서 흐르는 것처럼 보인다 |
| `low`~`high` 세로로 채움 | 앞 칸과 높이가 다르면 선이 끊기므로 그 사이를 이어 준다 |
| `if (step != drawn)` | 한 칸 움직였을 때만 다시 그려 일을 줄인다 |
| `OnDestroy` | 코드로 만든 그림(Texture2D)은 Scene을 떠나도 저절로 지워지지 않아 직접 지운다 |

Scene: `MonitorZoom`에 `PriceLine`·`ShutterTop`·`ShutterBottom`·`GlowLine`, `Main`에 `NextSlot`·`ZoomLast` 추가. 틀 240×140 → 260×156, 버튼 70×36 → 106×34.
조절: `Line Seconds`·`Open Seconds`(HUD의 `MonitorZoomPanel`), `Steps Per Second`(`PriceLine`).
그림: `python tools/make_art_zoom.py game`.

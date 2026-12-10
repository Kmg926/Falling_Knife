# draft/154 — 가운데 "다음" 칸과 왼쪽 "직전" 칸

> 코드는 AI가 작성해 Scripts에 직접 반영(stock-screen 방식). 바뀐 줄 전체는 `154.diff`(153 다음 상태와 비교). 판정(`GameManager`)은 바뀌지 않았다.

| `TerminalView` | 왜 |
|---|---|
| `rumor`·`newlyKnown`·`wasRevealing` | `Refresh`는 "지금 상태"만 받는다. 지난번 값과 달라졌는지 견줘야 "방금 찌라시를 썼다", "방금 알게 됐다", "방금 공개가 끝났다"를 알 수 있다 |
| `Play` / `StopStage` | 장면(코루틴)은 한 번에 하나만 돈다. 새 장면 전에 앞 장면을 멈추고 `ShowIdle`로 끝난 모양을 그려서, 빨리 행동해도 반쯤 밀린 캔들이 남지 않는다 |
| `ShowIdle` | 평소 모양을 한 곳에서 정한다: 왼쪽 = `last`, 가운데 = 모르면 `?`, 알면 비쳐 보이는 캔들 |
| `Reveal` | 153의 깜빡임과 채워짐 그대로. 끝은 `GameManager`가 정하므로 스스로 끝나지 않는다 |
| `Settle` | 0.45초 보여 준 뒤 0.25초 동안 왼쪽으로 민다. `last`를 먼저 바꿔 두어 중간에 끊겨도 "직전"이 맞다 |
| `Discard` | 0.3초 무엇인지 보임 → X 0.7초 → 떨어지며 사라짐. `last`를 바꾸지 않으므로 버린 캔들은 "직전"이 되지 않는다 |
| `drop = -10 * k * k` | 제곱이라 처음엔 천천히, 갈수록 빨리 떨어진다 |
| `PutBig` | 상승 그림은 기준점이 아래 끝, 하락은 위 끝이다. 반 길이만큼 옮겨 둘 다 기준선 가운데에 놓는다 |
| `Snap` | 자리를 0.5칸(새 도트 1개)에 맞춰 움직일 때 도트가 어긋나지 않게 한다 |

| `MonitorZoomPanel` | 왜 |
|---|---|
| `nextCandle`·`unknownSprite` | 글자 `?` 대신 테이블 모니터와 같은 그림 3장(모름·상승·하락)을 바꿔 끼운다 |

조절(GameScene의 `TerminalView`): `Hold Seconds`, `Slide Seconds`, `Stamp Delay`, `Stamp Hold`, `Last Color`.
그림: `python tools/make_art_monitor.py slot`. 규칙 1쪽 그림: `python tools/make_rules_screen.py`.

## Scene(GameScene)에서 바뀐 것
- 새로: `LastCandle`(직전 캔들), `DiscardMark`(X), `LastLabel`("직전"), `ZoomNextLabel`(확대 화면 "다음")
- 이름·쓰임 바꿈: `QuestionMark` → `NextLabel`(늘 "다음"), `ZoomKnown` → `ZoomNext`
- 지움: `KnownCandle`, `ZoomUnknown`
- 옮김: `EmptyCandle` x −10 → 2(화면 한가운데 = "다음" 자리)
- 숨김 목록에 추가: `IntroStory`(시작 스토리)와 `ResultPanel`(결과 화면)은 목록에 적힌 것만 숨긴다. 모니터 위에 새 그림을 놓으면 두 목록에도 넣어야 한다

# draft/153 — 빈 캔들이 깜빡이다 채워지는 공개

> 코드는 AI가 작성해 Scripts에 직접 반영(stock-screen 방식). 바뀐 줄 전체는 `153.diff`. 판정(`GameManager`)은 바뀌지 않았다.

| `TerminalView` | 왜 |
|---|---|
| `emptyCandle`·`emptyUp`·`emptyDown` | 속이 빈 캔들을 그리는 칸과 초록·빨강 그림. 공개 캔들보다 뒤(순서 21)에 있어 채워지는 그림이 위에 덮인다 |
| `Awake`의 `centerY` | Scene에서 공개 캔들이 놓인 높이가 모니터 기준선이다. 뒤에 자리를 옮기므로 처음 값을 기억한다 |
| `first = Random.Range(0, 2)` | 처음 색을 0 또는 1로 뽑는다. 바뀌는 횟수는 늘 같으므로 마지막 색도 무작위라 결과를 미리 알 수 없다 |
| `step = blinkCount * (1 - left * left)` | `left`는 1에서 0으로 준다. 제곱 때문에 처음에는 빨리, 끝에는 천천히 늘어나 깜빡임이 느려진다 |
| `(first + step) % 2` | 2로 나눈 나머지는 0, 1, 0, 1… → 초록·빨강이 번갈아 나온다 |
| `t = Time.time - start` | 시작 시각과의 차이로 잰다. 프레임 시간을 더하는 방식은 시작 프레임이 느리면 결과가 일찍 보였다(시험에서 0.64초) |
| `Mathf.Ceil(… * rows) / rows` | 도트 한 줄 단위로 채워 흐려지지 않게 한다 |
| `CenterCandle` | 상승 그림은 기준점이 아래 끝, 하락 그림은 위 끝이다. 반 길이만큼 옮겨 둘 다 가운데에 오게 한다 |
| 지운 것 | `Wobble`·`ShowPrice`·`wobbleShare`·`wobbleAmount`(47의 출렁임) |

조절: `Blink Share`(깜빡이는 몫), `Blink Count`(색이 나오는 수) — GameScene의 `TerminalView`.
그림: `python tools/make_art_monitor.py empty`.

# draft/148 — F9 바로 승리 / F10 바로 패배 (개발용)

> 사용자 지시(2026-12-08): "승리, 패배 트리거 만들어줘". 바뀐 파일: `GameManager.cs`·`UIManager.cs`(`148.diff`). 코드는 AI가 작성해 Scripts에 직접 반영.

## 바뀐 줄

| 줄 | 왜 |
|---|---|
| `GameManager.DebugEnd(bool win)` | 승리·패배를 바로 만드는 개발용 함수. 판정은 GameManager가 하므로 여기 둠 |
| `if (!Debug.isDebugBuild) return;` | 최종 빌드에선 아무 일도 안 함(F1 개발용 글자와 같은 규칙, release-prep 103) |
| `if (IsGameOver \|\| IsEnding \|\| IsRevealing \|\| IsClownTurn ...) return;` | 캔들 공개·광대 차례처럼 코루틴이 돌고 있을 때 끼어들면 차례·잔고가 꼬임 → 내 차례에 가만히 있을 때만 |
| `RoundNumber = RoundCount; StartRound();` | 최종 승리는 마지막 라운드에서만 성립(`IsFinalVictory`) → 1·2라운드면 3라운드를 새로 시작 |
| `TakeDamage(Balance - 1)` + `ResolveSell(Candle.Down)` / `ResolveBuy(Candle.Down)` | 잔고 1만 남기고 실제 판정 함수에 하락을 넣음 → 피해 소리·흔들림·광대 대사("하하."·웃음 147)가 진짜 판과 같은 길 |
| `if (gameEndTime < 0f) gameEndTime = Time.time;` | 평소 `RevealRoutine`이 하는 일 — 결과 화면 플레이 타임이 계속 늘지 않게 |
| `ui.Refresh(this);` | 화면 갱신 → 결과 연출 시작(`ResultPanel.Refresh`의 `justOver`) |
| `UIManager.lastGame` | `Update`에는 GameManager 인자가 없어서, 마지막 `Refresh` 때 받은 것을 기억 |
| `UIManager.Update`: `f9Key` / `f10Key` | 키는 개발 도구라 PlayerInputHandler(입력 파일)를 거치지 않고 F1처럼 직접 읽음 |

## 확인 (MCP Play)

- `DebugEnd(true)`: 1라운드 → 3라운드, 광대 잔고 0, 승리 연출 → 생존 화면
- 다시하기 → `DebugEnd(false)`: "하하." → 검은 화면 "……다음."
- Console 오류 0
- MCP 키 흉내(`simulate_key`)는 기존 F1도 반응하지 않아 함수를 직접 불러 확인 — 실제 키보드 확인은 사용자

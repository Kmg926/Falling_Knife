# draft 138 — 지면 광대가 웃고 화면이 뚝 끊긴 뒤 GAME OVER (줄별 설명)

전체 diff: `138.diff`. AI가 작성해 Scripts에 직접 씀(CLAUDE.md 4장 예외, result-fx Grilling Q8).
바뀐 파일 1개: `ResultPanel.cs`. 건너뛰기·일시정지 막기(`IsEnding`)는 137에서 만든 것을 그대로 씀.

## 한 줄 요약 (면담용)

"패배 순간 `ResultPanel`이 GAME OVER를 바로 켜지 않고 `DefeatRoutine` 코루틴을 돌린다. 광대 말풍선을 2초 보여 주고, `Time.timeScale = 0`으로 0.3초 화면 전체를 멈춘 뒤, 페이드 없이 GAME OVER를 켠다."

## 입력 → 조건 → 결과

| 입력 | 조건 | 결과 |
|---|---|---|
| 마지막 공개 뒤 `ui.Refresh` | `IsGameOver`가 막 참이 됨(`justOver`) + 패배 | `DefeatRoutine` 시작, GAME OVER는 아직 숨김(`revealed = false`) |
| 연출 2초 뒤 | 건너뛰기 안 함 | `Time.timeScale = 0` → 0.3초 → 1로 되돌림 |
| 연출 끝 | — | `revealed = true` → `EndEnding` 안의 화면 갱신에서 GAME OVER 켜짐 + 패배 음악 먹먹함 시작 |
| Space·클릭·Esc | 연출 중(`IsEnding`) | `SkipRequested` → 기다림이 바로 끝나고 멈춤도 건너뜀 → 바로 GAME OVER |

## ResultPanel.cs

| 바뀐 줄 | 왜 |
|---|---|
| `defeatHold = 2f`, `freezeSeconds = 0.3f` (Inspector 칸) | 말풍선을 읽을 시간, 멈춘 시간. 숫자는 Spec(Q3·Q10). 테스트하며 Inspector에서 바꿀 수 있게 |
| `SetDefeat(over && !survived && revealed)` | 전에는 패배 순간 바로 음악이 먹먹해짐. 이제 GAME OVER가 실제로 보일 때부터(연출 중에는 아직 평소 음악) |
| `revealed = false;` + `StartCoroutine(survived ? VictoryRoutine() : DefeatRoutine())` | 137에서는 패배만 `revealed = true`(바로 보여 줌)였다. 이제 둘 다 연출 뒤에 보여 줌. `? :`는 "이겼으면 왼쪽, 아니면 오른쪽" |
| `DefeatRoutine` 첫 줄 `game.BeginEnding()` | "연출 중" 상태를 켬 → Space·Esc가 건너뛰기가 되고 일시정지가 안 열림 |
| `yield return Wait(defeatHold)` | 2초 기다림. 흔들림·붉은 깜빡임·말풍선은 판정(`ResolveBuy`)에서 이미 나왔으므로 여기서는 기다리기만 |
| `if (!game.SkipRequested) { Time.timeScale = 0f; ... }` | `Time.timeScale`은 게임 시계의 속도(0 = 멈춤). 광대 숨쉬기·시세 선·말풍선이 모두 굳어 "멈춘 듯"이 된다. 소리는 시계와 따로라 계속 남. 건너뛰었으면 멈춤도 생략 |
| 끝의 `Time.timeScale = 1f;` 한 번 더 | 어떤 길로 와도 시계가 멈춘 채 남지 않게(안전장치) |
| `revealed = true; game.EndEnding();` | 페이드 없이 바로 켬 = "뚝" 끊김(Q10). `EndEnding`이 화면을 갱신해서 GAME OVER가 켜짐 |
| `Wait`: `Time.deltaTime` → `Time.unscaledDeltaTime` | `deltaTime`은 timeScale 0이면 0이 되어 영원히 기다림. `unscaledDeltaTime`은 실제 흐른 시간이라 멈춤 중에도 0.3초를 셀 수 있음. 승리 연출(137)은 timeScale 1이라 결과 같음 |

## 확인 (2026-12-08, MCP Play)

| 항목 | 결과 |
|---|---|
| 시간 순서 | 매수 0초 → 공개 끝 1.0초(연출 시작, 잔고 0) → 3.0초 멈춤(timeScale 0) → 3.3초 GAME OVER + 패배 음악 시작. 피해 순간부터 약 2.3초 |
| Esc 건너뛰기 | 연출 1.5초에 Esc → 그 프레임에 GAME OVER, 일시정지 안 열림, timeScale 1 |
| 다시하기 | 1라운드, timeScale 1 |
| 승리 퇴행 | 137 순서 그대로(연출 시작 1.0 → 생존 2.4 → 끝 4.2) |
| Console | 오류 0, 경고 0 |

못 한 것: 실제 키보드·마우스 입력, 멈춤 순간 캡처(캡처 호출이 늦어 GAME OVER가 찍힘), 직접 보기(허탈함·길이).

주의(알려진 약점): 멈춤 0.3초 사이에 씬이 바뀌면 timeScale이 0으로 남을 수 있다. 지금은 연출 중 입력이 건너뛰기뿐이라 생기지 않음.

# draft 137 — 이기면 불이 꺼지고 생존 화면이 차례로 뜬다 (줄별 설명)

전체 diff: `137.diff`. AI가 작성해 Scripts에 직접 씀(CLAUDE.md 4장 예외, result-fx Grilling Q8).
바뀐 파일 3개: `GameManager.cs`(연출 상태·건너뛰기), `ClownView.cs`(광대 어둡게), `ResultPanel.cs`(연출 본체).

## 한 줄 요약 (면담용)

"이긴 순간 `ResultPanel`이 결과 화면을 바로 켜지 않고 코루틴을 돌린다. 전등을 깜빡여 끄고, 화면을 검게 했다 밝히고, 글을 한 줄씩 켠다. 그 사이 Space·클릭·Esc는 `GameManager`가 '건너뛰기'로만 받는다."

## 입력 → 조건 → 결과

| 입력 | 조건 | 결과 |
|---|---|---|
| 마지막 공개 뒤 `ui.Refresh` | `IsGameOver`가 막 참이 됨(`justOver`) + 승리 | `VictoryRoutine` 시작, 결과 화면은 아직 숨김(`revealed = false`) |
| 같은 순간 | 패배 | 지금처럼 바로 GAME OVER(`revealed = true`) — 138에서 바꿈 |
| Space·클릭(`Execute`) / Esc(`TogglePause`) | `IsEnding`(연출 중) | `SkipRequested = true`만 하고 끝 → 연출의 각 단계가 이걸 보고 바로 끝남 |
| 다시하기 | `IsGameOver`가 막 거짓이 됨(`justReset`) | `RestoreRoom`: 전등·광대·음악·평소 깜빡임 원래대로 |

## GameManager.cs

| 바뀐 줄 | 왜 |
|---|---|
| `public bool IsEnding` | "결과 화면 앞 연출 중"이라는 상태 하나. 판정과 상관없음 |
| `BeginEnding()` / `EndEnding()` | 덱 공개 연출의 `BeginPresentation`/`EndPresentation`과 같은 모양. 켜고 끌 때 `SkipRequested`를 지우고 화면을 갱신 |
| `Execute`: `if (IsPresenting \|\| IsEnding)` | 연출 중 Space·클릭 = 건너뛰기. 원래 덱 공개 연출에만 있던 규칙을 그대로 넓힘 |
| `TogglePause` 첫 부분 `if (IsEnding) { SkipRequested = true; return; }` | Esc도 건너뛰기(Q11). 일시정지는 열리지 않음 |

## ClownView.cs

| 바뀐 줄 | 왜 |
|---|---|
| `animator.SetBool(IsLit, lit && !lightsOut)` | 원래 규칙(광대 차례·라운드 끝이면 밝게)에 "전등이 꺼졌으면 어둡게"를 더함 |
| `SetLightsOut(bool on)` | 결과 화면이 부름. `on`이면 바로 어둡게, `false`면 다음 갱신 때 원래 규칙으로 |

## ResultPanel.cs

| 바뀐 줄 | 왜 |
|---|---|
| `using UnityEngine.Rendering.Universal;` | 전등 스포트 조명(`Light2D`)의 세기를 바꾸려고 |
| 칸 `lampLights`·`lampLight`·`roomFlicker`·`clownView` | 끌 대상(빛줄기·바닥 빛·스포트 조명)과 같이 다룰 것. Inspector에서 연결 |
| 칸 `blinkCount`~`lineSeconds` | 시간 값. 처음 값 합계 약 3초(깜빡임 0.6 + 어둠 0.4 + 검게 0.4 + 밝게 0.3 + 줄 5개 × 0.3) |
| `Awake`: `lampAlpha`·`lampIntensity` 기억 | 되돌릴 원래 값. 평소 깜빡임 도중에 재면 틀린 값이라 시작 때 잼 |
| `Awake`: `lineObjects`·`lineOf` | 나타날 순서: 0 생존 / 1 이유 / 2 결정타(이름표+내용) / 3 기록 / 4 버튼 |
| `Update`: `if (!revealed \|\| game.IsEnding) return;` | 연출 중 Space가 결과 화면 버튼(다시하기)으로 새지 않게. 두 번째 판부터 강조 칸이 남아 있어서 꼭 필요 |
| `Refresh`: `justOver`·`justReset`을 먼저 계산하고 `wasOver = over` | 연출 시작(`BeginEnding`)이 `Refresh`를 다시 부르므로, 먼저 "이미 끝남"을 적어 두어야 연출이 두 번 시작하지 않음 |
| `revealed = !survived` | 승리는 연출이 끝나야 결과 화면, 패배는 바로(138 전까지) |
| `showing = over && revealed` | 원래 `over`를 쓰던 곳(화면 켜기·버튼 강조)을 `showing`으로 |
| `VictoryRoutine()` ① | `roomFlicker`를 멈추고(도중에 전등을 다시 켜지 않게) 깜빡임 3번 → `LightsOut`(전등 0, 광대 어둡게) → 음악 줄이기 시작 → 0.4초 어둠 |
| ② | 화면 전체 검은 판(`ScreenFade.CreateCover`, 다시하기와 같은 도구)을 0 → 1 |
| ③ | `revealed = true; Refresh(game);`로 생존 화면을 채워 켜고 `SetLines(0)`로 글·버튼을 숨긴 뒤 판을 1 → 0 |
| ④ | `SetLines(1..5)` 0.3초 간격 |
| 끝 `LightsOut(); HideCover(); SetLines(LineCount); game.EndEnding();` | 건너뛰었어도 최종 모습이 같게. 그다음부터 입력은 결과 화면이 받음 |
| `Wait` / `FadeCover` | 기다림·판 투명도 바꾸기. 둘 다 `SkipRequested`를 보면 바로 끝남 |
| `FadeMusic` | `MusicPlayer.SetDuck` 1 → 0.35를 1초에 걸쳐. 덱 공개 때 음악을 줄이는 것과 같은 기능 |
| `SetLamp(mul)` | 빛줄기·바닥 빛 투명도와 스포트 세기를 "원래 값 × mul" |
| `SetLines(n)` | n번째 줄까지 켬(`SetActive`) |
| `RestoreRoom()` | 다시하기 때: 음악 줄이기 멈춤·원래 크기, 전등 1, 광대 원래 규칙, 평소 깜빡임 다시, 판 숨김 |

## Spec과 다른 점

- Spec은 "기존 `Tween` 사용"이라 했지만 쓰지 않았다. 줄이 "나타나기"만 해서 움직임 함수가 필요 없었다(lean).
- 연출 동안 장비 LED 깜빡임(`RoomFlicker`의 다른 일)도 같이 멈춘다. 불이 꺼진 방이라 어색하지 않다고 봄 — 직접 보고 판단 필요.

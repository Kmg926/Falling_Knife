# draft 139 (반려·되돌림 — 기록용) — 이기면 이번 판 잔고 차트가 그려진다 (줄별 설명)


> **2026-12-08 사용자 반려:** "통계 보여주기에 너무 매몰, 잔고 그래프도 별로" → 이 코드는 게임에서 모두 되돌렸다. 아래는 만들었던 내용의 기록(면담 때 "AI 제안을 보고 거절한 사례"로 설명).
전체 diff: `139.diff`(새 파일 `ResultChartView.cs` 포함). AI가 작성해 Scripts에 직접 씀(CLAUDE.md 4장 예외, result-fx Grilling Q8·Q21).
바뀐 파일: `Participant.cs`(잔고 알림), `GameManager.cs`(잔고 기록), `ResultChartView.cs`(새, 차트 그리기), `AudioManager.cs`(차트 틱), `ResultPanel.cs`(승리 화면 순서), `tools/make_sfx.py`(틱 후보). 씬(MCP): 결과 화면에 `Chart` 추가, 글·버튼 자리 옮김, `Box`·`Clown`·`Reason` 끔, 칸 연결.

## 한 줄 요약 (면담용)

"한 판 동안 두 사람 잔고가 바뀔 때마다 `GameManager`가 점을 하나씩 모은다. 이기면 `ResultChartView`가 그 점들을 도트 텍스처에 계단 모양 선으로, 1.5초 동안 왼쪽부터 그린다. 광대 선이 0에 닿은 곳마다 X, 마지막(결정타)은 금색 X."

## 입력 → 조건 → 결과

| 입력 | 조건 | 결과 |
|---|---|---|
| 라운드 시작(`StartRound`) | — | 라운드 첫 점 번호를 `roundStarts`에 넣고, 두 잔고로 점 하나. 새 두 사람의 `BalanceChanged`를 들음 |
| `TakeDamage` / `Heal` 성공 | 값이 지난 점과 다름 | 점 하나 더(`RecordBalances`). 같으면(잔고 −0 등) 안 찍음 |
| 새 판(`StartGame`) | — | 기록을 비움 |
| 승리 연출 ③ 화면이 밝아질 때 | — | `chart.Begin(기록)`: 기록을 복사해 두고 빈 차트 |
| 승리 연출 ④ 두 번째 줄 | — | `DrawChart`: 1.5초 동안 진행도 0 → 1. 점을 지날 때마다 틱(0.05초에 한 번까지) |
| Space·클릭·Esc | 연출 중 | 진행도 바로 1(소리 없이), 모든 줄 보임 |

## Participant.cs

| 바뀐 줄 | 왜 |
|---|---|
| `public event System.Action BalanceChanged;` | "잔고가 바뀌었다"를 알리는 방송. 누가 듣는지는 Participant가 모름(GameManager가 구독) |
| `BalanceChanged?.Invoke();` (TakeDamage 끝, Heal 성공 때) | 잔고가 바뀌는 곳이 이 두 함수뿐이라 여기서 알리면 빠짐없음(캔들·복권·채권·회복 아이템 모두). `?.` = 듣는 쪽이 없으면 그냥 넘어감 |

## GameManager.cs

| 바뀐 줄 | 왜 |
|---|---|
| `balanceHistory` (`List<Vector2Int>`) | 점 목록. `Vector2Int`의 x = 내 잔고, y = 광대 잔고(정수 두 개 묶음) |
| `roundStarts` | 각 라운드 첫 점 번호. 차트에서 라운드 사이 선을 끊고 점선을 넣는 데 씀 |
| `IReadOnlyList` 속성 2개 | 화면은 읽기만, 바꿀 수 없게 |
| `RecordBalances()` | 지금 두 잔고로 점 하나. 라운드 첫 점이 아니고 지난 점과 같으면 안 찍음 |
| `StartGame`: `Clear()` 두 줄 | 다시하기 = 새 차트 |
| `StartRound`: `roundStarts.Add` → `RecordBalances()` → `+=` 두 줄 | 라운드마다 Participant를 새로 만들므로 매번 새로 구독. 지난 라운드 사람은 더 안 쓰여서 알림도 안 옴 |

## ResultChartView.cs (새 파일)

| 부분 | 왜 |
|---|---|
| `[RequireComponent(typeof(RawImage))]`, `Awake`에서 `Texture2D` 448×160, `FilterMode.Point` | `ChartLinesView`와 같은 방법: 화면 단위 224×80의 2배 도트, 흐리지 않게 |
| 색 칸 8개 | 팔레트 안의 색만(bg0·gray0·green2/green0·red3/red0·gold2) — 새 색 없음 |
| `Begin` | 기록을 복사(다시하기로 원본이 비워져도 화면 유지), 최댓값으로 세로 크기, 가로 위치 계산, 진행도 0 |
| `LayoutX` | 점 하나에 한 칸, 라운드가 바뀌는 곳에 빈 칸 하나 |
| `SetProgress(value, sound)` | 진행도만큼 왼쪽부터 보이게 다시 그림. 새로 지난 점이 있고 틱 간격이 지났으면 틱 |
| `Draw` | 바탕 → 0선(점선) → 라운드 경계(세로 점선) → 광대 선 → 내 선(위에) → 0이 된 곳 X |
| `DrawSeries` | 라운드 안에서만 잇고, 계단 모양(수평 → 중간에서 수직 → 수평): 잔고는 사건 순간에 뚝 바뀌므로 |
| `Segment` | 두께 2도트 + 아래 그림자 1도트 |
| `Cross` | 광대가 0이 된 곳: 라운드 끝은 빨간 작은 X, 마지막 점(결정타)은 금색 큰 X |

## AudioManager.cs

| 바뀐 줄 | 왜 |
|---|---|
| `chartTickClip`, `chartTickVolume = 0.5` | 차트 틱 소리와 크기(점이 많아 자주 나므로 절반) |
| `PlayChartTick()` | 다른 효과음과 같은 재생기 |

## ResultPanel.cs

| 바뀐 줄 | 왜 |
|---|---|
| `chart`, `chartSeconds = 1.5f` | Spec Q17 "약 1.5초" |
| `lineObjects`의 `reasonText` → `chart.gameObject`, `reasonText` 끔 | 줄 순서: 생존 → 차트 → 결정타 → 기록 → 버튼(Q18). "광대의 잔고가 0이 되었다"는 차트가 대신 보여 줌 |
| `statsText` 한 줄 | 통계는 작게 한 줄(Q18) |
| `chart.Begin(...)` | 화면이 밝아지기 전에 빈 차트로 |
| `if (n == 2) yield return DrawChart(); else ...` | 차트 줄은 다 그려질 때까지 기다리고 다음 줄 |
| 끝에 `chart.SetProgress(1f, false)` | 건너뛰었을 때 소리 없이 다 그린 모습 |
| `DrawChart()` | 0 → 1까지 매 프레임 진행. 건너뛰기면 멈춤 |

## tools/make_sfx.py

`charttick` 후보 A(단말기 "삑")·B(부드러운 "핍")·C(계전기 "딸깍"), 0.025~0.035초. `python tools/make_sfx.py charttick .scratch/result-fx/candidates`. 지금 게임에는 **임시로 A**(`Audio/Sounds/charttick.wav`) — 사용자가 듣고 고름.

## 씬 (MCP)

결과 화면(승리 전용, 패배는 `gameOverRoot`): `Title` 가운데 위, `Chart` (48,−44) 224×80, `CauseLabel`·`Cause` 차트 아래 오른쪽 맞춤, `Stats` 가운데 한 줄, 버튼 2개 가운데. `Box`·`Clown`·`Reason` 끔(Q19: 결과 화면에 광대 없음). `ResultPanel.chart`·`ResultChartView.audioManager`·`AudioManager.chartTickClip` 연결. 저장 뒤 카메라 rect (0,0,1,1)로 되돌리고 다시 저장.

## 확인 (2026-12-08, MCP Play)

| 항목 | 결과 |
|---|---|
| 기록 개수(C7) | 라운드 3개 + 잔고 바뀜 14번 = 17점, 마지막 매도 뒤 18점·마지막 점 5/0 = 실제 잔고. 다시하기 뒤 1점(새 판 첫 점) |
| 승리 화면(C8) | 생존 → 차트(라운드 경계 점선 2개, 라운드 끝 빨간 X 2개, 금색 X 1개) → 결정타 → 한 줄 기록 → 버튼. 매도부터 끝까지 5.4초 |
| 건너뛰기(C12) | 차트 진행 0.20에서 Space → 1.00, 8개 모두 보임, 일시정지 안 열림 |
| Console | 오류 0 |

못 한 것: 틱 소리 직접 듣기(후보 고르기), 실제 키·마우스, 퇴행 T65~T68·T143, 패배 화면 다시 보기(코드 경로는 안 바뀜).

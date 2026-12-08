# draft/150 — 이기면 금화가, 지면 빨간 캔들이 쏟아진다

> Grilling 라운드 12(Q57~Q62, 전부 채택, 2026-12-09). 사용자: "좀 더 화려했으면 좋겠어."
> 바뀐 파일: `ResultPanel.cs`·`ChartLinesView.cs`·`AudioManager.cs`·`DustMotes.cs`, 새 파일 `ResultFx.cs`(`150.diff`). 코드는 AI가 작성해 Scripts에 직접 반영.
> 소리: `tools/make_sfx.py fx`(금화 짤랑·폭락 우웅, 후보 A 사용·B 예비). 그림은 새로 만들지 않고 지금 있는 동전(`HUD/coin-on`)·하락 캔들(`Play/candle-down`)을 씀.

## 새 파일 — ResultFx.cs

승리 화면(`CoinRain`)·패배 화면(`CandleRain`)에 하나씩. 같은 코드, Inspector 설정만 다름.

| 줄 | 왜 |
|---|---|
| `Awake`: 조각 60개를 미리 만들어 꺼 둠 | 떨어질 때마다 새로 만들고 지우면 쓰레기가 쌓임 → 미리 만든 칸을 돌려씀(풀) |
| `anchorMin = anchorMax = (0, 1)` | 결과 화면의 다른 칸과 같은 "왼쪽 위 기준" 좌표 |
| `Flash()` | 글자가 박힐 때 화면 전체 막을 `flashSeconds`(0.1초) 동안 켬. `unscaledTime` = 멈춤(timeScale 0) 중에도 꺼지게 |
| `Begin(withBurst)` | 쏟아짐 시작. 건너뛰기면 `false` → 처음 쏟아짐 없이 잔잔한 것만. 이미 돌고 있으면 그대로(끝 블록에서 또 불려도 한 번) |
| `Begin`: 글자 자리·색 기억 | 글리치·빛 지나감 뒤 원래대로 돌리려고 |
| `Stop()` | 다시하기 → 조각 모두 끄고 글자 원래대로 |
| `Update`: `spawnDebt += burstCount / burstSeconds * dt` | 1초에 몇 개를 떨어뜨릴지 소수로 쌓다가 1이 넘을 때마다 하나 → 프레임 속도가 달라도 같은 양 |
| 그 뒤 `trickleInterval × 0.7~1.3`마다 1~2개 | 박힌 뒤엔 잔잔하게(Q60) |
| `Step`: `vel.y -= gravity * dt` | 떨어지는 속도가 점점 빨라짐(중력) |
| 금화: `localScale.x = |cos(phase)|`(최소 0.15) | 도는 동전 — 가로 폭이 줄었다 늘었다. 완전히 0이면 사라져 보여 얇게 남김 |
| 금화: `landY`에 닿으면 한 번 `−vel.y × 0.3`로 튀고, 두 번째에 누움 | 테이블에 "탁" 튀었다 눕는 느낌. 누운 뒤 `lieSeconds` 머물고 0.5초에 흐려짐 |
| 캔들: `turn`(도/초)만큼 기울며 떨어지고 −200 아래면 끔 | 하락 캔들이 비처럼 쏟아져 화면 밖으로 |
| `Place`: `Mathf.Round` | 도트 칸에 맞춤 |
| `UpdateLetters`: `letterInterval`마다 효과 | 승리 3초마다 빛, 패배 4초마다 글리치(Q58·Q59) |
| `Shine(k)`: 꼭짓점마다 빛 띠와의 거리로 색 섞기 | 글자 하나 = 사각형 1개(꼭짓점 4개) → 띠 반쪽 폭(`shineWidth` 30)을 글자 폭쯤으로 넓혀야 그라데이션이 보임(처음 10은 안 보였음). `x + y × 0.4` = 살짝 기운 빛 |
| `Upload()` | TMP의 `UpdateVertexData`가 글자가 두 번째 아틀라스(Galmuri Multi Atlas)에만 있을 때 빈 칸에서 NullReference → 꼭짓점이 있는 칸만 직접 올림 |
| `Glitch()` | 프레임마다 글자를 1~2칸 엇갈려 밀고 navy2/원래 색을 번갈아 → 0.12초 지지직 |

## 바뀐 줄 — ResultPanel.cs

| 줄 | 왜 |
|---|---|
| `victoryFx`·`defeatFx`·`chart`·`crashDots`·`crashSeconds` | 화면별 효과, 뒤 벽 시세 선, 폭락 깊이(−120 = 바닥까지)·시간 |
| `Slam(…, ResultFx fx)` → `SlamLetter`에서 `fx.Flash()` | 글자 박힘마다 번쩍(Q61). 승리 gold3, 패배 red4(각 ResultFx 설정) |
| 승리 박힘 뒤 `victoryFx.Begin(true)` + `PlayCoins()` | 금화 비 + 짤랑. 건너뛰었으면 하지 않음 |
| 승리 끝 블록 `victoryFx.Begin(false)` | 건너뛰었어도 최종 모습엔 잔잔한 금화·빛 |
| 패배 박힘 뒤 `chart.Crash` + `defeatFx.Begin(true)` + `PlayCrash()` | 시세 선 곤두박질 + 캔들 비 + "우웅" |
| 패배 끝 블록 `chart.Crash`·`defeatFx.Begin(false)` | 건너뛰어도 최종 모습은 폭락한 선(소리 없이) |
| `RestoreRoom`: `Stop()`·`chart.Release()` | 다시하기 → 모두 치움, 시세 선 평소대로 |

## 바뀐 줄 — 나머지

| 파일 | 줄 | 왜 |
|---|---|---|
| `ChartLinesView` | `Crash(target, seconds)` | 평소 출렁임(떨어졌다 회복)과 달리 떨어져서 바닥에 머묾. `k²` = 처음엔 천천히, 끝에 빠르게. `crashed`로 한 번만 |
| | `Release()` | 출렁임 0, 평소대로 |
| | `UpdateSpike`: `if (crashed) … return` | 폭락 중엔 회복 단계를 건너뜀. 새로 붙는 값에만 Spike가 더해지므로 선이 오른쪽 끝에서 곤두박질쳐 왼쪽으로 밀려가며 결국 바닥에 깔림 |
| `AudioManager` | `coinsClip`·`crashClip`·`PlayCoins()`·`PlayCrash()` | 새 소리 2종 |
| `DustMotes` | `count = 42` | 먼지 3배(Q58). Scene 값도 42 |

## Scene (MCP)

- `ResultScreen`: Background → Dust → Vignette → **CoinRain**(ResultFx, 동전 8.5×5, letters = Title·Title2, shine) → Band → 글자 … → **Flash**(맨 위, 꺼짐)
- `GameOverScreen`: Vignette → **CandleRain**(ResultFx, 캔들 5×18, letters = DefeatTitle·DefeatTitle2, 글리치 4초) → Band → 글자 … → **Flash**
- `ResultPanel`: victoryFx·defeatFx·chart 연결 / `AudioManager`: `result-coins.wav`·`result-crash.wav`

## 확인 (MCP Play, `DebugEnd`)

- 승리: 금화 43개가 쏟아져 테이블에 튀고 쌓임 → 잔잔, "생존" 위 금색 빛 지나감, 먼지 많아짐
- 패배: 시세 선 폭락(Spike −120) → 바닥에 깔림, 캔들이 기울며 떨어짐, "배" 글자 navy·엇갈림 글리치
- 다시하기: 금화 0·캔들 0·Spike 0
- 승리 건너뛰기: 쏟아짐 없이 잔잔한 금화만
- Console 오류 0 (시험 중 한 번 Play 중에 파일을 고쳐 Unity가 다시 컴파일하며 오류가 났음 — 코드 문제 아님, 새로 Play해서 0 확인)
- 남은 것(사용자): 직접 보기·듣기 — 금화·캔들 양과 속도, 번쩍임 세기, 소리

## 사용자 확인 뒤 고침 (Scene만, 코드 변경 없음)

| 문제 | 원인 | 고침 |
|---|---|---|
| 승리: 빨간 코가 모니터 아래와 겹침 | `ClownNose`(그림 순서 12)가 모니터(15) 바로 아래 걸쳐 아래 반만 삐져나옴 | 위치 (0, −18) → (−64, −20), 모니터 왼쪽 테이블 위 |
| 패배: "패배"가 가운데로 안 보임 | `GameOverScreen`이 화면 전체로 늘어나는 칸인데 sizeDelta가 (16, 16) → 왼쪽 위 모서리가 화면 밖 8칸 → 왼쪽 위 기준 칸(글자·플레이 타임·버튼)이 모두 왼쪽 8·위 8 밀림 | sizeDelta (0, 0) — 승리 `ResultScreen`과 같게 |
| 패배: 더 오른쪽으로(사용자) | 글자 그림 자체가 칸 가운데보다 약 3칸 왼쪽 | "패"·"배" x 138·182 → 144·188 |

## 패배 화면에서 광대가 계속 웃음 (사용자 "패배했을 때 광대가 계속 웃게 해봐", `150-laugh.diff`)

| 줄 | 왜 |
|---|---|
| 검은 화면 때 `SetFace(laughFace)` (전: `SetFace(null)`) | 평소 얼굴로 돌리지 않고 "하하." 때의 웃는 얼굴 그대로 — 149 Q55(평소 얼굴로 조용히 기다림)를 뒤집음 |
| `defeatLaughEvery = 0.4f`, `nextDefeatLaugh` | 다시 웃는 간격. 처음 2.5초 → 사용자 "계속 위아래로" → ClownView `bobSeconds`(0.4)와 같게 = 쉬지 않고 들썩임(Scene 값도 0.4) |
| `UpdateDefeatLaugh()` | 붉은 빛 속 방이 드러나기 시작한 뒤(`defeatReveal > 0`)부터 간격마다 `clownView.Laugh()` = 147의 웃음 동작(위아래 두 번 들썩임). 판이 끝난 뒤엔 Laugh가 얼굴을 평소로 돌리지 않으므로 계속 웃는 얼굴 |
| 다시하기 | `RestoreRoom`이 원래대로 `SetFace(null)` → 평소 얼굴, 제자리(y −10) 확인 |

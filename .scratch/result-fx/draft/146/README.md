# draft/146 — 이기면 "생존"이 쾅 박히고 방이 어둠 속으로 사라진다

> AI가 작성하고 Scripts에 직접 반영(2026-12-08, CLAUDE.md 4장 result-fx 예외). 면담 대비로 아래 줄별 설명을 읽고 내 말로 설명할 수 있어야 한다.
> 파일: `146.diff`(AudioManager·UIManager), `ResultPanel-143-146.diff`(ResultPanel — 143과 146 변경이 함께 들어 있음. 146 부분은 아래 표)
> 구현 중 사용자 추가 지시: "생존 두 글자니까 한 글자씩 박히면 좋겠다" → "생" 쾅, 0.3초 뒤 "존" 쾅.

## 흐름 (마지막 대사 뒤)

| 시각 | 화면 | 코드 |
|---|---|---|
| 0초 | 빈 자리 위에 "생"이 2배 크기에서 0.12초 만에 떨어져 멈춤 → 쾅·흔들림·한 프레임 금색 | `Slam()` → `SlamLetter(생)` |
| 0.42초 | "존"도 같게 | `SlamLetter(존)` |
| 0.55초~2초 | 방이 bg0 단색으로 덮임(1.5초) | `SetBackgroundAlpha` 반복 |
| 2.05초 | 플레이 타임 | `SetLines(2)` |
| 2.35초 | 버튼 | `SetLines(3)` |

## `UIManager.cs`

| 줄 | 왜 |
|---|---|
| `public void ShakeScreen(float strength, float seconds)` | 피해 없이 화면만 흔드는 입구. 세기는 "피해 흔들림의 몇 배", 흔들림 끄기 설정(`screenShake`)을 그대로 따름 |
| 흔들던 중이면 먼저 제자리로 | 두 흔들림이 겹쳐 화면이 어긋난 자리에 멈추지 않게(피해 흔들림과 같은 방법) |
| `ShakeRoutine(int dots, float seconds)` | 원래 피해용으로 값이 고정돼 있던 것을 받는 값으로 바꿈. 피해 때는 전과 같은 `shakeDots, shakeSeconds`를 넘기므로 동작이 같다 |

## `AudioManager.cs`

| 줄 | 왜 |
|---|---|
| `[SerializeField] AudioClip[] slamClips;` | "쾅" 소리 칸 여러 개 = 글자마다 다른 소리(0번 = "생", 1번 = "존"). 사용자 선택 slam C → `slam-1.wav`·`slam-2.wav` |
| `PlaySlam(int index, ...)`: `Mathf.Clamp(index, 0, slamClips.Length - 1)` | index번째 글자 소리. 칸보다 글자가 많으면 마지막 칸 소리(배열 밖으로 나가 오류 나지 않게). 칸이 비면 아무 소리 없이 끝 |
| `public void PlaySlam(float scale = 1f)` | 140 칭호 도장은 같은 소리를 작게(`scale`) 쓸 예정 |

## `ResultPanel.cs` (146 부분)

| 줄 | 왜 |
|---|---|
| `TMP_Text[] titleLetters` (`titleText` 대신) | "생"·"존"을 따로 둔 글자 칸. 한 글자씩 박히게(사용자 지시) |
| `darkenSeconds = 1.5f` | 박힌 뒤 방이 단색으로 덮이는 시간(Q37). 143은 0.4초 반투명 막이었음 |
| `ui`, `slamSeconds`, `slamFromScale`, `slamShake`, `slamShakeSeconds`, `slamFlashColor`, `slamGap` | 박힘에 쓰는 값. 모두 Inspector에서 조절 |
| `titleColor = titleLetters[0].color` | 금색 한 프레임 뒤 돌아갈 원래 색(크림) |
| `lineObjects`를 목록으로 만듦 | 글자 칸 수가 정해져 있지 않아도 되게(0줄 = 글자들, 1 = 플레이 타임, 2 = 버튼) |
| ⑤ `SetBackgroundAlpha(0f)` → `Slam()` → 단색 → `n = 2`부터 | 처음엔 빈 자리가 보이는 채로 글자가 박히고, 그 뒤 방이 사라짐(Q33). 글자 줄(1)은 `Slam`이 직접 켜므로 2부터 |
| `Slam()` | 글자를 모두 숨긴 뒤 하나씩. 두 번째부터는 `slamGap`(0.3초) 쉬고 |
| `SlamLetter`: `Mathf.Lerp(slamFromScale, 1f, k * k)` | k²(제곱)이라 처음엔 천천히 줄고 끝에 빠르게 = 위에서 떨어져 내려앉는 느낌. 1을 넘었다 돌아오는 값이 없어 튕기지 않음(Q34) |
| `if (game.SkipRequested) yield break;` | 건너뛰었으면 소리·흔들림 없이(Q40) |
| `PlaySlam(index)`·`ShakeScreen(2, 0.25)`·`letter.color = slamFlashColor; yield return null;` | 멈추는 그 프레임에 쾅 + 흔들림(피해의 2배, 0.25초) + 한 프레임만 금색 |
| `ResetTitle()` | 끝·건너뛰기·다시하기 때 글자 크기 1·원래 색으로 |

## Scene (MCP)
- `ResultScreen/Title`("생", (138, −70))·`Title2`("존", (182, −70)) — 원래 Title을 복사해 둘로. 크기 40 그대로.
- 플레이 타임 y −112, 다시하기 −128, 타이틀 −143(가운데 아래로, 140 칭호 도장 자리를 비움).
- Background = bg0 `#0E1016` 불투명(목표값). `ResultPanel.ui` = UIManager.

## 확인 (2026-12-08, MCP Play)
- 기록: "생" 박힘 → 0.42초 "존" 박힘(금색 한 프레임 뒤 크림) → 흔들림 ±4도트 → 0.8초 제자리 → 2초 bg0 불투명 → 2.05초 플레이 타임 → 2.35초 버튼 → 끝. 흔들린 화면은 정확히 제자리, 콘솔 오류 0
- 최종 화면 캡처: 단색 위 "생존"·플레이 타임·버튼
- 소리: `Slam()`이 글자 순서 `i`를 `SlamLetter(letter, i)`로 넘기고, 그 안에서 `PlaySlam(index)` → 첫 글자와 마지막 글자가 다른 소리(마지막이 더 찰짐)
- 아직: 귀로 듣기, 실제 키로 건너뛰기, 직접 보기

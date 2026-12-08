# draft/149 — 결과 화면 뒤에 방이 어둡게 남는다

> Grilling 라운드 11(Q49~Q56, 전부 채택, 2026-12-08). 바뀐 파일: `ResultPanel.cs`, 새 파일 `DustMotes.cs`(`149.diff`). 코드는 AI가 작성해 Scripts에 직접 반영. 그림은 `tools/make_art_epilogue.py resultbg`.

## 바뀐 줄 — ResultPanel.cs

| 줄 | 왜 |
|---|---|
| `roomDim = 0.6f` | 방을 덮는 막의 투명도. 승리·패배 같은 값(Q50). 예전 `backgroundAlpha`(Scene 값 1 = 단색)를 대신함 |
| `hideOnResult` | 결과 화면에서 숨길 것 목록(잔고 전광판·폰·라운드 글자·단말기·레버리지·캔들, Q56). Scene에서 연결 |
| `defeatGlowDark`·`defeatGlowBright`·`defeatGlowSeconds` | 패배 붉은 빛: bg1 ↔ red0 사이를 4초에 한 번 숨 쉬듯(Q54) |
| `defeatBackground` = `gameOverRoot.GetComponent<Image>()` | 패배 화면 바탕 막(원래 불투명 검정)을 붉은 반투명 막으로 바꿔 씀 — 새 물체 없이 |
| `defeatReveal` (-1 / 0~1) | -1 = 안 씀, 0 = 검정 그대로, 1 = 붉은 빛 속 방이 다 드러남. `Update`가 이 값으로 색을 정함 |
| Awake: `transform is RectTransform` → `CanvasGroup` | UI는 다른 스크립트(UIManager 등)가 켜고 끄므로 투명도로 숨김(143의 `hideWhenGone`과 같은 방식) |
| Awake: 월드 그림은 `SetActive` | 단말기·캔들 그림은 스크립트가 `.enabled`만 바꾸고 물체는 안 켬 → 물체를 꺼도 안전. 끄기 전 상태(`hideWasActive`)를 기억해 그대로 되돌림 |
| `Update`: `UpdateDefeatGlow()` 먼저 | 아래 줄들이 결과 화면이 아니면 일찍 return 하므로 그 앞에서 |
| 승리: `SetBackgroundAlpha(roomDim * t / darkenSeconds)` | 단색 대신 60%까지만 → 불 켜진 방·빈 의자·코가 뒤에 보임(Q37 뒤집음) |
| `ClownGone()` 안 `HideHud(true)` | 승리는 불이 켜져 광대가 떠난 순간부터 방·의자·테이블만 |
| `HideHud(bool)` | 숨김·되돌림을 한 곳에서. `hudHidden`으로 두 번 불러도 한 번만(되돌릴 상태를 덮어쓰지 않게) |
| `UpdateDefeatGlow()` | `0.5 − 0.5·cos` = 0에서 시작해 1까지 갔다 돌아오는 부드러운 곡선. 투명도는 `roomDim`, 드러나는 정도는 검정 → 붉은 빛 `Lerp` |
| 패배 검은 화면 때: `roomFlicker` 끔 + `LightsOut()` + `SetFace(null)` + `HideHud(true)` + `defeatReveal = 0` | 검은 화면 뒤에서 미리 방을 바꿔 둠: 전등 꺼짐, 광대는 웃는 얼굴 대신 평소 얼굴(Animator 숨쉬기·깜빡임이 다시 보임, Q53). 평소 전등 깜빡임이 다시 켜지지 않게 승리와 같이 멈춤 |
| "패배" 쾅 뒤 `defeatReveal = t / darkenSeconds` | 1.5초 동안 검정이 걷히며 붉은 빛 속 광대가 드러남(Q52) |
| 끝 블록 `defeatReveal = 1f` | 건너뛰기 → 바로 최종 모습 |
| `RestoreRoom`: `HideHud(false)`, `defeatReveal = -1`, 바탕 색 되돌림 | 다시하기 → 모두 원래대로 |

## 새 파일 — DustMotes.cs (Q51)

| 줄 | 왜 |
|---|---|
| `beam` = LampBeam | 빛줄기 자리를 손으로 적지 않고 월드 그림에서 잼 → 그림·카메라가 바뀌어도 따라감 |
| `Awake`: 1×1 Image 14개 | 캔버스 1칸 = 도트 하나. 그림 파일 없이 색만(gold2·gold1·gold3) |
| `MeasureBeam()` | 월드 → 화면(`WorldToScreenPoint`) → 이 판의 좌표(`ScreenPointToLocalPointInRectangle`). 결과 화면이 켜질 때(`OnEnable`)마다 |
| `height[i] += riseSpeed …` | 천천히 위로. 맨 위를 넘으면 아래에서 새 가로 자리로 다시 |
| `Mathf.Lerp(1f, topWidth, height)` | 빛줄기는 위가 좁은 원뿔 → 위로 갈수록 가로 범위를 좁힘 |
| `Mathf.Round(x)`·`Round(y)` | 도트 칸에 맞춰 흐릿하게 걸치지 않게 |
| `alpha = 반짝임 × sin(height·π)` | 천천히 밝아졌다 흐려지고, 위·아래 끝에서는 사라져 갑자기 튀어나오지 않음 |

## Scene (MCP)

- `ResultScreen`: Background → **Dust**(DustMotes, 화면 전체) → **Vignette**(320×180) → **Band**(224×120, 글자·버튼 뒤) → 글자
- `GameOverScreen`: **Vignette** → **Band** → 글자 (바탕 막은 GameOverScreen 자체 Image)
- `ResultPanel.hideOnResult` 24개: TerminalTitle·QuestionMark·LeverageTitle·LeverageCount·NextDamage·BalanceBoard·ClownBalance·ClownPhoneClosed·RoundTurn·PlayerBalance·TurnBanner·ClownSpeech·PhoneClosed·MonitorButton·LotteryPopup(UI) + Terminal·LeverageBox·ShownCandle·KnownCandle·Flame1~3·MonitorOutline·BaselineFlash(월드)

## 확인 (MCP Play, F9·F10 대신 `DebugEnd`)

- 승리: 생존 → 방 60%, 빈 의자·코·시세 선 보임, 금색 먼지가 빛줄기 안에서 떠다님, 전광판·폰·단말기 숨김
- 다시하기 → 평소 방(모두 다시 보임)
- 패배: 대사 → 패배 → 붉은 빛 속 방, 어두운 광대, 붉은 빛이 밝아졌다 어두워짐
- 패배 도중 건너뛰기 → 최종 모습
- Console 오류 0
- 남은 것(사용자): 직접 보기 — 어두운 정도(0.6), 먼지 수·속도, 붉은 빛 세기

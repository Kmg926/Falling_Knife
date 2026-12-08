# draft/143 — 이기면 어둠 속 광대가 자리를 넘기고 떠난다

> AI가 작성하고 Scripts에 직접 반영(2026-12-08, CLAUDE.md 4장 result-fx 예외). 면담 대비로 아래 줄별 설명을 읽고 내 말로 설명할 수 있어야 한다.
> 파일: `143.diff`(ResultPanel·ClownView 바뀐 줄), `EpilogueDialog.cs`(새 파일 전문)

## 흐름 (승리 순간부터)

| 시각(대략) | 화면 | 코드 |
|---|---|---|
| 0초 | 광대 얼굴에 검은 그늘(`clown-shadow`), 전등 3번 깜빡 | `clownView.SetFace(shadowFace)` → 137 깜빡임 |
| 0.6초 | 전등 꺼짐, 음악 줄어듦 | `LightsOut()`, `FadeMusic()` (137 그대로) |
| 1초 | 어둠 속 대사 "……칼을 넘길 줄 아는군." → "이 자리는 이제 네 거다." | `epilogue.Say(darkLines, …)` |
| 4.7초 | 딸깍, 전등 켜짐. 광대·광대 폰·말풍선 사라지고 빈 의자·빨간 코 | `audioManager.PlayClick()`, `ClownGone()` |
| 5.5초 | 대사 "다음 손님이 오면… 네가 말해 줘." | `epilogue.Say(lightLines, …)` |
| 8.3초 | 어두운 막(투명도 0 → 0.85) → 생존 → 플레이 타임 → 버튼 | `SetBackgroundAlpha`, `SetLines(n)` |
| 9.6초 | 연출 끝, 키 입력 받음 | `game.EndEnding()` |

Space·클릭·Esc 한 번(`game.SkipRequested`) → 모든 기다림·대사가 바로 끝나고 마지막 "끝" 묶음이 최종 모습(빈 자리 + 최종 화면)으로 맞춘다.

## 새 파일 `EpilogueDialog.cs` — 줄별 설명

| 줄 | 왜 |
|---|---|
| `[SerializeField] GameObject dialogBox; TMP_Text lineText;` | 시작 스토리의 대사 상자를 Scene에서 복사해 둔 것(`HUD/Epilogue`). 그림·글꼴·자리가 시작 스토리와 같다(Q31) |
| `Image black` | 144(패배 대사)에서 쓸 화면 전체 검정. 143에서는 안 씀 |
| `charSeconds`·`punctSeconds`… | 시작 스토리와 같은 값. 글자 속도가 같아야 "같은 광대"로 들림 |
| `autoNextSeconds = 1.2f` | 한 줄이 다 나온 뒤 저절로 다음 줄로(Q31). 누르는 키는 건너뛰기로 쓰기 때문에 "다음 줄" 키가 없다 |
| `public IEnumerator Say(string[] lines, Func<bool> skip)` | 여러 줄을 차례로. `skip`은 "건너뛰기를 눌렀나"를 묻는 함수 — 이 클래스는 GameManager를 몰라도 된다(144에서도 그대로 씀) |
| `dialogBox.SetActive(true)` … `false` | 말하는 동안만 상자를 보임 |
| `for (… t < autoNextSeconds && !skip(); t += Time.unscaledDeltaTime)` | 기다리는 중에도 건너뛰기를 매 프레임 확인. `unscaled`라 시간 배율과 상관없이 같은 길이 |
| `Type`: `lineText.maxVisibleCharacters` | 글은 다 넣어 두고 보이는 글자 수만 늘림(줄바꿈 자리가 처음부터 정해져 글자가 흔들리지 않음 — 시작 스토리와 같은 방법) |
| `sounded++ % charsPerSound == 0` | 2글자마다 광대 목소리 한 번, 문장부호·빈칸은 소리 없음 |
| `IntroStory.PauseAfter(...)` | 문장부호 뒤 멈춤 계산은 시작 스토리의 공용 함수를 그대로 씀(규칙을 두 번 쓰지 않음) |
| `Hide()` | 건너뛰기·다시하기 때 상자와 검정을 모두 숨김 |

## `ClownView.cs` 바뀐 줄

| 줄 | 왜 |
|---|---|
| `Sprite faceOverride; SpriteRenderer body; Renderer[] parts;` | 덮어 씌울 얼굴, 광대 몸 그림, 몸+눈 덮개 그림 목록 |
| `public void SetFace(Sprite face)` | 다른 얼굴로 바꿈(`null`이면 평소). 덮는 동안 눈 덮개(`Eyes`)는 `forceRenderingOff`로 그리지 않음 — 안 그러면 밝은 평소 눈이 그늘 위에 그려진다. clown-hurt 145도 이 함수를 쓸 예정 |
| `public void SetHidden(bool on)` | 광대가 자리를 떠남: 모든 그림을 그리지 않음. `SetActive(false)`가 아니라 그리기만 끄므로 Animator·깜빡임 타이머는 그대로 돈다 |
| `CacheParts()` | 처음 부를 때 한 번만 그림 목록을 찾아 둠 |
| `void LateUpdate() { … body.sprite = faceOverride; }` | Animator가 매 프레임 숨쉬기 그림을 정한 **뒤**(LateUpdate는 Animator보다 늦게 돈다) 몸 그림만 바꿔 끼운다. Animator 상태를 건드리지 않으니 덮개를 벗기면 숨쉬기가 끊김 없이 이어진다 |

## `ResultPanel.cs` 바뀐 줄

| 줄 | 왜 |
|---|---|
| 그림·글자 칸 정리(`box`·`clown`·`reasonText`·`causeText`·색 칸 등 삭제) | 120 이후 이 화면은 승리 전용이고, 3판에서 결정타·통계·광대 그림·상자를 뺐다(사용자 "통계에 매몰"). Scene의 해당 물체도 지움 |
| `background` 설명 바꿈 | 이제 반투명 검은 막. Scene에 둔 투명도(0.85)가 목표값 |
| `[Header("result-fx 143 …")]` 새 칸 | 대사 상자, 딸깍 소리, 그늘 얼굴, 빈 의자·코, 숨길 광대 폰·말풍선, 대사 문구(Inspector에서 고칠 수 있게), 시간 |
| `const int LineCount = 3` + `lineObjects`/`lineOf` | 차례로 나오는 줄이 생존 → 플레이 타임 → 버튼 3단계로 줄었다 |
| `backgroundAlpha = background.color.a;` | 막의 목표 투명도를 처음에 기억(연출에서 0부터 올리므로) |
| `goneGroups` (Awake) | 광대 폰·말풍선에 투명도 칸(CanvasGroup)을 붙여 둠. `SetActive`로 끄면 각 View가 화면 갱신 때 다시 켤 수 있어서 투명도로 숨긴다(시작 스토리와 같은 방법) |
| `Refresh`: `titleText.text = "생존"; statsText.text = $"플레이 타임 …"` | 최종 화면 글자는 이 둘만 |
| `VictoryRoutine` ① 앞 `clownView.SetFace(shadowFace)` | 불이 꺼지기 직전부터 그늘 진 얼굴(142 그림). 깜빡이는 동안 보인다 |
| ② `yield return epilogue.Say(darkLines, () => game.SkipRequested)` | 어둠 속 대사 2줄이 끝날 때까지 기다림 |
| ③ `if (!game.SkipRequested) audioManager.PlayClick(); ClownGone();` | 딸깍(건너뛰었으면 소리 없이) + 빈 자리 |
| ④ `epilogue.Say(lightLines, …)`, `Wait(afterLastLine)` | 광대는 없고 목소리만 남은 마지막 한 줄 |
| ⑤ `SetBackgroundAlpha(backgroundAlpha * t / darkenSeconds)` | 어두운 막이 서서히 짙어짐. 그 위에 줄이 하나씩 |
| 끝 묶음(`epilogue.Hide(); ClownGone(); …`) | 건너뛰기로 어느 단계에서 빠져나와도 최종 모습이 같도록 한 번 더 맞춤 |
| `ClownGone()` | 전등 원래 밝기, 광대 그림 숨김, 폰·말풍선 투명, 의자·코 켬 |
| `FadeCover`·`HideCover`·`endCover` 삭제 | 137의 "화면 전체를 검게 했다가 밝히기"를 쓰지 않음(빈 자리가 최종 화면 뒤에 비쳐 보이게) |
| `RestoreRoom`에 `SetFace(null)`·`SetHidden(false)`·폰·말풍선 투명도 1·의자·코 끔·`epilogue.Hide()` | 다시하기 때 모두 원래대로(C17) |

## Scene (MCP로 바꿈)
- `HUD/Epilogue` 새로: `HUD/Intro`를 복사 → `IntroStory`·건너뛰기 안내·예/아니오 지움, `EpilogueDialog` 붙임.
- `PlayArt/EmptyChair`(chair-empty, 광대와 같은 자리, 순서 0 = 테이블 뒤)·`PlayArt/ClownNose`(clown-nose, (0,−18), 순서 12) 새로, 평소 꺼짐.
- `ResultScreen`: Box·Clown·Reason·CauseLabel·Cause 지움. Background = 그림 없음 + 검정 투명도 0.85. 생존 = 가운데 위, 플레이 타임·버튼 = 패배 화면(GAME OVER)과 같은 자리·글자 버튼.

## 확인 (2026-12-08, MCP Play)
- 기록: 0초 그늘 얼굴·깜빡임 → 0.6초 꺼짐 → 1.0초 대사1 → 3.1초 대사2 → 4.7초 불 켜짐·광대·폰 숨김·의자·코 → 5.5초 대사3 → 8.3초 최종 화면 → 9.6초 끝. 콘솔 오류 0 (C13·C15)
- 1.5초에 Esc → 바로 빈 자리 + 최종 화면, 일시정지 안 열림 (C16)
- 다시하기 → 전등·광대 평소 얼굴·눈 덮개·폰 다시 보임, 의자·코·대사 꺼짐, 1라운드 (C17)
- 아직 안 함: 실제 키·클릭으로 건너뛰기, 소리 직접 듣기, 화면 분위기 직접 보기

# draft/144 — 지면 검은 화면에 광대의 마지막 말이 남고, "패배"가 쾅 박힌다

> Grilling 라운드 10(Q43~Q48, 사용자 "전부 추천대로"): 패배도 146처럼 한 글자씩 박힘 → 144에 합침. Q41(패배는 "뚝" 그대로)을 뒤집음.
> 코드는 AI가 작성해 Scripts에 직접 반영(CLAUDE.md 4장 result-fx 예외). 바뀐 파일: `ResultPanel.cs` 하나(`144.diff`). Scene은 MCP로.

## 순서 (Play로 잰 시간, 건너뛰기 없이)

| 시각 | 화면 | 코드 |
|---|---|---|
| 0초 | 내 잔고 0 → 광대가 몸을 숙여 웃는 그림(142 `clown-laugh`)으로, 말풍선 | `clownView.SetFace(laughFace)` |
| 2.0초 | 0.3초 동안 화면 전체가 굳음(138) | `Time.timeScale = 0` |
| 2.3초 | 뚝 — 페이드 없이 검은 화면, 패배 음악 먹먹함 시작 | `epilogue.SetBlack(true)`, `defeatDark = true`, `SetDefeat(true)` |
| 2.9초 | "칼을 잡았군." | `epilogue.Say(defeatLines, …)` |
| 4.3초 | "……다음." | (같은 함수, 1.2초 뒤 자동 넘김) |
| 6.7초 | 검은 패배 화면이 켜지고 "패" 쾅(첫 글자 소리·흔들림·한 프레임 밝은 빨강) | `Refresh` → `Slam(defeatLetters, …)` |
| 7.2초 | "배" 쾅(마지막 글자 소리, 더 찰짐) | `SlamLetter(…, 1, …)` |
| 7.6초 | 플레이 타임 | `SetDefeatLines(2)` |
| 7.9초 | 버튼 2개, 연출 끝 | `SetDefeatLines(3)`, `game.EndEnding()` |

## 바뀐 줄

| 줄 | 왜 |
|---|---|
| `laughFace`, `defeatLines`, `blackPause`, `defeatLetters`, `defeatFlashColor` | Inspector 칸. 웃는 그림, 대사 2줄, 검은 화면 뒤 첫 대사까지 0.6초, "패"·"배" 글자 칸, 박히는 순간 색(red4) |
| `defeatColor` | 글자 원래 색(Scene 값 red3)을 `Awake`에서 기억 — 한 프레임 밝게 한 뒤 되돌릴 색 |
| `defeatDark` | 뚝 검은 화면이 된 뒤인지. `Refresh`가 연출 중에 다시 불려도 음악 먹먹함을 끄지 않게 `SetDefeat(... (revealed \|\| defeatDark))`. 다시하기(`RestoreRoom`)에서 false |
| `BuildLines(...)` | 143·146에서 `Awake`에 직접 쓰던 "글자(0줄) → 플레이 타임(1줄) → 버튼(2줄)" 목록 만들기를 함수로. 승리·패배 화면이 같은 규칙을 씀 |
| `SetLines` / `SetDefeatLines` → `ShowLines` | n줄까지 보이게 — 같은 일을 두 목록에 |
| `Slam(letters, flash, baseColor)`, `SlamLetter(letter, index, flash, baseColor)` | 146 박힘을 글자 목록·색을 받게 바꿈. 승리는 (생존, 금색, 크림), 패배는 (패배, red4, red3). 소리는 글자 순서 `index`로 `PlaySlam(index)` |
| `ResetTitle` → `ResetLetters` 두 번 | 건너뛰기·다시하기 뒤 두 화면의 글자 크기·색을 원래대로 |
| `DefeatRoutine` ①~③ | 위 순서표. 각 기다림은 `Wait`(건너뛰기를 누르면 바로 끝), `Say`도 건너뛰기를 봄. 마지막 블록은 건너뛰었을 때도 최종 모습(검은 화면 + 패배 + 플레이 타임 + 버튼)으로 맞춤 — 박힘은 건너뛰면 소리·흔들림 없이 |
| `epilogue.Hide()` 위치 | 패배 화면(검정)을 켠 같은 프레임에 대사 상자의 검은 막을 치움 → 둘 다 검정이라 이어 보임 |

## Scene (MCP)

- `ShakeRoot/GameOverScreen`: 그림 `gameover-bg`(GAME OVER 글자·글리치) 뺌 → 검정 단색. 크기 +16(흔들림 ±4도트 때 가장자리에 방이 안 보이게)
- 새 글자 `DefeatTitle` "패" (138,−70)·`DefeatTitle2` "배" (182,−70): 승리 글자 칸 복사, 크기 40, red3 `#C43A3A`
- 플레이 타임 (60,−112), 버튼 (110,−128)·(110,−143): 승리 화면과 같은 자리
- `ResultPanel`: `Laugh Face` = `Sprites/Result/clown-laugh`, `Defeat Letters` = 위 두 칸

## 확인 (MCP Play)

- 순서·시간: 위 표. Console 오류 0
- 검은 화면 대사 중 Esc → 바로 최종 모습(글자 크기 1, 버튼 보임), 일시정지 안 열림
- 다시하기 → 1라운드, 패배 화면 꺼짐, 광대 원래 얼굴, 방 그대로
- 아직: 귀로 듣기(박힘 소리·먹먹함), 웃는 광대가 모니터에 많이 가려지는지 직접 보기, `gameover-bg` 그림은 이제 안 씀(지울지는 사용자)

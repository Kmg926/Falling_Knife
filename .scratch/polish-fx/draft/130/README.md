# draft 130 — 다시하기 화면 전환

바뀐 파일: `ScreenFade.cs`(새), `ResultPanel.cs`, `TutorialGuide.cs`(전: `*.before.cs`).

| 파일 · 바뀐 곳 | 왜 이렇게 동작하나 |
|---|---|
| `ScreenFade.CreateCover(canvas, name)` | Canvas 맨 위에 화면 전체 검정 Image를 만듦(앵커 0~1 = 꽉, 클릭 통과, 처음엔 꺼 둠). 튜토리얼·다시하기가 같이 씀 |
| `ScreenFade.Fade(img, from, to, seconds)` | 투명도를 from → to로(unscaled 시간). 시작할 때 맨 위로 올리고, 0이 되면 끔 |
| ResultPanel 버튼 `Retry` | 다시하기 클릭·Space·Enter(키는 onClick.Invoke)가 모두 여기로. 전환 중(`retrying`)이거나 게임이 안 끝났으면 무시 |
| ResultPanel `RetryRoutine` | 0.5초 어두워짐(타이틀 → 게임과 같음) → `BeginIntro`(덱 공개 연출·입력을 미루는 "시작 스토리 중" 상태) → `Restart`(1라운드부터) → 1초 밝아짐(시작 스토리와 같음) → `EndIntro`(한 판 시간 재기 시작 + 덱 공개 연출) |
| ResultPanel `Update` | 전환 중엔 결과 화면 키 입력을 무시 |
| TutorialGuide `FadeImage`·`FadeBlack` | 129에서 직접 만들던 검정 판을 ScreenFade로 바꿈(같은 동작). 시작 때는 판을 켜고 완전 검정으로 덮어 둠 |

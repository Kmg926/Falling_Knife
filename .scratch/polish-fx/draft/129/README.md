# draft 129 — 튜토리얼 페이드, 패배 음악 효과

바뀐 파일(전: `*.before.cs`): `TutorialGuide.cs`, `MusicPlayer.cs`, `ResultPanel.cs`.

| 파일 · 바뀐 곳 | 왜 이렇게 동작하나 |
|---|---|
| TutorialGuide `fadeInSeconds`(1)·`fadeOutSeconds`(0.5) | 시작 스토리(1초)·타이틀 → 게임(0.5초)과 같은 시간 |
| TutorialGuide `FadeImage()` | HUD Canvas 맨 위에 화면 전체를 덮는 검정 Image를 한 번 만듦(앵커 0~1로 꽉, 클릭은 통과). 시작 스토리의 검정은 꺼진 Intro 묶음 안이라 켜도 안 보여서 따로 만듦 |
| TutorialGuide `Start` | 시작하자마자 검정 판을 완전 검정으로 덮어 둠 → 첫 화면부터 어둡게 |
| TutorialGuide `FadeBlack(from, to, seconds)` | 투명도를 from → to로 조금씩(일시정지와 상관없는 unscaled 시간). 0이 되면 판을 끔 |
| TutorialGuide `Run` 처음 | 한 프레임 뒤(게임 준비) 1초 동안 밝아짐 → 다 밝아진 뒤 첫 대사 |
| TutorialGuide 끝 | 선택 뒤 0.5초 어두워진 다음 실전(다시 로드) 또는 타이틀 |
| MusicPlayer `defeatReverb`·`defeatLowpass`·`defeatFadeSeconds` | 울림 종류(동굴), 고음을 깎을 높이(1200Hz), 걸리는 시간(1초) — Inspector에서 바꿀 수 있음 |
| MusicPlayer `Awake` 필터 | AudioReverbFilter·AudioLowPassFilter는 같은 오브젝트의 소리에 걸리고, 소리보다 뒤에 붙어야 해서 소리 두 개를 만든 다음에 붙임. 프리셋의 울림 크기(`room`)를 기억하고 처음엔 꺼 둠 |
| MusicPlayer `SetDefeat(on)` | 가려는 세기(0/1)만 정함 |
| MusicPlayer `Update`·`ApplyDefeat` | 세기를 1초에 걸쳐 바꿈. 울림 크기 = −10000(안 들림) ~ 프리셋 값, 고음 깎기 = 22000Hz ~ 1200Hz(귀에 고르게 들리게 로그로 섞음). 세기 0이면 필터 끔 |
| MusicPlayer `OnSceneLoaded` | 다시하기·타이틀로 Scene이 바뀌면 바로 세기 0(음악은 이어서 원래 소리로) |
| ResultPanel `Refresh` | 결과 화면이 켜질 때 파산이면 `SetDefeat(true)`, 아니면 false. 승리 화면은 그대로 |

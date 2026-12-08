# draft/147 — 내가 매수했다가 하락하면 광대가 웃으며 몸을 들썩인다

> 사용자 지시(2026-12-08): "하하 대사는 내가 매수해서 대미지 입는 경우에만, 광대 표정을 웃는 걸로 바꾼 다음 몸을 위아래로 빠르게 왕복 두 번". "하하."는 clown-tell 81부터 이미 이 경우에만 나옴 → 대사 조건은 그대로, 얼굴·움직임만 추가.
> 바뀐 파일: `ClownView.cs`·`UIManager.cs`·`GameManager.cs`(`147.diff`). 코드는 AI가 작성해 Scripts에 직접 반영.

## 바뀐 줄

| 줄 | 왜 |
|---|---|
| `ClownView`: `laughFace`, `laughSeconds`(1.5), `bobSeconds`(0.4), `bobHeight`(2) | Inspector 칸. 웃는 그림, 웃는 얼굴 시간, 두 번 들썩이는 시간, 올라가는 높이 |
| `Laugh()` | 웃는 중에 또 불리면 앞 동작을 멈추고 처음부터 |
| `home` / `homeSet` | 들썩이기 전 자리를 처음 한 번만 기억 — 들썩이는 도중에 다시 불려도 올라간 자리를 제자리로 착각하지 않게 |
| `Mathf.Abs(Mathf.Sin(t / bobSeconds * 2π))` | sin 한 바퀴의 절댓값 = 0 → 위 → 0 → 위 → 0, 곧 두 번 왕복 |
| `Mathf.Round(up * 2f) / 2f` | 그림 1칸(0.5 월드 단위)씩 끊어 움직여 도트가 번지지 않음 |
| `if (faceOverride == laughFace && !game.IsGameOver) SetFace(null)` | 1.5초 뒤 평소 얼굴. 다른 연출이 얼굴을 바꿨거나 파산(패배 연출이 웃는 얼굴을 씀)이면 건드리지 않음 |
| `UIManager.ClownLaugh()` | GameManager는 광대 그림을 모르고 UIManager를 통해 화면에 알림(지금까지와 같은 길: `FlashDamage`처럼) |
| `GameManager.ResolveBuy`: `if (Current == Player) ui.ClownLaugh();` | 매수 + 하락 + 맞은 사람이 나 = "하하."와 같은 조건 |

## 그림

- `Sprites/Result/clown-laugh.png` ← 후보 I(`tools/make_art_epilogue.py laugh2`: 1.05배, 머리를 3칸 들어 입이 모니터 위로). 처음 고른 E(1.2배)는 "머리가 갑자기 너무 커진다"로 바꿈 → F(1.1배) → 사용자 "I로 해보자"
- `clown-laugh`·`clown-shadow`·`clown-hurt` 가져오기 설정: Pivot Center → **Bottom Center**(평소 광대 그림과 같음). 전에는 48칸 아래에 그려져 모니터에 가려졌음 — 승리 그늘 얼굴도 같은 문제였음

## 확인 (MCP Play)

- 들썩임 y −10 → −8 → −10, 1.5초 뒤 평소 얼굴(`clown-idle-*`)
- 그 피해로 파산: 1.9초에도 웃는 얼굴(패배 연출 계속)
- Console 오류 0

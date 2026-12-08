# draft/145 — 광대 잔고를 깎으면 광대 얼굴에 검은 그늘이 잠깐 드리운다

> Grilling `../../grilling.md` Q1~Q9(전부 채택). 바뀐 파일: `ClownView.cs`·`UIManager.cs`(`145.diff`). 코드는 AI가 작성해 Scripts에 직접 반영.
> 그림: `Sprites/Clown/clown-hurt.png`(result-fx 142의 그늘 B) + 새 `clown-hurt-dim.png`(`tools/make_art_epilogue.py hurtdim`).

## 바뀐 줄

| 줄 | 왜 |
|---|---|
| `ClownView`: `hurtFace`, `hurtDimFace`, `hurtSeconds`(1.2) | Inspector 칸. 밝은 판·어두운 판 그림, 그늘 시간 |
| `isLit = lit && !lightsOut` (Refresh) | 평소 얼굴이 밝은지 어두운지를 Animator와 같은 규칙으로 기억 → 그늘 얼굴도 같은 판을 고름 |
| `Hurt()` | `hurtUntil = 지금 + 1.2초`로 둠. 그늘 중에 또 맞으면 다시 1.2초(Q6). 얼굴은 147·143과 같은 `SetFace` 칸 — 숨쉬기 그림 위를 덮고 눈 덮개(깜빡임·힐끗·떨림)는 숨김 |
| `StopLaugh()` | 웃는 중(147)에 광대가 맞으면 웃음을 끊고 들썩이던 몸을 제자리로 |
| `Laugh()`의 `hurtUntil = -1f` | 반대로 그늘 중에 웃으면 웃음이 이김 |
| `TickHurt()` (Update 맨 앞) | 시간이 다 되면 평소 얼굴. 그 사이 차례가 바뀌어 조명이 달라지면 밝은 판·어두운 판을 바꿔 끼움. 다른 연출이 얼굴을 가져갔으면(승리 그늘 얼굴 등) 손대지 않음 |
| `UIManager.FlashDamage` else 쪽 `clownView.Hurt()` | 광대가 맞는 세 경우(내 매도+하락, 광대 매수+하락, 위험 채권 실패)가 모두 이 함수를 지남 → 한 곳에서. 빨간 깜빡임·흔들림은 그대로 함께 |
| `!lastGame.Clown.IsBankrupt` | 마지막 한 방(광대 잔고 0)은 승리 연출(137·143)이 얼굴을 맡으므로 빼기 |

## 확인 (MCP Play)

- 내 매도 + 하락 → 광대 차례(조명) → `clown-hurt`, 눈 덮개 꺼짐 → 1.2초 뒤 평소 숨쉬기
- 0.6초 뒤 다시 맞음 → 1.5초에도 그늘, 2.0초엔 평소(다시 셈)
- 내 차례(조명 없음) → `clown-hurt-dim`, 차례가 광대로 바뀌면 같은 그늘 중에 `clown-hurt`로
- 마지막 한 방(F9 경로) → `clown-shadow`(승리 연출), 그늘 얼굴 안 나옴
- Console 오류 0
- 아직(사용자): 실제 판에서 보기 — 특히 `clown-hurt-dim`이 너무 검은지

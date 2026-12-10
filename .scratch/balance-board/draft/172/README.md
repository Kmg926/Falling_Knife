# draft 172: 숫자 칸 두 개 고정

`BalanceView.cs`. 전체 diff `172.diff`(커밋 `69961a3` 대비). 처음 고침(두 자리면 줄이기)은 사용자 지적으로 버림. 자리 숫자는 Scene(Tens·Ones·Cell0~9)에 있음.

| 줄 | 왜 |
|---|---|
| `tensDigit` 주석 | 십의 자리가 이제 늘 켜져 있음(전광판 칸 수가 바뀌지 않게) |
| `tensShift` 칸 삭제 | 두 자리일 때 일의 자리를 옮기던 값. 이제 두 칸이 Scene 자리에 고정이라 필요 없음 |
| `digitOff`, `dangerDigitOff` 칸 | 획이 모두 꺼진 숫자 그림(평소·빨강). 한 자리 잔고의 십의 자리에 씀 |
| `onesHome` 삭제 | 일의 자리를 옮겼다가 되돌릴 때 쓰던 원래 자리. 이제 옮기지 않음 |
| `tensDigit.sprite = b >= 10 ? … : (red ? dangerDigitOff : digitOff)` | 10 이상이면 십의 자리 숫자, 아니면 꺼진 칸. 위험 깜빡임(빨강 세트)일 때는 빨강 꺼진 칸 — 두 칸 색이 같이 바뀌게 |
| `tensDigit.enabled = …` 삭제 | 십의 자리를 끄고 켜지 않음 |

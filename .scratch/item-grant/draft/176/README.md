# draft 176: 라운드별 아이템 지급 개수

`GameManager.cs`, `TitleMenu.cs`. diff `176.diff`.

| 줄 | 왜 |
|---|---|
| `roundStartGrant = { 0, 4, 8 }` | 라운드 시작 때 한 사람에게 줄 개수. 배열 칸 0 = 1라운드 |
| `reloadGrant = { 0, 4, 4 }` | 덱 재장전(캔들 다 씀) 때 개수 |
| `itemsPerGrant`·`bigGrantMin`·`bigGrantMax` 삭제 | 옛 규칙(재장전 2개, 2·3라운드 시작 4~8 무작위). 표가 대신함 |
| `LastGrantSize = GrantFor(LastFillWasRoundStart ? … : …)` | 이번 채우기가 라운드 시작인지 재장전인지에 따라 표를 고름 |
| `GrantFor` | `RoundNumber - 1`번째 값. 라운드가 표보다 많으면 마지막 값(`Clamp`), 음수는 0 |
| 0개일 때 | `for`가 한 번도 안 돌고, `RecordGrant`는 0이면 폰 신호를 안 올림(원래 코드) → 1라운드는 조용 |
| 재장전 글 `아이템 +{LastGrantSize}` | 개발용 글이 실제 준 개수를 보여 주게 |
| `rulesItemsIntro` | 규칙 3쪽 설명을 새 규칙으로 |

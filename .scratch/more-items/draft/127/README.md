# draft 127 — 2·3라운드 아이템 4~8개, 스크롤 폰

바뀐 파일(전: `*.before.cs`): `Participant`, `GameManager`, `ItemSlotsView`, `PhoneView`, `PlayerInputHandler`, `TitleMenu`. 그림 `tools/make_art_phone.py table8`. Scene은 MCP.

| 파일 · 바뀐 곳 | 왜 이렇게 동작하나 |
|---|---|
| `Participant.Capacity` + 생성자 인자 | 사람마다 폰 칸 수. `AddItem`이 이 수를 넘으면 받지 않음(버림). `MaxItems`(4)는 기본값, `MaxSlots`(8)는 가장 많을 때 |
| `GameManager` `bigItemRoundFrom`·`bigGrantMin/Max`·`bigRoundCapacity` | 2라운드부터, 4~8개, 8칸 — Inspector에서 바꿀 수 있는 숫자 |
| `IsBigItemRound` | 튜토리얼이 아니고 라운드 2 이상 |
| `StartRound` Participant 생성 | 큰 라운드면 8칸, 아니면 4칸 |
| `GiveItems` n | 큰 라운드 **시작**(`LastFillWasRoundStart`)이면 `Random.Range(4, 9)` 한 번 뽑아 두 사람 모두 n개(Q2 같은 개수), 재장전이면 `itemsPerGrant`(2). 지급 제한은 `NextItem`이 그대로 지킴 |
| `MovePhoneCursor` 세로 | 줄이 2개보다 많을 수 있어 "아이템 있는 줄 수"로 위·아래 순환. 그 자리에 아이템 없으면 그대로. 옮긴 뒤 `KeepCursorVisible` |
| `PhoneScrollRow`·`PhoneFirstVisible`·`CanScrollUp/Down` | 화면 맨 위 줄, 화면 첫 칸 번호(= 줄 × 2), ▲▼ 표시 여부. 줄 수는 지금 보는 폰의 칸 수(`PhoneCapacity`)로 |
| `KeepCursorVisible` | 금색 틀 줄이 화면(2줄) 밖이면 그 줄이 보이게 스크롤 |
| `ScrollPhone(dir)` | 휠 한 칸 = 한 줄. 금색 틀이 밀려나면 보이는 칸(아이템 있는) 안으로 데려옴 |
| 폰 열기·1~8·인수 시작 | 스크롤을 0으로 / 고른 칸이 보이게 맞춤 |
| `PlayerInputHandler.Update` | 5~8 키 → `SelectItem(4~7)`, 폰 목록에서 휠 → `ScrollPhone`. 1~4는 원래 입력 동작 |
| `ItemSlotsView` | 화면 칸 4개는 그대로, 칸 i = 실제 칸 `first + i`(아이콘·흐림·"N"·금색 틀·번호 글자·눌림·클릭 모두). 번호 글자("Key")는 처음 쓸 때 찾음(꺼진 채 Refresh가 불려도 안전) |
| `PhoneView` | 제목 "아이템 n/칸수", ▲▼(`scrollUpMark/DownMark`)를 목록일 때만 켬. 테이블 폰 개수 그림은 배열이 9장이 되어 8까지 그림으로 |
| `TitleMenu.FirstItemsTop` | 소개 글이 3줄로 길어져 첫 아이템 쪽 줄 시작을 "본문 위치 − 소개 글 높이 − 3"으로 계산(짧으면 원래 −50) |

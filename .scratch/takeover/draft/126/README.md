# draft 126 — 적대적 인수

바뀐 파일(전: `*.before.cs`): `ItemType`, `Participant`, `GameManager`, `ClownAI`, `ClownLine`, `ClownSpeechView`, `ItemSlotsView`, `PhoneView`, `LotteryPopupView`, `PhoneBuzz`. 그림 도구 `tools/make_art_hd_items.py takeover`. 에셋·Scene은 MCP.

| 파일 · 바뀐 곳 | 왜 이렇게 동작하나 |
|---|---|
| `ItemType` 맨 뒤 `Takeover` | 앞 7종 번호(0~6)가 그대로라 저장된 값·그림 배열 순서가 안 깨짐. 그림 배열 8번째 칸 |
| `Participant.GotTakeover` | 이번 라운드에 받았나. `CanReceive`가 false를 주면 무작위 지급에서 무게 0(배당금과 같은 방식, Q5). Participant는 라운드마다 새로 만들어져 저절로 초기화 |
| `GameManager.ItemWeights` 8번째 0.5 | 작전·위험 채권처럼 절반만 나옴(AI 기본값) |
| `ItemFromChar('T')` | 시험용 고정 지급 글자 |
| `UseConfirmedItem` case Takeover | 고를 게 없으면 "사용 불가"(아이템 남음). 있으면 `StartTakeover`로 고르는 화면을 열고 **아직 지우지 않음**(취소하면 그대로) |
| `CanUseNow(user, item, …)` | 지금 바로 쓸 수 있나: 상대가 이미 정지면 거래 정지 ✗, 잔고가 가득이면 배당금 ✗, 인수는 상대에게 (그 칸을 빼고) 쓸 수 있는 게 남아야 ○(Q4·Q7) |
| `CanTakeSlot(slot)` / `FirstTakeable` | 화면에서 고를 수 있는 칸인가 / 금색 틀이 처음 놓일 칸 |
| `StartTakeover` | `IsTakingOver = true` + 광대 폰 목록(item-phone 66 보기 화면)을 그대로 염. `takeoverSlot`에 내 인수 칸을 기억(연쇄면 -1) |
| `ViewSlot` 맨 앞 | 고르는 중이면 칸 클릭·Space(Execute → ViewSlot) = `TakeSlot` |
| `TakeSlot` | 고를 수 없는 칸이면 무시. 내 인수 칸을 지우고(사용 1회), 광대 칸을 지우고(광대 폰 진동 신호), 빼앗은 게 인수면 `StartTakeover(-1, true)`로 한 번 더. 아니면 화면을 닫고 `ApplyEffect(Player, 그것)` — 바로 사용(Q3) |
| `ApplyEffect(user, item)` | 아이템 효과 하나. 전에 광대 쪽 switch에만 있던 것을 플레이어·광대 공통으로 꺼냄 |
| `CancelTakeover` / `ClosePhone` | 고르는 중 닫기(Esc·우클릭·빨간 키) = 취소. 내 인수는 남음 |
| `SelectItem`·`OpenPhone`·`OpenClownPhone` | 고르는 중에는 다른 폰 화면으로 바뀌지 않게 막음 |
| `UseClownItem(item, target)` → `UseClownTakeover` | 광대가 고른 것을 내 폰에서 지우고(내 폰 진동 신호) 바로 `ApplyEffect(Clown, …)`. 인수였으면 `ClownAI.PickTakeoverTarget`으로 하나 더 |
| `ItemLine`·`ItemResultLine` | 광대 대사: 쓸 때 "적대적 인수. 네 걸 가져간다.", 뒤에는 빼앗아 쓴 아이템의 결과 대사 |
| `ClownAI` ②′ + `PickTakeoverTarget` | 거래 정지 다음. 지금 쓸모 있는 것만 이 순서: 차트 분석(다음을 모를 때) > 거래 정지(상대 정지 아님) > 찌라시 > 배당금(가득 아님) > 위험 채권(잔고 ≤ 기준·≥ 2) > 복권(잔고 ≤ 기준) > 인수(남은 것에 쓸모 있는 게 있을 때). 작전은 다음을 모르면 손해라 안 고름. 없으면 null → 안 씀 |
| `ClownMove.Target` / `Takeover(target)` | 광대가 "무엇을" 빼앗을지 함께 넘김 |
| `ClownLine.UseTakeover` + `ClownSpeechView` 표 | 대사 종류와 글(GameScene 표에도 MCP로 추가 — 저장된 표가 코드 기본값을 덮으므로) |
| `ItemSlotsView` `dimTint` | 고르는 중 못 고르는 칸 아이콘을 어둡게 곱함. 투명도는 이 UI에서 안 먹어서(시험) 색으로 |
| `PhoneView` 제목 | 고르는 중 "인수할 아이템" |
| `LotteryPopupView` | 인수 신호(`PlayerTakeoverCount`)가 바뀌면 "적대적 인수 / ○○ 인수". 복권·위험 채권·작전은 그 판이 이미 뜨므로 따로 안 띄우고 제목만 "인수 · ○○"(`PlayerUsedByTakeover`) |
| `PhoneBuzz` | 빼앗김 신호(`PlayerStolenCount`/`ClownStolenCount`)가 바뀌면 진동음 + 흔들림만(`Buzz(0)` = "+N" 깜빡임 없음) |

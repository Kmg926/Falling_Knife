# draft/151 — QA에서 찾은 중간급 버그

> 코드는 AI가 작성해 Scripts에 직접 반영(사용자 지시 2026-12-10). 바뀐 줄 전체는 `151.diff`.

| 파일 | 바뀐 줄 | 왜 |
|---|---|---|
| `CandleDeck` | `if (Debug.isDebugBuild) Debug.Log(...)` | 최종 빌드는 로그를 파일로 남긴다. 편집기·개발용 빌드에서만 적으면 덱 순서가 새지 않는다 |
| `GameManager` | `MarkGameEnd()` | 끝난 시각을 남기는 줄이 캔들 공개에만 있었다. 함수로 빼서 위험 채권도 같이 쓴다. `gameEndTime < 0f`라 처음 한 번만 남는다 |
| `GameManager` | `PlayerRumorCount`·`LastRumorText` | 화면은 "번호가 바뀌었나"만 보고 결과 판을 띄운다(복권·작전과 같은 방식) |
| `GameManager` | `LastFillByPlayerRumor` | 찌라시로 마지막 장을 버리면 바로 재장전된다. 결과 판과 덱 공개가 같은 자리에 겹치지 않게 알리는 표시 |
| `GameManager` | `CanStartTakeover` | 상세 화면이 "지금 쓸 수 있나"를 물어보는 창구. 판정 함수 `FirstTakeable`을 그대로 쓴다 |
| `GameManager`·`TerminalView` | `RumorCount` → `Flash` | 누가 찌라시를 쓰든 버린 캔들을 한 번 번쩍인다. 전에는 공개가 끝날 때만 번쩍였다 |
| `ResultPanel` | `TooEarly`, `wasEnding` | 연출이 끝난 순간부터 0.4초 동안 키와 클릭을 모두 무시한다. 클릭 건너뛰기가 생겨 더블클릭이 다시하기로 이어질 수 있어서 |
| `DeckRevealView` | `rumorDelay` 1.5초 | 위 표시가 켜졌으면 결과 판 시간만큼 기다린 뒤 시작. Space로 건너뛸 수 있다 |
| `LotteryPopupView` | `ShowRumor()` | 찌라시 결과 판. 인수로 빼앗아 쓴 찌라시도 이 판(제목 "인수 · 찌라시") |
| `ItemCloseupPanel` | 적대적 인수 안내 줄 | 거래 정지·배당금과 같은 방식으로 못 쓰는 까닭을 보여 준다 |
| `MusicPlayer` | `OnSceneLoaded`에서 `SetDuck(1f)` | 음악 재생기는 Scene이 바뀌어도 남는다. 승리 연출이 줄인 크기도 같이 남아서 되돌린다 |
| `ClownView` | `home`을 `Awake`에서 기억 | 전에는 웃는 순간에 기억했다. 그때는 피해 흔들림이 이미 광대를 2칸 민 뒤라 틀린 자리를 제자리로 알았다 |
| `UIManager` | `Player.Items` → `PhoneItems` | 칸 번호는 "지금 열린 폰"의 번호다. 광대 폰을 볼 때 내 목록을 읽으면 칸이 모자란다 |
| `PlayerInputHandler` | `IsEnding`일 때 왼쪽 클릭 → `Execute()` | Spec은 Space·클릭·Esc로 건너뛰기인데 클릭만 빠져 있었다 |
| GameScene EventSystem | `Send Navigation Events` 끔 | 마우스로 누른 버튼은 "선택됨"으로 남는다. Enter를 누르면 게임 입력과 그 버튼이 함께 실행됐다. 이 게임은 키를 직접 읽으므로 필요 없다 |

# draft/152 — QA에서 찾은 낮은 버그

> 코드는 AI가 작성해 Scripts에 직접 반영(사용자 지시 2026-12-10). 바뀐 줄 전체는 `152.diff`.

| 파일 | 바뀐 줄 | 왜 |
|---|---|---|
| `BalanceView` | `if (who != lastWho) flashUntil = deltaUntil = -1f` | 라운드마다 `Participant`를 새로 만든다. 사람이 바뀌었으면 지난 라운드의 깜빡임·"▼n" 시간을 지운다 |
| `ActionButtonsView` | `OnDisable`에서 제자리로 | 실행하면 모니터가 닫히며 버튼도 꺼진다. 꺼진 오브젝트의 코루틴은 멈추므로 1칸 내려간 뒤 올라오는 줄이 실행되지 않았다 |
| `GameManager` | `roundClearTime`, `clearKeyDelay` 0.8초 | 클리어 판이 뜬 시각을 남기고 0.8초 안의 Space는 무시한다. 캔들과 위험 채권이 모두 `MarkGameEnd`를 지나므로 거기서 남긴다 |
| `TutorialGuide` | `waitRelease` | 일시정지에서 돌아오면 Space·Enter·클릭을 뗄 때까지 받지 않는다. 튜토리얼은 Space를 "뗄 때" 넘기므로 "계속"을 고른 Space가 대사도 넘겼다. 끝 선택(시작/타이틀)은 판이 끝난 뒤라 일시정지가 열리지 않아 그대로 둔다 |
| `TutorialGuide` | 대사 4곳 | 화면 글("잔고 −N")과 같은 말, 2·3라운드 아이템 4~8개, 적대적 인수 소개 추가 |
| `TitleMenu` | 규칙 글 2곳 | "1~8", "캔들로 잔고가 감소하거나"(위험 채권으로 잃으면 레버리지가 그대로라서). Scene에 저장된 글도 MCP로 같이 바꿈 |
| `IntroStory`·`PausePanel`·`SettingsPanel`·`TitleMenu`·`TutorialGuide` | `numpadEnterKey` | 숫자판 Enter는 큰 Enter와 다른 키라 따로 물어봐야 한다 |
| `GameSettings`·`SettingsPanel` | `SyncFullscreen`, `wasFullscreen` | Alt+Enter는 Unity가 직접 창을 바꿔 저장값이 모른다. 설정 창을 열 때와 창 상태가 바뀔 때 실제 상태로 맞춘다 |
| GameScene | 튜토리얼 `Use Button` → `SoftLeftHit` | 전에는 꺼진 옛 버튼을 가리켜 틀이 숨었다 |

TitleScene에는 전에 추가된 광대 표정 칸의 기본값 7줄도 저장되며 같이 들어갔다(비어 있어 동작은 같음).

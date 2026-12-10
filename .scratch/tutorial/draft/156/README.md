# draft/156 — 튜토리얼 개편 (Ticket 156 1부 · 157 2부)

> 코드는 AI가 작성해 Scripts에 직접 반영(tutorial 방식). 두 Ticket이 같은 파일을 고쳐서 함께 만들었다. 바뀐 줄 전체는 `156-157.diff`. 판정은 바뀌지 않았다.

| `TutorialGuide` | 왜 |
|---|---|
| `BasicPart` / `ItemPart` | 1부와 2부를 함수 하나씩으로 나눔. `Run`은 순서(1부 → 선택 → 2부 → 선택)만 정한다 |
| `Trade(행동, 횟수)` | 전의 `Act`에서 매수·매도 부분. `RevealCount`가 늘면 "해냈다"로 본다 |
| `Use(아이템)` | 폰에서 아이템 하나 쓰기. `ItemUses`는 실제로 썼을 때만 늘어서 어떤 아이템에도 쓸 수 있다(전에는 차트 분석만 확인) |
| `resultSeconds` 1.6초 | 작전·찌라시 결과 판이 1.5초 보인다. 다 본 뒤에 대화창을 띄운다 |
| `Choose(params string[])` | `params` = 글을 몇 개든 받는다. 3개면 맨 왼쪽 자리(`moreChoice`)를 함께 쓰고, 끝나면 꺼서 시작 스토리의 예/아니오에 보이지 않게 한다 |
| `Pick(Choice - 1)` / `+ 1` | 선택지가 3개라 방향키가 한 칸씩 움직여야 한다. 끝을 넘으면 `Clamp`가 막는다 |
| 2부 앞뒤 `FadeBlack` | 광대 잔고가 0에서 4로 튀는 순간을 어두운 사이에 숨긴다 |

| `GameManager` | 왜 |
|---|---|
| `BeginTutorialItems` | 1부에서 광대 잔고가 0이 되어 이어 갈 수 없으므로 2부 값으로 `StartRound`를 다시 부른다 |
| `Queue<ClownMove>` | 광대 각본에 아이템도 넣으려고. 실행은 실제 광대와 같은 코드를 써서 따로 만들지 않았다 |
| `tutorialItem` | 이번 단계 아이템이 아니면 `SelectItem`이 무시한다 |
| 내 아이템 순서 `CFJ` | 쓰면 뒤 칸이 앞으로 당겨져 쓸 아이템이 늘 첫 칸에 있다. 강조 자리가 하나면 된다 |

`LeverageView`: 늘 보이는 조건을 1부로 좁힘.

Scene: `HUD/Tutorial`에 `NextArea`·`LastArea`(강조 자리, 그림 없음), `Choices`에 `More`(평소 꺼짐).
각본 값은 GameManager의 "튜토리얼" 묶음에 있다. 대사는 각본 순서와 맞춰 쓴 것이라 덱 순서를 바꾸면 대사도 고쳐야 한다.

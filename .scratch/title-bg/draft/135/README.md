# draft 135 — ChartLinesView 글자 뒤 흐리게 (줄별 설명)

전체 diff: `ChartLinesView.diff`. AI가 작성해 Scripts에 직접 씀(CLAUDE.md 4장 예외, 사용자 지시).

| 바뀐 줄 | 왜 |
|---|---|
| `[SerializeField] RectInt dimArea` | 흐리게 할 사각형. 텍스처 도트 좌표(왼쪽 아래가 0,0). 폭·높이 0이면 아무 일도 안 함 → GameScene은 그대로 |
| `[SerializeField, Range(0,1)] float dimAlpha = 0.35f` | 영역 안 선의 진하기. 1이면 그대로, 0이면 안 보임 |
| `[SerializeField] int dimEdge = 12` | 영역 경계에서 뚝 끊기지 않게 12도트에 걸쳐 서서히 흐려짐 |
| `Draw()` 안 `DimArea();` | 선 2개를 다 그린 뒤, 텍스처에 올리기 전에 흐리게 함 |
| `DimArea()` 첫 줄 `if (... <= 0) return;` | 영역이 없으면 바로 끝(게임 화면) |
| 이중 `for` 범위 `dimArea ± dimEdge` | 영역과 가장자리 띠만 돌아서 계산을 줄임 |
| `if (pixels[i].a == 0) continue;` | 선이 없는 투명 칸은 건너뜀 |
| `dx`, `dy` | 그 칸이 영역 밖으로 가로·세로 몇 도트 떨어졌나(안이면 0) |
| `t = Clamp01(max(dx,dy) / dimEdge)` | 0(영역 안) ~ 1(가장자리 띠 밖) |
| `a = Lerp(dimAlpha, 1, t)` | 영역 안은 0.35, 띠를 지나며 1로 |
| `pixels[i].a = ... * a` | 색은 그대로, 투명도만 낮춤 → 뒤 벽이 비쳐 흐려 보임 |

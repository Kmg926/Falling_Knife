# 161 설명 (면담 대비)

바뀐 파일: `TutorialGuide.cs` (전체 차이는 `161.diff`)

| 코드 | 왜 |
|---|---|
| `enum Side { Above, Below, Left }` | 글 상자가 대상의 어느 쪽에 붙는지. 숫자 대신 이름이라 부르는 곳에서 읽힌다 |
| `Look(target, summary, side = Side.Above)` | 대부분 위라서 기본값으로 두고, 다른 곳만 적는다. `Left`는 좁아서 "Space ▶"를 둘째 줄로 |
| `Point(target, side)` | 강조 틀을 놓은 뒤 `PlaceCallout(side)`를 부른다. 틀이 없으면 `ShowTask(false)`로 글 상자도 숨긴다 |
| `PlaceCallout`의 `center` 계산 | 강조 틀은 화면 가운데 기준(위가 +), 글 상자는 왼쪽 위 기준이라 같은 기준(왼쪽 위, 아래가 +)으로 바꾼다 |
| `y = center.y ∓ half.y ∓ calloutGap` | 틀의 가장자리에서 `calloutGap`(5칸)만큼 떨어진 자리 |
| `Mathf.Clamp(x, screenEdge, right - size.x)` | 글이 길어도 화면 밖으로 안 나가게 |
| `rightColumnX`·`rightColumnBottom` | 오른쪽 위의 "TUTORIAL"·턴 글자·레버리지 칸을 가리지 않게, 그 높이에서는 x 256까지만 |
| `link` | 강조 틀의 자식인 1칸 굵기 선. 틀 가장자리 가운데(`edge`)에 붙이고 `pivot = 1 - edge`라서 바깥으로 뻗는다 |
| `BoxSize` | 왼쪽 자리는 정해진 두 줄 크기, 나머지는 `GetPreferredValues`로 잰 글 폭 + 양옆 여백 |
| `UpdateTask()`를 `Look`·`BeginTask`에서 바로 부름 | 켜진 첫 프레임에 전 자리가 잠깐 보이지 않게 |

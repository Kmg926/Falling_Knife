# draft 125 — 조작 통일

바뀐 파일(전: `*.before.cs`): `TitleMenu.cs`, `ResultPanel.cs`, `PlayerInputHandler.cs`, `GameManager.cs`, `FallingKnife.inputactions`. TitleScene의 규칙 1쪽 글은 MCP로.

| 파일 · 바뀐 곳 | 왜 이렇게 동작하나 |
|---|---|
| TitleMenu `Update` 첫 줄 | Esc 또는 **우클릭**이면 `Back()` — 게임 안에서 우클릭이 닫기인 것과 같게(E) |
| TitleMenu `UpdatePager(kb, mouse, turn)` | 규칙·크레딧이 같이 쓰는 쪽 넘기기. `turn`에 넘길 함수(`Turn` 또는 `TurnCredits`)를 받아서 같은 키로 다른 창을 넘김. ←·A·휠 위 = −1, →·D·휠 아래·Space·Enter·클릭 = +1(A) |
| TitleMenu `PagerFooter(n, N)` | 안내 한 줄을 한 곳에서 만듦 → 두 창 글이 늘 같음. 한 쪽뿐이면 "Esc 닫기"만 |
| TitleMenu `ShowPage` 제목 | "규칙 · 화면"처럼 쪽 번호를 빼고, 번호는 아래 안내에(크레딧과 같은 자리) |
| TitleMenu `rulesScreenNotesText` | 규칙 1쪽 조작 글: Space·Enter·클릭 / Esc·우클릭 닫기 / Esc 일시정지(F). Scene에 저장된 값이 코드 기본값을 덮으므로 TitleScene 값도 같이 바꿈 |
| ResultPanel `Update` 키보드 | 결과 화면이 켜져 있고 0.4초(`keyDelay`) 지나면 ↑·W·←·A = 앞 버튼, ↓·S·→·D = 다음 버튼, Space·Enter = 강조된 버튼의 `onClick.Invoke()`(클릭과 똑같은 일). 0.4초는 마지막 행동 때 Space를 연타하다 바로 다시하기가 눌리지 않게(B) |
| ResultPanel `shownAt` | 결과 화면이 막 켜질 때(`Refresh`) 시각을 기억 |
| GameManager `MovePhoneCursor(dir, vertical)` | 폰 목록이 열려 있을 때만(상세·일시정지·연출 중 아님). 가로 = 칸 순서대로 한 칸(끝에서 반대쪽), 세로 = 같은 열의 다른 줄(칸이 2×2라 줄이 2개뿐) — 그 칸이 비었으면 그대로. 옮기면 클릭 소리 + `ui.Refresh`로 금색 틀 다시 그림(C) |
| PlayerInputHandler `OnSelect` | 폰 목록이 열려 있으면 ←→가 매수·매도 대신 금색 틀 이동 |
| PlayerInputHandler `Update` | ↑↓·W/S는 입력 파일에 동작이 없어(게임 중엔 안 씀) 폰 목록일 때만 키보드를 직접 읽음 |
| PlayerInputHandler `OnCancel` | 키보드 Esc뿐 아니라 일시정지·설정 창이 열려 있을 때는 우클릭도 `TogglePause()` → 설정이면 설정만 닫고, 아니면 계속하기. 일시정지를 **여는** 건 여전히 Esc만(E) |
| `FallingKnife.inputactions` Execute | `<Keyboard>/enter`, `<Keyboard>/numpadEnter` 추가 → Space와 똑같이 `Execute()`(D) |

# 125: 어느 화면에서든 같은 키로 넘기고·고르고·닫는다

**What to build:** Grilling A~F. 규칙·크레딧 쪽 넘기기 통일, 결과·게임 오버 키보드, 폰 목록 방향키, 게임 중 Enter = Space, 타이틀 창·일시정지 우클릭 = 닫기, 규칙 1쪽 조작 글.

**Blocked by:** 없음

**Status:** done

- [x] 규칙·크레딧: 같은 키(←→·A/D·휠·Space·Enter·클릭), 같은 안내 "←→ 쪽 넘기기 (n/N)"
- [x] 결과·게임 오버: ↑↓·←→로 고르고 Space·Enter로 결정(켜진 뒤 0.4초는 무시)
- [x] 폰 목록: ←→ 칸 순서, ↑↓ 줄, 소리·금색 틀
- [x] 게임 중 Enter로 모니터 열기·실행
- [x] 타이틀 창 우클릭 닫기, 일시정지 우클릭 계속하기(설정 창이면 설정만 닫기)
- [x] 규칙 1쪽 조작 글(TitleScene 저장값도 MCP로)

Grilling: `../grilling.md`

## Comments
- 2026-11-30 AI 구현: `TitleMenu.cs`·`ResultPanel.cs`·`PlayerInputHandler.cs`·`GameManager.cs`(Scripts 직접), `FallingKnife.inputactions` Enter 2줄, TitleScene `rulesScreenNotesText`(MCP). 컴파일 오류 0.
- 확인(Play, 입력 이벤트를 직접 넣어서): 규칙 Enter·휠, 크레딧 →, 우클릭 닫기, 게임 Enter = 모니터 열림, 폰 ↓·← 이동과 금색 틀, 일시정지 우클릭 → 계속, 게임 오버 ↓ → 타이틀 강조·↑ + Enter → 다시하기. 콘솔 경고·오류 0(Galmuri 임포터 경고 제외). 캡처 `../draft/125/capture/`.
- 참고: MCP `runtime_simulate_key`(press)는 같은 프레임에 눌렀다 떼서 `wasPressedThisFrame`가 못 봄 → `InputSystem.QueueStateEvent`로 누름·뗌을 따로 넣어 시험.
- **사람이 직접 확인 못 한 것:** 실제 마우스 휠·우클릭 손맛, 튜토리얼 대사 중 Enter(이전에도 Enter = 다음 줄이었음, 실행 입력은 대사 중 무시됨).

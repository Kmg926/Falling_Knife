# 128: "피해" 대신 "잔고가 감소"로 읽는다

**What to build:** 사용자 "피해를 받는다 → 잔고가 감소된다". AI가 플레이어가 읽는 글을 찾아 검수 목록 9개 → 사용자 모두 채택. 튜토리얼 대사는 사용자가 고친 `lines.md`대로.

**Blocked by:** 없음

**Status:** done (튜토리얼 #40·217·227·233 옛 표현은 사용자 lines.md 대기)

- [x] 레버리지 상자 "다음 피해 N" → "잔고 −N"(LeverageView, GameScene 기본 글)
- [x] 규칙 2쪽 표·설명 4줄(TitleMenu 코드 기본값 + TitleScene 저장값)
- [x] 승리 화면 결정타 "피해 N" → "잔고 −N"(GameManager 2곳, GameScene 기본 글)
- [x] 위험 채권 설명 "잔고를 1 잃는다" → "잔고가 1 감소한다"(Bailout.asset)
- [x] 규칙 1쪽 그림 다시 캡처(rules-screen.png, 상자 "잔고 −1")
- [x] 튜토리얼: lines.md #50 반영(TutorialGuide 238), 가리킴 글 #67 "잔고 −N"으로 맞춤(206, lines.md도)

## Comments
- 2026-11-30 AI(Scripts 직접 4개, MCP: Scene 글·ItemData, 그림 도구 make_rules_screen.py 다시 실행). 컴파일 오류 0.
- 그대로 둔 것: 시작 스토리 "더 잃을 게 없으니"·튜토리얼 "오늘은 잃을 게 없어"(이야기 대사), F1 개발용 글.
- 사용자 lines.md #77 "…8개까지."는 튜토리얼(1라운드, 4칸)과 맞지 않아 AI가 "지금은 4개까지, 2·3라운드엔 8개까지." 추천 → 사용자 채택, 코드·lines.md 반영.

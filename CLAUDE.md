# Falling Knife — Claude 작업 메모

> 이 파일은 Claude Code가 세션을 시작할 때 자동으로 읽는다.
> Cowork(클라우드) 세션에서 이어 온 내용을 정리했다. 마지막 갱신: 2026-12-18

## 0. 나에 대해 · 대화 방식
- 대학 수업(Unity / C#) 기말 프로젝트. **이름·학번·학교·과목·로컬 경로는 `CLAUDE.local.md`(Git 제외)에 있다.** 이 저장소는 공개이므로 추적 파일에 개인 정보를 쓰지 않는다.
- **한국어, 짧게.** 결론 먼저, 표·번호 목록 위주. 코드는 필요한 부분만 짧게.
- Unity 메뉴 위치·버튼 이름은 정확히 쓴다. 내가 모르는 용어(Int/Float, Controller 등)는 비유로 풀어서 설명한다.
- 내가 "진행"이라고 하면 다음 단계를 순서 있는 체크리스트로 준다.

## 1. 이 프로젝트
- **게임:** Falling Knife — 턴제 위험 선택 대전 (Buckshot Roulette 구조, 코인 차트 소재)
- **Unity 프로젝트 루트:** `C:\AT_Project\Falling_Knife` (이 폴더)
- **기획서(GDD, 기준 문서):** 중간고사 GDD v1.6 (PDF 제출본, 경로는 `CLAUDE.local.md`)
  - 화면 스케치: 같은 폴더 `week08_FallingKnife_화면스케치_v2.pdf`
- **강의 실습 프로젝트(별개):** `C:\GameEngineI` — 주차별 실습용. 여기서 만든 코드(PlayerAnimation, PlayerProgress 등)는 참고만 한다.
- **강의 자료:** 수업 사이트(주소는 `CLAUDE.local.md`, 주차별 `week-NN-periodN.html`). **로컬 md보다 사이트가 최신**이다.

## 2. 게임 규칙 요약 (GDD 04장 기준, 숫자는 테스트로 조정)
- 1인칭 고정 화면, 320×180 도트를 4배 → 1280×720. 플레이어 vs 광대(AI). 3라운드.
- 한 판 3~5분. 성공: 3라운드에서 광대 잔고 0 / 실패: 어느 라운드든 내 잔고 0
- **행동:** 매수(나에게; GDD는 "보유", #57) / 매도(상대에게). 숨겨진 캔들 덱에서 1장 공개.
  - 매수+상승: 레버리지 +1, 턴 유지 / 매수+하락: 내 잔고 −(1+레버리지), 레버리지 0, 턴 넘김
  - 매도+하락: 상대 잔고 −(1+레버리지), 레버리지 0, 턴 넘김 / 매도+상승: 변화 없음, 턴 넘김
- **레버리지:** 공용, 0~3. 라운드 시작 시 0.
- **라운드별:** 잔고 2/3/4, 덱(하락:상승) 2:3 / 3:4 / 4:4. 덱 소진 시 같은 구성 재장전 + 아이템 2개씩.
  - **지금 값(2026-12-18, #79·#93):** 시작 잔고 1·2라운드 5~7 무작위(나·광대 같은 값)·3라운드 10, 덱 총 장수 **모든 라운드 2~8장**(채울 때마다)·하락 수 1 ~ 총−1 무작위. 아래 11월 값은 이 값이 대신함
  - **변경 결정(2026-11-09, gdd-changes #23~26):** 잔고 10/10/10, 덱은 채울 때마다(라운드 시작·재장전) 총 장수 2~6 / 4~8 / 7~9(처음 4~6 / 6~8 / 7~9, #28)와 하락 수(1 ~ 총−1)를 랜덤. 개수 공개·순서 숨김 유지. 구현은 `.scratch/random-deck/`
- **아이템 8종 (2026-12-18, 폰 칸 최대 8개):** 처음 4종 + 배당금(잔고 +1)·위험 채권(50% 잔고 +2 / 아니면 −1)·작전(다음 캔들 뒤집기)·적대적 인수(상대 폰에서 하나 빼앗아 바로 사용), gdd-changes #77·82·88·90. 처음 4종: 차트 분석(다음 캔들 나만 확인), 찌라시(다음 캔들 공개 후 버림), 거래 정지(상대 턴 1회 건너뜀), 복권(25%씩: 잔고+1 / 레버리지+1 / 아이템+1 / 꽝)
  - 구현(2026-11-09, `.scratch/items/`): 라운드 시작·재장전 때 두 사람 2개씩 4종 중 무작위(#30)
  - **변경(2026-12-13, #119):** 1라운드 아이템 없음 / 2라운드 시작 4·재장전 4 / 3라운드 시작 8·재장전 4 (`GameManager` `roundStartGrant`·`reloadGrant`), 복권 잔고는 시작 잔고 상한·적용 불가면 꽝(#31), 두 사람 아이템 모두 화면에 표시(#34)
- **처리 순서:** 피해 적용 → 잔고 0 판정 → 덱 소진 확인 (파산이 재장전보다 먼저)
- **입력:** A/D·←/→로 매수·매도 선택, Space·Enter·클릭 실행, 폰·1~8 아이템 확인, Space 사용, Esc/우클릭 취소(일시정지는 Esc만, #89). 캔들 공개·광대 턴엔 입력 무시. (클릭·우클릭 Ticket 26에서 추가)
  - 지금 값: 캔들 공개 **0.5초**(#20), 광대 생각 **2초**(#22 → #78), 초침은 공개 시작 0.2초 뒤(sound-feel Spec)
- **광대 AI:** (작전: 다음이 하락인 걸 알면 작전) 차트 분석 있으면 사용→결과대로 / 거래 정지 사용 / 쓸모 있는 아이템이 있으면 적대적 인수 / **잔고 3 이하**면 배당금 → 위험 채권(잔고 2 이상) → 복권(GDD는 복권만, 잔고 1, #32) / 그 외 남은 덱 하락 비율 50% 이상이면 찌라시(있으면)·매도, 미만이면 매수. 아이템 하나 쓸 때마다 ①부터 다시 판단(`ClownAI`)
- **결정(2026-11-16, gdd-changes #39·40 → 2026-11-17 #59로 더 줄임):** 단말기에 개수 글자를 아예 안 보임, 덱을 채울 때 캔들 색만 보여 줌. 공개 기록은 없앰 (`.scratch/formal-ui/grilling.md`)
  - 2026-11-09: 지금 가운데 텍스트는 **개발용 시스템 UI**(아트·정식 UI가 생기면 없앰). 그래서 이 결정은 **정식 UI(단말기) 만들 때** 한다. 기억력 재미를 위해 행동 로그 자체를 없앴다(gdd-changes #29). 단말기의 "공개 기록"도 같은 이유로 정식 UI 때 다시 판단

## 3. 구현 계획 (GDD 08·09장)
- Scene: `TitleScene`, `GameScene` (결과·일시정지는 GameScene 안 패널)
- 주요 스크립트: GameManager, CandleDeck, LeverageCounter(GDD의 StackCounter, ADR 0001), Participant, PlayerInputHandler, ClownAI, UIManager, ItemCloseupPanel, AudioManager, ItemData/ItemEffect(ScriptableObject)
  - 지금 있는 것(2026-11-15): GameManager, CandleDeck, LeverageCounter, Participant, PlayerInputHandler, ClownAI(+ClownMove), UIManager, RoundConfig, ItemType, ItemData(이름·설명만, ItemEffect는 만들지 않음 #33). AudioManager(효과음·배경음악, Ticket 21·23). ItemCloseupPanel(27), ResultPanel(28), PausePanel·TitleMenu·TitleScene(29), 화면 조각 View 7개(25~26)
- 수업에서 안 배우는 것(직접 학습): 코루틴, ScriptableObject, 셔플, Scene 전환, Pixel Perfect Camera
- **마일스톤:** ① 텍스트 UI로 덱·보유·매도·레버리지·잔고·턴, 1라운드 완주 → ② 아이템·AI·3라운드·정식 UI → ③ Alpha + 3인 플레이테스트 → ④ 수정·제출 후보 → ⑤ 최종 빌드
  - 2026-11-16: ① 완료, **② 완료**(3라운드·광대 AI·아이템·소리·정식 UI·타이틀·결과·일시정지). 다음은 ③ Alpha + 3인 플레이테스트
  - **2026-12-18: 제출 직전.** 기말고사가 프로젝트 제출로 바뀜(공지 2026-12-16). 제출물 = ① 빌드 zip(`Builds/FallingKnife_2026-12-18.zip`) ② 트레일러(`Builds/FallingKnife_Trailer.mp4`, `.scratch/trailer/`). 둘 다 Git 제외, e-Class 제출은 내가 직접
  - GDD는 원래 주차(9~16주)로 적혀 있지만 **연휴로 실제 수업이 약 2주 밀렸다.** 실제 공지에 맞춰 조정 필요.
- **범위 밖:** 멀티플레이, 상점, 추가 아이템, 여러 상대, 실제 시세 연동

## 4. 작업 원칙
- **9주차 흐름을 따른다: Grilling → Spec → Ticket → 구현.** Grilling·Spec·Ticket 단계에서는 구현하지 않는다.
  - Spec: `.scratch/<기능>/spec.md` (7개 섹션) / Ticket: `.scratch/<기능>/issues/` (파일 1개 = Ticket 1개)
  - Ticket 제목은 플레이어 행동으로. `Blocked by`는 실제 선행만. Status: `ready-for-agent` / `ready-for-human` / `needs-info`
- **합의하지 않은 내용을 사실처럼 채우지 않는다.** 확인한 사실 / 내가 정한 결정 / 아직 가정인 것을 구분해서 말한다. 모르면 "확인하지 못했다".
- **코드 작성 범위 (기말 코드 구술 면담 있음, 확정 2026-11-02):** AI 초안 + 내가 재작성
  - AI는 Ticket 단위로 초안 코드를 `.scratch/<기능>/draft/`에 주고, **바뀐 줄마다 왜 그렇게 동작하는지** 설명한다.
  - 내가 직접 타이핑·수정해서 `Assets/_Project/Scripts/`에 반영한다. AI는 Scripts 폴더에 직접 쓰지 않는다.
  - 반영 후 AI는 내 코드를 리뷰만 한다(초안과 다른 점, 버그 가능성).
  - **예외 기록:** Ticket 01 스크립트 5개(CandleDeck·Participant·LeverageCounter·GameManager·UIManager)는 내 지시로 AI가 초안 그대로 Scripts에 생성했다 (2026-11-02). 이유: Parsec 원격 접속의 네트워크 지연 때문에 그때 직접 타이핑할 수 있는 환경이 아니었다. 면담 대비로 draft/01/README의 줄별 설명을 직접 읽고 설명할 수 있어야 한다. 02부터는 원래 규칙대로 한다(따로 지시하면 예외).
    - Ticket 02(스크립트 6개 + `Input/FallingKnife.inputactions`)도 내 지시로 AI가 초안 그대로 생성했다 (2026-11-02). 이유: 01과 같음(Parsec 원격 접속 네트워크 지연으로 직접 타이핑할 수 없는 환경).
    - Ticket 03(`GameManager.cs`)도 같은 이유로 내 지시에 따라 AI가 초안 그대로 반영했다 (2026-11-02).
    - Ticket 04(`Participant.cs`, `GameManager.cs`)도 같은 이유로 내 지시에 따라 AI가 초안 그대로 반영했다 (2026-11-02).
    - Ticket 05(`GameManager.cs`, `UIManager.cs`, `PlayerInputHandler.cs` + Restart Action 칸 연결)도 같은 이유로 내 지시에 따라 AI가 반영했다 (2026-11-02).
    - 2026-11-02 Parsec 원격 접속을 끝내고 메인 컴퓨터로 접속했다. 이후 Ticket부터는 원래 규칙(내가 직접 타이핑)으로 돌아간다.
    - Ticket 15(로그 제거: `GameManager.cs`, `UIManager.cs`에서 Ticket 14 코드 삭제 → Ticket 13 버전 `2ede120`과 같은 내용)는 내 지시로 AI가 반영했다 (2026-11-09). 이유: 여러 곳에 흩어진 줄을 내가 지우다 일부만 지워 불안정해질 것 같아서("이번에 한해서"). 새로 쓴 코드는 없고 지우기만 했다. 이후는 다시 원래 규칙.
    - Ticket 16의 Input Actions(`Item1`~`4`·`Cancel`을 `FallingKnife.inputactions`에 추가, PlayerInputHandler 칸 재연결, 기본 파일 `Assets/Settings/InputSystem_Actions.inputactions`에 잘못 들어간 `Game` 맵 되돌리기)와 ItemData 에셋 4개는 내 지시로 AI가 MCP로 했다 (2026-11-09). 이유: 편집 창에서 두 파일의 `Game` 맵이 헷갈려 기본 파일에 들어갔고, 다시 해도 저장되지 않았다. 스크립트 6개는 내가 직접 타이핑.
    - Ticket 25(`CandleDeck.cs`·`GameManager.cs`·`UIManager.cs` 바뀐 줄 + 새 파일 `TerminalView.cs`·`LeverageView.cs`·`ClownView.cs`)는 AI가 채팅으로 준 코드 전문을 내가 붙여넣어 반영했다 (2026-11-16). 처음에 "직접 타이핑"이라고 했다가 정정함(커밋 `d01b475` 메시지는 잘못된 기록). 면담 대비로 `.scratch/formal-ui/draft/25/README.md`의 줄별 설명을 읽고 설명할 수 있어야 한다. 이후는 다시 원래 규칙(따로 지시하면 예외).
    - Ticket 26(`GameManager.cs`·`UIManager.cs` 바뀐 줄 + 새 파일 `BalanceView.cs`·`RoundTurnView.cs`·`ActionButtonsView.cs`·`ItemSlotsView.cs`)는 내 지시("claude md에 그 제한은 없어졌으니 대신 작성해줘")로 AI가 `draft/26` 그대로 Scripts에 직접 썼다 (2026-11-16). 면담 대비로 `.scratch/formal-ui/draft/26/README.md`의 줄별 설명을 읽고 설명할 수 있어야 한다. (이 4장 규칙 자체는 아직 "내가 직접 타이핑"으로 남아 있음 — 바꿀지는 내가 정함)
    - Ticket 27(`ItemData.cs`·`GameManager.cs`·`UIManager.cs` 바뀐 줄 + 새 파일 `ItemCloseupPanel.cs`)도 내 지시("AI가 작성")로 AI가 `draft/27` 그대로 Scripts에 직접 썼다 (2026-11-16). ItemData 에셋 4개의 분류 값도 AI가 MCP로 입력. 면담 대비: `.scratch/formal-ui/draft/27/README.md`.
    - Ticket 28(`GameManager.cs`·`UIManager.cs`·`RoundTurnView.cs`·`PlayerInputHandler.cs` 바뀐 줄 + 새 파일 `ResultPanel.cs`)도 내 지시("진행, AI가 작성")로 AI가 `draft/28`을 만들고 Scripts에 직접 썼다 (2026-11-16). 입력 파일의 Restart 동작 삭제도 AI가 MCP로. 면담 대비: `.scratch/formal-ui/draft/28/README.md`.
    - Ticket 29(`GameManager.cs`·`PlayerInputHandler.cs`·`ResultPanel.cs`·`UIManager.cs` 바뀐 줄 + 새 파일 `PausePanel.cs`·`TitleMenu.cs`)도 내 지시("진행, AI가 작성")로 AI가 `draft/29`를 만들고 Scripts에 직접 썼다 (2026-11-16). TitleScene 만들기·Build Settings도 AI가 MCP로. 면담 대비: `.scratch/formal-ui/draft/29/README.md`.
    - ui-revamp Ticket 30~(`Tween.cs` 새 파일, `ClownView.cs`·`RoundTurnView.cs` …)도 내 지시(Grilling Q8 "코드는 AI가 작성")로 AI가 `.scratch/ui-revamp/draft/NN`을 만들고 Scripts에 직접 쓴다 (2026-11-16~). 면담 대비: 각 draft README.
    - art-hd Ticket 35~(`BalanceView.cs`·`Tween.cs` …)도 같은 방식(art-hd Spec "코드는 AI가 작성", 사용자 채택)으로 AI가 `.scratch/art-hd/draft/NN`을 만들고 Scripts에 직접 쓴다 (2026-11-17~). 면담 대비: 각 draft README.
    - stock-screen Ticket 40~(`TerminalView.cs` …)도 같은 방식(stock-screen Grilling Q9 "코드는 AI가 작성", 사용자 채택)으로 AI가 `.scratch/stock-screen/draft/NN`을 만들고 Scripts에 직접 쓴다 (2026-11-17~). 면담 대비: 각 draft README.
    - monitor-trade Ticket 42~44·clown-idle Ticket 45~46·48·title-bg Ticket 52·title-menu Ticket 53~(`ClownView.cs`·`UIManager.cs`·`ChartLinesView.cs`·`TitleMenu.cs` …)도 같은 방식(monitor-trade·clown-idle Grilling Q7·title-bg Grilling Q8·title-menu Grilling Q9 "코드는 AI가 작성", 사용자 채택)으로 AI가 `.scratch/<기능>/draft/NN`을 만들고 Scripts에 직접 쓴다 (2026-11-17~). Animator·클립도 AI가 MCP로. 면담 대비: 각 draft README.
    - item-phone(아이템 폴더폰·모니터 정리, 2026-11-18~)도 같은 방식(item-phone Grilling Q6 "코드는 AI가 작성", 사용자 채택)으로 AI가 `.scratch/item-phone/draft/NN`을 만들고 Scripts에 직접 쓴다. 면담 대비: 각 draft README.
    - intro-story(시작 스토리 시네마틱)·clown-tell(광대 말풍선, Grilling Q5)·clown-phone(광대 폰·건너뛰기, Grilling Q7)·heal-items·game-settings(회복 아이템·게임 중 설정, Grilling Q8)(2026-11-22~)도 같은 방식(intro-story Grilling Q7 "코드는 AI가 작성", 사용자 채택)으로 AI가 `.scratch/intro-story/draft/NN`을 만들고 Scripts에 직접 쓴다. 면담 대비: 각 draft README.
    - tutorial(튜토리얼 판·타이틀 권유, 2026-11-23~)도 같은 방식(tutorial Grilling Q12 "AI가 draft + Scripts 직접", 사용자 채택)으로 `.scratch/tutorial/draft/NN`. 면담 대비: 각 draft README.
    - round-feedback(라운드 클리어 판·복권 결과, 사용자 지시)·flip-item(작전 아이템, Grilling Q13 채택)(2026-11-23~)도 같은 방식으로 `.scratch/<기능>/draft/NN`. 면담 대비: 각 draft README.
    - title-polish(104)·rules-card(규칙 3쪽·튜토리얼 2줄, Grilling Q8 채택)·device-art(폰·모니터 그림, 폰 목록 109)·balance-board(잔고 전광판 112, Grilling Q10)·room-dress(배경·테이블 113~115, Grilling Q10)·item-limit(지급 제한 116)·정지 표시(117)·일시정지 맨 위·튜토리얼 대사(118·119)·gameover(패배 화면 120)·risk-bond(위험 채권 121)·규칙 아이템 설명 그대로(rules-card 123)(2026-11-27, 사용자 지시)·조작 통일(input-consistency 125, 2026-11-30, Grilling 채택)·적대적 인수(takeover 126, 2026-11-30, Grilling 채택)·2·3라운드 아이템 4~8개·스크롤 폰(more-items 127, 2026-11-30, Grilling 채택)·"피해" → "잔고 감소" 글(text-consistency 128, 2026-11-30, 사용자 검수)·튜토리얼 페이드·패배 음악 효과·다시하기 전환·폰 칸 마우스 올림·광대 말풍선 줄바꿈(polish-fx 129~132, 2026-11-30~12-01, 사용자 지시)·광대 실사풍 다시 칠하기(clown-real 133, 2026-12-02~03, 사용자 지시 — 그림이라 `tools/` 코드, Scripts 변경 없음)·광대 새 생김새(clown-new 134, 2026-12-03, Grilling 채택 — 그림이라 `tools/` 코드, Scripts 변경 없음)·타이틀 시세 선 화면 전체·글자 뒤 흐리게(title-bg 135, 2026-12-03, 사용자 채택)·광대 낮은 목소리(clown-voice 136, 2026-12-03, 사용자 지시·후보 B → F)·승리·패배 화면 앞 연출(result-fx 137~, 2026-12-08, Grilling Q8 채택)·QA 버그 고치기(qa 151·152, 2026-12-10~11, 사용자 지시)·벽 실적 보드(balance-board 158, 2026-12-11, 사용자 지시)·테이블 소품(room-dress 159)·내 모니터 받침(stock-screen 160)(2026-12-11, 사용자 지시 — 그림이라 `tools/` 코드, Scripts 변경 없음)·튜토리얼 설명을 대상 옆에(tutorial 161, 2026-12-11, 사용자 지시)·고른 반투명 막(polish-fx 162, 2026-12-11, 사용자 지시 — 그림, Scripts 변경 없음)·전자 화면 보드와 어두운 방(balance-board 163)·은은한 빛(room-dress 164, 그림, Scripts 변경 없음)(2026-12-11, 사용자 지시)·차례 스포트라이트(room-dress 165, 2026-12-11, 사용자 채택)·모니터 받침 원근(stock-screen 166, 2026-12-11, 사용자 지시 — 그림, Scripts 변경 없음)·빛 줄이기와 휴대폰 빛(room-dress 167, 2026-12-11, 사용자 지시 — 그림, Scripts 변경 없음)·전등 빛 매끄럽게(room-dress 168, 2026-12-11, 사용자 지시 — 그림, Scripts 변경 없음)·튜토리얼 끝은 타이틀로(tutorial 169, 2026-12-11, 사용자 지시)·광대 말투 맞추기(clown-tell 170, 2026-12-11, 사용자 지시)·결과 화면에도 내 모니터(result-fx 171, 2026-12-11, 사용자 지시 — Scene만, Scripts 변경 없음)·잔고 10 두 자리 배치(balance-board 172, 2026-12-11, 사용자 지적)·타이틀 곡과 게임 곡 번갈아(sound-feel 173, 2026-12-11, 사용자 지시)·타이틀 더 어둡게·전등 빛 강조(title-bg 174, 2026-12-11, 사용자 지시 — Scene 수치만, Scripts 변경 없음)·은은한 전등과 가끔 깜빡임(title-bg 175, 2026-12-11, 사용자 지시)·라운드별 아이템 지급 개수(item-grant 176, 2026-12-13, 사용자 지시)·게임 곡 사이 페이드 아웃·인(sound-feel 177, 2026-12-13, 사용자 지적)·튜토리얼에 아이템 지급 규칙(tutorial 178, 2026-12-13, 사용자 지시)·배경음악 xjj9 하나만(sound-feel 179, 2026-12-14, 사용자 지시 — 173·177 철회)·타이틀 맨 아래 버전·조작 안내 글자 절반(title-polish 180, 2026-12-16, 사용자 지시 — Scene 수치만, Scripts 변경 없음)·광대 목소리 크게·낮게, 음악 기본 크기 낮춤, 첫 실행 소리 100%(sound-feel 181, 2026-12-16, 사용자 지시)도 같은 방식으로 `.scratch/<기능>/draft/NN`. 면담 대비: 각 draft README.
    - 트레일러(trailer, 2026-12-16~18, 사용자 지시): 게임 코드 변경 없음. 촬영용 Unity Recorder 패키지만 추가, 자동 플레이는 코드 직접 호출(`script_eval`), 편집은 별도 세션. 기록은 `.scratch/trailer/spec.md`
  - **에셋 만드는 코드(`tools/`)는 AI가 쓴다** (2026-11-15, sound-feel Grilling Q3, ADR 0003). 게임 코드(`Assets/_Project/Scripts`)가 아니라 그림·소리를 만드는 도구라서 직접 타이핑 규칙과 구분한다. 결과물은 내가 보고 듣고 고른다. 그림(스프라이트)도 AI가 만들고 고친다 — 나는 시안을 고르고 고칠 곳을 말로 지시, 직접 픽셀 보정은 안 함(2026-11-16, gdd-changes #42). 배경음악은 AI로 만들지 않는다(내가 구함). 로컬 ComfyUI는 2026-11-18 시험했지만 채택 안 함(ADR 0004, comfy-local Ticket 50·51) — 그림은 계속 코드로.
- **파일을 바꾸기 전에 무엇을 바꿀지 먼저 말하고 허락받는다.** 바꾼 뒤에는 다시 읽어서 실제로 반영됐는지 확인하고 결과를 알려준다. (확인 없이 "완료"라고 하지 않는다.)
- **Unity 파일 안전 규칙**
  - `.meta`, `Library/`, `Temp/`, `Logs/`는 건드리지 않는다. 파일 이동·이름 변경은 Unity Project 창에서 하도록 안내한다(.meta가 같이 움직여야 연결이 유지됨).
  - `.unity`/`.prefab` YAML을 직접 고치지 않는다. MCP·Pipeline으로 Editor를 통해 바꾸거나, 내가 Inspector에서 할 순서를 알려준다. (간단한 수치 변경은 내가 허락하면 예외)
  - 씬 상태를 읽기 전에 내가 **Ctrl+S로 저장했는지** 확인한다. Editor가 열려 있을 때 파일을 바꾸면 Reload 안내를 한다.
  - 상태 확인 요청에는 읽기 전용으로 동작한다("변경하지 마").
- **폴더 구조:** `Assets/_Project/{Scenes, Scripts, Prefabs, Sprites, Audio, Input, Data}` 로 처음부터 정리한다.

## 5. 기록 (기말 평가 15점: AI 투명성·선택 근거·권리)
- 도움을 줄 때마다 묻지 않고 아래 파일에 한 줄 추가한다:
  작업기록 파일 `_작업기록.md` (경로는 `CLAUDE.local.md`)
  `| 날짜 | 과제 | AI가 도운 내용 | 내가 직접 한 부분 |`
- Grilling에서 내가 AI 추천을 채택·거절한 **이유**를 Spec이나 `docs/adr/`에 남기게 돕는다.
- AI 생성 에셋(광대·아이템·배경·효과음)은 도구·프롬프트(또는 만든 코드)·직접 보정한 부분·권리 조건을 `docs/asset-rights.md`에 기록한다. 폰트: Galmuri11 (SIL OFL 1.1, 사용 중, TMP 에셋 Multi Atlas Textures 켬). 외부 곡(배경음악)은 출처·라이선스를 외부 에셋 표에.
- **GDD(v1.6)는 제출본이라 수정 불가.** GDD와 달라지는 결정(변경·구체화·임시)이 생길 때마다 묻지 않고 `docs/gdd-changes.md` 표에 한 줄 추가한다. 최종 제출 때 이 표를 쓴다.

## 6. 진행 현황 (마지막 갱신 2026-12-18)
- **제출 직전 상태 (2026-12-18):** 코드·Scene 변경 없음(마지막 코드 변경 커밋 `1086b58`, 그 뒤는 문서만). 문서 정리 완료: `tutorial.md`(최종 규칙으로 다시 씀)·`docs/gdd-changes.md`(원문 대조 끝, #122)·`docs/asset-rights.md`(트레일러). 남은 것(나): 트레일러 듣고 확인, 빌드 직접 실행해 보기, e-Class 제출, 과제 3 메일, 구술 면담 대비
- [x] 첫 세션 설정: 코드 작성 범위 확정, Unity 6.6(6000.6.2f1) 통일(GDD는 `docs/gdd-changes.md` #1), 9주차 1교시 설치(CLI beta.15·Pipeline·MCP `unity-editor-mcp`·스킬) 확인. 자세한 과정은 `_작업기록.md`
  - 주의: 앱 터미널(PowerShell)에서는 `npx` 대신 `npx.cmd`. 명령은 `C:\AT_Project\Falling_Knife`에서 실행
  - 주의: Unity를 다시 켜면 MCP 연결이 끊길 수 있다 → Unity가 완전히 열린 뒤 다시 확인
- [x] **마일스톤 ① 완료: 캔들 덱 + 보유/매도 한 턴** (`.scratch/candle-deck-turn/`: spec·issues 01~05·draft 01~05, 모두 done)
  - 01 덱을 섞고 남은 개수를 본다 / 02 보유 → 1초 공개 → 판정 / 03 매도 / 04 덱 소진 시 재장전 / 05 승패·R 재시작
  - 코드는 Parsec 지연 때문에 AI가 반영(4장 예외 기록). 다음 Ticket부터 직접 타이핑
- [x] 되돌아갈 지점: Git 저장소(`main`) (2026-11-09, 9주차 1교시 6단계). Ticket 구현 전마다 커밋한다
  - 원격: GitHub **Public** 저장소(주소는 `CLAUDE.local.md`). 개인 정보는 `CLAUDE.local.md`로 분리했고, 공개 전 기록은 개인 정보 없는 새 커밋 하나로 다시 만들었다. push는 내가 요청할 때만
- [x] **10주차 완료: 3라운드 진행** (`.scratch/three-rounds/`: grilling·spec·analysis·issues 06~08·draft 06~08·`making-log.md`, 모두 done, 커밋 `cc6fff4`)
  - 코드는 내가 직접 타이핑. 공개 시간 0.5초(gdd-changes #20)
  - 경험: 텍스트 UI라 라운드 전환 느낌 약함 → 정식 UI 과제 / 클리어 화면 `차례: 광대` 보류
  - 주의: MCP 테스트 전 컴파일 시각이 스크립트 저장 시각보다 나중인지 확인 (Unity 포커스 없으면 재컴파일 안 됨)
  - 임시: Run In Background 켜짐(MCP 테스트용) → 최종 빌드 전 끄기
- 다음 할 일
  - [x] 9주차 보충: Grilling 대화 기록(`.scratch/candle-deck-turn/grilling.md`), Ticket "시연 순서" (2026-11-09)
  - [x] **광대 행동** (`.scratch/clown-ai/`): Ticket 09·10 done (경험 확인은 보류)
  - [x] **덱 개수 랜덤 + 잔고 10** (`.scratch/random-deck/`): Ticket 11·12 done. 잔고 10은 임시 유지, 경험 판단은 행동 로그 뒤
  - [x] **광대 속도 + 행동 로그** (`.scratch/action-log/`): 13(광대 생각 1초·결과에 행동한 사람) done, 14(로그) 철회 → 15 로그 제거 done (`81e03f1`). 15는 내 지시로 AI가 지우기만 함(4장 예외)
    - 지금 값: 잔고 10/10/10, 덱 범위 2~6 / 4~8 / 7~9, 공개 0.5초(`Reveal Seconds`), 광대 생각 1초(`Clown Think Seconds`)
    - 주의: AI는 Scene 저장 전에 내가 Inspector에서 바꾼 값이 있는지 먼저 확인한다
  - [x] **마일스톤 ② 아이템** (`.scratch/items/`): Ticket 16 지급·찌라시 / 17 차트 분석 / 18 거래 정지 / 19 복권 / 20 광대 아이템(규칙 ①~④) 모두 done. 16의 입력·에셋은 AI가 MCP로(4장 예외). 경험 확인은 직접 플레이로
  - [x] Comfy Cloud 구독 안 함 → 그림·효과음은 AI가 코드로 만듦(ADR 0003, gdd-changes #36~38). 배경음악은 내가 구함(인더스트리얼 다크 하우스·하드 테크노)
  - [x] **12주차 소리·화면 반응** (`.scratch/sound-feel/`): Ticket 21 효과음 4종(`9839d6f`) / 22 피해 깜빡임 0.2초·잔고 3 이하 긴장 색(`444f788`) / 23 배경음악 자리·공개 중 음악 20% done. 코드는 내가 직접 타이핑. **남은 것(나):** 스피커로 듣고 효과음 최종 선택(지금 임시 후보 A), 긴장 색 대비 확인. 배경음악은 2026-11-22 "xjj9 — prod. by cryalxt" 연결(인트로 + 루프, `sound-feel/draft/79`, 원본은 Git 제외)
  - [x] **11주차 아트·정식 UI** (`.scratch/formal-ui/`: Ticket 24 광대·아트 메모 / 25 단말기·레버리지 / 26 잔고·버튼·슬롯·클릭·F1 / 27 아이템 확인 패널 / 28 결과 화면·기록·R 제거 / 29 타이틀·일시정지 모두 done, 2026-11-16). 그림은 AI 코드 생성(#42), 25는 붙여넣기·26~29는 AI가 Scripts 작성(4장 예외). **남은 것(나):** 실제 키·마우스·F1 확인, 화면 분위기 직접 보기
  - [x] 정식 UI(단말기·잔고·레버리지 그림) — 남은 개수·공개 기록은 #39·40으로 결정, Ticket 25~26에서 구현
  - [ ] 나중 과제: 더 고차원적인 광대 규칙(사용자 메모)
  - [ ] 직접 플레이 경험 확인: 광대가 상대처럼 느껴지는가, 아이템 지급량, 한 판 길이
  - [ ] 구술 면담 대비: 각 기능 폴더 `draft/01`~`21` README의 줄별 설명을 읽고 내 말로 설명할 수 있게 하기
  - [x] GDD 원문 대조 (2026-12-18): PDF를 직접 읽어 `docs/gdd-changes.md` "원문 확인" ☐ 69줄을 모두 ☑·— 로 바꿈. 틀린 줄 5개 정정, #122(광대 대사·표정) 추가. 주의: `pdftotext`는 한글이 빠짐 → PyMuPDF로 읽음
  - [ ] 아직 확인 못 함: 3라운드 패배 직접 확인(재장전 2번 이상은 자동 대전에서 확인됨), 아이템 실제 키(1~4·Esc) 입력
- **최종 빌드 전에 끄거나 정리할 임시 설정** (gdd-changes "임시" 줄과 함께 확인)
  - ~~R 재시작 키(#19)~~ Ticket 28에서 제거, CandleDeck `Use Fixed Order`·라운드 표 고정 순서, GameManager `Use Fixed Items`·`Use Fixed Lottery`(#35)
  - Run In Background(MCP 테스트용, 원래 꺼짐): 빌드할 때만 끄고, 그 뒤에 다시 켬. 제출 빌드는 끈 상태로 만듦
  - ~~개발용 텍스트 UI F1 켜고 끄기(#41)~~ 2026-11-27 release-prep 103: 최종 빌드에선 빠지게 함(편집기·개발용 빌드에만)
  - 임시 효과음(후보 A) → 내가 고른 것으로 교체, `asset-rights.md` 갱신
  - 2026-12-18 확인: R 키·고정 순서·F1·F9/F10 모두 제출 빌드에서 꺼져 있음(`gdd-changes.md` 마지막 점검 줄)

## 7. 지금까지의 진행 상황 (강의 실습, `C:\GameEngineI`)
- 4주차 점프 코스, 5주차 수집·위험·목표(영상 제출 완료) 끝.
- 6주차: 1교시 Clip 5개 완료. 2교시 Animator 파라미터·전환·대시 연결 중. 남은 것: Any State→Fall 조건 `Less`→`Equals` 수정 확인, Ground Layer + PlayerAnimation 연결, Cinemachine 설치·추적·Confiner, 3교시 테스트 T01~T08·영상·CSV.
- 실습 씬 이름은 `WeekNN_Prac`/`WeekNN_Sub` 형식으로 쓰고 있다(사이트 이름과 다를 수 있음).

## Agent skills

### Issue tracker
로컬 Markdown: `.scratch/<기능>/` 아래 spec.md + issues/NN-*.md. See `docs/agents/issue-tracker.md`.

### Triage labels
기본 5개 라벨 그대로 사용 (`Status:` 줄에 기록). See `docs/agents/triage-labels.md`.

### Domain docs
single-context: 루트 `GLOSSARY.md` + `docs/adr/`. See `docs/agents/domain.md`.

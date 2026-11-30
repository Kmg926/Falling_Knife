# 130: 다시하기도 게임 시작처럼 어두워졌다 밝아진다

**What to build:** 사용자 "다시하기 했을 때도 화면전환 자연스럽게". 다시하기 = 0.5초 어두워짐 → 처음부터 다시 → 1초 밝아짐 → 덱 공개 연출. 튜토리얼과 같은 검정 판 도구(ScreenFade)를 같이 씀.

**Blocked by:** 없음

**Status:** done

- [x] ScreenFade(검정 판 만들기·투명도 바꾸기) 새 파일, 튜토리얼도 이것을 씀
- [x] ResultPanel 다시하기(클릭·Space·Enter) → 어두워짐 → BeginIntro·Restart → 밝아짐 → EndIntro
- [x] 전환 중 키 무시·두 번 눌러도 한 번만

## Comments
- 2026-11-30 AI 구현(Scripts 직접: ScreenFade 새 파일, ResultPanel, TutorialGuide). 컴파일 오류 0.
- 확인(Play, 패배 → 다시하기): 0.5초 뒤 검정 판 0.56(어두워지는 중), 1.4초 무렵 새 판·덱 공개 연출 멈춤(intro)·판 0.09, 2.8초 무렵 판 꺼짐·덱 공개 연출 시작. 패배 음악 효과도 같은 1초 동안 풀림. 콘솔 경고·오류 0.
- 타이틀 버튼(타이틀로)은 그대로 바로 바뀜 — 요청 범위 밖.

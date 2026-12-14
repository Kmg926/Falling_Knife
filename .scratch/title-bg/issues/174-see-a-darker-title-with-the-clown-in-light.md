# 174: 타이틀이 더 어둡고, 광대 위 전등 빛이 도드라진다

**What to build:** 타이틀 방 전체를 어둡게 하고, 전등 빛줄기와 광대 아래 테이블의 빛 웅덩이를 더 밝게 해서 광대만 빛 속에 있게 한다.

**Blocked by:** 168

**Status:** done (사용자 확인 남음)

## 정한 것 (사용자, 2026-12-11)
- "타이틀도 더 어둡게, 광대 아래 조명을 강조하고 싶어"

## 바꾼 것 (AI, TitleScene 수치만 — MCP. Scripts·그림 변경 없음)
| 오브젝트 | 값 | 전 | 지금 |
|---|---|---|---|
| `TitleArt/Global Light 2D` | 세기 | 0.35 | 0.2 |
| `TitleArt/Room` | 색(밝기) | 0.45 | 0.33 |
| `TitleArt/Table` | 색(밝기) | 0.5 | 0.4 |
| `TitleArt/Lamp/LampLight` | 세기 | 1.3 | 1.9 |
| `TitleArt/LampBeam` | 투명도 | 0.16 | 0.26 |
| `TitleArt/LampPool` | 투명도 | 0.16 | 0.5 |

## 확인 (AI, Play 캡처 `draft/174/compare.png`)
- [x] 방·왼쪽 메뉴 뒤가 더 어두움, 빛줄기·광대 얼굴·광대 아래 테이블 빛이 더 밝음
- [x] 글자(로고·메뉴) 읽힘
- [ ] (사용자) 직접 보기

# 179: 타이틀과 게임에서 xjj9 한 곡만 들린다

**What to build:** 배경음악을 xjj9 하나로 되돌린다. 타이틀부터 게임까지 인트로 한 번 + 끝없는 루프, Scene이 바뀌어도 끊기지 않는다. Gi-i·gloomy 두 곡과 곡 바꾸기·페이드 코드(173·177)는 없앤다.

**Blocked by:** —

**Status:** done (사용자 듣기 남음)

## 정한 것 (사용자, 2026-12-14)
- 곡 바뀌는 부분을 미리 듣고 "gloom이랑 gil 다 없애자. xjj9 하나만 쓰자"

## 바꾼 것 (AI)
| 곳 | 한 일 |
|---|---|
| `MusicPlayer.cs` | 173 이전(커밋 `1273583`) 버전으로 되돌림. 인트로 + 루프, 패배 필터, 공개 중 줄이기는 그대로. 되돌린 코드 사본 `draft/179/MusicPlayer.restored.cs` |
| `TitleMenu.cs` | 크레딧 기본 글에서 Gi-i·gloomy 3줄 삭제 (TitleScene에 저장된 글도 같게) |
| Scene 2개 | 저장하면서 `moreClips`·`titleClip` 칸이 사라짐. 인트로·루프 연결은 그대로 |
| 파일 | `giii.ogg`, `gloom.ogg`(+`.meta`) Unity에서 삭제 |
| 문서 | asset-rights 3·4줄 "사용 안 함", 크레딧 블록, gdd-changes #120, CLAUDE.md, Ticket 173·177 "철회됨" |

## 확인 (AI, Play)
- [x] 타이틀: 재생 중, 크기 0.245 / GameScene으로 바뀐 뒤: 같은 오브젝트, 재생 중, 같은 크기
- [x] Console 오류 0, 컴파일 오류 0
- [ ] (사용자) 직접 듣기

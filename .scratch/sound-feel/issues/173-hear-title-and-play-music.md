# 173: 타이틀에서는 타이틀 곡, 게임에서는 두 곡이 번갈아 흐른다

**What to build:** 타이틀은 타이틀 곡(gloomy musicTechnoAmbient)을 끝없이 반복. 게임(시작 스토리·튜토리얼·판)에서는 xjj9(인트로 → 루프 한 번) → Gi-i Dark Ambient Techno → 다시 xjj9 … 를 빈틈 없이 이어 튼다. 타이틀 ↔ 게임으로 씬이 바뀔 때만 0.8초 줄였다가 곡을 바꾸고, 다시하기는 이어서 튼다.

**Blocked by:** 88

**Status:** 철회됨 (2026-12-14, Ticket 179 — 곡을 xjj9 하나만 쓰기로 함)

## 정한 것 (사용자, 2026-12-11)
- Gi-i(OpenGameArt) 링크·파일을 주고 "타이틀 음악" → 곧 "그냥 이 노래도 플레이 bgm으로 쓸게. 타이틀 bgm은 구하고 있어"
- 두 곡 순서: **번갈아 이어 틀기**(추천안 채택; 라운드마다·판마다 무작위는 거절)
- 타이틀 곡 구하기 전: 게임 곡 이어 틀기(추천안 채택) → 곧 gloom(OpenGameArt)을 주며 "이걸 타이틀 곡으로"
- 그래서 88의 "시작을 해도 노래가 안 끊기게"는 타이틀 → 게임에서 곡이 바뀌는 것으로 바뀜

## 곡 (둘 다 SouljahdeShiva, CC-BY 3.0, OpenGameArt) — `docs/asset-rights.md` 외부 3·4
| 파일 | 원본 | 가공(AI) |
|---|---|---|
| `Audio/Music/giii.ogg` | `giii_8inst_1.mp3` 137.2초 | +6dB(지금 게임 곡보다 7.6dB 작았음), OGG q6 |
| `Audio/Music/gloom.ogg` | `gloom.mp3` 116.6초 | 끝 무음 자르기(0~114.3초, 반복 빈틈 없게), +5dB(+6은 찌그러짐), OGG q6 |

CC-BY라 재배포 가능 → xjj9와 달리 Git에 올림.

## 바꾼 것 (AI)
- `MusicPlayer.cs`: 소리 두 개를 번갈아 써서 다음 곡을 앞 곡이 끝나는 샘플에 예약(1초 전에). `moreClips`(Gi-i), `titleClip`(gloom), 씬이 바뀔 때 `Switch`.
- `TitleMenu.cs` 크레딧 기본값 + TitleScene 크레딧 글(MCP): 두 곡 이름·제작자·CC-BY 3.0, opengameart.org.
- 두 씬 MusicPlayer에 곡 연결(MCP).

## 확인 (AI, Play)
- [x] 게임: 3초 xjj9-intro → 65초 xjj9-loop → (강제로 시간 당겨) giii → 다음은 처음(인트로)
- [x] 타이틀: gloom, 끝나면 gloom 다시
- [x] 타이틀 → 게임: 0.4초 크기 절반(줄이는 중) → 2.4초 xjj9-intro 원래 크기 / 다시하기: 이어서 / 게임 → 타이틀: gloom
- [x] Console 오류 0
- [ ] (사용자) 곡 사이 이음, 크기 차이 듣기

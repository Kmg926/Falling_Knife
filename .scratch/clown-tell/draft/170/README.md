# draft 170: 광대 말투 맞추기

글(문자열)만 바뀜, 동작은 같음. 전체 diff `170.diff`, 바뀐 대사 표는 `../../issues/170-hear-one-consistent-clown-voice.md`, 규칙은 `../../persona.md`.

## 줄별 설명
- `TutorialGuide.cs`: `Talk(...)` 안의 대사 문자열만 바꿈. `Talk`는 줄마다 플레이어가 넘길 때까지 기다리는 대화창 함수라 문장 수·순서가 같으면 흐름도 같음.
- `IntroStory.cs`: `lines`, `replies` 기본값. `[SerializeField]`라 실제 게임은 Scene에 저장된 값을 씀 → Scene 값도 MCP로 같이 바꿈(기본값만 바꾸면 게임에 안 보임).
- `ClownSpeechView.cs`: `entries` 표의 `HaltDone` 한 줄. Scene 표 `entries[14]`도 같이.
- `ResultPanel.cs`: `lightLines` 기본값. Scene 값도 같이.
- `ClownLine.cs`: 주석만. 각 순간 옆에 적힌 대사가 예전 것이라 지금 대사로 맞춤.

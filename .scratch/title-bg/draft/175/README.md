# draft 175: 은은한 전등 + 가끔 깜빡임

`RoomFlicker.cs` (diff `175.diff`) + TitleScene 수치(Ticket 175 표).

| 줄 | 왜 |
|---|---|
| `using UnityEngine.Rendering.Universal;` | `Light2D`(URP 2D 조명) 형식을 쓰려고 |
| `Light2D lampLight` 칸 | 타이틀은 광대를 실제 조명(Light2D)이 비춤 → 그림(빛줄기)만 옅어지면 얼굴은 그대로라 깜빡임이 약함. 비어 있으면 아무 일 없음(GameScene) |
| `baseIntensity`, `Start`의 한 줄 | 시작할 때 조명 세기를 기억 — 깜빡임 뒤 원래대로 돌리는 기준 |
| `SetLamp` 첫 줄 | 그림 투명도와 같은 비율(`mul`)로 조명 세기도 곱함 |

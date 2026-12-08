# 142: 광대가 고개를 떨구거나 숙여 웃고, 빈 의자와 코가 남는다

> 3판(Grilling Q29·Q30) 기준으로 다시 씀: 그림 2장 → 4장.

**What to build:** 그림 4장을 `tools/` 코드로 만든다(clown-new 134의 생김새·팔레트 유지): ① 고개 떨군 광대 — 승리 때 불이 꺼지기 직전 ② 몸을 앞으로 숙여 웃는 광대 — 패배 말풍선 2초 동안 ③ 빨간 코 — 승리 뒤 광대가 떠난 테이블 위 ④ 빈 의자 등받이 — 광대가 있던 자리(지금 광대 그림엔 의자가 없음). 시안은 사용자가 고르고, 고칠 곳은 말로 지시(gdd-changes #42). 그림을 쓰는 코드는 143·144에서. `docs/asset-rights.md` 기록.

**Blocked by:** 138

**Status:** done (2026-12-08)

- [x] 4장 시안 후보 → 사용자 선택
- [x] 생김새·크기가 지금 광대(192×192)·테이블과 맞음 (가져오기 설정도 `clown-idle`과 같음: Sprite·Point·PPU 2·압축 없음)
- [x] `asset-rights.md` 기록 (#56)

Spec: `../spec.md` (3판) · Grilling: `../grilling.md` (Q29·Q30)

## Comments

- 2026-12-08 시안 과정(`tools/make_art_epilogue.py draft`, 후보는 `../art/`):
  - 고개 떨군 광대 1차(목을 내림) → 사용자 "그냥 목을 내린 것 같은데" → 2차(앞에서 숙임, 챙이 눈을 덮음) → "머리가 잘린 것처럼 보여" → 3차(옆으로 기울임) → 사용자 "고개를 숙이는 거 말고 그냥 안색이 어두워지는 걸로" → 4차(살색만 어둡게) → "검은색을 확실히 써 봐" → **5차: 자세는 평소 그대로, 얼굴에 검은 그늘**.
  - 사용자 선택: 검은 그늘 **A**(위에서 드리워 입 근처에서 풀림), 웃는 **B**, 코 **B**, 의자 **A**. 5차 **B**(얼굴 두 단계 어둡게 + 이마~눈 검은 세로줄)는 "게임 중 광대 잔고가 줄 때 써도 될 것 같다"(사용자) → 함께 가져오고 `.scratch/clown-hurt/` Ticket 145로.
  - 가져온 파일: `Sprites/Result/clown-shadow.png`(승리 불 꺼지기 직전) · `Sprites/Result/clown-laugh.png`(패배 말풍선 2초) · `Sprites/Result/clown-nose.png`(32×24) · `Sprites/Result/chair-empty.png` · `Sprites/Clown/clown-hurt.png`(145용). 그림을 쓰는 코드는 143·144·145에서.

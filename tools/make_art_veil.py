"""Falling Knife 뒤 화면을 어둡게 덮는 막 (AI 작성, polish-fx Ticket 162).

사용법 (C:\\AT_Project\\Falling_Knife 에서):
    python tools/make_art_veil.py     # 출력 .scratch/art/drafts/veil/*.png → 게임 파일에 같은 이름으로 복사

- 사용자 "화면 블러처리 할 때 도트로 된 거 눈 아파" → 한 칸 걸러 찍던 점무늬(make_art.dim_dither)를 고른 반투명 막으로.
- 색은 전과 같은 bg0. 반투명이라 뒤 화면과 섞인 색은 32색 밖이 될 수 있다(이 막만 예외).
- 전 그림은 make_art.py의 closeup·title·turn 명령이 다시 만들 수 있으므로, 그 명령을 돌린 뒤에는 이 도구를 다시 돌린다.
"""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_art import write_png  # noqa: E402
from make_art_hd import load_pal  # noqa: E402

OUT = Path(__file__).resolve().parent.parent / ".scratch" / "art" / "drafts" / "veil"
OPACITY = 0.7
SIZES = {"closeup-dim": (320, 144), "pause-dim": (320, 180), "turn-banner": (320, 16)}


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    rgb = load_pal()["bg0"]
    for name, (w, h) in SIZES.items():
        img = np.zeros((h, w, 4), np.uint8)
        img[..., :3] = rgb
        img[..., 3] = round(255 * OPACITY)
        write_png(OUT / f"{name}.png", img)
        print(name, w, h, img[0, 0])


if __name__ == "__main__":
    main()

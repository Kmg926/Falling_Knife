"""Falling Knife 벽 스포트라이트 불빛 (AI 작성, room-dress Ticket 165).

사용법 (C:\\AT_Project\\Falling_Knife 에서):
    python tools/make_art_spot.py     # 출력 Assets/_Project/Sprites/Play/spot-mine.png·spot-clown.png (160×160)

- 방 그림의 꺼진 무대 조명(make_art_room.py spotlight) 위에 겹치는 "켜진 모습": 렌즈 + 보드로 떨어지는 빛.
- 빛은 조명에서 보드 한가운데로 퍼지고, 보드 한가운데에 둥근 빛이 맺힘. 보드의 금속 틀은 빛을 더 받음. 숫자·칸은 UI라 빛 위에 그려짐.
- 렌즈는 32색, 빛은 반투명이라 섞인 색은 32색 밖. 무작위 없음.
"""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_art import write_png  # noqa: E402
from make_art_clown_new import read_png  # noqa: E402
from make_art_hd import load_pal  # noqa: E402
from make_art_room import SPOTS  # noqa: E402

SPR = Path(__file__).resolve().parent.parent / "Assets" / "_Project" / "Sprites"
SIZE = 160
TOP = 20
# 이름: (그림 왼쪽 x, 보드 왼쪽 x) — 640 격자. 보드 위 끝 y = 70
AREA = {"mine": (104, 128), "clown": (380, 388)}


def spot(pal, name):
    cx, aim = SPOTS[name]
    left, board_x = AREA[name]
    yy, xx = np.mgrid[0:360, 0:640]
    c = np.array([cx, 52.0])                       # make_art_room.spotlight와 같은 계산
    d = np.array(aim, float) - c
    d /= np.linalg.norm(d)
    n = np.array([-d[1], d[0]])
    rel = np.stack([xx, yy], -1) - (c + d * 15)
    along, across = rel @ d, rel @ n
    reach = np.linalg.norm(np.array(aim, float) - c) - 15        # 렌즈에서 보드 한가운데까지
    beam = np.clip(1 - (across / (9 + 0.45 * np.maximum(along, 0))) ** 2, 0, 1) ** 1.5
    beam *= np.clip(1 - along / (reach * 1.3), 0, 1) * (along > 0)
    pool = np.clip(1 - ((xx - aim[0]) / 74) ** 2 - ((yy - aim[1]) / 60) ** 2, 0, 1)
    beam = 1 - (1 - beam) * (1 - 0.8 * pool)
    frame = np.zeros((360, 640), bool)
    b = np.asarray(read_png(SPR / "Board" / f"wall-board-{name}.png"))
    frame[70:70 + b.shape[0], board_x:board_x + b.shape[1]] = (b[..., 3] > 0) & (b[..., :3].max(-1) >= 60)
    img = np.zeros((360, 640, 4))
    img[..., :3] = pal["gold3"]
    img[~frame, :3] = np.array(pal["gold3"]) * 0.48               # 벽·보드 안: 어두운 색 + 5배 투명도 = 같은 밝기, 단계가 촘촘해 줄무늬가 안 보임
    img[..., 3] = beam * np.where(frame, 0.25, 0.125) * 255
    lens = along ** 2 / 4 ** 2 + across ** 2 / 10 ** 2 <= 1
    img[lens] = (*pal["gold2"], 255)
    img[along ** 2 / 2.5 ** 2 + across ** 2 / 7 ** 2 <= 1] = (*pal["cream2"], 255)
    return img[TOP:TOP + SIZE, left:left + SIZE].round().astype(np.uint8)


if __name__ == "__main__":
    palette = load_pal()
    for key in SPOTS:
        write_png(SPR / "Play" / f"spot-{key}.png", spot(palette, key))
    print("스포트라이트 2장")

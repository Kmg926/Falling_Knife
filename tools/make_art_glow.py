"""Falling Knife 빛나는 것 둘레의 은은한 빛 (AI 작성, room-dress Ticket 164).

사용법 (C:\\AT_Project\\Falling_Knife 에서):
    python tools/make_art_wall.py screen   # 먼저: 전자 보드 숫자·칸 원본(번짐 없음)을 게임 폴더에
    python tools/make_art_glow.py          # 그 위에 번짐을 더해 덮어씀(두 번 연달아 돌리면 안 됨 → 크기를 보고 멈춤)

- 사용자 "빛이 나오는 부분(전등, 체력판, 배경에 서버컴 같은 빛)에 은은한 빛 효과".
  벽 전체를 물들이는 빛은 빼기로 했으므로(163) 빛나는 도트에서 몇 칸 안에서만 사라지게 한다.
- 서버 LED·오른쪽 벽 모니터 글줄: room-leds-a/b.png에 번짐을 같이 그림(게임에서 번갈아 켜는 그림 그대로)
- 전자 보드: 숫자는 사방 8도트, 칸은 양옆 8도트 넓어짐 → Scene의 칸 크기도 그만큼 큼
- 테이블 위 폰: phone-table-*-glow.png(초록 액정 둘레, 167). 167에서 나머지 번짐 세기는 절반으로 줄임
- 전등: lamp-halo.png(전구 둘레 타원 + 빛줄기 안쪽에서 아래로 내려오는 빛). 반투명이라 섞인 색은 32색 밖
"""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import make_art_room as room  # noqa: E402
from make_art import write_png  # noqa: E402
from make_art_clown_new import read_png  # noqa: E402
from make_art_hd import load_pal  # noqa: E402
from make_art_lamp_soft import blur  # noqa: E402

SPR = Path(__file__).resolve().parent.parent / "Assets" / "_Project" / "Sprites"
M = 8


def halo(img, lit, sigma, peak):
    """img(RGBA) 위에 lit 도트의 번짐을 더함. 가장 진한 곳의 투명도 = peak. 빛나는 도트 자체는 그대로"""
    if not lit.any():                                   # 172: 꺼진 숫자 칸 — 번질 빛이 없음
        return img
    m = lit.astype(float)
    d = blur(m, sigma)
    a = d / d.max() * peak
    a[a < 1 / 255] = 0
    rgb = np.dstack([blur(img[..., c] * m, sigma) / np.maximum(d, 1e-6) for c in range(3)])
    base_a = img[..., 3] / 255.0
    out_a = a + base_a * (1 - a)
    out = (rgb * a[..., None] + img[..., :3] * (base_a * (1 - a))[..., None]) / np.maximum(out_a, 1e-6)[..., None]
    res = np.dstack([out.clip(0, 255), out_a * 255]).round().astype(np.uint8)
    res[lit] = img[lit]
    return res


def main():
    pal = load_pal()
    board = SPR / "Board"
    if np.asarray(read_png(board / "wall-digit-0.png")).shape[1] != 26:
        sys.exit("보드 그림에 이미 번짐이 있음 → make_art_wall.py screen 을 먼저 돌릴 것")
    # 서버 LED + 벽 모니터 글줄(방 그림의 어두운 초록 도트)
    wall = np.asarray(read_png(SPR / "Play" / "room.png"))
    lines = (wall[..., :3] == np.array(pal["green0"])).all(-1)
    for phase in (0, 1):
        img = np.asarray(room.leds(pal, phase).rgba()).copy()
        img = halo(img, img[..., 3] > 0, 4, 0.08)
        img[lines] = (*pal["green0"], 255)                 # 턴 글자("내 턴") 바로 밑이라 LED보다 훨씬 약하게
        img = halo(img, lines, 4, 0.015)
        write_png(SPR / "Play" / f"room-leds-{'ab'[phase]}.png", img)
    # 보드 숫자: 꺼진 획(bg0)은 빛나지 않음
    for f in sorted(board.glob("wall-digit-*.png")):
        img = np.pad(np.asarray(read_png(f)), ((M, M), (M, M), (0, 0)))
        lit = (img[..., 3] > 0) & (img[..., :3] != np.array(pal["bg0"])).any(-1)
        write_png(f, halo(img, lit, 3, 0.07))
    # 보드 칸: 세로로 늘어나는 그림이라 양옆으로만 번짐
    for name in ("mine", "clown", "hit", "heal", "off", "off-clown"):
        f = board / f"wall-cell-{name}.png"
        img = np.pad(np.asarray(read_png(f)), ((0, 0), (M, M), (0, 0)))
        if not name.startswith("off"):
            face = img[1, 30, :3]
            x = np.arange(img.shape[1])
            away = np.maximum(np.maximum(M - x, x - (M + 47)), 0)
            soft = (0.05 * np.clip(1 - away / (M + 1), 0, 1) ** 2 * 255).round()
            empty = img[..., 3] == 0
            img[empty, :3] = face
            img[..., 3] = np.where(empty, soft[None, :], img[..., 3])
        write_png(f, img.astype(np.uint8))
    # 전구 둘레(136×48 타원) + 빛줄기 안쪽의 밝은 빛(전구에서 아래로 270도트, 퍼지며 서서히 사라짐 — 168: 180에서 늘림). 전구 = 위에서 24도트
    w, h, bulb, down = 440, 294, 24, 270
    yy, xx = np.mgrid[0:h, 0:w] + .5
    side = np.abs(xx - w / 2)
    r = np.hypot(np.maximum(side - 24, 0) / 44, (yy - bulb) / 24)
    near = np.clip(1 - r, 0, 1) ** 2.5
    t = np.clip((yy - bulb) / down, 0, 1)
    across = np.clip(1 - (side / (38 + 160 * t)) ** 2, 0, 1) ** 2
    cone = np.where(yy > bulb, 0.9 * across * (1 - t) ** 2 * np.clip((yy - bulb) / 8, 0, 1), 0)
    img = np.zeros((h, w, 4), np.uint8)
    img[..., :3] = pal["gold3"]
    img[..., 3] = ((1 - (1 - near) * (1 - cone)) * 255).round()
    write_png(SPR / "Play" / "lamp-halo.png", img)
    # 테이블 위 폰 2대: 초록 액정 둘레(폰 그림보다 사방 20도트 큼). 개수 그림이 바뀌어도 액정 자리는 같음
    for who in ("mine", "clown"):
        img = np.pad(np.asarray(read_png(SPR / "Phone" / f"phone-table-{who}.png")), ((20, 20), (20, 20), (0, 0)))
        lcd = (img[..., 3] > 0) & (img[..., :3] == np.array(pal["green"])).all(-1)
        d = blur(lcd.astype(float), 5)
        d[lcd] = 0                                          # 액정 안은 비움: 숫자가 흐려지지 않게
        out = np.zeros_like(img)
        out[..., :3] = pal["green2"]
        out[..., 3] = (d / d.max() * 0.13 * 255).round()
        write_png(SPR / "Phone" / f"phone-table-{who}-glow.png", out)
    print("번짐 완료: LED 2, 숫자 20, 칸 6, 전구 1, 폰 2")


if __name__ == "__main__":
    main()

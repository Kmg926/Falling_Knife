"""Falling Knife 천장 전등 빛, 점무늬 없는 시안 (AI 작성).

사용법 (C:\\AT_Project\\Falling_Knife 에서):
    python tools/make_art_lamp_soft.py draft   # 출력 .scratch/art/drafts/lamp/{A,B}/lamp-beam·lamp-pool·lamp-beam-title.png
    python tools/make_art_lamp_soft.py smooth  # 168: A안과 같은 크기·밝기를 곡선으로 계산 → lamp/smooth/ (게임에 쓰는 것)

- 점무늬 그림의 "점이 얼마나 촘촘한가"를 빛의 세기로 읽어 같은 모양·밝기로 다시 그린다.
- A = 부드럽게 이어지는 빛, B = 세기를 4단계로 끊은 빛(경계가 보이는 도트풍).
- 원본(점무늬)은 덮어쓰기 전에 .scratch/art/drafts/lamp/dots/ 에 한 번만 복사해 두고 늘 거기서 읽는다.
"""
import shutil
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_art import write_png  # noqa: E402
from make_art_clown_new import read_png  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "Assets" / "_Project" / "Sprites" / "Play"
OUT = ROOT / ".scratch" / "art" / "drafts" / "lamp"
NAMES = ("lamp-beam", "lamp-pool", "lamp-beam-title")


def blur(a, sigma):
    r = int(sigma * 3)
    k = np.exp(-np.arange(-r, r + 1) ** 2 / (2 * sigma ** 2))
    k /= k.sum()
    for axis in (0, 1):
        a = np.apply_along_axis(lambda v: np.convolve(np.pad(v, r, mode="edge"), k, "valid"), axis, a)
    return a


def draft():
    (OUT / "dots").mkdir(parents=True, exist_ok=True)
    for name in NAMES:
        keep = OUT / "dots" / f"{name}.png"
        if not keep.exists():
            shutil.copyfile(SRC / f"{name}.png", keep)
        img = np.asarray(read_png(keep)).astype(float)
        alpha = img[..., 3] / 255
        density = blur(alpha, 6)
        colour = np.dstack([blur(img[..., c] * alpha, 6) / np.maximum(density, 1e-3) for c in range(3)])
        density[density < 0.01] = 0
        steps = np.ceil(density / density.max() * 4 - 0.35).clip(0, 4) / 4 * density.max()
        steps = steps[::2, ::2].repeat(2, 0).repeat(2, 1)[:density.shape[0], :density.shape[1]]
        for kind, a in (("A", density), ("B", steps)):
            (OUT / kind).mkdir(exist_ok=True)
            out = np.dstack([colour.clip(0, 255), a * 255]).round().astype(np.uint8)
            write_png(OUT / kind / f"{name}.png", out)
        print(name, img.shape[:2], "세기 최대 %.2f" % density.max(), "평균 %.3f → A %.3f B %.3f" % (alpha.mean(), density.mean(), steps.mean()))


def smooth():
    """168(사용자 "타이틀에서 전등 내부 빛이 뚝 끊긴 게 어색해"): A안은 점무늬의 촘촘함(몇 단계뿐)을 읽어서 밝기 계단이 남았음.
    같은 폭·비슷한 밝기를 식으로 계산해 위에서 아래로, 가운데에서 가장자리로 끊김 없이 줄어들게."""
    def ease(v):
        v = np.clip(v, 0, 1)
        return v * v * (3 - 2 * v)

    (OUT / "smooth").mkdir(parents=True, exist_ok=True)
    for name, w, h in (("lamp-beam", 440, 236), ("lamp-beam-title", 440, 274), ("lamp-pool", 600, 110)):
        yy, xx = np.mgrid[0:h, 0:w] + .5
        side = np.abs(xx - w / 2)
        if name == "lamp-pool":
            r = np.hypot(side / 255, yy / 98)
            a = ease((1 - r) / 1.15) * 0.24 + 0.1 * np.exp(-yy / 7) * ease((1 - r) / 0.8)
        else:
            s = yy / h
            a = (0.2 * (1 - s) + 0.055 * s + 0.13 * np.exp(-yy / 9)) * ease((1 - side / (44 + 130 * s)) / 0.5)
        img = np.zeros((h, w, 4), np.uint8)
        img[..., :3] = (217, 180, 90)                # gold2
        img[..., 3] = (a * 255).round()
        write_png(OUT / "smooth" / f"{name}.png", img)
    print("매끄러운 빛 3장")


if __name__ == "__main__":
    if sys.argv[1:] == ["draft"]:
        draft()
    elif sys.argv[1:] == ["smooth"]:
        smooth()
    else:
        print(__doc__)

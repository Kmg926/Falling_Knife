"""Falling Knife 벽 실적표 그림 (AI 작성, 잔고를 뒤쪽 벽에 표시하는 시안).

사용법 (C:\\AT_Project\\Falling_Knife 에서):
    python tools/make_art_wall.py draft   # 시안 A·B·C, B를 양쪽으로 나눈 B2·B3(시작 잔고 10) (640x360, 투명 바탕)
    python tools/make_art_wall.py game    # 게임 그림(balance-board 158): 보드 2장·숫자 0~9 평소/빨강·칸 → Sprites/Board/wall-*.png
    python tools/make_art_wall.py screen  # 163: 화이트보드 → 빛나는 전자 화면(같은 파일 이름 + 꺼진 칸 광대용)

- 640 격자(지금 좌표 x2), 32색, 무작위 없음. (163의 파란 불빛 2색만 32색 밖) 출력: .scratch/art/drafts/hd/wall/
- 벽 시세판 안(지금 좌표 x 48~272, y 20~98). 가운데는 광대가 가리므로 왼쪽·오른쪽만 쓴다.
- 시안 값: 나 3/7, 광대 5/7. 이름 글자는 게임 글꼴로 따로 얹는다.
"""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import make_art_phone as P  # noqa: E402
from make_art import write_png  # noqa: E402
from make_art_board import SEGS, seg_masks  # noqa: E402
from make_art_hd import Canvas, check32, load_pal  # noqa: E402

OUT = Path(__file__).resolve().parent.parent / ".scratch" / "art" / "drafts" / "hd" / "wall"
GAME = Path(__file__).resolve().parent.parent / "Assets" / "_Project" / "Sprites" / "Board"
W, H = 640, 360
ME, CLOWN, START = 3, 5, 7
TOP = 37      # 보드 위쪽 y. 처음 22는 벽 조명을 가려서 내림(사용자 "보드를 내려")


def box(cv, x0, y0, x1, y1, name, r=0):
    cv.fill(P.round_rect(W, H, int(x0 * 2), int(y0 * 2), int(x1 * 2), int(y1 * 2), r), name)


def number(cv, n, x, y, w, h, t, face, edge, off=None):
    """7세그먼트 숫자(왼쪽 위 x, y = 지금 좌표, 크기 w x h 도트). off = 꺼진 획 색"""
    m = seg_masks(w, h, t=t)
    x, y = int(x * 2), int(y * 2)
    for k, mask in m.items():
        on = k in SEGS[str(n)]
        if not on and off is None:
            continue
        full = np.zeros((H, W), bool)
        full[y:y + h, x:x + w] = mask
        cv.fill(full, edge if on else off)
        if on:
            cv.fill(full & ~P.outline_of(~full, 1), face)


def panel_a(cv, x0, n, face, edge):
    """시안 A: 천장에서 내려온 전광판 한 대. 위 = 이름, 가운데 = 큰 숫자, 아래 = 칸"""
    x1, y0, y1 = x0 + 62, 25, 64
    for rx in (x0 + 9, x1 - 11):
        box(cv, rx, 17, rx + 2, y0, "gray0")
    box(cv, x0, y0, x1, y1, "gray0", 5)
    box(cv, x0 + .5, y0 + .5, x1 - .5, y0 + 1.5, "gray1")
    box(cv, x0 + 2, y0 + 2, x1 - 2, y1 - 2, "bg00", 3)
    number(cv, n, x0 + 37, y0 + 5, 30, 44, 6, face, edge, "bg0")
    for i in range(START):
        cx = x0 + 5 + i * 7.5
        box(cv, cx, y1 - 8, cx + 6, y1 - 4, face if i < n else "navy0", 1)


def draft_a(pal):
    cv = Canvas(pal, W, H)
    panel_a(cv, 60, ME, "red4", "red2")
    panel_a(cv, 190, CLOWN, "green2", "green0")
    return cv


def draft_b(pal):
    """시안 B: 사무실 실적 화이트보드. 사람마다 세로 막대 하나, 잔고 1 = 1칸, 위에 숫자"""
    cv = Canvas(pal, W, H)
    x0, y0, x1, y1 = 202, 22, 255, 95
    box(cv, x0 + 2, y0 + 2, x1 + 2, y1 + 2, "bg00", 3)
    box(cv, x0, y0, x1, y1, "gray1", 4)
    box(cv, x0 + 2, y0 + 2, x1 - 2, y1 - 2, "cream0", 2)
    yy, xx = np.mgrid[0:H, 0:W]
    inner = P.round_rect(W, H, (x0 + 2) * 2, (y0 + 2) * 2, (x1 - 2) * 2, (y1 - 2) * 2, 2)
    cv.fill(inner & ((xx + yy) % 170 < 3), "cream")                      # 유리 반사
    box(cv, x0 + 6, y0 + 13, x1 - 6, y0 + 13.5, "gray1")                 # 제목 밑줄
    base = y1 - 14
    box(cv, x0 + 6, base, x1 - 6, base + 1, "gray0")                     # 가로축
    for who, (bx, n, face, dark) in enumerate(((x0 + 5, ME, "navy2", "navy"), (x0 + 28, CLOWN, "red2", "red1"))):
        for i in range(START):
            by = base - 1 - (i + 1) * 5.5
            if i < n:
                box(cv, bx, by, bx + 10, by + 5, dark)
                box(cv, bx + .5, by + .5, bx + 9.5, by + 4, face)
            else:
                for k in range(0, 20, 4):                                # 지운 칸 = 점선 자국
                    box(cv, bx + k / 2, by + 4.5, bx + k / 2 + 1, by + 5, "gray1")
        number(cv, n, bx + 12, base - 12, 14, 22, 3, "bg0", "bg0")
    box(cv, x0 + 12, y1 - 1, x1 - 12, y1 + 1, "gray0", 1)                # 펜 받침
    box(cv, x0 + 18, y1 - 2, x0 + 27, y1 - .5, "red2")
    box(cv, x0 + 30, y1 - 2, x0 + 39, y1 - .5, "navy2")
    return cv


def draft_c(pal):
    """시안 C: 벽 시세 선 자체가 실적 그래프. 선 높이 = 잔고, 오른쪽 끝에 지금 숫자"""
    cv = Canvas(pal, W, H)
    top = 26
    unit = 9

    def y(v):
        return top + (START - v) * unit
    for v in range(START + 1):
        for x in range(52, 236, 4):
            box(cv, x, y(v), x + (2 if v == 0 else 1), y(v) + .5, "navy" if v else "gray1")
    hist = ((ME, (7, 7, 5, 5, 6, 6, 4, 4, 3), "navy2", "navy", 0), (CLOWN, (7, 6, 6, 6, 5, 4, 4, 5, 5), "red3", "red1", 1))
    for n, values, face, dark, off in hist:
        xs = np.linspace(52, 234, len(values) + 1)
        for i, v in enumerate(values):
            yv = y(v) + off * 1.5
            box(cv, xs[i], yv + 1, xs[i + 1], yv + 2, dark)
            box(cv, xs[i], yv - .5, xs[i + 1], yv + 1, face)
            if i:
                a, b = sorted((y(values[i - 1]) + off * 1.5, yv))
                box(cv, xs[i] - .5, a - .5, xs[i] + 1, b + 1, face)
        yv = y(n) + off * 1.5
        box(cv, 234, yv - 8, 248, yv + 8, face, 3)
        box(cv, 235, yv - 7, 247, yv + 7, "bg00", 2)
        number(cv, n, 237.5, yv - 5.5, 14, 22, 3, "cream2", "cream2")
    return cv


def body(cv, x0, flip):
    """보드 몸통만(막대 밑줄까지). 왼쪽 위 = (x0, TOP - 2), 64x50(그림자 포함). 벽 조명(y 17~35) 아래라 매다는 줄 대신 벽 고리"""
    x1, y0, y1 = x0 + 62, TOP, TOP + 46
    for rx in (x0 + 10, x1 - 14):
        box(cv, rx, y0 - 1.5, rx + 4, y0, "gray1", 1)
    box(cv, x0 + 1.5, y0 + 2, x1 + 1.5, y1 + 2, "bg00", 4)
    box(cv, x0, y0, x1, y1, "gray0", 4)
    box(cv, x0 + 1, y0 + .5, x1 - 1, y0 + 1, "gray1")
    box(cv, x0 + 2, y0 + 2, x1 - 2, y1 - 2, "cream0", 2)
    yy, xx = np.mgrid[0:H, 0:W]
    inner = P.round_rect(W, H, (x0 + 2) * 2, (y0 + 2) * 2, (x1 - 2) * 2, (y1 - 2) * 2, 2)
    cv.fill(inner & (np.abs(xx + yy - (x1 * 2 + y0 * 2 - 22)) < 2), "cream")
    box(cv, x0 + 5, y0 + 13.5, x1 - 5, y0 + 14, "gray1")
    bx = x1 - 6 - 24 if flip else x0 + 6
    box(cv, bx - 1, y1 - 5, bx + 25, y1 - 4, "gray0")


def board(cv, x0, n, start, face, dark, flip):
    """시안 B2: 한 사람의 실적 보드 62x46. 막대(잔고 1 = 1칸) + 큰 숫자, 위 줄은 이름·변화 글자 자리. flip = 좌우 뒤집기"""
    x1, y0, y1 = x0 + 62, TOP, TOP + 46
    body(cv, x0, flip)
    base, top = y1 - 5, y0 + 17
    bx = x1 - 6 - 24 if flip else x0 + 6
    step = int((base - top) * 2 // start)                                # 칸 높이(도트): 시작 잔고가 많으면 얇아짐
    for i in range(start):
        by = base - (i + 1) * step / 2
        if i < n:
            box(cv, bx, by, bx + 24, by + step / 2 - .5, dark)
            box(cv, bx + .5, by, bx + 23.5, by + step / 2 - 1, face)
        else:
            for k in range(0, 24, 3):
                box(cv, bx + k, by + step / 2 - 1, bx + k + 1.5, by + step / 2 - .5, "gray1")
    digits = str(n)
    w, gap = (26, 0) if len(digits) == 1 else (20, 3)
    total = (w * len(digits) + gap * (len(digits) - 1)) / 2
    cx = x0 + 18 if flip else x1 - 18
    for i, d in enumerate(digits):
        number(cv, int(d), cx - total / 2 + i * (w + gap) / 2, top, w, 46, 5, "bg0", "bg0")


def draft_b2(pal, me=ME, clown=CLOWN, start=START):
    cv = Canvas(pal, W, H)
    board(cv, 64, me, start, "navy2", "navy", False)
    board(cv, 194, clown, start, "red2", "red1", True)
    return cv


def digit(pal, d, color):
    """보드 숫자 한 자리 26x46 도트(획 5)"""
    cv = Canvas(pal, 26, 46)
    for k, mask in seg_masks(26, 46, t=5).items():
        if k in SEGS[d]:
            cv.fill(mask, color)
    return cv.rgba()


def cell(pal, face, dark):
    """막대 칸 48x5 도트. 세로로만 늘어남(위 1줄·아래 2줄은 그대로): 맨 아래 줄 = 틈, 그 위 = 어두운 줄. face 없음 = 점선 자국"""
    cv = Canvas(pal, 48, 5)
    yy, xx = np.mgrid[0:5, 0:48]
    if face is None:
        cv.fill((yy == 3) & (xx % 6 < 3), dark)
    else:
        cv.fill(yy < 4, dark)
        cv.fill((yy < 3) & (xx > 0) & (xx < 47), face)
    return cv.rgba()


def game(pal):
    out = GAME
    files = {}
    for name, x0, flip in (("mine", 64, False), ("clown", 194, True)):
        cv = Canvas(pal, W, H)
        body(cv, x0, flip)
        files[f"wall-board-{name}"] = cv.rgba()[(TOP - 2) * 2:(TOP + 48) * 2, x0 * 2:x0 * 2 + 128]
    for d in "0123456789":
        files[f"wall-digit-{d}"] = digit(pal, d, "bg0")
        files[f"wall-digit-red-{d}"] = digit(pal, d, "red2")
    files["wall-cell-mine"] = cell(pal, "navy2", "navy")
    files["wall-cell-clown"] = cell(pal, "red2", "red1")
    files["wall-cell-off"] = cell(pal, None, "gray1")
    files["wall-cell-hit"] = cell(pal, "red4", "red3")
    files["wall-cell-heal"] = cell(pal, "green2", "green")
    for name, img in files.items():
        write_png(out / f"{name}.png", img)
    return [out / f"{n}.png" for n in files]


# ───────── 163: 전자 화면 (사용자 "어두울 때 안 보일 수 있으니 전자 표시라는 연출") ─────────
# 팔레트의 남색은 어두운 화면에서 불빛으로 안 보여서, 켜진 파랑만 새 2색을 쓴다: 그릴 땐 navy2·cream2로 칠하고 마지막에 바꿈
LED_BLUE, LED_BLUE_LIGHT = (92, 128, 224), (172, 198, 255)


def blue_light(pal, img):
    out = img.copy()
    for name, rgb in (("navy2", LED_BLUE), ("cream2", LED_BLUE_LIGHT)):
        out[(img[..., :3] == np.array(pal[name])).all(-1) & (img[..., 3] > 0), :3] = rgb
    return out


def screen_body(cv, x0, flip, line):
    """전자 화면 몸통: 자리·크기는 화이트보드(body)와 같음. 어두운 유리 + 이름 밑줄 + 전원 불"""
    x1, y0, y1 = x0 + 62, TOP, TOP + 46
    for rx in (x0 + 10, x1 - 14):
        box(cv, rx, y0 - 1.5, rx + 4, y0, "gray0", 1)
    box(cv, x0 + 1.5, y0 + 2, x1 + 1.5, y1 + 2, "bg00", 4)
    box(cv, x0, y0, x1, y1, "gray0", 4)
    box(cv, x0 + 1, y0 + .5, x1 - 1, y0 + 1, "gray1")
    box(cv, x0 + 2, y0 + 2, x1 - 2, y1 - 2, line, 3)
    box(cv, x0 + 2.5, y0 + 2.5, x1 - 2.5, y1 - 2.5, "bg00", 2)
    box(cv, x0 + 5, y0 + 13.5, x1 - 5, y0 + 14, line)
    lx = x0 + 4 if flip else x1 - 5.5
    box(cv, lx, y1 - 1.5, lx + 1.5, y1 - .5, "green2")


def screen_digit(pal, d, face, edge, off):
    """d = "0"~"9", 또는 "off"(172: 획이 모두 꺼진 칸 — 잔고가 한 자리일 때 십의 자리)"""
    lit = SEGS.get(d, "")
    cv = Canvas(pal, 26, 46)
    for k, mask in seg_masks(26, 46, t=5).items():
        if k not in lit:
            cv.fill(mask, off)
    for k, mask in seg_masks(26, 46, t=5).items():
        if k in lit:
            cv.fill(mask, edge)
            cv.fill(mask & ~P.outline_of(~mask, 1), face)
    return cv.rgba()


def screen_cell(pal, face, edge, top=None):
    """막대 칸 48x5(위 1줄·아래 2줄 고정, 가운데만 늘어남). top = 켜진 칸의 밝은 윗줄"""
    cv = Canvas(pal, 48, 5)
    yy = np.mgrid[0:5, 0:48][0]
    cv.fill(yy < 4, face)
    cv.fill(yy == 3, edge)
    if top:
        cv.fill(yy == 0, top)
    return cv.rgba()


def screen(pal):
    files = {}
    for name, x0, flip, line in (("mine", 64, False, "navy"), ("clown", 194, True, "red0")):
        cv = Canvas(pal, W, H)
        screen_body(cv, x0, flip, line)
        files[f"wall-board-{name}"] = cv.rgba()[(TOP - 2) * 2:(TOP + 48) * 2, x0 * 2:x0 * 2 + 128]
    for d in [*"0123456789", "off"]:
        files[f"wall-digit-{d}"] = blue_light(pal, screen_digit(pal, d, "cream2", "navy2", "bg0"))
        files[f"wall-digit-red-{d}"] = screen_digit(pal, d, "red4", "red3", "bg0")
    files["wall-cell-mine"] = blue_light(pal, screen_cell(pal, "navy2", "navy", "cream2"))
    files["wall-cell-clown"] = screen_cell(pal, "red3", "red1", "red4")
    files["wall-cell-off"] = screen_cell(pal, "bg0", "navy0")
    files["wall-cell-off-clown"] = screen_cell(pal, "bg0", "bg1")
    files["wall-cell-hit"] = screen_cell(pal, "cream2", "red4")
    files["wall-cell-heal"] = screen_cell(pal, "green2", "green", "cream2")
    for name, img in files.items():
        write_png(GAME / f"{name}.png", img)
    exact = [n for n in files if n != "wall-cell-mine" and not (n.startswith("wall-digit-") and "red" not in n)]
    return [GAME / f"{n}.png" for n in exact]


if __name__ == "__main__":
    if sys.argv[1:] == ["screen"]:
        pal = load_pal()
        sys.exit(0 if check32(screen(pal), pal) else 1)
    if sys.argv[1:] == ["game"]:
        pal = load_pal()
        sys.exit(0 if check32(game(pal), pal) else 1)
    if sys.argv[1:] != ["draft"]:
        print(__doc__)
        sys.exit(1)
    pal = load_pal()
    OUT.mkdir(parents=True, exist_ok=True)
    files = []
    for name, fn in (("A", draft_a), ("B", draft_b), ("C", draft_c),
                     ("B2", draft_b2), ("B3", lambda p: draft_b2(p, 10, 8, 10))):
        write_png(OUT / f"wall-{name}.png", fn(pal).rgba())
        files.append(OUT / f"wall-{name}.png")
    sys.exit(0 if check32(files, pal) else 1)

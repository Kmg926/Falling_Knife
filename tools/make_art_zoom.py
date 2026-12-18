"""Falling Knife 확대 모니터 그림 (AI 작성, stock-screen Ticket 155).

사용법 (C:\\AT_Project\\Falling_Knife 에서):
    python tools/make_art_zoom.py draft   # 테이블 모니터와 같은 CRT 틀 + 화면 안 시안 A·B·C + 버튼·아이콘·큰 캔들
    python tools/make_art_zoom.py game    # 고른 시안 C(버튼 그림 없음): 틀·조준 틀·큰 캔들 3장·버튼 3장 → game/

- 640 격자(지금 좌표 x2), 32색, 무작위 없음. 출력: .scratch/art/drafts/hd/zoom/
- 틀은 make_art_device.crt(테이블 모니터)와 같은 부품·색·빛 방향을 가까이서 본 크기로 다시 그림(확대 복사 아님 → 도트 크기 같음).
"""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import make_art_phone as P  # noqa: E402
from make_art import write_png  # noqa: E402
from make_art_device import seg, sparse  # noqa: E402
from make_art_hd import Canvas, check32, load_pal  # noqa: E402
from make_art_monitor import CANDLE_COLORS, QUESTION  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / ".scratch" / "art" / "drafts" / "hd" / "zoom"

# 지금 좌표(320x180, y 아래로)
LEFT, TOP, RIGHT, BEZEL_B, BOTTOM = 30, 16, 290, 166, 172
SCR = (42, 27, 278, 152)               # 화면 236x125 = 테이블 모니터 화면(94x50)과 같은 비율
TICKER, BASE = 44, 76                  # 종목 줄 구분선, 기준선(캔들 한가운데)
CHART_B = 107                          # 차트 칸 아래 끝


def X(x):
    return int((x - LEFT) * 2)


def Y(y):
    return int((y - TOP) * 2)


def inside(mask, t):
    """mask 안쪽 가장자리 t도트. 그림 끝에 닿은 변도 가장자리로 침(바깥에 빈 칸을 둘러 계산)."""
    big = np.pad(mask, t)
    return (P.outline_of(~big, t) & big)[t:-t, t:-t]


def frame(pal):
    """테이블 모니터와 같은 베이지 CRT: 둥근 앞판, 화면 둘레 홈, 유리 반사, 통풍구, 버튼 4개, 초록 불, 받침."""
    W, H = X(RIGHT), Y(BOTTOM)
    cv = Canvas(pal, W, H)
    yy, xx = np.mgrid[0:H, 0:W]

    def R(x0, y0, x1, y1, r=0):
        return P.round_rect(W, H, X(x0), Y(y0), X(x1), Y(y1), r)
    body, light, dark, deep = "gray1", "cream0", "gray0", "bg00"
    stand = R(104, BEZEL_B - 2, 216, BOTTOM, 5)
    cv.fill(stand, dark)
    cv.fill(stand & (yy < Y(BEZEL_B + 2)), deep)
    cv.fill(stand & (yy >= H - 3), "bg00")
    bez = R(LEFT, TOP, RIGHT, BEZEL_B, 14)
    cv.fill(bez, body)
    sparse(cv, bez, dark, np.clip((yy / H) * 0.5 + (xx / W) * 0.25 - 0.25, 0, 0.5))
    rim = inside(bez, 3)
    low = (xx / W + yy / Y(BEZEL_B)) > 1.0                            # 왼쪽 위 = 빛, 오른쪽 아래 = 그늘
    cv.fill(rim & ~low, light)
    cv.fill(rim & low, dark)
    # 화면 둘레 홈
    well = R(SCR[0] - 4, SCR[1] - 4, SCR[2] + 4, SCR[3] + 4, 11)
    cv.fill(well, dark)
    ring = P.outline_of(well, 2)
    cv.fill(ring & ((yy > Y(SCR[3])) | (xx > X(SCR[2]))), light)
    cv.fill(ring & (yy < Y(SCR[1])) & (xx < X(SCR[2])), deep)
    sparse(cv, well & (yy < Y(SCR[1])), deep, 0.5)
    cv.fill(R(SCR[0] - 2, SCR[1] - 2, SCR[2] + 2, SCR[3] + 2, 9), "bg00")
    # 화면: 바탕 + 주사선 + 둥근 모서리
    scr = R(SCR[0], SCR[1], SCR[2], SCR[3], 10)
    cv.fill(scr, "bg0")
    cv.fill(scr & (yy % 2 == 1), "bg00")
    d = (xx - X(SCR[0])) + (yy - Y(SCR[1]))
    for a, w in ((34, 6), (48, 2), (372, 4)):                       # 유리 사선 반사
        cv.fill(scr & (d >= a) & (d < a + w) & (yy < Y(96)) & ((xx + yy) % 2 == 0), "navy0")
    # 앞판 아래: 통풍구, 버튼 4개, 전원 불
    by = Y(SCR[3] + 6)
    for i in range(8):
        cv.fill((slice(by, by + 8), slice(X(46) + i * 9, X(46) + i * 9 + 5)), deep)
        cv.fill((slice(by + 8, by + 9), slice(X(46) + i * 9, X(46) + i * 9 + 5)), light)
    for i in range(4):
        bx = X(206) + i * 20
        cv.fill((slice(by, by + 8), slice(bx, bx + 15)), dark)
        cv.fill((slice(by, by + 2), slice(bx, bx + 15)), light)
        cv.fill((slice(by + 8, by + 9), slice(bx, bx + 15)), deep)
    lx = X(270)
    cv.fill((slice(by, by + 8), slice(lx, lx + 8)), "bg00")
    cv.fill((slice(by + 2, by + 6), slice(lx + 2, lx + 6)), "green2")
    # 긁힘·때
    bez_only = bez & ~well & ~rim
    for p0, p1 in (((14, 26), (34, 14)), ((20, 30), (30, 24)), ((W - 40, H - 30), (W - 18, H - 42)), ((W - 12, 60), (W - 9, 84))):
        seg(cv, p0, p1, dark, bez_only)
    return cv


def grid(cv, x0=46, x1=274):
    """종목 줄 구분선, 옅은 격자, 금색 기준선, 오른쪽 가격 눈금."""
    ty = Y(TICKER)
    cv.fill((slice(ty, ty + 1), slice(X(SCR[0]) + 6, X(SCR[2]) - 6)), "navy")
    for gx in range(X(x0) + 12, X(x1), 28):
        for y in range(Y(TICKER) + 5, Y(CHART_B), 4):
            cv.fill((y, gx), "navy0")
    for gy in range(Y(BASE) - 48, Y(CHART_B), 16):
        for x in range(X(x0), X(x1), 4):
            cv.fill((gy, x), "navy0")
    for x in range(X(x0), X(x1), 3):
        cv.fill((slice(Y(BASE), Y(BASE) + 1), slice(x, x + 2)), "gold0")


def price_line(cv, x0, x1, end, col="navy2", shade="navy0"):
    """꾸밈 시세 선(덱과 무관): 사인 + 규칙적인 잔 흔들림, 오른쪽 끝이 기준선에 닿음."""
    prev = None
    for x in range(X(x0), X(x1)):
        t = x / 23.0
        fade = min(1.0, (X(x1) - x) / 50.0) if end else 1.0
        v = (np.sin(t) * 13 + np.sin(t * 2.7 + 1) * 6 + ((x * 7919) % 7 - 3)) * fade
        y = int(round(Y(BASE) - v))
        lo, hi = (y, y) if prev is None else (min(prev, y), max(prev, y))
        for yy in range(hi + 3, Y(CHART_B) - 2, 4):
            if (x + yy // 4) % 4 == 0:
                cv.fill((yy, x), shade)
        cv.fill((slice(lo, hi + 2), x), col)
        prev = y


def big_candle(pal, kind):
    """큰 "다음" 캔들 32x72: unknown(회색 + ?) / up / down(비쳐 보임). candle-*-와 같은 모양을 2배 자리에 새로 그림."""
    w, h = 32, 72
    cv = Canvas(pal, w, h)
    yy, xx = np.mgrid[0:h, 0:w]
    line = "gray1" if kind == "unknown" else CANDLE_COLORS[kind]["light"] if "light" in CANDLE_COLORS[kind] else {"up": "green2", "down": "red3"}[kind]
    cv.fill((slice(0, 12), slice(14, 18)), line)
    cv.fill((slice(h - 8, h), slice(14, 18)), line)
    cv.fill((slice(12, h - 8), slice(0, w)), line)
    inner = (yy >= 15) & (yy < h - 11) & (xx >= 3) & (xx < w - 3)
    cv.fill(inner, "bg00")
    if kind == "unknown":
        for r, row in enumerate(QUESTION):
            for c, v in enumerate(row):
                if v == "1":
                    cv.fill((slice(24 + r * 4, 28 + r * 4), slice(8 + c * 4, 12 + c * 4)), "gold2")
    else:
        cv.fill(inner & ((yy // 2 + xx // 2) % 2 == 0), CANDLE_COLORS[kind]["body"])
    return cv


def old_candle(cv, cx, kind):
    """"직전" 캔들(어둡게) 16x36."""
    body, lite = ("green0", "green") if kind == "up" else ("red0", "red1")
    x, y = X(cx) - 8, Y(BASE) - 18
    cv.fill((slice(y, y + 36), slice(x + 7, x + 9)), "gray0")
    cv.fill((slice(y + 6, y + 32), slice(x, x + 16)), body)
    cv.fill((slice(y + 6, y + 32), slice(x + 1, x + 4)), lite)


def paste(cv, src, x, y):
    cv.idx[y:y + src.h, x:x + src.w][src.mask] = src.idx[src.mask]
    cv.mask[y:y + src.h, x:x + src.w] |= src.mask


def reticle(cv, cx, col="gold1"):
    """다음 캔들 둘레 조준 모서리 4개."""
    x0, x1, y0, y1 = X(cx) - 26, X(cx) + 26, Y(BASE) - 44, Y(BASE) + 44
    cv.fill((slice(y0, y1), slice(x0, x1)), "bg00")
    for sx, dx in ((x0, 1), (x1 - 1, -1)):
        for sy, dy in ((y0, 1), (y1 - 1, -1)):
            for k in range(10):
                for t in range(2):
                    cv.fill((sy + dy * t, sx + dx * k), col)
                    cv.fill((sy + dy * k, sx + dx * t), col)


def person(pal, who, s):
    """사람 표시(설계 16x16칸, 한 칸 = s도트). me = 머리·어깨, clown = 중절모·빨간 머리·코."""
    art = {"me": ["................", ".....cccccc.....", "....cccccccc....", "....cccccccc....", "....cccccccc....", "....cccccccc....",
                  ".....cccccc.....", "......cccc......", "......gggg......", "...cccccccccc...", "..cccccccccccc..", ".cccccccccccccc.",
                  ".cccccccccccccc.", ".cccccccccccccc.", ".cccccccccccccc.", "................"],
           "clown": [".....wwwwww.....", "....wwwwwwww....", "....RRRRRRRR....", "..wwwwwwwwwwww..", ".rr.cccccccc.rr.", "rrrrcnccccncrrrr",
                     "rrrrcbbccbbcrrrr", ".rr.cnccccnc.rr.", "....cccRRccc....", "....cccRRccc....", "....cccccccc....", ".....cRRRRc.....",
                     ".....RccccR.....", "......cccc......", "................", "................"]}[who]
    col = {"c": "cream", "g": "gray1", "w": "wood3", "R": "red3", "r": "red2", "n": "navy", "b": "bg00"}
    cv = Canvas(pal, 16 * s, 16 * s)
    for y, row in enumerate(art):
        for x, v in enumerate(row):
            if v != ".":
                cv.fill((slice(y * s, y * s + s), slice(x * s, x * s + s)), col[v])
    return cv


def button(pal, kind, who):
    """매수·매도 버튼 106x34(지금 좌표): 화면 속 버튼. who = 왼쪽 그림(나 / 광대), None = 그림 없음(사용자 선택)."""
    w, h = 212, 68
    cv = Canvas(pal, w, h)
    yy, xx = np.mgrid[0:h, 0:w]
    shape = P.round_rect(w, h, 0, 0, w, h, 5)
    line, fill, lite = {"normal": ("navy", "bg0", "navy2"), "selected": ("gold1", "wood", "gold2"), "disabled": ("gray0", "bg0", "gray0")}[kind]
    cv.fill(shape, line)
    cv.fill(inside(shape, 1) & (yy < 6), lite)
    t = 4 if kind == "selected" else 2
    inner = P.round_rect(w, h, t, t, w - t, h - t, 3)
    cv.fill(inner, fill)
    cv.fill(inner & (yy % 2 == 1), "wood0" if kind == "selected" else "bg00")
    if who:
        cv.fill((slice(8, h - 8), slice(58, 59)), line)
        paste(cv, person(pal, who, 3), 8, 10)
    if kind == "disabled":
        cv.fill(inner & ((xx + yy) % 2 == 0), "bg00")
    return cv


def arrow(cv, x0, x1, col):
    """가로 점선 화살표 x0 → x1(지금 좌표), 기준선 높이."""
    a, b, y = X(x0), X(x1), Y(BASE)
    s = 1 if b > a else -1
    cv.fill((slice(y - 6, y + 8), slice(min(a, b) - 2, max(a, b) + 2)), "bg00")
    for x in range(a, b - s * 10, s * 8):
        for k in range(5):
            cv.fill((slice(y - 1, y + 2), x + s * k), col)
    for k in range(9):
        cv.fill((slice(y - k, y + k + 1), b - s * k), col)


def fork(cv, cx):
    """다음 캔들에서 위(상승)·아래(하락)로 갈라지는 길."""
    x0, x1, x2 = X(cx) + 28, X(cx + 25), X(cx + 31)
    cv.fill((slice(Y(BASE) - 1, Y(BASE) + 2), slice(x0, X(274))), "bg00")
    for col, s in (("green2", -1), ("red3", 1)):
        dy = 28
        for x in range(x0, x1):
            y = Y(BASE) + s * int(round((x - x0) / (x1 - x0) * dy))
            cv.fill((slice(y - 1, y + 2), x), col)
        cv.fill((slice(Y(BASE) + s * dy - 1, Y(BASE) + s * dy + 2), slice(x1, x2)), col)


def screen(pal, kind):
    cv = frame(pal)
    grid(cv)
    if kind == "A":        # 갈림길
        price_line(cv, 46, 72, False)
        old_candle(cv, 82, "up")
        reticle(cv, 124)
        paste(cv, big_candle(pal, "unknown"), X(124) - 16, Y(BASE) - 36)
        fork(cv, 124)
    elif kind == "B":      # 누가 받나
        reticle(cv, 160)
        paste(cv, big_candle(pal, "unknown"), X(160) - 16, Y(BASE) - 36)
        arrow(cv, 142, 106, "gold2")
        arrow(cv, 178, 214, "navy")
        for who, cx in (("me", 84), ("clown", 236)):
            p = person(pal, who, 4)
            paste(cv, p, X(cx) - 32, Y(BASE) - 34)
    else:                  # 테이블 모니터 그대로 크게 + 흐르는 시세 선
        price_line(cv, 46, 274, False)
        cv.fill((slice(Y(BASE) - 24, Y(BASE) + 24), slice(X(108) - 14, X(108) + 14)), "bg00")
        old_candle(cv, 108, "up")
        reticle(cv, 160)
        paste(cv, big_candle(pal, "unknown"), X(160) - 16, Y(BASE) - 36)
    return cv


def make_draft(pal):
    OUT.mkdir(parents=True, exist_ok=True)
    parts = {f"panel-{k}": screen(pal, k) for k in "ABC"}
    for kind in ("normal", "selected", "disabled"):
        for who in ("me", "clown"):
            parts[f"button-{who}-{kind}"] = button(pal, kind, who)
    files = []
    for name, cv in parts.items():
        write_png(OUT / f"{name}.png", cv.rgba())
        files.append(OUT / f"{name}.png")
    print("팔레트 검사 (32색):")
    return check32(files, pal)


def slot(pal):
    """가운데 "다음" 칸 26x44(지금 좌표): 검은 바탕(뒤의 시세 선을 가림) + 조준 모서리."""
    big = Canvas(pal, X(RIGHT), Y(BOTTOM))
    reticle(big, 160)
    x0, y0 = X(160) - 26, Y(BASE) - 44
    cv = Canvas(pal, 52, 88)
    cv.idx[:], cv.mask[:] = big.idx[y0:y0 + 88, x0:x0 + 52], big.mask[y0:y0 + 88, x0:x0 + 52]
    return cv


def make_game(pal):
    dst = OUT / "game"
    dst.mkdir(parents=True, exist_ok=True)
    panel = frame(pal)
    grid(panel)
    parts = {"zoom-panel": panel, "zoom-slot": slot(pal)}
    parts.update({f"zoom-next-{k}": big_candle(pal, k) for k in ("unknown", "up", "down")})
    parts.update({f"button-{k}": button(pal, k, None) for k in ("normal", "selected", "disabled")})
    files = []
    for name, cv in parts.items():
        write_png(dst / f"{name}.png", cv.rgba())
        files.append(dst / f"{name}.png")
    print("팔레트 검사 (32색):")
    return check32(files, pal)


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else ""
    if cmd == "draft":
        sys.exit(0 if make_draft(load_pal()) else 1)
    if cmd == "game":
        sys.exit(0 if make_game(load_pal()) else 1)
    print(__doc__)

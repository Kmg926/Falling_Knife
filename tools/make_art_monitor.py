"""Falling Knife 주식 모니터·모니터용 큰 캔들 (AI 작성, stock-screen Ticket 40).

사용법 (C:\\AT_Project\\Falling_Knife 에서):
    python tools/make_art_monitor.py draft   # 시안 A(100x62, 캔들 18)·B(100x54, 캔들 14) 그림 + 팔레트 검사
    python tools/make_art_monitor.py game    # 사용자가 고른 A를 게임 파일 이름(terminal·candle-up-big·candle-down-big)으로
    python tools/make_art_monitor.py flash   # Ticket 47: 굳는 순간 캔들 테두리(위·아래 기준점 2장)·기준선 번쩍임
    python tools/make_art_monitor.py empty   # Ticket 153: 공개 중 깜빡이는 빈 캔들(초록·빨강)
    python tools/make_art_monitor.py slot    # Ticket 154: "다음" 창 없는 모니터, 모르는·비쳐 보이는 캔들, 버림 X, 넓은 기준선
    python tools/make_art_monitor.py stand   # Ticket 160: 목과 받침이 보이는 모니터(216x140)와 선택 테두리 → game160/
    python tools/make_art_monitor.py base    # Ticket 166: 테이블 위에 놓인 받침(내 모니터·광대 모니터) → game166/

- 640 격자(지금 좌표 x2), 팔레트 32색. 무작위 없음. 출력: .scratch/art/drafts/hd/monitor/
- 모니터 그림 = 테두리 + 화면(주사선·가장자리 어둡게) + 위 줄 구분선 + 차트 칸(옅은 격자·가격 눈금·가운데 기준선 점선)
  + 오른쪽 "다음" 창 틀. 글자(`GE코인`·`남은 n`·`?`)와 캔들은 그림에 넣지 않는다(Canvas 글자·SpriteRenderer).
- 큰 캔들: 상승은 기준점이 아래(위로 자람), 하락은 기준점이 위(아래로 자람) → Unity에서 기준점만 다르게 가져온다.
"""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_art import write_png  # noqa: E402
from make_art_hd import Canvas, check32, load_pal  # noqa: E402
from make_art_hd_items import CANDLE_COLORS  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / ".scratch" / "art" / "drafts" / "hd" / "monitor"

# 시안 규격(지금 좌표). 그림 왼쪽 위 = (112, top). 모든 값은 지금 좌표, 그릴 때 x2.
VARIANTS = {
    "a": dict(top=78, height=62, bezel_bottom=134, screen=(115, 81, 209, 131), ticker_line=93, baseline=112, candle=18,
              next_box=(190, 101, 204, 125)),
    "b": dict(top=86, height=54, bezel_bottom=134, screen=(115, 89, 209, 131), ticker_line=101, baseline=116, candle=14,
              next_box=(190, 104, 204, 128)),
}
LEFT, WIDTH = 112, 100


def monitor(pal, v):
    w, h = WIDTH * 2, v["height"] * 2
    cv = Canvas(pal, w, h)

    def r(x0, y0, x1, y1):                                     # 지금 좌표 사각형 → 그림 안 640 격자 slice
        return (slice((y0 - v["top"]) * 2, (y1 - v["top"]) * 2), slice((x0 - LEFT) * 2, (x1 - LEFT) * 2))

    bb = v["bezel_bottom"]
    # 받침대: 목 + 바닥(테이블 위 그림자 한 줄)
    cv.fill(r(152, bb, 172, bb + 3), "navy0")
    cv.fill(r(152, bb, 154, bb + 3), "navy")
    cv.fill(r(138, bb + 3, 186, v["top"] + v["height"]), "navy")
    cv.fill((slice(h - 2, h), r(138, 0, 186, 1)[1]), "bg00")
    cv.fill((slice((bb + 3 - v["top"]) * 2, (bb + 3 - v["top"]) * 2 + 1), r(138, 0, 186, 1)[1]), "navy2")
    # 테두리(베젤): 남색 판, 위·왼쪽 빛, 아래·오른쪽 그늘, 오른쪽 아래 전원 불빛
    cv.fill(r(LEFT, v["top"], LEFT + WIDTH, bb), "navy")
    cv.fill((slice(0, 1), slice(0, w)), "navy2")
    cv.fill((slice(0, (bb - v["top"]) * 2), slice(0, 1)), "navy2")
    cv.fill((slice((bb - v["top"]) * 2 - 2, (bb - v["top"]) * 2), slice(0, w)), "navy0")
    cv.fill((slice(0, (bb - v["top"]) * 2), slice(w - 2, w)), "navy0")
    ly, lx = (bb - v["top"]) * 2 - 4, w - 10
    cv.fill((slice(ly, ly + 2), slice(lx, lx + 2)), "green2")
    # 화면: 어두운 바탕 + 주사선(새 도트 한 줄 걸러 더 어둡게) + 가장자리 어둡게
    sx0, sy0, sx1, sy1 = v["screen"]
    scr = r(sx0, sy0, sx1, sy1)
    cv.fill(scr, "bg0")
    ys = np.arange(scr[0].start, scr[0].stop)
    for y in ys[1::2]:
        cv.fill((slice(y, y + 1), scr[1]), "bg00")
    cv.fill((slice(scr[0].start, scr[0].start + 2), scr[1]), "bg00")
    cv.fill((slice(scr[0].stop - 2, scr[0].stop), scr[1]), "bg00")
    cv.fill((scr[0], slice(scr[1].start, scr[1].start + 2)), "bg00")
    cv.fill((scr[0], slice(scr[1].stop - 2, scr[1].stop)), "bg00")
    # 위 줄(종목 줄) 구분선
    ty = (v["ticker_line"] - v["top"]) * 2
    cv.fill((slice(ty, ty + 1), slice(scr[1].start + 2, scr[1].stop - 2)), "navy0")
    # 차트 칸: 옅은 격자(점선), 오른쪽 가격 눈금, 가운데 기준선(금색 점선)
    cx0, cx1 = scr[1].start + 4, (v["next_box"][0] - LEFT) * 2 - 4
    cy0, cy1 = ty + 3, scr[0].stop - 3
    for gx in range(cx0 + 10, cx1, 24):
        for y in range(cy0, cy1, 4):
            cv.fill((y, gx), "navy0")
    for gy in range(cy0 + 6, cy1, 12):
        for x in range(cx0, cx1, 4):
            cv.fill((gy, x), "navy0")
    by = (v["baseline"] - v["top"]) * 2
    for x in range(cx0, cx1, 3):
        cv.fill((slice(by, by + 1), slice(x, x + 2)), "gold0")
    for gy in range(cy0, cy1, 6):                               # 가격 눈금(차트 칸 오른쪽 끝)
        cv.fill((slice(gy, gy + 1), slice(cx1 - 4, cx1)), "gray0")
    cv.fill((slice(by, by + 1), slice(cx1 - 6, cx1)), "gold1")
    # "다음" 창: 남색 틀(안은 화면 그대로) — 안에 작은 캔들 또는 `?`(글자)
    nx0, ny0, nx1, ny1 = v["next_box"]
    nb = r(nx0, ny0, nx1, ny1)
    cv.fill((slice(nb[0].start, nb[0].start + 2), nb[1]), "navy")
    cv.fill((slice(nb[0].stop - 2, nb[0].stop), nb[1]), "navy")
    cv.fill((nb[0], slice(nb[1].start, nb[1].start + 2)), "navy")
    cv.fill((nb[0], slice(nb[1].stop - 2, nb[1].stop)), "navy")
    cv.fill((slice(nb[0].start, nb[0].start + 1), nb[1]), "navy2")
    return cv


def big_candle(pal, kind, length):
    """모니터 큰 캔들: 폭 8(새 16), 길이 length(새 2배). 위 심지 3 + 몸통 + 아래 심지 2(지금 좌표)."""
    w, h = 16, length * 2
    cv = Canvas(pal, w, h)
    c = CANDLE_COLORS[kind]
    top_wick, bot_wick = 6, 4
    cv.fill((slice(0, top_wick), slice(7, 9)), "gray1")
    cv.fill((slice(0, 1), slice(7, 9)), "cream0")
    cv.fill((slice(h - bot_wick, h), slice(7, 9)), "gray1")
    cv.fill((slice(top_wick, h - bot_wick), slice(0, w)), c["edge"])
    cv.fill((slice(top_wick + 1, h - bot_wick - 1), slice(1, w - 1)), c["body"])
    cv.fill((slice(top_wick + 1, h - bot_wick - 1), slice(3, 5)), c["light"])
    cv.fill((slice(top_wick + 1, top_wick + 2), slice(1, w - 1)), c["light"])
    cv.fill((slice(top_wick + 1, h - bot_wick - 1), slice(w - 4, w - 1)), c["shade"])
    cv.fill((slice(h - bot_wick - 2, h - bot_wick - 1), slice(1, w - 1)), c["shade"])
    cv.fill((slice(top_wick + 2, top_wick + 5), slice(5, 6)), "cream2" if kind == "up" else "red4")
    return cv


def make_draft(pal):
    OUT.mkdir(parents=True, exist_ok=True)
    files = []
    for key, v in VARIANTS.items():
        for name, cv in ((f"monitor-{key}", monitor(pal, v)),
                         (f"candle-up-big-{key}", big_candle(pal, "up", v["candle"])),
                         (f"candle-down-big-{key}", big_candle(pal, "down", v["candle"]))):
            p = OUT / f"{name}.png"
            write_png(p, cv.rgba())
            files.append(p)
    print("팔레트 검사 (32색):")
    return check32(files, pal)


def make_game(pal):
    """사용자가 고른 시안 A를 게임 파일 이름으로(art-hd처럼 단말기 그림 `terminal.png`에 덮어써 연결 유지)."""
    v = VARIANTS["a"]
    dst = OUT / "game"
    dst.mkdir(parents=True, exist_ok=True)
    files = []
    for name, cv in (("terminal", monitor(pal, v)),
                     ("candle-up-big", big_candle(pal, "up", v["candle"])),
                     ("candle-down-big", big_candle(pal, "down", v["candle"]))):
        p = dst / f"{name}.png"
        write_png(p, cv.rgba())
        files.append(p)
    print("팔레트 검사 (32색):")
    return check32(files, pal)


# ---------- stock-screen 47: 굳는 순간 번쩍임 ----------
def candle_flash(pal, length):
    """큰 캔들(8 x length)과 같은 모양의 **테두리만** cream2 — 굳는 순간 캔들 위에 0.1초."""
    from make_art_hd import edge
    base = big_candle(pal, "up", length)
    m = base.mask
    ring = edge(m, -1, 0) | edge(m, 1, 0) | edge(m, 0, -1) | edge(m, 0, 1)
    cv = Canvas(pal, base.w, base.h)
    cv.fill(ring, "cream2")
    return cv


def baseline_flash(pal):
    """모니터 차트 칸 기준선(지금 좌표 x 117~188, 새 도트 142 x 2)을 잠깐 덮는 밝은 줄 gold2."""
    cv = Canvas(pal, 142, 2)
    cv.fill((slice(0, 2), slice(0, 142)), "gold2")
    return cv


def make_flash(pal):
    dst = OUT / "game47"
    dst.mkdir(parents=True, exist_ok=True)
    v = VARIANTS["a"]
    files = []
    for name, cv in (("candle-flash-up", candle_flash(pal, v["candle"])), ("candle-flash-down", candle_flash(pal, v["candle"])),
                     ("baseline-flash", baseline_flash(pal))):
        p = dst / f"{name}.png"
        write_png(p, cv.rgba())
        files.append(p)
    print("팔레트 검사 (32색):")
    return check32(files, pal)


# ---------- stock-screen 153: 빈 캔들 ----------
def empty_candle(pal, kind, length):
    """큰 캔들과 같은 크기·모양인데 속이 빈 것: 심지와 2도트 테두리만 색, 안은 어두운 bg00."""
    w, h = 16, length * 2
    cv = Canvas(pal, w, h)
    c = CANDLE_COLORS[kind]
    top_wick, bot_wick = 6, 4
    cv.fill((slice(0, top_wick), slice(7, 9)), c["light"])
    cv.fill((slice(h - bot_wick, h), slice(7, 9)), c["light"])
    cv.fill((slice(top_wick, h - bot_wick), slice(0, w)), c["light"])
    cv.fill((slice(top_wick + 2, h - bot_wick - 2), slice(2, w - 2)), "bg00")
    return cv


def make_empty(pal):
    dst = OUT / "game153"
    dst.mkdir(parents=True, exist_ok=True)
    files = []
    for kind in ("up", "down"):
        p = dst / f"candle-empty-{kind}.png"
        write_png(p, empty_candle(pal, kind, VARIANTS["a"]["candle"]).rgba())
        files.append(p)
    print("팔레트 검사 (32색):")
    return check32(files, pal)


# ---------- stock-screen 154: 가운데 "다음" 칸 ----------
QUESTION = ["0110", "1001", "0001", "0010", "0100", "0000", "0100"]


def unknown_candle(pal, length):
    """모르는 다음 캔들: 회색 빈 캔들 + 금색 ?(4x7 글자를 2배)."""
    w, h = 16, length * 2
    cv = Canvas(pal, w, h)
    cv.fill((slice(0, 6), slice(7, 9)), "gray1")
    cv.fill((slice(h - 4, h), slice(7, 9)), "gray1")
    cv.fill((slice(6, h - 4), slice(0, w)), "gray1")
    cv.fill((slice(8, h - 6), slice(2, w - 2)), "bg00")
    for y, row in enumerate(QUESTION):
        for x, v in enumerate(row):
            if v == "1":
                cv.fill((slice(12 + y * 2, 14 + y * 2), slice(4 + x * 2, 6 + x * 2)), "gold2")
    return cv


def known_candle(pal, kind, length):
    """차트 분석으로 비쳐 보이는 다음 캔들: 색 테두리 + 속은 2도트 바둑판(꽉 찬 캔들 = 이미 나온 것과 구분)."""
    cv = empty_candle(pal, kind, length)
    h, w = length * 2, 16
    yy, xx = np.mgrid[0:h, 0:w]
    inner = (yy >= 8) & (yy < h - 6) & (xx >= 2) & (xx < w - 2)
    cv.fill(inner & ((yy // 2 + xx // 2) % 2 == 0), CANDLE_COLORS[kind]["body"])
    return cv


def discard_x(pal):
    """찌라시로 버린 캔들 위에 찍히는 X(24x24): cream2 획 + bg00 테두리."""
    n = 24
    yy, xx = np.mgrid[0:n, 0:n]
    d = np.minimum(np.abs(xx - yy), np.abs(xx + yy - (n - 1)))
    cv = Canvas(pal, n, n)
    cv.fill(d <= 3, "bg00")
    cv.fill((d <= 1) & (yy >= 2) & (yy < n - 2), "cream2")
    return cv


def make_slot(pal):
    from make_art_device import crt
    dst = OUT / "game154"
    dst.mkdir(parents=True, exist_ok=True)
    n = VARIANTS["a"]["candle"]
    base = Canvas(pal, 176, 2)
    base.fill((slice(0, 2), slice(0, 176)), "gold2")
    files = []
    for name, cv in (("terminal", crt(pal, "A", next_box=False)), ("baseline-flash", base), ("candle-unknown", unknown_candle(pal, n)),
                     ("candle-known-up", known_candle(pal, "up", n)), ("candle-known-down", known_candle(pal, "down", n)),
                     ("candle-discard", discard_x(pal))):
        p = dst / f"{name}.png"
        write_png(p, cv.rgba())
        files.append(p)
    print("팔레트 검사 (32색):")
    return check32(files, pal)


def make_stand(pal):
    """160(사용자 "받침과 목이 안 보여서 태블릿 같아"): 앞판은 154 그대로, 낮은 받침 대신 목 + 테이블에 놓인 받침판.
    그림 216x140 = 화면 y 110~180. 선택 테두리도 낮아진 앞판에 맞춤. 뒤에서 앞 순서: 그림자 → 받침판 윗면 → 앞면 → 목 → 앞판."""
    import make_art_device as D
    from make_art_hd import BAYER4, polygon
    # 앞판 위쪽을 6칸 낮춤(제목과 캔들 사이 빈 곳만 줄임) → 뒤의 광대 모니터 받침도 보임
    cut = 6
    D.M_TOP += cut
    D.SCR = (D.SCR[0], D.SCR[1] + cut, D.SCR[2], D.SCR[3])
    D.TICKER += cut
    src = D.crt(pal, "A", next_box=False)
    outline = D.crt_outline(pal)
    bh = (D.M_BEZEL_B - D.M_TOP) * 2                                     # 앞판 높이(도트)
    w, h = src.w, 152 - cut * 2
    cv = Canvas(pal, w, h)
    yy, xx = np.mgrid[0:h, 0:w]
    cx = w // 2

    def trap(y0, half0, y1, half1):
        return polygon([(cx - half0, y0), (cx + half0, y0), (cx + half1, y1), (cx - half1, y1)], w, h)

    def sparse(region, name, level):
        cv.fill(region & (level > BAYER4[yy % 4, xx % 4]), name)

    sparse(trap(bh + 6, 54, h, 66), "bg00", 0.6)                         # 테이블 그림자
    top = trap(bh + 5, 42, bh + 16, 54)                                  # 받침판 윗면(멀수록 좁음)
    cv.fill(top, "gray1")
    sparse(top, "gray0", np.clip((bh + 14 - yy) / 12, 0, 0.9))           # 모니터 그늘: 뒤쪽이 어두움
    cv.fill(top & (yy == bh + 15), "cream0")                             # 앞 모서리 빛
    front = (yy >= bh + 16) & (yy < bh + 21) & (np.abs(xx - cx + .5) < 54)
    cv.fill(front, "gray0")
    cv.fill(front & (yy == bh + 20), "bg00")
    neck = (yy >= bh - 4) & (yy < bh + 11) & (np.abs(xx - cx + .5) < 17)
    cv.fill(neck, "gray1")
    cv.fill(neck & (xx < cx - 14), "cream0")
    cv.fill(neck & (xx >= cx + 10), "gray0")
    sparse(neck, "bg00", np.clip((bh + 6 - yy) / 8, 0, 0.8))             # 앞판 바로 아래 그늘
    cv.fill((yy == bh + 11) & (np.abs(xx - cx + .5) < 19), "bg00")       # 목이 받침판에 꽂힌 자리
    bez = np.zeros((h, w), bool)
    bez[:bh] = src.mask[:bh] & D.P.round_rect(w, src.h, 0, 0, w, bh, 6)[:bh]
    idx = np.zeros((h, w), np.int32)
    idx[:bh] = src.idx[:bh]
    cv.idx[bez] = idx[bez]
    cv.mask |= bez
    dst = OUT / "game160"
    dst.mkdir(parents=True, exist_ok=True)
    write_png(dst / "terminal.png", cv.rgba())
    write_png(dst / "monitor-outline.png", outline.rgba())
    print("테두리", outline.w, outline.h)
    return check32([dst / "terminal.png", dst / "monitor-outline.png"], pal)


def plate_on_table(rgba, floor, rx, cy, ry, thick, neck, pal):
    """테이블에 놓인 받침 하나를 rgba의 floor줄(앞판 아래 끝)부터 그림. 앞판은 그대로 덮여 있음.
    둥근 판을 비스듬히 내려다본 모양: 윗면(가운데 cy, 반지름 rx·ry) + 앞면 두께 + 테이블 그림자. 목은 판 한가운데에 꽂힘."""
    h, w = rgba.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w] + .5
    below = yy > floor
    side = np.abs(xx - w / 2)

    def oval(c, a, b):
        return (side / a) ** 4 + (np.abs(yy - c) / b) ** 2 <= 1

    def put(region, name):
        rgba[region & below] = (*pal[name], 255)

    rgba[below] = 0
    for grow, alpha in ((6, 90), (3, 170)):                              # 그림자: 바깥이 옅은 두 겹(점무늬 없음)
        rgba[below & oval(cy + thick, rx + grow, ry + grow / 3)] = (*pal["bg00"], alpha)
    top = oval(cy, rx, ry)
    face = np.zeros((h, w), bool)
    for k in range(1, thick + 1):
        face |= oval(cy + k, rx, ry)
    put(face, "bg0")
    put(top, "gray0")
    put(top & ~oval(cy - 1, rx, ry), "gray1")                            # 앞 모서리에 걸린 빛
    put(((xx - w / 2 - 2) / (neck + 5)) ** 2 + ((yy - cy - 1) / 3.5) ** 2 <= 1, "bg0")   # 목이 판에 드리운 그늘(오른쪽 아래)
    pillar = (side < neck) & (yy < cy + 1 + 1.5 * (1 - (side / neck) ** 2))             # 아래 끝이 둥근 기둥
    put(pillar, "gray1")
    put(pillar & (xx < w / 2 - neck + 3), "cream0")
    put(pillar & (xx > w / 2 + neck * 0.5), "gray0")
    put(pillar & (yy < floor + 1), "bg00")                               # 앞판 바로 밑 그늘
    return rgba


def make_base(pal):
    """166(사용자 "받침 원근법 적용, 테이블 위에 올려져 있는 게 아닌 것 같아"): 160 받침은 테이블 앞 모서리(y 352)를 넘었고,
    광대 모니터 받침은 윗면이 없는 막대였음. 내 앞판 아래 테두리를 1칸 줄여 자리를 내고, 받침 앞 끝은 y 349."""
    import make_art_device as D
    D.M_TOP, D.M_BEZEL_B = D.M_TOP + 6, D.M_BEZEL_B - 1
    D.SCR = (D.SCR[0], D.SCR[1] + 6, D.SCR[2], D.SCR[3])
    D.TICKER += 6
    src = D.crt(pal, "A", next_box=False)
    bh = (D.M_BEZEL_B - D.M_TOP) * 2
    mine = np.zeros((140, src.w, 4), np.uint8)                           # 화면 y 220~360
    bez = src.mask[:bh] & D.P.round_rect(src.w, src.h, 0, 0, src.w, bh, 6)[:bh]
    mine[:bh][bez] = src.rgba()[:bh][bez]
    plate_on_table(mine, bh, 58, 117, 9, 3, 15, pal)
    clown = D.crt_back(pal, "A").rgba().copy()                           # 화면 y 136~216, 앞판 아래 끝 = 68줄
    plate_on_table(clown, 68, 36, 71, 5, 2, 11, pal)
    dst = OUT / "game166"
    dst.mkdir(parents=True, exist_ok=True)
    files = [dst / f"{n}.png" for n in ("terminal", "monitor-outline", "clown-monitor")]
    for f, img in zip(files, (mine, D.crt_outline(pal).rgba(), clown)):
        write_png(f, img)
    print("앞판 높이", bh, "테두리", D.crt_outline(pal).h)
    return check32(files, pal)


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else ""
    if cmd == "draft":
        sys.exit(0 if make_draft(load_pal()) else 1)
    if cmd == "game":
        sys.exit(0 if make_game(load_pal()) else 1)
    if cmd == "flash":
        sys.exit(0 if make_flash(load_pal()) else 1)
    if cmd == "slot":
        sys.exit(0 if make_slot(load_pal()) else 1)
    if cmd == "stand":
        sys.exit(0 if make_stand(load_pal()) else 1)
    if cmd == "base":
        sys.exit(0 if make_base(load_pal()) else 1)
    if cmd == "empty":
        sys.exit(0 if make_empty(load_pal()) else 1)
    print(__doc__)

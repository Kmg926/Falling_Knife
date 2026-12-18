"""Falling Knife 광대를 "더 실사같이" 다시 칠하기 (AI 작성, clown-real 133, 사용자 2026-12-02 "광대를 좀 더 실사같이, 컨셉은 지키면서. 머리카락은 알아서").

사용법 (C:\\AT_Project\\Falling_Knife 에서):
    python tools/make_art_clown_real.py draft   # 시안: 평소·생각 중·어둡게 3장 + 비교 그림(지금 / 새것)

- 입력: 지금 쓰는 2배 광대(Assets/_Project/Sprites/Clown/clown-idle·thinking.png, 192x192). 모양(머리·얼굴·눈·코·입·옷 자리)은
  그대로 읽고, 색만 "빛으로" 다시 칠한다 → 눈 마름모 자리·눈동자·이마·턱 줄이 같아서 깜빡임·힐끗·발작·숨쉬기 그림을
  기존 명령(idle·breath·twitch)으로 그대로 다시 만들 수 있다.
- 빛: 광대 위 전등(위·약간 왼쪽 앞). 얼굴·머리·코는 가장자리까지 거리로 만든 "높이"에서 기울기를 구해 빛 세기 →
  색 단계(밝게/어둡게 몇 칸)로 바꾸고, 4x4 바이어 무늬로 단계 사이를 섞음(디더링).
  - 얼굴: 흰 분장(cream) 위에 볼륨, 눈두덩·코 아래·팔자 주름 그늘, 아래로 갈수록 어두워짐(전등에서 멀어짐)
  - 코: 빨간 공(구) + 왼쪽 위 반사광
  - 머리카락: 둥근 덩어리 전체 볼륨 + 작은 곱슬 덩어리(육각 격자, 무작위 없음) 하나하나 볼륨, 덩어리 사이 깊은 그늘
  - 옷: 원래 줄무늬·점 그대로, 몸통 원통 볼륨 + 턱 아래 그늘 + 옷 주름 두 줄
- 눈 마름모 안쪽·테두리, 입 선은 원래 도트 그대로(표정 유지).
- 32색, 무작위 없음. 출력: .scratch/art/drafts/hd/clown-real/
"""
import sys
from collections import deque
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_art import read_png, write_png  # noqa: E402
from make_art_hd import Canvas, check32, load_pal  # noqa: E402
from make_art_clown_hd import EYES, FOREHEAD, eye_interior, to_index, to_canvas  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
SPR = ROOT / "Assets" / "_Project" / "Sprites"
OUT = ROOT / ".scratch" / "art" / "drafts" / "hd" / "clown-real"

# 한 칸 밝게 / 어둡게(색 계열 안에서). 없는 색은 그대로
LIGHT = {"cream0": "cream", "cream": "cream2", "gray0": "gray1", "gray1": "cream0",
         "bg00": "bg1", "bg1": "red0", "red0": "red1", "red1": "red2", "red2": "red3", "red3": "red4",
         "navy0": "navy", "navy": "navy2"}
DARK = {"cream2": "cream", "cream": "cream0", "cream0": "gray1", "gray1": "gray0", "gray0": "bg00",
        "red4": "red3", "red3": "red2", "red2": "red1", "red1": "red0", "red0": "bg1", "bg1": "bg00",
        "navy2": "navy", "navy": "navy0", "navy0": "bg00"}
FACE_COLS = ("cream", "cream0", "cream2", "gray1")
FACE_FILL = ("cream", "cream2")    # 얼굴 바탕만(cream0·gray1은 얼굴 테두리·턱 선이라 이걸로 번지면 칼라까지 넘어감 — 시안 1차)
DITHER = 0.6                       # 바이어 무늬 세기(1 = 단계 사이 전부 섞음). 낮출수록 경계 근처만 섞여 덜 지저분함
RED_COLS = ("red0", "red1", "red2", "red3", "red4", "bg1")
BODY_Y = 132                       # 이 줄부터 아래는 옷(목·몸)
MOUTH_Y = 112                      # 입 줄(원래 그림: x 82~111이 빨간 줄, 양끝은 아래로 휘어 117줄까지)
MOUTH_X = (82, 111)
FACE_MID = 97.5                    # 얼굴 가운데 x(두 눈 상자 사이)
LIGHT_DIR = np.array([-0.35, -0.75, 0.56])   # 위·약간 왼쪽 앞(그림 좌표: y가 아래로 +)
LIGHT_DIR = LIGHT_DIR / np.linalg.norm(LIGHT_DIR)
BAYER = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.0 - 0.5


def flood(allowed, seed):
    """seed에서 allowed 칸으로만 번지는 영역."""
    h, w = allowed.shape
    seen = np.zeros_like(allowed)
    q = deque([seed])
    while q:
        y, x = q.popleft()
        if not (0 <= y < h and 0 <= x < w) or seen[y, x] or not allowed[y, x]:
            continue
        seen[y, x] = True
        q.extend(((y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)))
    return seen


def fill_holes(region):
    """영역 안의 구멍(눈·코·입)을 채움: 바깥에서 영역이 아닌 칸으로 번진 곳을 뺀 나머지."""
    pad = np.pad(~region, 1, constant_values=True)
    outside = flood(pad, (0, 0))[1:-1, 1:-1]
    return ~outside


def inside_dist(region, cap):
    """가장자리에서 안쪽으로 몇 칸인가(0 = 바깥, cap에서 멈춤)."""
    d = np.zeros(region.shape, float)
    cur = region.copy()
    for k in range(1, cap + 1):
        d[cur] = k
        up = np.pad(cur, 1, constant_values=False)
        cur = cur & up[:-2, 1:-1] & up[2:, 1:-1] & up[1:-1, :-2] & up[1:-1, 2:]
        if not cur.any():
            break
    return d


def lambert(height, scale):
    """높이 그림 → 각 칸의 빛 세기(-1~1). scale이 클수록 볼록함이 세게 보임."""
    gy, gx = np.gradient(height)
    n = np.stack([-gx * scale, -gy * scale, np.ones_like(height)], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return n @ LIGHT_DIR


def step(names, idx, shade, where, dither=DITHER):
    """shade(칸 단위 실수)를 바이어 무늬로 정수 칸으로 바꿔 밝게/어둡게."""
    out = idx.copy()
    h, w = idx.shape
    by = BAYER[np.arange(h)[:, None] % 4, np.arange(w)[None, :] % 4]
    k = np.floor(shade + 0.5 + by * dither).astype(int)
    for y, x in zip(*np.nonzero(where)):
        c = names[out[y, x]]
        n = k[y, x]
        while n > 0 and c in LIGHT:
            c, n = LIGHT[c], n - 1
        while n < 0 and c in DARK:
            c, n = DARK[c], n + 1
        out[y, x] = names.index(c)
    return out


def regions(idx, names):
    isin = lambda cols: np.isin(idx, [names.index(c) for c in cols])
    face = flood(isin(FACE_FILL) & (np.arange(idx.shape[0])[:, None] < BODY_Y), (FOREHEAD[1], FOREHEAD[0]))
    head = fill_holes(face)                                   # 얼굴 + 눈·코·입
    red = isin(RED_COLS)
    ys = np.arange(idx.shape[0])[:, None]
    nose = red & head & (ys < MOUTH_Y - 6)                    # 입(빨강)은 코에서 뺌 — 코 중심이 아래로 끌려가지 않게(눈썹·눈·입 디테일 때)
    hair = red & ~head & (ys < BODY_Y)
    body = (idx >= 0) & ~head & ~hair & (ys >= 118)
    return face, head, nose, hair, body


def keep_mask(idx, names, head):
    """원래 도트를 그대로 둘 칸: 눈 마름모(안쪽·테두리)와 얼굴 안의 선(입 등, 얼굴색·빨강이 아닌 칸)."""
    keep = np.zeros(idx.shape, bool)
    for box in EYES:
        x0, y0, x1, y1 = box
        inner = eye_interior(idx, names, box)
        ring = np.zeros_like(inner)
        ring[y0:y1, x0:x1] = ~np.isin(idx[y0:y1, x0:x1], [names.index(c) for c in FACE_COLS]) & (idx[y0:y1, x0:x1] >= 0)
        keep |= inner | ring
    lines = head & (idx >= 0) & ~np.isin(idx, [names.index(c) for c in FACE_COLS + RED_COLS])
    return keep | lines


def paint(idx, names, eyes=None):
    face, head, nose, hair, body = regions(idx, names)
    keep = keep_mask(idx, names, head)
    h, w = idx.shape
    ys, xs = np.mgrid[0:h, 0:w].astype(float)
    out = idx.copy()

    # ── 얼굴: 흰 분장 바탕을 하나로(cream) 깔고 볼륨 ──
    skin = face & ~keep
    out[skin] = names.index("cream")
    hgt = np.sqrt(inside_dist(head, 16) / 16.0)
    light = lambert(hgt * 16, 0.55)
    # 2026-12-03 사용자 "음영이 너무 많이 들어갔어" → 세기를 전반적으로 약 절반으로(괄호 안 = 전 값)
    shade = (light - 0.5) * 1.3                               # (0.62, 2.2)
    shade -= np.clip((ys - 80) / 70.0, 0, 1) * 0.35           # 아래로 갈수록 전등에서 멀어짐 (70, 0.7)
    # 눈두덩 그늘(마름모 위·바깥 4칸)
    for x0, y0, x1, y1 in EYES:
        cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
        r = np.hypot((xs - cx) / ((x1 - x0) / 2 + 4), (ys - cy) / ((y1 - y0) / 2 + 3))
        shade -= np.clip(1.15 - r, 0, 0.4) * 0.9              # (1.6)
    # 코 아래 그늘 + 팔자 주름(코 옆에서 입꼬리 쪽으로)
    nys, nxs = np.nonzero(nose)
    if len(nys):
        ncx, ncy, nr = nxs.mean(), nys.mean(), (nxs.max() - nxs.min() + 1) / 2
        under = np.exp(-(((xs - ncx) / (nr * 1.2)) ** 2 + ((ys - (ncy + nr + 2)) / 3.0) ** 2))
        shade -= under * 0.5                                  # (1.4 → 1.0 → 0.5, 사용자 2026-12-03 "코 밑에 음영 줄여")
        # (팔자 주름은 2026-12-03 사용자 "팔자주름 삭제해"로 뺌)
    shade = np.clip(shade, -1.0, 1.0)                         # 흰 분장: 가장 어두워도 cream0 근처까지 (-1.6)
    face_where = skin
    out = step(names, out, shade, face_where, dither=0.3)       # 분장은 매끈하게: 섞임을 줄여 띠 경계에만(시안 2차 "지저분")

    # ── 코: 빨간 공 ──
    if len(nys):
        out[nose] = names.index("red2")
        dn = np.hypot(xs - ncx, ys - ncy) / max(nr, 1)
        hz = np.sqrt(np.clip(1 - dn ** 2, 0, 1))
        nl = lambert(hz * nr, 1.0)
        nshade = (nl - 0.45) * 3.0
        out = step(names, out, nshade, nose)
        sx, sy = ncx - nr * 0.4, ncy - nr * 0.45
        glow = nose & (np.hypot(xs - sx, ys - sy) <= max(1.6, nr * 0.24))
        out[glow] = names.index("red4")                          # 반사광 둘레
        spec = nose & (np.hypot(xs - sx, ys - sy) <= max(0.8, nr * 0.11))
        out[spec] = names.index("cream2")                        # 가장 밝은 점(작게)

    # ── 머리카락: 큰 덩어리 볼륨 + 곱슬 덩어리 ──
    out[hair] = names.index("red1")
    big = np.sqrt(inside_dist(hair | head, 30) / 30.0)
    gl = lambert(big * 30, 0.5)
    # 곱슬: 격자 중심을 조금씩 흔들고(sin 해시, 무작위 없음) 크기도 달리 → 비늘·뜨개질처럼 반듯하지 않게(시안 1차 지적).
    # 칸마다 "자기 크기로 나눈 거리"가 가장 작은 곱슬을 고름(큰 곱슬이 작은 것을 덮음)
    sp = 10.0
    best = np.full((h, w), 1e9)
    bx = np.zeros((h, w))
    byy = np.zeros((h, w))
    brr = np.ones((h, w))
    hsh = lambda a, b, s: np.sin(a * 12.9898 + b * 78.233 + s) * 43758.5453 % 1.0
    for row in range(-1, int(h / (sp * 0.866)) + 2):
        for col in range(-1, int(w / sp) + 2):
            cx = col * sp + ((sp / 2) if row % 2 else 0) + (hsh(row, col, 1.0) - 0.5) * 5.0
            cy = row * sp * 0.866 + (hsh(row, col, 2.0) - 0.5) * 5.0
            rr = sp * (0.55 + 0.3 * hsh(row, col, 3.0))
            dd = np.hypot(xs - cx, ys - cy) / rr
            m = dd < best
            best[m], bx[m], byy[m], brr[m] = dd[m], cx, cy, rr
    R = brr
    best = best * brr                                           # 다시 칸 단위 거리로
    cz = np.sqrt(np.clip(1 - (best / R) ** 2, 0, 1))
    # 곱슬 하나의 빛: 중심에서 빛 쪽 방향으로 밝음
    lx, ly = (xs - bx) / R, (ys - byy) / R
    curl = np.clip(-(lx * LIGHT_DIR[0] + ly * LIGHT_DIR[1]) + cz * LIGHT_DIR[2], -1, 1)
    hshade = (gl - 0.55) * 3.0 + (curl - 0.35) * 1.6
    hshade -= (best > R) * 1.6                                # 곱슬 사이 깊은 틈
    near_face = inside_dist(~head, 4) <= 3                    # 얼굴 테두리 3칸 = 머리카락이 얼굴에 드리운 그늘
    hshade -= near_face * 0.9
    hshade -= np.clip((ys - 90) / 50.0, 0, 1) * 0.8           # 아래쪽(어깨 쪽) 어둡게
    out = step(names, out, hshade, hair)

    # ── 옷: 원래 무늬 그대로, 볼륨만 ──
    bshade = 0.35 - np.abs(xs - 96) / 62.0 * 1.4              # 몸통 원통: 가운데 밝고 양옆 어둡게
    bshade -= np.clip((ys - 150) / 40.0, 0, 1) * 0.9          # 아래로 갈수록(모니터 뒤) 어둡게
    chin = np.max(np.nonzero(head.any(1))[0]) if head.any() else BODY_Y
    bshade -= np.exp(-((ys - (chin + 3)) / 4.0) ** 2) * np.exp(-((xs - 96) / 22.0) ** 2) * 1.8   # 턱 아래 그늘
    for x0, slope in ((70, 0.5), (122, -0.5)):                 # 옷 주름 두 줄(어깨에서 가슴 쪽으로)
        bshade -= np.exp(-((xs - (x0 + (ys - 150) * slope)) / 1.6) ** 2) * (ys > 146) * 0.9
    out = step(names, out, bshade, body & ~keep)

    out[keep] = idx[keep]                                       # 눈·입은 원래 도트
    if eyes is not None:
        out = eyes_from(eyes, out, names)                       # 생각 중: 눈동자 자리만 그 그림에서
    return details(out, names, face, idx)


def details(out, names, face, ref):
    """눈썹·눈·입 디테일(사용자 2026-12-02 "눈썹, 눈, 입 디테일 추가"). 모양(자리)은 원래 그림 그대로, 그 위에 덧칠."""
    out = out.copy()
    N = names.index
    h, w = out.shape
    dark1 = lambda c: DARK.get(c, c)

    def put(y, x, col, only_face=True):
        if 0 <= y < h and 0 <= x < w and (face[y, x] or not only_face):
            out[y, x] = N(col)

    navy = np.isin(ref, [N(c) for c in ("navy", "navy0", "navy2")])
    ys = np.arange(h)[:, None]

    # ── 눈썹: 위 가장자리에 털결(3칸마다 바깥쪽으로 기운 한 칸), 바로 아래 한 줄 눈썹뼈 그늘 ──
    brow = navy & (ys < EYES[0][1])
    for x in range(w):
        col = np.nonzero(brow[:, x])[0]
        if not len(col):
            continue
        top, bot = col.min(), col.max()
        out_dir = -1 if x < FACE_MID else 1
        if x % 3 == 0:
            put(top - 1, x + out_dir, "navy0")                  # 털 한 올(바깥 위로)
        put(bot + 1, x, dark1(names[out[bot + 1, x]]))          # 눈썹 아래 그늘
    # 미간 주름: 찡그린 입과 맞춰 세로 두 줄(가운데 3칸은 진하게)
    for x in (int(FACE_MID) - 1, int(FACE_MID) + 2):
        for y in range(56, 60):                                 # 옅게: cream0만(전 gray1, 2026-12-03 "음영이 너무 많이")
            put(y, x, "cream0")

    # ── 눈 ──
    pupil = N("bg0")
    for box in EYES:
        inner = eye_interior(out, names, box)
        iy, ix = np.nonzero(inner)
        # 윗눈꺼풀 그늘: 칸마다 맨 위 2칸을 한 단계 어둡게(눈알이 눈꺼풀 밑으로 들어간 느낌)
        for x in np.unique(ix):
            col = iy[ix == x]
            for y in (col.min(), col.min() + 1):
                if out[y, x] != pupil:
                    out[y, x] = N(dark1(names[out[y, x]]))
        # 핏발: 양쪽 끝(마름모 왼·오른 꼭짓점) 안쪽에 빨간 점 2개씩
        mid = int(round(iy.mean()))
        for tip, d in ((ix.min(), 1), (ix.max(), -1)):
            for dy, dx, col in ((0, 1, "red1"), (-1, 2, "red0"), (1, 3, "red0")):
                y, x = mid + dy, tip + d * dx
                if inner[y, x] and out[y, x] != pupil:
                    out[y, x] = N(col)
        # (눈동자 반사광 한 칸은 시험했다가 뺌: 2칸 폭 눈동자에 구멍이 나 "?"처럼 보임)
        # 눈 밑 그늘(다크서클): 마름모 아래 꼭짓점 밑으로 둥근 반달
        cx = (box[0] + box[2]) / 2 - 0.5
        for dx in range(-3, 4):                                 # 짧고 옅게(전 -5~5, 가운데 gray1)
            y = box[3] + int(round(1 * (1 - (dx / 3.5) ** 2)))
            put(y, int(cx + dx), "cream0")
        # (눈가 주름 두 줄은 2026-12-03 "음영이 너무 많이"로 뺌)

    # ── 입: 칠한 입술(윗입술 어둡게·아랫입술 밝게 + 반사광), 입 벌어진 틈, 아랫입술 그늘, 입꼬리 주름 ──
    x0, x1 = MOUTH_X
    for x in range(x0 + 1, x1):
        put(MOUTH_Y - 1, x, "red1", False)                      # 윗입술(빛을 덜 받음)
    for x in (int(FACE_MID) - 4, int(FACE_MID) - 3, int(FACE_MID) + 4, int(FACE_MID) + 5):
        put(MOUTH_Y - 2, x, "red1", False)                      # 윗입술 산(가운데가 살짝 파임)
    for x in range(x0, x1 + 1):
        edge = x - x0 < 3 or x1 - x < 3
        put(MOUTH_Y, x, "bg1" if edge else "bg00", False)        # 입 틈
    for x in range(x0 + 2, x1 - 1):
        put(MOUTH_Y + 1, x, "red2", False)                      # 아랫입술 윗줄
    for x in range(x0 + 3, x1 - 2):
        hl = abs(x - FACE_MID + 1.5) <= 4
        put(MOUTH_Y + 2, x, "red4" if hl else "red3", False)    # 아랫입술 가운데(빛) + 반사광
    for x in range(x0 + 6, x1 - 5):
        put(MOUTH_Y + 3, x, "red1", False)                      # 아랫입술 아래 가장자리
    for x in range(int(FACE_MID) - 5, int(FACE_MID) + 6):
        put(MOUTH_Y + 4, x, "cream0")                           # 아랫입술 밑 그늘(옅게, 전 gray1 섞음)
    # 입꼬리: 아래로 휜 원래 선을 어둡게 + 두 칸 더 이어진 주름
    for y in range(MOUTH_Y, MOUTH_Y + 7):
        for x in list(range(x0 - 6, x0)) + list(range(x1 + 1, x1 + 7)):
            if np.isin(ref[y, x], [N(c) for c in RED_COLS]):
                out[y, x] = N("red0" if names[ref[y, x]] in ("red0", "red1", "bg1") else "red1")
    for lx, rx in ((x0 - 5, x1 + 5),):                          # 입꼬리 주름 한 칸만(전 두 칸 gray1)
        put(MOUTH_Y + 6, lx, "cream0")
        put(MOUTH_Y + 6, rx, "cream0")
    return out


def eyes_from(src, dst, names):
    """src의 눈 마름모(안쪽·테두리)를 dst에 그대로 복사(생각 중 = 눈동자 위치만 다름)."""
    out = dst.copy()
    for box in EYES:
        x0, y0, x1, y1 = box
        inner = eye_interior(src, names, box)
        ring = np.zeros_like(inner)
        ring[y0:y1, x0:x1] = ~np.isin(src[y0:y1, x0:x1], [names.index(c) for c in FACE_COLS]) & (src[y0:y1, x0:x1] >= 0)
        m = inner | ring
        out[m] = src[m]
    return out


def dim_of(idx, names, steps=2):
    """불 꺼진 판: 눈동자(bg0)만 빼고 steps칸 어둡게."""
    out = idx.copy()
    pupil = names.index("bg0")
    for y, x in zip(*np.nonzero(idx >= 0)):
        if idx[y, x] == pupil:
            continue
        c0 = c = names[idx[y, x]]
        for _ in range(steps):
            c = DARK.get(c, c)
        if c0 in ("cream2", "cream", "cream0", "gray1") and c == "bg00":
            c = "gray0"                                         # 흰 분장은 꺼진 불에서도 검게 뭉개지지 않게(시안 2차)
        out[y, x] = names.index(c)
    return out


def make_draft(pal):
    OUT.mkdir(parents=True, exist_ok=True)
    names = list(pal)
    old_idle = to_index(read_png(SPR / "Clown/clown-idle.png"), pal)
    old_think = to_index(read_png(SPR / "Clown/clown-thinking.png"), pal)
    old_dim = to_index(read_png(SPR / "Clown/clown-dim.png"), pal)
    new_idle = paint(old_idle, names)
    new_think = paint(old_idle, names, eyes=old_think)       # 디테일이 생각 중 눈에도 들어가게
    new_dim = dim_of(new_idle, names)
    files = []
    for key, arr in (("clown-idle", new_idle), ("clown-thinking", new_think), ("clown-dim", new_dim)):
        p = OUT / f"{key}.png"
        write_png(p, to_canvas(arr, pal).rgba())
        files.append(p)
    # 비교 그림: 위 = 지금, 아래 = 새것(평소·생각 중·어둡게), 방 색 바탕, 3배
    bg = pal["bg0"].astype(np.uint8)
    sheet = np.tile(bg, (2 * 196, 3 * 196, 1))
    for c, (o, n) in enumerate(((old_idle, new_idle), (old_think, new_think), (old_dim, new_dim))):
        for r, img in enumerate((o, n)):
            rgba = to_canvas(img, pal).rgba()
            m = rgba[..., 3] > 0
            reg = sheet[r * 196 + 2:r * 196 + 194, c * 196 + 2:c * 196 + 194]
            reg[m] = rgba[..., :3][m]
    write_png(OUT / "clown-real-compare-x3.png", sheet.repeat(3, 0).repeat(3, 1))
    face = (slice(30, 150), slice(36, 156))
    write_png(OUT / "clown-real-face-x5.png", np.concatenate([to_canvas(old_idle, pal).rgba()[face], to_canvas(new_idle, pal).rgba()[face]], 1).repeat(5, 0).repeat(5, 1))
    print("팔레트 검사 (32색):")
    return check32(files, pal)


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else ""
    if cmd == "draft":
        sys.exit(0 if make_draft(load_pal()) else 1)
    print(__doc__)

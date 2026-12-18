"""Falling Knife 에필로그 그림 시안 (AI 작성, result-fx 142, Grilling Q29·Q30 채택 2026-12-08).

사용법 (C:\\AT_Project\\Falling_Knife 에서):
    python tools/make_art_epilogue.py draft   # 시안 4종 × A·B·C + 비교 그림 → .scratch/result-fx/art/

만드는 것(clown-new 134 광대의 생김새·팔레트를 그대로 씀, 무작위 없음, 32색):
① clown-headdown-{A,B,C}.png 192x192 — 승리: 불이 꺼지기 직전 안색이 어두워진 광대(자세는 평소 그대로, 4차)
② clown-laugh-{A,B,C}.png    192x192 — 패배: 몸을 앞으로 숙여(머리가 커지고 내려옴) 입을 벌려 웃는 광대
③ nose-{A,B,C}.png           32x24   — 승리 뒤 테이블 위에 남은 빨간 코
④ chair-{A,B,C}.png          192x192 — 광대가 떠난 자리의 빈 의자 등받이(광대 그림과 같은 틀·자리)
"""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_art import write_png  # noqa: E402
from make_art_hd import check32, load_pal  # noqa: E402
from make_art_clown_hd import to_canvas  # noqa: E402
import make_art_clown_new as C  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / ".scratch" / "result-fx" / "art"
G = C.G
CX = C.CX


# ---------- 층(layer): -1 = 투명. 나중 층이 위 ----------
def stack(*layers):
    out = np.full((G, G), -1)
    for a in layers:
        out[a >= 0] = a[a >= 0]
    return out


def body_layer(names):
    P = C.Pic(names)
    C.draw_body(P)
    return P.a


def collar_layer(names, face):
    P = C.Pic(names)
    C.draw_collar(P, face)
    return P.a


def head_layer(names, eyes="open", mouth="sad", look=(0, 0), open_px=5):
    """머리만(얼굴·분장·머리카락·모자·눈·코·입·번짐). 몸·칼라는 따로."""
    P = C.Pic(names)
    face = C.face_mask(P)
    C.draw_face(P, face)
    C.draw_paint(P)
    C.draw_hair(P, face)
    hat, under = C.draw_hat(P)
    P.put(face & under & ~hat & (P.a == names.index("cream")), "cream0")
    if eyes == "open":
        C.draw_eyes(P, look)
    else:
        closed_eyes(P, happy=(eyes == "happy"))
    C.draw_nose(P)
    if mouth == "sad":
        C.draw_mouth(P)
    else:
        laugh_mouth(P, open_px)
    C.draw_smear(P, face)
    return P.a, face


def closed_eyes(P, happy):
    """감은 눈: 지친 눈은 바깥 끝이 처진 일자(∪ 쪽), 웃는 눈은 가운데가 올라간 ∩."""
    for side, ex in enumerate(C.EYE_X):
        for dx in range(-4, 4):
            x = ex + dx
            t = (dx + 0.5) / 4.0                        # -1 ~ 1
            if happy:
                y = 40 + int(round(1.6 * t * t)) - 1    # 가운데 39, 끝 40~41
            else:
                y = 40 + (1 if (dx <= -3 if side == 0 else dx >= 2) else 0)   # 바깥 끝 한 칸 처짐
            P.px(y - 1, x, "gray1")                     # 감은 눈꺼풀(그늘)
            P.px(y, x, "bg00")                          # 속눈썹 선
        for dx in range(-3, 3):
            P.px(42, ex + dx, "navy0")                  # 아랫눈꺼풀 = 분장 위 선(평소 눈과 같음)


def laugh_mouth(P, open_px):
    """벌린 웃음: 입꼬리가 올라간 칠한 입술, 안은 어둡고 윗줄에 누런 이."""
    for x in range(37, 59):
        t = (x + 0.5 - CX) / 10.5
        if abs(t) > 1:
            continue
        top = int(round(55 - 2.5 * t * t))              # 입꼬리가 위로
        bot = int(round(top + open_px * (1 - t * t) + 1))
        P.px(top - 1, x, "red1")                        # 윗입술
        P.px(top - 2, x, "red1" if abs(t) < 0.8 else "red0")
        for y in range(top, bot):
            P.px(y, x, "bg1")                           # 입 안
        if bot - top >= 2 and abs(t) < 0.75:
            P.px(top, x, "cream0" if (x % 3) else "gray1")   # 윗니(사이사이 틈)
        P.px(bot, x, "red2")                            # 아랫입술
        P.px(bot + 1, x, "red3" if abs(t) < 0.3 else "red2")
        P.px(bot + 2, x, "red0")


def warp(a, k=1.0, dy=0, dx=0, cy=66.0, ky=1.0):
    """머리 층 옮기기: 목(CX, cy)을 중심으로 k배(세로는 k×ky — ky<1이면 위아래가 눌려 고개를 숙인 듯), 아래로 dy·옆으로 dx(가장 가까운 칸)."""
    ys, xs = np.mgrid[0:G, 0:G].astype(float)
    sy = np.round((ys - dy - cy) / (k * ky) + cy).astype(int)
    sx = np.round((xs - dx - CX) / k + CX).astype(int)
    ok = (sy >= 0) & (sy < G) & (sx >= 0) & (sx < G)
    out = np.full((G, G), -1)
    out[ok] = a[sy[ok], sx[ok]]
    return out


def clown_pose(names, eyes, mouth, k, dy, dx, look=(0, 0), open_px=5, ky=1.0):
    head, face = head_layer(names, eyes, mouth, look, open_px)
    head = warp(head, k, dy, dx, ky=ky)
    face = warp(face.astype(int) * 1 - (~face).astype(int), k, dy, dx, ky=ky) >= 1
    out = stack(body_layer(names), head, collar_layer(names, face))
    return out.repeat(2, 0).repeat(2, 1)


# ---------- 고개 떨군 광대 2차(사용자 "고개를 떨군 게 아니라 그냥 목을 내린 것 같은데") ----------
# 앞에서 본 숙인 머리: 모자 윗면이 보이고 챙이 눈을 덮음, 얼굴은 위아래로 짧아지고 이목구비가 아래(칼라 쪽)로 몰림, 챙 밑은 그늘.
SHADE = {"cream2": "cream", "cream": "cream0", "cream0": "gray1", "gray1": "gray0", "navy2": "navy", "navy": "navy0",
         "red3": "red2", "red2": "red1", "red1": "red0", "red4": "red3"}


def hat_layer(names):
    P = C.Pic(names)
    hat, _ = C.draw_hat(P)
    xs, ys = P.xs, P.ys
    # 위에서 내려다보이는 모자 윗면: 둥근 윗면을 넓게 밝힘
    top = hat & (np.hypot((xs - (CX - 1)) / 12.5, (ys - 19) / 5.0) <= 1)
    P.put(top, "wood2")
    P.put(top & (np.hypot((xs - (CX - 4)) / 7.0, (ys - 17.5) / 2.8) <= 1), "wood3")
    P.put(C.edge(hat), "bg00")
    return P.a


def face_layer(names):
    """모자 없이 얼굴·분장·머리카락·감은 눈·코·처진 입·번짐."""
    P = C.Pic(names)
    face = C.face_mask(P)
    C.draw_face(P, face)
    C.draw_paint(P)
    C.draw_hair(P, face)
    closed_eyes(P, happy=False)
    C.draw_nose(P)
    C.draw_mouth(P)
    C.draw_smear(P, face)
    return P.a, face


def shear(a, amount):
    """위로 갈수록 옆으로 밀기(몸이 한쪽으로 기운 듯). amount = 맨 위 줄이 밀리는 칸 수."""
    out = np.full_like(a, -1)
    for y in range(G):
        s = int(round(amount * (68 - y) / 68)) if y < 68 else 0
        if s >= 0:
            out[y, s:] = a[y, :G - s] if s else a[y]
        else:
            out[y, :s] = a[y, -s:]
    return out


def clown_bowed(names, fky, hat_dy, hat_ky, shade_rows, lean=0):
    face_a, face = face_layer(names)
    chin = float(C.CHIN)
    face_a = warp(face_a, 1.0, 2, 0, cy=chin, ky=fky)                  # 턱을 기준으로 위아래를 눌러 이목구비가 아래로
    face_m = warp(face.astype(int) * 2 - 1, 1.0, 2, 0, cy=chin, ky=fky) >= 1
    hat = warp(hat_layer(names), 1.0, hat_dy, 0, cy=28.5, ky=hat_ky)   # 챙 높이를 기준으로 키우고 아래로
    head = stack(face_a, hat)
    # 챙 바로 밑 얼굴은 그늘
    for x in range(G):
        rows = np.nonzero(hat[:, x] >= 0)[0]
        if len(rows) == 0:
            continue
        for y in range(rows.max() + 1, min(G, rows.max() + 1 + shade_rows)):
            if face_a[y, x] >= 0:
                n = names[face_a[y, x]]
                head[y, x] = names.index(SHADE.get(n, n))
    if lean:
        head = shear(head, lean)
        face_m = shear(face_m.astype(int) * 2 - 1, lean) >= 1
    out = stack(body_layer(names), head, collar_layer(names, face_m))
    return out.repeat(2, 0).repeat(2, 1)


# ---------- 고개 떨군 광대 3차(사용자 "지금도 고개를 숙인 게 아니라 그냥 머리가 잘린 것처럼 보여") ----------
# 앞에서 본 숙임(원근으로 눌림)은 이 크기에선 "잘린 머리"로 읽힘 → 2D 그림에서 잘 읽히는 "축 처짐": 머리를 한쪽으로 기울여 떨어뜨리고
# 눈은 아래를 봄(또는 감음). 목(칼라 위 가운데)을 축으로 돌리고 살짝 내림. 가장 가까운 칸으로 돌려 도트를 유지.
def rotate(a, deg, dy=0, dx=0, cx=CX, cy=64.0):
    th = np.deg2rad(deg)
    ys, xs = np.mgrid[0:G, 0:G].astype(float)
    ux, uy = xs - dx - cx, ys - dy - cy
    sx = np.round(np.cos(th) * ux + np.sin(th) * uy + cx).astype(int)     # 거꾸로 돌려 원래 칸을 찾음
    sy = np.round(-np.sin(th) * ux + np.cos(th) * uy + cy).astype(int)
    ok = (sy >= 0) & (sy < G) & (sx >= 0) & (sx < G)
    out = np.full((G, G), -1)
    out[ok] = a[sy[ok], sx[ok]]
    return out


def clown_slumped(names, deg, dy, dx, eyes, look=(0, 0)):
    head, face = head_layer(names, eyes, "sad", look)
    head = rotate(head, deg, dy, dx)
    face_m = rotate(face.astype(int) * 2 - 1, deg, dy, dx) >= 1
    out = stack(body_layer(names), head, collar_layer(names, face_m))
    return out.repeat(2, 0).repeat(2, 1)


# ---------- 안색이 어두워진 광대 4차(사용자 "고개를 숙이는 거 말고 그냥 안색이 어두워지는 걸로") ----------
# 자세·이목구비는 평소 광대 그대로, 얼굴 살색(cream 계열)만 어둡게. 몸·모자·분장 칠·코는 그대로라 "얼굴만 질린" 게 읽힘.
SKIN = ["cream2", "cream", "cream0", "gray1", "gray0"]    # 밝은 → 어두운


def clown_pale(names, steps, eye_band=0):
    """steps: 살색을 몇 단계 내릴지. eye_band: 눈 위아래 줄(챙 밑~눈 밑)을 한 단계 더(눈가 그늘)."""
    a = C.draw(names)[::2, ::2].copy()
    face = C.face_mask(C.Pic(names))
    ys = np.mgrid[0:G, 0:G][0]
    for y, x in zip(*np.nonzero(face & (a >= 0))):
        n = names[a[y, x]]
        if n not in SKIN:
            continue
        k = steps + (1 if eye_band and 30 <= ys[y, x] <= 30 + eye_band else 0)
        a[y, x] = names.index(SKIN[min(SKIN.index(n) + k, len(SKIN) - 1)])
    return a.repeat(2, 0).repeat(2, 1)


# ---------- 5차(사용자 "검은색을 확실히 써 봐") ----------
# 만화식 "얼굴에 그늘이 드리움": 얼굴 위쪽부터 검게 덮고 아래로 갈수록 바둑판 점으로 풀림. 빨간 코는 남겨 둠(눈에 띄는 한 점).
NOSE = {"red2", "red3", "red4"}


def darken(n, steps):
    for _ in range(steps):
        n = C.DARK.get(n, n)
    return n


def clown_black(names, kind):
    """5차 2판: 얼굴을 한 색으로 덮으면 "얼굴이 없어진" 듯 보여서, 칸마다 원래 색을 여러 단계 어둡게(이목구비가 어둠 속에 남음).
    A: 위(모자 밑)부터 검은 그늘이 드리우고 입 쯤에서 풀림 / B: 얼굴 전체 두 단계 + 이마~눈 세로 검은 줄
    C: 얼굴 전체가 거의 검게, 테두리만 희미하게 남고 눈동자에 흰 점 하나(어둠 속에서 눈만 보임)."""
    a = C.draw(names)[::2, ::2].copy()
    face = C.face_mask(C.Pic(names))
    rim = C.edge(face)
    I = names.index
    for y, x in zip(*np.nonzero(face & (a >= 0))):
        n = names[a[y, x]]
        if np.hypot(x - C.NOSE[0], y - C.NOSE[1]) <= C.NOSE[2] + 0.6:
            continue                                   # 빨간 코(둥근 자리 전체)는 그대로 — 어둠 속 한 점
        chk = (x + y) % 2 == 0
        if kind == "A":
            k = 4 if y <= 40 else 3 if y <= 45 else (2 if chk else 3) if y <= 49 else (1 if chk else 2) if y <= 54 else (0 if chk else 1) if y <= 58 else 0
        elif kind == "B":
            k = 2
            if x % 3 == 0 and y <= (42 if x % 6 == 0 else 37):
                a[y, x] = I("bg00")
                continue
        else:
            k = 4
        a[y, x] = I(darken(n, k))
        if kind == "C" and rim[y, x] and y > 32:
            a[y, x] = I("gray0")
    if kind == "C":
        for ex in C.EYE_X:
            a[39, ex - 1] = I("cream2")                # 눈동자 위 흰 점
    return a.repeat(2, 0).repeat(2, 1)


# ---------- 빨간 코 (16x12 → 32x24) ----------
def nose(names, variant):
    w, h = 16, 12
    a = np.full((h, w), -1)
    ys, xs = np.mgrid[0:h, 0:w].astype(float)
    I = names.index
    cx, cy = 7.5, 5.5
    rx, ry = (5.5, 5.5) if variant != "C" else (6.0, 4.8)
    if variant in ("B", "C"):
        sh = np.hypot((xs - cx - 1) / 7.0, (ys - 10.2) / 1.6) <= 1     # 바닥 그림자
        a[sh] = I("bg00")
    m = np.hypot((xs - cx) / rx, (ys - cy) / ry) <= 1
    a[m] = I("red2")
    a[m & ((xs - cx) + (ys - cy) > 3.0)] = I("red1")
    a[m & (np.hypot(xs - (cx - 2), ys - (cy - 2)) <= 2.0)] = I("red3")
    a[m & (np.hypot(xs - (cx - 2.4), ys - (cy - 2.4)) <= 0.8)] = I("red4")
    a[C.edge(m) & (ys > cy)] = I("red0")
    if variant == "C":
        a[int(cy - 3), int(cx - 2)] = I("cream2")
    return a.repeat(2, 0).repeat(2, 1)


# ---------- 빈 의자 등받이 (광대와 같은 96 격자, 몸이 있던 자리) ----------
def chair(names, variant):
    P = C.Pic(names)
    xs, ys = P.xs, P.ys
    ax = np.abs(xs - CX)
    if variant == "A":     # 나무 의자: 기둥 2개 + 휜 위 가로대 + 가운데 가로대
        post = (np.abs(ax - 19) <= 1.5) & (ys >= 46)
        rail = (ax <= 21) & (ys >= 44 + 0.012 * ax ** 2) & (ys <= 50 + 0.012 * ax ** 2)
        mid = (ax <= 19) & (ys >= 64) & (ys <= 66)
        wood = post | rail | mid
        P.put(wood, "wood2")
        P.put(wood & (ys <= 46 + 0.012 * ax ** 2), "wood3")            # 위 전등 빛
        P.put(wood & (xs > CX) & ~rail, "wood0")                        # 오른쪽 그늘
        P.put(C.edge(wood), "bg00")
    elif variant == "B":   # 붉은 벨벳 높은 등받이 + 금 징(서커스)
        back = (np.hypot((xs - CX) / 22, (ys - 52) / 14) <= 1) | ((ax <= 22) & (ys >= 52))
        back &= ys >= 38
        pad = back & (np.hypot((xs - CX) / 18, (ys - 54) / 11) <= 1) | (back & (ax <= 18) & (ys >= 54))
        P.put(back, "wood0")
        P.put(pad, "red0")
        P.put(pad & (np.hypot((xs - CX + 4) / 10, (ys - 50) / 6) <= 1), "red1")   # 벨벳 윗면 빛
        stud = back & ~pad & ((np.round(xs) + np.round(ys)) % 4 == 0)
        P.put(stud, "gold1")
        P.put(C.edge(back), "bg00")
    else:                  # C: 낡은 철제 접이식 의자: 회색 틀 + 남색 등판
        frame = ((np.abs(ax - 18) <= 1) & (ys >= 48)) | ((ax <= 18) & (np.abs(ys - 48) <= 1))
        board = (ax <= 15) & (ys >= 51) & (ys <= 63)
        P.put(board, "navy0")
        P.put(board & (ys <= 52), "navy")
        P.put(frame, "gray1")
        P.put(frame & (xs > CX + 17), "gray0")
        P.put(C.edge(frame | board), "bg00")
    return P.a.repeat(2, 0).repeat(2, 1)


def make_draft(pal):
    OUT.mkdir(parents=True, exist_ok=True)
    names = list(pal)
    files = []
    pics = {}
    poses = {
        "clown-headdown-A": dict(eyes="tired", mouth="sad", k=1.0, dy=4, dx=0, ky=0.88),
        "clown-headdown-B": dict(eyes="tired", mouth="sad", k=1.0, dy=7, dx=0, ky=0.80),
        "clown-headdown-C": dict(eyes="tired", mouth="sad", k=1.0, dy=7, dx=3, ky=0.80),
        "clown-laugh-A": dict(eyes="happy", mouth="laugh", k=1.10, dy=3, dx=0, open_px=4),
        "clown-laugh-B": dict(eyes="happy", mouth="laugh", k=1.20, dy=6, dx=0, open_px=6),
        "clown-laugh-C": dict(eyes="open", mouth="laugh", k=1.20, dy=6, dx=0, open_px=6),
    }
    for key, kw in poses.items():
        pics[key] = clown_pose(names, **kw)
    # 고개 떨군 3차: 머리를 한쪽으로 떨어뜨림(2차 "머리가 잘린 듯"을 대신함). 2차 함수 clown_bowed는 기록으로 남김
    pics["clown-headdown-A"] = clown_slumped(names, deg=14, dy=3, dx=1, eyes="open", look=(1, 0))   # 기울임 작게, 아래를 봄
    pics["clown-headdown-B"] = clown_slumped(names, deg=22, dy=5, dx=2, eyes="tired")               # 더 기울고 눈 감음
    pics["clown-headdown-C"] = clown_slumped(names, deg=30, dy=8, dx=4, eyes="tired")               # 축 늘어짐
    # 4차: 고개를 숙이지 않고 안색만 어둡게(3차 clown_slumped는 기록으로 남김)
    pics["clown-headdown-A"] = clown_pale(names, steps=1)                  # 한 단계: 핏기가 빠짐
    pics["clown-headdown-B"] = clown_pale(names, steps=1, eye_band=14)     # + 눈가 그늘
    pics["clown-headdown-C"] = clown_pale(names, steps=2)                  # 두 단계: 잿빛
    # 5차: 검은 그늘(4차 clown_pale은 기록으로 남김)
    for v in "ABC":
        pics[f"clown-headdown-{v}"] = clown_black(names, v)
    for v in "ABC":
        pics[f"nose-{v}"] = nose(names, v)
        pics[f"chair-{v}"] = chair(names, v)
    for key, arr in pics.items():
        p = OUT / f"{key}.png"
        write_png(p, to_canvas(arr, pal).rgba())
        files.append(p)

    # 비교 그림: 지금 광대 + 시안 3개씩 한 줄(바탕 bg0), 3배
    bg = pal["bg0"].astype(np.uint8)
    now = C.draw(names)
    rows = [[now] + [pics[f"clown-headdown-{v}"] for v in "ABC"],
            [now] + [pics[f"clown-laugh-{v}"] for v in "ABC"],
            [np.full((192, 192), -1)] + [pics[f"chair-{v}"] for v in "ABC"]]
    sheet = np.tile(bg, (3 * 196, 4 * 196, 1))
    for r, row in enumerate(rows):
        for c, img in enumerate(row):
            rgba = to_canvas(img, pal).rgba()
            m = rgba[..., 3] > 0
            reg = sheet[r * 196 + 2:r * 196 + 194, c * 196 + 2:c * 196 + 194]
            reg[m] = rgba[..., :3][m]
    # 코 3개는 의자 줄 맨 왼쪽 칸에
    for i, v in enumerate("ABC"):
        rgba = to_canvas(pics[f"nose-{v}"], pal).rgba()
        m = rgba[..., 3] > 0
        reg = sheet[2 * 196 + 20 + i * 56:2 * 196 + 44 + i * 56, 80:112]
        reg[m] = rgba[..., :3][m]
    write_png(OUT / "epilogue-compare-x2.png", sheet.repeat(2, 0).repeat(2, 1))
    print("팔레트 검사 (32색):")
    return check32(files, pal)


# ---------- 웃는 광대 2차(사용자 "몸을 숙여 웃는 게 모니터에 가려져서 안 보여") ----------
# 게임에서 광대 그림 아래쪽(위에서 약 118줄)부터는 가운데 모니터에 가려짐 → 입이 그 위에 오게 머리를 올림.
# 비교 그림은 가려지는 곳을 어둡게 칠해 게임에서 보이는 만큼만 밝게 보여 줌
MONITOR_ROW = 118   # 게임 화면에서 잰 값(B 그림의 코·모자 위치로 맞춤)


def make_laugh2(pal):
    OUT.mkdir(parents=True, exist_ok=True)
    names = list(pal)
    poses = {
        "clown-laugh-D": dict(eyes="happy", mouth="laugh", k=1.20, dy=0, dx=0, open_px=6),    # 크기는 B 그대로, 내리지 않음
        "clown-laugh-E": dict(eyes="happy", mouth="laugh", k=1.20, dy=-4, dx=0, open_px=6),   # 머리를 조금 들어 앞으로 내밂
        "clown-laugh-F": dict(eyes="happy", mouth="laugh", k=1.10, dy=-5, dx=0, open_px=6),   # 덜 크게, 더 들어 올림
        # 3차(사용자 "웃을 때 머리가 갑자기 너무 커지는데"): 머리 크기는 평소 그대로(k=1.0), 입만 크게 벌리고 조금 들어 올림
        "clown-laugh-G": dict(eyes="happy", mouth="laugh", k=1.0, dy=0, dx=0, open_px=6),     # 평소 자리 그대로
        "clown-laugh-H": dict(eyes="happy", mouth="laugh", k=1.0, dy=-2, dx=0, open_px=6),    # 2칸 들어 올림
        "clown-laugh-I": dict(eyes="happy", mouth="laugh", k=1.05, dy=-3, dx=0, open_px=6),   # 아주 조금만 크게 + 3칸 들어 올림
    }
    files, pics = [], {}
    for key, kw in poses.items():
        pics[key] = clown_pose(names, **kw)
        p = OUT / f"{key}.png"
        write_png(p, to_canvas(pics[key], pal).rgba())
        files.append(p)
    bg = pal["bg0"].astype(np.uint8)
    # 맨 왼쪽 = 지금 게임 그림(B)
    cur = to_canvas(clown_pose(names, eyes="happy", mouth="laugh", k=1.20, dy=6, dx=0, open_px=6), pal).rgba()
    row = [cur] + [to_canvas(pics[k], pal).rgba() for k in poses]
    sheet = np.tile(bg, (196, len(row) * 196, 1))
    for c, rgba in enumerate(row):
        m = rgba[..., 3] > 0
        reg = sheet[2:194, c * 196 + 2:c * 196 + 194]
        reg[m] = rgba[..., :3][m]
        cover = sheet[2 + MONITOR_ROW:194, c * 196 + 2:c * 196 + 194]
        cover[:] = (cover * 0.25).astype(np.uint8)        # 모니터에 가려지는 곳
    write_png(OUT / "laugh2-compare-x3.png", sheet.repeat(3, 0).repeat(3, 1))
    print("팔레트 검사 (32색):")
    return check32(files, pal)


# ---------- clown-hurt 145: 조명 없는(내 차례) 판 ----------
# 게임 중 광대 잔고가 줄 때 쓰는 clown-hurt(그늘 B)를 평소 dim 광대와 같은 규칙(dim_of, 1칸)으로 한 단계 어둡게
def make_hurt_dim(pal):
    OUT.mkdir(parents=True, exist_ok=True)
    names = list(pal)
    dim = C.dim_of(clown_black(names, "B"), names, steps=1)
    p = OUT / "clown-hurt-dim.png"
    write_png(p, to_canvas(dim, pal).rgba())
    print("팔레트 검사 (32색):")
    return check32([p], pal)


# ---------- 149: 결과 화면 뒤 방을 남길 때 쓰는 비네트·글자 띠 ----------
# 색은 bg00 한 가지, 투명도만 4단계(0·¼·½·¾)로 나누고 4x4 바이어 점으로 섞어 도트 느낌을 낸다
BAYER4 = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16.0
ALPHA_STEPS = [0, 64, 128, 192]


def dither_alpha(a):
    """0~1 투명도 → 4단계(바이어 점 섞기). a 의 1.0 = 192(¾)."""
    h, w = a.shape
    level = np.clip(a, 0, 1) * (len(ALPHA_STEPS) - 1)
    lo = np.floor(level).astype(int)
    frac = level - lo
    th = np.tile(BAYER4, (h // 4 + 1, w // 4 + 1))[:h, :w]
    idx = np.clip(lo + (frac > th), 0, len(ALPHA_STEPS) - 1)
    return np.array(ALPHA_STEPS, np.uint8)[idx]


def solid_rgba(pal, alpha):
    h, w = alpha.shape
    out = np.zeros((h, w, 4), np.uint8)
    out[..., :3] = pal["bg00"]
    out[..., 3] = alpha
    return out


def make_result_bg(pal):
    OUT.mkdir(parents=True, exist_ok=True)
    # ① 비네트 320x180: 가운데 타원 안은 투명, 바깥으로 갈수록 ¾까지 어두워짐
    h, w = 180, 320
    y, x = np.mgrid[0:h, 0:w]
    d = np.sqrt(((x + 0.5 - w / 2) / (w / 2)) ** 2 + ((y + 0.5 - h / 2) / (h / 2)) ** 2)
    vig = dither_alpha((d - 0.62) / (1.25 - 0.62))
    p1 = OUT / "result-vignette.png"
    write_png(p1, solid_rgba(pal, vig))
    # ② 글자 띠 224x120: 글자·버튼 뒤 옅은 검은 판, 가장자리 16칸이 부드럽게 사라짐, 가운데 ½
    bh, bw, edge = 120, 224, 16.0
    y, x = np.mgrid[0:bh, 0:bw]
    ex = np.minimum(x + 0.5, bw - x - 0.5) / edge
    ey = np.minimum(y + 0.5, bh - y - 0.5) / edge
    band = dither_alpha(np.clip(np.minimum(ex, ey), 0, 1) * (2 / 3))
    p2 = OUT / "result-band.png"
    write_png(p2, solid_rgba(pal, band))
    # 비교 그림: 밝은 회색 위에 올려 x3
    for p, a in ((p1, vig), (p2, band)):
        base = np.full(a.shape + (3,), 160.0)
        k = a[..., None] / 255.0
        img = (base * (1 - k) + pal["bg00"] * k).astype(np.uint8)
        write_png(OUT / (p.stem + "-preview-x3.png"), img.repeat(3, 0).repeat(3, 1))
    print("팔레트 검사 (32색):")
    return check32([p1, p2], pal)


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else ""
    if cmd == "resultbg":
        sys.exit(0 if make_result_bg(load_pal()) else 1)
    if cmd == "draft":
        sys.exit(0 if make_draft(load_pal()) else 1)
    if cmd == "hurtdim":
        sys.exit(0 if make_hurt_dim(load_pal()) else 1)
    if cmd == "laugh2":
        sys.exit(0 if make_laugh2(load_pal()) else 1)
    print(__doc__)

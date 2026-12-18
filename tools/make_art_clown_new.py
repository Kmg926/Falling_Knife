"""Falling Knife 새 광대 — 생김새를 처음부터 (AI 작성, clown-new 134, 사용자 2026-12-03 "아예 생김새를 처음부터").

사용법 (C:\\AT_Project\\Falling_Knife 에서):
    python tools/make_art_clown_new.py draft   # 시안: 평소·생각 중·어둡게 3장 + 비교 그림(지금 / 새것)

Grilling(사용자 채택, 2026-12-03):
- 느낌: 지치고 슬픈 광대. 남길 것: 빨간 공 코.
- 큰 도트: 96x96 격자에 그리고 2배로 키워 192x192(지금 광대 파일과 같은 크기·자리). 면마다 색 2~3단, 디더링 없음.
- 눈: 반쯤 감긴 처진 눈꺼풀 + 작은 눈동자(깜빡임·힐끗·발작이 그대로 동작하게 눈동자는 bg0, 눈 안쪽은 어두운 선으로 막음).
- 분장: 눈 위아래 남색 삼각형, 아래로 처진 굵은 빨간 입술.
- 머리·옷: 정수리는 벗겨지고 양옆에만 부스스한 빨간 머리, 목에 큰 빨간 주름 칼라, 그 아래 남색·금색 반반 광대 옷.
- 레퍼런스(사용자 첨부 4장)에서 분위기·형태만 참고. 특정 게임 캐릭터의 생김새는 따라 그리지 않음.
- 32색, 무작위 없음. 출력: .scratch/art/drafts/hd/clown-new/
"""
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
from make_art import read_png, write_png  # noqa: E402
from make_art_hd import check32, load_pal  # noqa: E402
from make_art_clown_hd import to_index, to_canvas  # noqa: E402
from make_art_clown_real import DARK as _DARK  # noqa: E402

ROOT = Path(__file__).resolve().parent.parent
SPR = ROOT / "Assets" / "_Project" / "Sprites"
OUT = ROOT / ".scratch" / "art" / "drafts" / "hd" / "clown-new"

G = 96                 # 그리는 격자(2배 → 192)
CX = 47.5              # 얼굴 가운데 x
EYE_Y = 40
EYE_X = (40, 56)       # 왼눈·오른눈 가운데(격자). 2배 그림의 눈 상자 = make_art_clown_hd.EYES 갱신용
NOSE = (47.5, 47.0, 5.5)
CHIN = 68              # 턱 끝 줄(2배 = 136 = make_art_clown_hd.CHIN_Y)


class Pic:
    def __init__(self, names):
        self.names = names
        self.a = np.full((G, G), -1)
        self.ys, self.xs = np.mgrid[0:G, 0:G].astype(float)

    def put(self, mask, col):
        self.a[mask] = self.names.index(col)

    def px(self, y, x, col):
        if 0 <= y < G and 0 <= x < G:
            self.a[int(y), int(x)] = self.names.index(col)


def edge(mask):
    """mask의 바깥 테두리 1칸(안쪽 칸 중 이웃이 바깥인 칸)."""
    p = np.pad(mask, 1, constant_values=False)
    inner = p[:-2, 1:-1] & p[2:, 1:-1] & p[1:-1, :-2] & p[1:-1, 2:]
    return mask & ~inner


def tri(P, ax, ay, bx0, bx1, by):
    """꼭짓점 (ax, ay), 밑변 y=by에서 x bx0~bx1 인 삼각형."""
    t = (P.ys - ay) / (by - ay)
    inside = (t >= 0) & (t <= 1)
    x0 = ax + (bx0 - ax) * t
    x1 = ax + (bx1 - ax) * t
    return inside & (P.xs >= np.floor(x0)) & (P.xs <= np.ceil(x1))


def face_mask(P):
    y = P.ys
    hw = 16.5 * np.sqrt(np.clip(1 - ((y - 45.5) / 23.5) ** 2, 0, 1))   # 달걀(정수리 22, 턱 68)
    hw += 1.6 * np.exp(-((y - 55) / 6.0) ** 2)                          # 늘어진 볼살
    return (np.abs(P.xs - CX) <= hw) & (y >= 22) & (y <= CHIN)


def draw_body(P):
    """광대 옷(8차, 사용자 "얼굴에 비해 옷 디테일이 아쉬워"): 남색·겨자색 반반 + 마름모(할리퀸) 무늬, 둥근 어깨와 소매 솔기,
    가운데 솔기 위 빨간 방울 단추 2개, 얼룩(헝겊은 뺌). 아래로 갈수록 어둡게."""
    xs, ys = P.xs, P.ys
    ax = np.abs(xs - CX)
    top = 70 + np.clip(ax - 9, 0, None) * 0.32 + (ax / 37.0) ** 6 * 10     # 처진 어깨(목은 평평, 어깨선은 비스듬히, 끝에서 팔로 떨어짐)
    body = (ys >= top) & (ax <= 37)
    left = xs < CX
    # 마름모 무늬: (x/4 + y/5)와 (x/4 − y/5)의 정수 칸 합이 짝수면 무늬 칸
    u = np.floor((xs - CX) / 6.0 + (ys - 70) / 8.0)
    v = np.floor((xs - CX) / 6.0 - (ys - 70) / 8.0)
    dia = ((u + v) % 2 == 0)
    P.put(body & left, "navy")
    P.put(body & left & dia, "navy0")
    P.put(body & ~left, "goldD")                                         # 바랜 겨자색(공포 분위기에 맞게 어둡게)
    P.put(body & ~left & dia, "gold0")
    # 어깨 윗면(전등 쪽) 밝게
    sh = body & (ys < top + 2.5)
    P.put(sh & left, "navy2")
    P.put(sh & ~left, "gold1")
    # 소매 솔기(어깨에서 아래로 휘는 선)와 그 바깥 그늘
    seam = np.abs(ax - (25 + (ys - 78) * 0.25)) < 0.6
    P.put(body & seam & (ys > 77), "bg00")
    arm = body & (ax > 25 + (ys - 78) * 0.25) & (ys > 77)
    P.put(arm & left & ~dia, "navy0")
    P.put(arm & ~left & ~dia, "gold0")
    # 아래로 갈수록 어둡게(모니터 뒤)
    P.put(body & left & (ys > 89), "navy0")
    P.put(body & ~left & (ys > 89), "wood0")
    # 가운데 솔기
    P.put(body & (np.abs(xs - (CX - 0.5)) < 0.6), "bg00")
    # 왼쪽 어깨 기운 헝겊은 사용자 "바느질 자국이랑 저 헝겊같은거도 없애야지"로 통째로 뺌(2026-12-03)
    # 오른쪽 얼룩
    for x, y in ((CX + 12, 84), (CX + 13, 84), (CX + 12, 85), (CX + 18, 88), (CX + 9, 90)):
        P.px(y, x, "wood2")
    # 빨간 방울 단추 2개(가운데 솔기 위)
    for by in (83, 90):
        d = np.hypot(xs - (CX - 0.5), ys - by)
        m = d <= 2.2
        P.put(m, "red1")
        P.put(m & (np.hypot(xs - (CX - 1.3), ys - (by - 0.8)) <= 1.0), "red2")
        P.put(edge(m) & (ys > by), "bg1")
    P.put(edge(body) & (ys < 95), "bg00")


def draw_collar(P, face):
    """주름 칼라 2단(아래 단이 더 넓고 뒤). 주름 하나 = 세로 원통(왼쪽 밝음·오른쪽 어두움), 아래 끝은 둥근 물결."""
    xs, ys = P.xs, P.ys
    for tier, (half, top0, bot0, pw) in ((1, (27, 62, 72, 5)),):         # 8차: 2단 → 1단(작게) — 옷이 보이게
        u = (xs - CX) / half
        top = top0 + 5 * u ** 2
        wob = 0.9 * np.sin((xs - CX) * 0.23 + tier)                       # 주름 폭이 고르지 않게(8차)
        ph = ((xs - CX + wob) / pw) % 1.0                                 # 주름 안 위치 0~1
        bot = bot0 + 3 * u ** 2 + 1.8 * np.sin(ph * np.pi)                 # 주름마다 둥근 아래 끝
        col = (ys >= top) & (ys <= bot) & (np.abs(u) <= 1.0)
        # 9차(사용자 "넥카라 앞에 얼굴이 있는게 부자연스러워"): 칼라를 얼굴 다음에 그려 턱 아래 3줄을 덮음(턱이 칼라 속에 묻힘).
        # 얼굴 중 턱선(65.5) 위는 그대로 보이게 칼라에서 뺌
        col &= ~(face & (ys < 65.5))
        dark = tier == 0
        P.put(col, "red0" if dark else "red1")                              # 공포 분위기: 한 단계 어둡게
        P.put(col & (ph < 0.3), "red1" if dark else "red2")               # 밝은 쪽
        P.put(col & (ph > 0.75), "bg1" if dark else "red0")               # 접힌 그늘
        P.put(col & (ys >= bot - 2.2) & (ys < bot - 1.2), "gray1" if not dark else "gray0")   # 때 탄 테두리 줄
        # 해진 아래 끝: 몇 군데 주름 끝이 짧게 뜯김 + 테두리 줄 끊김·얼룩(8차)
        torn = col & (ys > bot - 2.5) & ((np.abs(xs - (CX - 13)) < 1.5) | (np.abs(xs - (CX + 17)) < 1.5))   # 뜯긴 주름 끝 2군데
        P.a[torn] = -1
        col = col & ~torn
        for x, y in ((CX - 7, 69), (CX - 6, 69), (CX + 9, 71), (CX + 22, 74)):   # 얼룩 몇 점
            if col[int(y), int(x)]:
                P.px(y, x, "wood2")
        P.put(edge(col) & (ys > top + 1), "bg1")


def draw_hair(P, face):
    """6차(사용자 "얼굴만 유지하고 너가 원하는 머리 or 모자 씌워봐. 지금 다 어색해", 2026-12-03, AI가 정함):
    떠돌이 광대의 찌그러진 중절모(볼러) + 모자 밑으로 삐져나온 짧은 빨간 곱슬. 지치고 슬픈 느낌, 볼러는 옛 증권가 신사 모자라 주식 소재와도 맞음.
    머리카락: 모자 챙 아래 양옆(관자놀이~귀 높이)에 작게 붙은 곱슬 뭉치. (1~5차 머리: 포도송이·귀·부스스·날개·양옆 큰 곱슬 — 모두 어색)"""
    xs, ys = P.xs, P.ys
    hair = np.zeros((G, G), bool)
    low = np.zeros((G, G), bool)
    for s in (-1, 1):
        cx, cy = CX + s * 17.5, 35.5
        dx, dy = (xs - cx) * s, ys - cy
        th = np.arctan2(dy, dx)
        bump = 1 + 0.2 * np.abs(np.sin(5.0 * th + 0.4)) * (dx > -2)
        m = np.hypot(dx / 5.5, dy / 7.0) <= bump
        hair |= m
        low |= m & ((dy > 2.5) | (dx < -2))
    hair &= ~face
    P.put(hair, "red1")                                                   # 공포 분위기: 한 단계 어둡게(전 red2·red1·red3)
    P.put(hair & low, "red0")
    P.put(hair & (ys < 32), "red2")
    P.put(edge(hair), "bg1")
    return hair


def draw_hat(P):
    """찌그러진 중절모: 둥근 머리(crown) + 얇은 챙, 오른쪽으로 살짝 기움. 위 전등 빛 → 윗면 밝고 오른쪽·챙 밑 어둡게."""
    xs, ys = P.xs, P.ys
    tilt = 0.07 * (xs - CX)                                               # 오른쪽이 조금 내려감
    yy = ys - tilt
    crown = (np.hypot((xs - (CX + 0.5)) / 15.5, (yy - 26.5) / 13.0) <= 1) & (yy <= 27.5)   # 1차 모자는 작아 얹힌 듯 → 크게·낮게
    crown &= ~((np.abs(xs - (CX + 0.5)) < 1.2) & (yy < 15.0))             # 꼭대기 찌그러진 홈
    brim = np.hypot((xs - (CX + 0.5)) / 23.0, (yy - 28.5) / 2.6) <= 1
    hat = crown | brim
    P.put(hat, "wood2")                                                   # 낡은 갈색(공포 분위기: 회색 → 바랜 갈색)
    P.put(crown & (np.hypot((xs - (CX - 5)) / 7.0, (yy - 18) / 4.0) <= 1), "wood3")   # 윗면 빛
    P.put(crown & ((xs - CX) > 8), "wood0")                              # 오른쪽 그늘
    band = crown & (yy >= 23.5) & (yy <= 27.5)
    P.put(band, "red1")
    P.put(band & (yy < 24.5), "red2")                                   # 띠 윗줄
    P.put(brim & (yy > 28.8), "wood0")                                  # 챙 아랫면
    P.put(brim & (yy <= 28.8) & (xs < CX - 8), "wood3")                 # 챙 왼쪽 윗면 빛
    P.px(17, CX - 0.5, "wood0")
    P.px(16, CX + 1.5, "wood0")                                          # 찌그러진 주름
    P.put(edge(hat), "bg00")
    # 챙 그늘이 이마에
    under = (ys - tilt > 30.5) & (ys - tilt <= 32.5) & (np.abs(xs - CX) < 15)
    return hat, under


def draw_face(P, face):
    xs, ys = P.xs, P.ys
    # 공포 분위기(사용자 2026-12-03, 추천 3개 채택): 핼쑥한 피부 = 바탕을 한 단계 어둡게(cream → cream0), 빛은 cream, 그늘은 gray1
    P.put(face, "cream0")
    P.put(face & (np.hypot((xs - 44) / 9, (ys - 34) / 6) <= 1), "cream")    # 이마 빛(전등)
    # 아래 볼살·턱: 가장자리 쪽 그늘(전등이 위)
    inner2 = face.copy()
    for _ in range(2):
        inner2 = inner2 & ~edge(inner2)
    P.put(face & ~inner2 & (ys > 44), "gray1")
    P.put(face & (ys >= CHIN - 3) & (np.abs(xs - CX) < 9), "gray1")       # 턱 아래
    P.put(edge(face), "gray0")
    # 눈두덩(꺼진 눈가)
    for ex in EYE_X:
        r = np.hypot((xs - ex + 0.5) / 6.5, (ys - EYE_Y) / 4.5)
        P.put(face & (r <= 1.05), "gray1")                                # 퀭한 눈구멍: 바깥 gray1
        P.put(face & (r <= 0.78), "gray0")                                # 안쪽 gray0(눈이 그늘에 묻힘)


def draw_paint(P):
    for ex in EYE_X:
        c = ex - 0.5
        up = tri(P, c, 29, c - 3.5, c + 3.5, 35)                          # 눈 위 삼각형(위로 뾰족)
        dn = tri(P, c, 48, c - 2.5, c + 2.5, 43)                          # 눈 아래 삼각형(아래로 뾰족)
        for m in (up, dn):
            P.put(m, "navy")
            P.put(edge(m), "navy0")
        P.put(up & (P.xs < c - 0.5) & (P.ys > 31), "navy2")               # 위 삼각형 왼쪽 빛


def draw_eyes(P, look=(0, 0)):
    """반쯤 감긴 처진 눈. 눈 안쪽 4방향이 모두 벽색(gray0·navy0·bg00)으로 막혀야 눈 덮개 도구가 안쪽을 찾음."""
    for side, ex in enumerate(EYE_X):
        s = -1 if side == 0 else 1          # 바깥쪽 방향
        # 상대 좌표(바깥쪽 = s 방향). 안쪽 줄: 39(-3..2), 40(-4..3), 41(-3..2) — 왼눈 기준, 오른눈은 좌우 반전
        def X(dx):
            return ex + (dx if s < 0 else -dx - 1)
        rows = {39: range(-3, 3), 40: range(-4, 4), 41: range(-3, 3)}
        for y, r in rows.items():
            for dx in r:
                P.px(y, X(dx), "cream0" if y > 39 else "gray1")           # 흐린 흰자(윗줄은 눈꺼풀 그늘) — 퀭한 눈
        for dx in range(-4, 4):
            P.px(38, X(dx), "gray0")                                       # 윗눈꺼풀 선
        for dx in range(-3, 3):
            P.px(37, X(dx), "gray0")                                       # 무거운 눈꺼풀 접힘(그늘 속)
        P.px(39, X(-4), "gray0")
        P.px(39, X(-5), "gray0")
        P.px(40, X(-5), "gray0")                                           # 바깥 끝이 아래로 처짐
        P.px(39, X(3), "gray0")
        P.px(40, X(4), "gray0")
        P.px(41, X(3), "navy0")
        P.px(41, X(-4), "navy0")
        for dx in range(-3, 3):
            P.px(42, X(dx), "navy0")                                       # 아랫눈꺼풀 = 아래 삼각형 분장 위 선
        # 눈동자 2x2(반쯤 감긴 눈꺼풀에 위가 닿음)
        for y in (39, 40):
            for dx in (-1, 0):
                P.px(y + look[0], ex + dx + look[1], "bg0")
        P.px(43, X(-4), "gray1")                                           # 눈 밑 처진 주름(다크서클)
        P.px(44, X(-3), "gray1")


def draw_nose(P):
    cx, cy, r = NOSE
    xs, ys = P.xs, P.ys
    d = np.hypot(xs - cx, ys - cy)
    m = d <= r
    P.put(m, "red2")
    P.put(m & ((xs - cx) + (ys - cy) > 3.2), "red1")                       # 오른쪽 아래 그늘
    P.put(m & (np.hypot(xs - (cx - 2), ys - (cy - 2)) <= 2.2), "red3")
    P.put(m & (np.hypot(xs - (cx - 2.5), ys - (cy - 2.5)) <= 0.9), "red4")
    P.put(edge(m) & (ys > cy), "red0")
    P.px(cy - 3, cx - 2.5, "cream2")                                       # 반사광 한 점


def draw_mouth(P):
    """아래로 처진 굵은 빨간 입술(칠한 입). m(x) = 입 선 줄."""
    for x in range(38, 58):
        t = (x + 0.5 - CX) / 9.5
        if abs(t) > 1:
            continue
        m = int(round(56 + 3.5 * t * t))
        thick = 2 if abs(t) < 0.7 else 1
        for k in range(1, thick + 1):
            P.px(m - k, x, "red1")                                         # 윗입술(빛 덜 받음)
        P.px(m, x, "bg1" if abs(t) < 0.8 else "red0")                      # 입 선
        for k in range(1, thick + 1):
            P.px(m + k, x, "red3" if (k == 1 and abs(t) < 0.35) else "red2")   # 아랫입술 + 가운데 빛
        P.px(m + thick + 1, x, "cream0")                                   # 아랫입술 밑 그늘
    P.px(55, 47, "red1")
    P.px(55, 48, "red1")                                                   # 윗입술 가운데 살짝 두툼


def draw_smear(P, face):
    """공포 분위기: 흘러내린 눈 아래 분장, 입술 밖으로 번진 립스틱, 분장의 금(얼굴 위에만)."""
    def on(y, x, col):
        if 0 <= y < G and 0 <= x < G and face[int(y), int(x)]:
            P.px(y, x, col)
    for ex in EYE_X:
        c = int(ex - 0.5)
        for dx, y0, n in ((-1, 47, 5), (1, 45, 4), (-2, 46, 2)):          # 아래 삼각형에서 눈물처럼 흐른 줄
            for k in range(n):
                on(y0 + k, c + dx, "navy" if k < n - 1 else "navy0")
    for x, y in ((38, 60), (38, 61), (39, 61), (37, 62), (57, 60), (57, 61), (58, 62), (58, 63)):
        on(y, x, "red1")                                                  # 입꼬리에서 흘러내린 립스틱
    for x, y in ((50, 53), (52, 53), (51, 52), (53, 54), (44, 62), (46, 63)):
        on(y, x, "red0")                                                  # 입술 밖 번진 자국
    for x, y in ((33, 34), (34, 35), (34, 36), (35, 37), (60, 50), (61, 51), (61, 52), (62, 53),
                 (36, 52), (37, 53), (55, 64), (56, 64), (57, 65)):
        on(y, x, "gray0")                                                 # 갈라진 분장 금


def draw(names, look=(0, 0)):
    P = Pic(names)
    face = face_mask(P)
    draw_body(P)
    draw_face(P, face)
    draw_collar(P, face)                           # 9차: 얼굴 다음(턱이 칼라 속으로)
    P.put(face & (P.ys >= 63.5) & (P.ys < 65.5) & (np.abs(P.xs - CX) < 12), "gray1")   # 칼라 바로 위 턱 그늘
    draw_paint(P)
    draw_hair(P, face)                             # 얼굴 옆(얼굴 밖) 짧은 곱슬
    hat, under = draw_hat(P)
    P.put(face & under & ~hat & (P.a == names.index("cream")), "cream0")   # 챙 그늘(분장 칠은 그대로)
    draw_eyes(P, look)
    draw_nose(P)
    draw_mouth(P)
    draw_smear(P, face)
    big = P.a.repeat(2, 0).repeat(2, 1)
    return big


DARK = dict(_DARK, wood3="wood2", wood2="wood0", wood0="bg00", gold1="goldD", goldD="gold0", gold0="bg00")


def dim_of(idx, names, steps=2):
    """불 꺼진 판: 눈동자(bg0)만 빼고 steps칸 어둡게(갈색 모자·금색 옷 포함). 흰 분장은 gray0에서 멈춤."""
    out = idx.copy()
    pupil = names.index("bg0")
    for y, x in zip(*np.nonzero(idx >= 0)):
        if idx[y, x] == pupil:
            continue
        c0 = c = names[idx[y, x]]
        for _ in range(steps):
            c = DARK.get(c, c)
        if c0 in ("cream2", "cream", "cream0", "gray1") and c == "bg00":
            c = "gray0"
        out[y, x] = names.index(c)
    return out


def make_draft(pal):
    OUT.mkdir(parents=True, exist_ok=True)
    names = list(pal)
    new_idle = draw(names)
    new_think = draw(names, look=(0, -2))          # 생각 중: 눈동자가 옆(광대 기준 오른쪽)으로
    # 사용자 "게임 플레이에서 광대가 조명 아래에 있는데 너무 어두워"(2026-12-03): 내 턴의 불 꺼진 판이 2칸이라 옷이 거의 검정
    # → 1칸으로(옛 광대 dim과 비슷한 밝기). 생존 화면 clown-dark는 그대로 3칸
    new_dim = dim_of(new_idle, names, steps=1)
    old = [to_index(read_png(SPR / f"Clown/{k}.png"), pal) for k in ("clown-idle", "clown-thinking", "clown-dim")]
    # 사용자 "승리 화면 광대도 새 그림으로"(2026-12-03): 생존 화면 Result/clown-dark = 불 꺼진 판보다 한 단계 더(3칸) 어둡게.
    # 옛 clown-dark도 평소 그림을 dim보다 한 단계 더 어둡게 한 것이라 같은 규칙
    new_dark = dim_of(new_idle, names, steps=3)
    files = []
    for key, arr in (("clown-idle", new_idle), ("clown-thinking", new_think), ("clown-dim", new_dim), ("clown-dark", new_dark)):
        p = OUT / f"{key}.png"
        write_png(p, to_canvas(arr, pal).rgba())
        files.append(p)
    bg = pal["bg0"].astype(np.uint8)
    sheet = np.tile(bg, (2 * 196, 3 * 196, 1))
    for c, (o, n) in enumerate(zip(old, (new_idle, new_think, new_dim))):
        for r, img in enumerate((o, n)):
            rgba = to_canvas(img, pal).rgba()
            m = rgba[..., 3] > 0
            reg = sheet[r * 196 + 2:r * 196 + 194, c * 196 + 2:c * 196 + 194]
            reg[m] = rgba[..., :3][m]
    write_png(OUT / "clown-new-compare-x3.png", sheet.repeat(3, 0).repeat(3, 1))
    face = (slice(14, 192), slice(4, 188))           # 날개 머리까지 보이게 넓힘
    pair = []
    for img in (old[0], new_idle):
        rgba = to_canvas(img, pal).rgba()[face]
        base = np.tile(bg, (rgba.shape[0], rgba.shape[1], 1))
        m = rgba[..., 3] > 0
        base[m] = rgba[..., :3][m]
        pair.append(base)
    write_png(OUT / "clown-new-face-x4.png", np.concatenate(pair, 1).repeat(4, 0).repeat(4, 1))
    print("팔레트 검사 (32색):")
    return check32(files, pal)


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else ""
    if cmd == "draft":
        sys.exit(0 if make_draft(load_pal()) else 1)
    print(__doc__)

"""Falling Knife 효과음 후보 만들기 (AI 작성 도구, ADR 0003 / sound-feel Grilling Q3·Q7).

외부 소리 파일·모델 없이 numpy로 파형을 계산해 합성한다.
소리마다 후보 A·B·C(톤·감쇠만 다름)를 만들고, 길이·앞 무음·최대 음량을 측정한다.
고르는 것은 사람이 한다(AI는 측정만).

사용법:
    python tools/make_sfx.py <출력 폴더>
    예) python tools/make_sfx.py .scratch/art-sound/candidates
    python tools/make_sfx.py buzz <출력 폴더>   # item-phone 62: 진동음 후보 A·B·C만
    python tools/make_sfx.py voice <출력 폴더>  # clown-voice 136: 광대 목소리 후보 A·B·C만
"""
import os
import sys
import wave

import numpy as np

SR = 44100          # 44.1kHz
SEED = 20261115     # 같은 코드면 같은 소리가 나오게 고정


# ---------- 공통 ----------
def t_axis(seconds):
    return np.arange(int(SR * seconds)) / SR


def smooth_noise(rng, n, width):
    """잡음을 이동평균으로 부드럽게(높은 소리 줄이기)."""
    x = rng.standard_normal(n)
    if width > 1:
        x = np.convolve(x, np.ones(width) / width, mode="same")
    return x


def fade_out(x, ms=5):
    n = min(len(x), int(SR * ms / 1000))
    x = x.copy()
    x[-n:] *= np.linspace(1, 0, n)
    return x


def normalize(x, peak_db):
    return x / (np.max(np.abs(x)) + 1e-12) * (10 ** (peak_db / 20))


def write_wav(path, x):
    data = (np.clip(x, -1, 1) * 32767).astype("<i2").tobytes()
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data)


def measure(x):
    """길이(초), 앞 무음(초, -50 dBFS 미만), 최대 음량(dBFS)."""
    level = np.abs(x)
    above = np.nonzero(level > 10 ** (-50 / 20))[0]
    lead = above[0] / SR if len(above) else len(x) / SR
    peak = 20 * np.log10(np.max(level) + 1e-12)
    return len(x) / SR, lead, peak


# ---------- 충격음 (0.3~0.4초): 하락으로 잔고가 줄 때 ----------
def impact(rng, variant):
    if variant == "A":   # 둔탁: 110→45Hz로 떨어지는 사인 + 짧은 잡음
        t = t_axis(0.35)
        f = 45 + 65 * np.exp(-t * 18)
        body = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 9)
        hit = smooth_noise(rng, len(t), 40) * np.exp(-t * 60) * 0.6
        x = body + hit
    elif variant == "B":  # 더 낮고 무거움: 38Hz 바닥 + 날카로운 첫 타격
        t = t_axis(0.4)
        f = 38 + 50 * np.exp(-t * 14)
        body = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 7)
        sub = np.sin(2 * np.pi * 30 * t) * np.exp(-t * 10) * 0.5
        hit = smooth_noise(rng, len(t), 8) * np.exp(-t * 120) * 0.8
        x = body + sub + hit
    else:                 # C: 책상을 내리치는 느낌(나무 공명 + 잡음)
        t = t_axis(0.3)
        f = 70 + 90 * np.exp(-t * 30)
        body = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t * 14)
        wood = np.sin(2 * np.pi * 180 * t) * np.exp(-t * 35) * 0.35
        hit = smooth_noise(rng, len(t), 20) * np.exp(-t * 80) * 0.7
        x = body + wood + hit
    return normalize(fade_out(x), -3.0)


# ---------- 초침 (0.05~0.08초): 캔들 공개 ----------
def tick(rng, variant):
    if variant == "A":   # 높은 시계 초침
        t = t_axis(0.06)
        x = (np.sin(2 * np.pi * 3200 * t) * 0.5 + np.sin(2 * np.pi * 5400 * t) * 0.3) * np.exp(-t * 160)
        x += rng.standard_normal(len(t)) * np.exp(-t * 400) * 0.3
    elif variant == "B":  # 낮은 나무 "톡"
        t = t_axis(0.07)
        x = (np.sin(2 * np.pi * 1200 * t) + np.sin(2 * np.pi * 1900 * t) * 0.4) * np.exp(-t * 110)
        x += smooth_noise(rng, len(t), 4) * np.exp(-t * 300) * 0.25
    else:                 # C: 기계식 "틱-" (짧은 두 겹)
        t = t_axis(0.08)
        first = np.sin(2 * np.pi * 2600 * t) * np.exp(-t * 220)
        second = np.where(t > 0.018, np.sin(2 * np.pi * 2200 * (t - 0.018)) * np.exp(-(t - 0.018) * 260) * 0.6, 0)
        x = first + second + rng.standard_normal(len(t)) * np.exp(-t * 500) * 0.2
    return normalize(fade_out(x, 3), -9.0)


# ---------- 클릭 (0.03~0.05초): 선택 이동, 아이템 확인·취소 ----------
def click(rng, variant):
    if variant == "A":   # 부드러운 버튼
        t = t_axis(0.04)
        x = np.sin(2 * np.pi * 900 * t) * np.exp(-t * 180)
        x += smooth_noise(rng, len(t), 6) * np.exp(-t * 500) * 0.3
    elif variant == "B":  # 또렷한 스위치
        t = t_axis(0.03)
        x = np.sin(2 * np.pi * 2000 * t) * np.exp(-t * 300)
        x += rng.standard_normal(len(t)) * np.exp(-t * 900) * 0.4
    else:                 # C: 낮고 먹먹한 키
        t = t_axis(0.05)
        x = np.sin(2 * np.pi * 420 * t) * np.exp(-t * 140)
        x += smooth_noise(rng, len(t), 12) * np.exp(-t * 400) * 0.35
    return normalize(fade_out(x, 3), -12.0)


# ---------- 셔플 (0.5~0.8초): 덱 재장전 ----------
def shuffle(rng, variant):
    if variant == "A":
        seconds, n_flicks, width, decay = 0.6, 14, 6, 90
    elif variant == "B":
        seconds, n_flicks, width, decay = 0.7, 22, 10, 120
    else:
        seconds, n_flicks, width, decay = 0.55, 10, 4, 70
    t = t_axis(seconds)
    x = np.zeros(len(t))
    # 카드가 촤라락 넘어가는 작은 소리들: 앞쪽은 빽빽하고 뒤로 갈수록 성기게
    starts = np.sort((np.linspace(0, 1, n_flicks) ** 1.4) * (seconds - 0.08))
    for i, s in enumerate(starts):
        idx = int(s * SR)
        n = int(0.04 * SR)
        seg_t = np.arange(n) / SR
        flick = smooth_noise(rng, n, width) * np.exp(-seg_t * decay) * (0.6 + 0.4 * rng.random())
        end = min(len(x), idx + n)
        x[idx:end] += flick[: end - idx]
    if variant == "C":   # 마지막에 덱을 탁 정리하는 소리
        idx = int((seconds - 0.07) * SR)
        n = len(x) - idx
        seg_t = np.arange(n) / SR
        x[idx:] += np.sin(2 * np.pi * 160 * seg_t) * np.exp(-seg_t * 60) * 1.2
    return normalize(fade_out(x, 8), -6.0)


# ---------- 진동음 (0.45~0.6초): 아이템을 받아 폰이 울릴 때 (item-phone 62) ----------
def buzz(rng, variant):
    def motor(t, hz, rough):
        # 진동 모터: 낮은 톱니파(배음이 많아 "지잉") + 약간의 거친 잡음, 시작·끝을 부드럽게
        saw = 2 * ((t * hz) % 1.0) - 1
        x = saw * 0.6 + np.sin(2 * np.pi * hz * t) * 0.4
        x += smooth_noise(rng, len(t), 6) * rough
        env = np.minimum(1, t / 0.02) * np.minimum(1, (t[-1] - t) / 0.03 + 1e-9)
        return np.convolve(x, np.ones(4) / 4, mode="same") * env
    if variant == "A":   # 한 번 길게 "지이잉" 0.5초, 150Hz
        x = motor(t_axis(0.5), 150, 0.15)
    elif variant == "B":  # 두 번 "지잉 지잉": 0.2초 + 쉼 0.08초 + 0.2초, 170Hz
        on = motor(t_axis(0.2), 170, 0.12)
        x = np.concatenate([on, np.zeros(int(SR * 0.08)), on])
    else:                 # C: 테이블 위에서 떠는 소리(130Hz + 나무 덜컥임 잡음 강하게) 0.55초
        t = t_axis(0.55)
        x = motor(t, 130, 0.35) * (0.75 + 0.25 * np.sign(np.sin(2 * np.pi * 12 * t)))
    # 사용자 고름(2026-11-18): B, "볼륨 반토막" → 처음 -6 dBFS에서 진폭 절반 = -12 dBFS
    # 사용자(2026-11-19): "진동 소리 현재의 75%로" → 진폭 ×0.75 = −12 + 20·log10(0.75) ≈ −14.5 dBFS
    return normalize(fade_out(x), -14.5)


# ---------- 광대 목소리 (0.06~0.1초): 대사 글자마다 (clown-voice 136) ----------
# 사용자(2026-12-03) "광대가 말할 때 나는 소리를 좀 더 낮은 소리로 어울리게" → 클릭음 대신 낮은 웅얼거림 한 토막.
# 게임에서 글자마다 높낮이를 ±5% 흔들어 말처럼 들리게 한다(코드 쪽).
def voice(rng, variant):
    def env(t, attack=0.006):
        # 앞 6ms에 걸쳐 올라옴(딱 소리 없게) → 지수로 줄어듦
        return np.minimum(1, t / attack) * np.exp(-t * 28)
    if variant == "A":   # 낮은 콧소리 "음" 130Hz, 배음 3개
        t = t_axis(0.08)
        x = sum(np.sin(2 * np.pi * 130 * k * t) / k for k in (1, 2, 3))
        x = np.convolve(x, np.ones(8) / 8, mode="same") * env(t)
    elif variant == "B":  # 거친 목소리 "웅" 95Hz 톱니 + 잡음, 먹먹하게
        t = t_axis(0.09)
        saw = 2 * ((t * 95) % 1.0) - 1
        x = saw + smooth_noise(rng, len(t), 10) * 0.25
        x = np.convolve(x, np.ones(14) / 14, mode="same") * env(t)
    elif variant == "C":  # C: 낮게 떨어지는 "웅" 170→120Hz, 둥근 소리
        t = t_axis(0.07)
        f = 170 - 50 * (t / t[-1])
        ph = 2 * np.pi * np.cumsum(f) / SR
        x = (np.sin(ph) + 0.35 * np.sin(2 * ph)) * env(t, 0.004)
    # 2026-12-03 사용자(B를 듣고) "약간 에코가 있는 느낌. 조금 더 둔탁했으면" → 꼬리를 짧게(빨리 줄어듦), 높은 소리를 더 깎음
    elif variant == "D":  # B를 짧고 먹먹하게: 95Hz 톱니, 0.06초, 감쇠 ×2.5, 이동평균 2번(높은 소리 더 깎음)
        t = t_axis(0.06)
        saw = 2 * ((t * 95) % 1.0) - 1
        x = saw + smooth_noise(rng, len(t), 16) * 0.15
        for _ in range(2):
            x = np.convolve(x, np.ones(24) / 24, mode="same")
        x = x * np.minimum(1, t / 0.005) * np.exp(-t * 70)
    elif variant == "F":  # 사용자 "B와 D 사이, 높이는 B에 가깝게": 0.075초, 감쇠 48(B 28·D 70 사이), 높은 소리는 B보다 조금만 더 깎음(이동평균 18 한 번)
        t = t_axis(0.075)
        saw = 2 * ((t * 95) % 1.0) - 1
        x = saw + smooth_noise(rng, len(t), 12) * 0.2
        x = np.convolve(x, np.ones(18) / 18, mode="same")
        x = x * np.minimum(1, t / 0.005) * np.exp(-t * 48)
    else:                 # E: 더 둔탁하게 "둥" 80Hz, 0.05초, 사인 위주 + 약한 톱니, 감쇠 ×3.5
        t = t_axis(0.05)
        saw = 2 * ((t * 80) % 1.0) - 1
        x = np.sin(2 * np.pi * 80 * t) + saw * 0.35
        x = np.convolve(x, np.ones(40) / 40, mode="same")
        x = x * np.minimum(1, t / 0.004) * np.exp(-t * 100)
    return normalize(fade_out(x, 6 if variant in "DEF" else 8), -12.0)


SOUNDS = [
    ("impact", impact, (0.3, 0.4)),
    ("tick", tick, (0.05, 0.08)),
    ("click", click, (0.03, 0.05)),
    ("shuffle", shuffle, (0.5, 0.8)),
]


def main():
    # item-phone 62: "buzz <출력 폴더>"면 진동음 후보만(기존 4종 후보 파일은 건드리지 않음)
    # clown-voice 136: "voice <출력 폴더>"면 광대 목소리 후보만
    only = sys.argv[1] if len(sys.argv) > 1 and sys.argv[1] in ("buzz", "voice") else None
    args = sys.argv[2:] if only else sys.argv[1:]
    out = args[0] if args else os.path.join(".scratch", "art-sound", "candidates")
    os.makedirs(out, exist_ok=True)
    rng = np.random.default_rng(SEED)
    rows = []
    if only == "buzz":
        sounds = [("buzz", buzz, (0.45, 0.6))]
    elif only == "voice":
        sounds = [("voice", voice, (0.05, 0.1))]
    else:
        sounds = SOUNDS
    for name, make, (lo, hi) in sounds:
        for v in ("ABCDEF" if name == "voice" else "ABC"):
            x = make(rng, v)
            path = os.path.join(out, f"{name}-{v}.wav")
            write_wav(path, x)
            length, lead, peak = measure(x)
            ok = "OK" if lo <= length + 1e-9 and length <= hi + 1e-9 else "범위 밖"
            rows.append(f"| {name}-{v}.wav | {length:.3f} | {lo}~{hi} | {ok} | {lead * 1000:.1f} | {peak:.1f} |")
    table = "\n".join([
        "| 파일 | 길이(초) | 정한 범위 | 범위 | 앞 무음(ms, -50dBFS 미만) | 최대(dBFS) |",
        "|---|---|---|---|---|---|",
        *rows,
    ])
    with open(os.path.join(out, "measurements.md"), "w", encoding="utf-8") as f:
        f.write("# 효과음 후보 측정표 (tools/make_sfx.py)\n\n" + table + "\n")
    print(table)


if __name__ == "__main__":
    main()

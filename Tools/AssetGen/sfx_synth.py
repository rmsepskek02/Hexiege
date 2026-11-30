# -*- coding: utf-8 -*-
"""
sfx_synth.py — 효과음 3종을 numpy 로 "절차적으로"(=녹음 없이 수학 공식으로) 만든다.

무엇을 만드는가 (「BRIEF」 = 2026-11-29 시험 때 asset-prompt-crafter 가 준 표현 사양 브리프. 원본은 저장소에 없고
핵심 사양은 Assets/_Project/Docs/_Tasks/2026-11-29/10_47_procedural-asset-trial/Plan.md 4-2절에 있다):
  - sfx_ui_button_click.wav     : UI 버튼 클릭 (소리 구간 ≈0.09초)
  - sfx_gun_medium_attack.wav   : 옛 화약총 한 발 (소리 구간 ≈0.30초, 파일 길이 ≤0.40초)
  - sfx_blade_medium_attack.wav : 긴 날 휘두름 + 금속 울림 (소리 구간 ≈0.38초, 파일 길이 ≤0.45초)

초보자를 위한 기본 개념:
  - 디지털 소리 = 1초에 44100번 찍은 "공기 압력" 숫자 배열(샘플). 값 범위 -1.0 ~ +1.0.
  - 한 소리를 여러 "층(layer)"으로 나눠 만든 뒤 더한다. 예) 총소리 = 딱(크랙) + 펑(몸통) + 쿵(저음) + 꼬리.
  - 엔벨로프(envelope) = 시간에 따라 소리 크기를 바꾸는 곡선. 여기서는 주로 지수 감쇠 exp(-t/τ) 를 쓴다.
    τ(타우)는 "크기가 약 37%(−8.7dB)로 줄어드는 데 걸리는 시간"이다. τ가 클수록 여운이 길다.
  - 필터 = 특정 높이(주파수)의 소리만 통과시키는 장치. HPF(고역 통과)는 높은 소리만, LPF(저역 통과)는 낮은 소리만,
    밴드패스는 가운데 구간만 남긴다. scipy 가 없으므로 아래에서 numpy 로 직접 구현했다.
  - dB(데시벨) = 크기를 로그로 표현한 값. −6dB ≈ 절반 크기, −20dB = 1/10 크기.

최종 크기 기준 (Unity 쪽 보정 도구 SfxNormalizeCore.cs 와 같은 정의):
  - 「체감 크기」 = 가장 시끄러운 50ms 구간의 RMS(제곱평균제곱근) → −26dB 에 맞춘다.
  - 피크(가장 큰 샘플 절댓값) ≤ −1dBFS.
  - 소리 시작 앞 5ms, 소리 끝 뒤 30ms 만 남기고 자르며, 마지막 10ms 는 0 으로 페이드아웃.
  두 목표(RMS −26, 피크 ≤ −1)를 동시에 만족하도록, 필요하면 "소프트 리미터"로 튀는 피크만 부드럽게 눌러 준다.

실행 방법 (Windows 는 `python`, macOS/Linux 는 환경에 따라 `python3`):
  python Tools/AssetGen/sfx_synth.py                       → 현재 폴더의 ./assetgen_out/ 에 wav 3개
  python Tools/AssetGen/sfx_synth.py --out D:/tmp/sfx      → 지정한 폴더에 wav 3개
  만든 뒤에는 sfx_measure.py 로 파일 자체를 다시 재서 기준(−26dB · 피크 ≤ −1dBFS · 길이)을 확인한다.

의존성: Python 3.9 이상 · numpy   (설치: python -m pip install pillow numpy — Pillow 는 sfx_measure.py 가 쓴다)
  wav 저장은 파이썬 표준 wave 모듈을 쓴다. scipy 등 다른 오디오 라이브러리는 쓰지 않는다.
  biquad · svf 필터는 샘플마다 파이썬 반복문을 돌기 때문에 몇 초 걸린다(정상).

출력 폴더 주의:
  - 기본값은 「명령을 실행한 현재 폴더」 아래 assetgen_out/ 이다. 저장소 Assets/ 에 바로 쓰지 않도록 일부러 이렇게 정했다.
    결과를 듣고 측정한 뒤 필요한 파일만 직접 Assets/_Project/Audio/SFX/... 로 옮긴다
    (이미 있는 파일을 덮어쓸 때 .meta 는 그대로 두어야 GUID 와 임포트 설정이 유지된다).
  - 저장소 루트에서 실행하면 루트에 assetgen_out/ 이 생기고 git status 에 '추적 안 됨'으로 보인다. 다 쓰면 지운다.

재현성 (중요):
  - 잡음은 난수로 만든다. 아래 RNG 의 씨앗(SEED)을 고정해 두었기 때문에 매번 같은 소리가 나온다.
  - 난수는 「클릭 → 총 → 칼」 순서로 한 줄로 이어서 꺼내 쓴다. 그래서 순서를 바꾸거나 일부만 만들면
    뒤 소리의 잡음이 달라진다 → 이 스크립트는 일부러 「하나만 만들기」 옵션을 두지 않고 항상 3개를 순서대로 만든다.
  - 새 소리를 추가할 때는 main() 의 jobs 목록 「맨 뒤」에 붙인다. 앞이나 중간에 끼우면 기존 소리가 바뀐다.
  - 2026-11-29 확인: Python 3.13 · numpy 2.5.3 에서 커밋 ce1cd2f 의 wav 3개와 sha256 까지 같았다.
    다른 numpy 버전/OS 에서는 부동소수점 끝자리 차이로 일부 샘플이 1 단위 다를 수 있다(확인 안 함).
"""
import argparse
import wave
from pathlib import Path
import numpy as np

SR = 44100                    # 샘플레이트(초당 샘플 수). 보정 도구가 요구하는 값과 같다.
TARGET_RMS_DB = -26.0         # 목표 체감 크기(dB)
PEAK_CEIL_DBFS = -1.0         # 피크 상한(dBFS)
PEAK_SAFE_DBFS = -1.05        # 16bit 반올림 오차를 감안해 실제로는 조금 더 낮게 맞춘다
THRESH_DB = -40.0             # 「소리 구간」 판정: 피크 대비 −40dB 보다 큰 샘플
LEAD_MS, TAIL_MS, FADE_MS = 5.0, 30.0, 10.0  # 앞 여유 · 뒤 여유 · 끝 페이드 (보정 도구 상수와 같다)
WIN_MS = 50.0                 # 체감 크기 측정 창 길이

# 같은 결과가 매번 나오도록(재현 가능) 난수 씨앗을 고정한다. 이 숫자를 바꾸면 모든 잡음 층이 달라진다.
SEED = 20261129
RNG = np.random.default_rng(SEED)


# ───────────────────────────── 기본 도구 ─────────────────────────────

def db(x):
    """dB 값을 선형 배율로 바꾼다. 예: db(-6) ≈ 0.5"""
    return 10.0 ** (x / 20.0)


def to_db(x):
    """선형 크기를 dB 로 바꾼다(0 이하는 −200 으로 표시)."""
    return 20.0 * np.log10(x) if x > 0 else -200.0


def tvec(n):
    """샘플 n 개짜리 시간 축(초)."""
    return np.arange(n) / SR


def place(buf, layer, start_s):
    """layer(짧은 배열)를 buf(전체 배열)의 start_s 초 위치부터 더한다. 넘치는 부분은 잘린다."""
    i0 = int(round(start_s * SR))
    n = min(len(layer), len(buf) - i0)
    if n > 0:
        buf[i0:i0 + n] += layer[:n]


def norm_peak(x):
    """층 하나를 피크 1.0 으로 맞춘다. 이후 레벨(dB)을 곱하면 '층 사이 상대 크기'가 사양대로 된다."""
    p = np.max(np.abs(x))
    return x / p if p > 0 else x


def exp_env(n, tau, attack_s=0.0):
    """
    지수 감쇠 엔벨로프. 시작 attack_s 초 동안은 0→1 로 직선 상승(어택), 그 뒤 exp(-t/τ) 로 감쇠.
    어택이 0 이면 첫 샘플부터 최대 크기 → '딱' 하는 날카로운 시작.
    """
    t = tvec(n)
    env = np.exp(-np.maximum(t - attack_s, 0.0) / tau)
    if attack_s > 0:
        a = int(attack_s * SR)
        env[:a] *= np.linspace(0.0, 1.0, a, endpoint=False)
    return env


def sweep_sine(n, f0, f1, sweep_s, kind="sine"):
    """
    주파수가 f0 → f1 로 sweep_s 초 동안 (지수적으로) 미끄러지는 음. 그 뒤엔 f1 유지.
    위상 = 주파수의 누적합. 주파수를 바로 sin(2πft) 에 넣으면 소리가 찢어지므로 반드시 누적해야 한다.
    kind="tri" 이면 삼각파(사인보다 조금 더 밝은, 홀수 배음이 섞인 소리).
    """
    t = tvec(n)
    k = np.clip(t / sweep_s, 0.0, 1.0)
    f = f0 * (f1 / f0) ** k
    phase = 2 * np.pi * np.cumsum(f) / SR
    if kind == "tri":
        return (2 / np.pi) * np.arcsin(np.sin(phase))
    return np.sin(phase)


def white(n):
    """흰잡음: 모든 높이의 소리가 같은 세기로 섞인 '쉬—' 소리."""
    return RNG.uniform(-1.0, 1.0, n)


def pink(n):
    """
    핑크잡음: 높은 소리일수록 약해지는(1/f) 잡음. 흰잡음보다 묵직하고 자연스러운 '쏴—'.
    FFT(소리를 높이별로 분해) → 높이별 세기를 1/√f 배 → 역FFT 로 만든다.
    """
    spec = np.fft.rfft(white(n))
    f = np.fft.rfftfreq(n, 1.0 / SR)
    f[0] = f[1]
    spec /= np.sqrt(f)
    return norm_peak(np.fft.irfft(spec, n))


def fft_band(x, lo=None, hi=None, slope_oct=0.25):
    """
    FFT 기반 대역 필터(고정 필터용). lo 아래·hi 위를 부드럽게(slope_oct 옥타브에 걸쳐) 깎는다.
    잘라내는 경계가 칼같으면 '울림(링잉)'이 생기므로 옥타브 단위 코사인 경사를 준다.
    주의: FFT 필터는 신호 전체를 한 번에 보므로, 짧은 잡음 조각에만 쓴다(시간 위치가 번지지 않게 조각 길이를 짧게).
    """
    n = len(x)
    spec = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1.0 / SR)
    g = np.ones_like(f)
    with np.errstate(divide="ignore"):
        lf = np.log2(np.maximum(f, 1e-9))
    if lo is not None:
        z = np.clip((lf - (np.log2(lo) - slope_oct)) / slope_oct, 0, 1)
        g *= 0.5 - 0.5 * np.cos(np.pi * z)
    if hi is not None:
        z = np.clip(((np.log2(hi) + slope_oct) - lf) / slope_oct, 0, 1)
        g *= 0.5 - 0.5 * np.cos(np.pi * z)
    return np.fft.irfft(spec * g, n)


def biquad(x, kind, fc, q=0.7071):
    """
    biquad(2차 IIR) 필터 직접 구현 — RBJ "Audio EQ Cookbook" 공식.
    IIR 필터는 '과거 출력'을 다시 써서 계산하므로(되먹임) 시간 위치가 번지지 않는다 → 트랜지언트(딱)에 적합.
    kind: "hp"(고역 통과) / "lp"(저역 통과).
    """
    w0 = 2 * np.pi * fc / SR
    cw, sw = np.cos(w0), np.sin(w0)
    alpha = sw / (2 * q)
    if kind == "lp":
        b0, b1, b2 = (1 - cw) / 2, 1 - cw, (1 - cw) / 2
    elif kind == "hp":
        b0, b1, b2 = (1 + cw) / 2, -(1 + cw), (1 + cw) / 2
    else:
        raise ValueError(kind)
    a0, a1, a2 = 1 + alpha, -2 * cw, 1 - alpha
    b0, b1, b2, a1, a2 = b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0
    y = np.zeros_like(x)
    x1 = x2 = y1 = y2 = 0.0
    for i in range(len(x)):          # 샘플마다 차례로 계산(되먹임 때문에 벡터화 불가)
        xi = x[i]
        yi = b0 * xi + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        x2, x1, y2, y1 = x1, xi, y1, yi
        y[i] = yi
    return y


def svf_bandpass_sweep(x, fc_curve, q):
    """
    중심 주파수가 시간에 따라 움직이는 밴드패스(상태변수 필터, TPT/Zavalishin 방식).
    휘두름 '휙' 소리는 잡음의 '가장 잘 들리는 높이'가 낮→높으로 미끄러지면서 생긴다.
    fc_curve: 샘플마다의 중심 주파수 배열.
    """
    y = np.zeros_like(x)
    ic1 = ic2 = 0.0
    k = 1.0 / q
    for i in range(len(x)):
        g = np.tan(np.pi * fc_curve[i] / SR)
        a1 = 1.0 / (1.0 + g * (g + k))
        a2 = g * a1
        a3 = g * a2
        v3 = x[i] - ic2
        v1 = a1 * ic1 + a2 * v3
        v2 = ic2 + a2 * ic1 + a3 * v3
        ic1 = 2 * v1 - ic1
        ic2 = 2 * v2 - ic2
        y[i] = v1 * k          # k 를 곱하면 중심 주파수에서 이득이 1 이 된다(밴드패스 정규화)
    return y


# ───────────────────────────── 측정 · 마감 ─────────────────────────────

def max_window_rms(x):
    """보정 도구와 같은 정의: 50ms 창을 한 샘플씩 밀며 잰 RMS 의 최댓값(선형)."""
    w = int(round(SR * WIN_MS / 1000.0))
    w = min(w, len(x))
    c = np.concatenate([[0.0], np.cumsum(x.astype(np.float64) ** 2)])
    sums = c[w:] - c[:-w]
    return float(np.sqrt(max(sums.max(), 0.0) / w))


def sound_range(x):
    """피크 대비 −40dB 보다 큰 첫·마지막 샘플 위치(보정 도구 FindSoundRange 와 같은 정의)."""
    p = np.max(np.abs(x))
    th = p * db(THRESH_DB)
    idx = np.nonzero(np.abs(x) > th)[0]
    return int(idx[0]), int(idx[-1])


def soft_limit(x, ceil):
    """
    소프트 리미터: |x| 가 무릎(knee = 상한의 70%)을 넘는 부분만 tanh 곡선으로 부드럽게 눌러
    어떤 값도 상한(ceil)을 넘지 못하게 한다. 무릎 아래(대부분의 소리)는 전혀 바뀌지 않는다.
    하드 클립(칼같이 자르기)보다 '지직' 왜곡이 훨씬 적다.
    """
    knee = 0.7 * ceil
    a = np.abs(x)
    over = a > knee
    out = x.copy()
    room = ceil - knee
    out[over] = np.sign(x[over]) * (knee + room * np.tanh((a[over] - knee) / room))
    return out


def finalize(x):
    """
    1) 체감 크기를 −26dB 로 맞추고, 피크가 상한을 넘으면 소프트 리미터 → 다시 맞추기를 반복.
    2) 소리 앞 5ms · 뒤 30ms 만 남기고 자르기, 끝 10ms 페이드아웃.
    3) 16bit 정수로 반올림.
    반환: (int16 배열, 리미터를 몇 번 썼는지)
    """
    ceil = db(PEAK_SAFE_DBFS)
    y = x.copy()
    limited = 0
    for _ in range(40):
        y = y * (db(TARGET_RMS_DB) / max_window_rms(y))
        if np.max(np.abs(y)) <= ceil:
            break
        y = soft_limit(y, ceil)
        limited += 1
        # 리미터가 RMS 를 조금 깎았으므로 다음 반복에서 다시 키운다. 차이가 0.02dB 안이면 종료.
        if abs(to_db(max_window_rms(y)) - TARGET_RMS_DB) < 0.02:
            break
    first, last = sound_range(y)
    a = max(0, first - int(round(LEAD_MS * SR / 1000)))
    b = min(len(y), last + 1 + int(round(TAIL_MS * SR / 1000)))
    y = y[a:b].copy()
    nf = int(round(FADE_MS * SR / 1000))
    # 보정 도구 ApplyFadeOut 과 같은 직선 페이드: 마지막 샘플이 정확히 0 이 된다.
    y[-nf:] *= (nf - 1 - np.arange(nf)) / nf
    q = np.round(y * 32768.0)
    lim = np.floor(db(PEAK_CEIL_DBFS) * 32768.0)
    q = np.clip(q, -lim, lim).astype(np.int16)
    return q, limited


def write_wav(path, pcm):
    """모노 · 44100Hz · 16bit PCM wav 로 저장(파이썬 표준 wave 모듈)."""
    # wave.open 은 파이썬 버전에 따라 Path 객체를 못 받으므로 문자열로 바꿔 넘긴다.
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


# ───────────────────────────── 소리 1: UI 클릭 ─────────────────────────────

def make_click():
    """
    UI 버튼 클릭(경쾌하고 아주 짧게). 층 3개:
      ① 트랜지언트: 흰잡음 1.5ms, 2kHz 고역 통과, 레벨 1.0 — '틱' 하는 첫 순간
      ② 몸통: 삼각파 1800→1200Hz 25ms 하강, τ 18ms, −3dB — '똑' 하는 음정감
      ③ 밝기: 3.6kHz 사인 12ms 감쇠, −12dB — 반짝이는 윗부분
    마지막에 600Hz 고역 통과를 두 번 걸어 300Hz 미만(웅웅거림)을 확실히 없앤다.
    """
    n = int(0.16 * SR)
    out = np.zeros(n)
    # ① 트랜지언트
    m = int(0.0015 * SR)
    burst = white(m) * np.hanning(m * 2)[m:] ** 0.5         # 1.5ms 동안 빠르게 줄어드는 잡음
    burst = biquad(np.concatenate([burst, np.zeros(200)]), "hp", 2000.0)
    place(out, norm_peak(burst) * db(0.0), 0.0)
    # ② 몸통 (어택 0.8ms — 사양 0~1ms)
    # 튜닝(2차): 사양 τ 18ms 로는 층 합산 피크 때문에 소리 구간이 0.066초로 짧아 τ 를 24ms 로 늘림(목표 ≈0.09초)
    body = sweep_sine(n, 1800.0, 1200.0, 0.025, kind="tri") * exp_env(n, 0.024, attack_s=0.0008)
    place(out, norm_peak(body) * db(-3.0), 0.0)
    # ③ 밝기 (12ms 지수 감쇠 = τ 12ms)
    bright = np.sin(2 * np.pi * 3600.0 * tvec(n)) * exp_env(n, 0.012, attack_s=0.0005)
    place(out, norm_peak(bright) * db(-12.0), 0.0)
    out = biquad(biquad(out, "hp", 600.0), "hp", 600.0)
    return np.concatenate([np.zeros(int(0.005 * SR)), out])   # 앞 5ms 여유(마감 단계가 다시 맞춘다)


# ───────────────────────────── 소리 2: 화약총 한 발 ─────────────────────────────

def make_gun():
    """
    옛 화약총 한 발(카툰 + 묵직). 층 6개 (BRIEF 2절 순서):
      ① 크랙 0ms: 흰잡음 3ms 후 τ 8ms 감쇠, 1.5kHz 고역 통과, 레벨 1.0 — 날카로운 '탕'의 앞머리
      ② 화약 몸통 1ms: 핑크잡음 150~1200Hz, τ 45ms, ~140ms 에서 끊김, −3dB — '펑' 하는 폭발 덩어리
      ③ 저음 쿵 0ms: 사인 160→70Hz 60ms 하강, τ 50ms, −4dB, tanh 소프트클립(drive 2) — 묵직한 가슴 울림
      ④ 금속 울림 2ms: 2.3k·3.1kHz 사인, τ 60ms, −24dB — 총신의 쇳소리
      ⑤ 짧은 꼬리 10ms: 300~3000Hz 잡음, τ 90ms, −18dB — 주변으로 퍼지는 여운
      ⑥ 초기 반사 18ms·35ms: (①~④의 합)을 2kHz 저역 통과한 복제, −14dB·−20dB — 벽에 한 번 튕긴 느낌
    """
    n = int(0.45 * SR)
    dry = np.zeros(n)
    # ① 크랙
    m = int(0.040 * SR)
    env = exp_env(m, 0.008)
    env[:int(0.003 * SR)] = 1.0                               # 처음 3ms 는 최대 크기 유지(버스트)
    crack = biquad(white(m) * env, "hp", 1500.0)
    place(dry, norm_peak(crack) * db(0.0), 0.0)
    # ② 화약 몸통
    m = int(0.150 * SR)
    env = exp_env(m, 0.045, attack_s=0.001)
    cut = int(0.120 * SR)                                     # 120~140ms 사이를 코사인으로 0 까지 내려 '끊기'
    k = np.clip((np.arange(m) - cut) / (0.020 * SR), 0, 1)
    env *= 0.5 + 0.5 * np.cos(np.pi * k)
    powder = fft_band(pink(m), lo=150.0, hi=1200.0) * env
    place(dry, norm_peak(powder) * db(-3.0), 0.001)
    # ③ 저음 쿵 (소프트클립으로 살짝 찌그러뜨려 '퍽'한 질감)
    m = int(0.300 * SR)
    thump = sweep_sine(m, 160.0, 70.0, 0.060) * exp_env(m, 0.050, attack_s=0.0015)
    thump = np.tanh(2.0 * thump) / np.tanh(2.0)
    place(dry, norm_peak(thump) * db(-4.0), 0.0)
    # ④ 금속 울림
    m = int(0.300 * SR)
    t = tvec(m)
    ring = (np.sin(2 * np.pi * 2300.0 * t) + 0.8 * np.sin(2 * np.pi * 3100.0 * t + 1.0)) * exp_env(m, 0.060, 0.001)
    place(dry, norm_peak(ring) * db(-24.0), 0.002)
    # ⑥ 초기 반사 (지금까지의 '직접음'을 복제 — 꼬리 넣기 전에 만든다)
    refl_src = biquad(dry.copy(), "lp", 2000.0)
    out = dry.copy()
    place(out, refl_src * db(-14.0), 0.018)
    place(out, refl_src * db(-20.0), 0.035)
    # ⑤ 짧은 꼬리
    m = int(0.400 * SR)
    # 튜닝(2차): 사양 τ 90ms 로는 소리 구간 0.242초 → 목표 ≈0.30초에 맞추려 τ 를 140ms 로 늘림(3차 조정: 115ms 는 0.260초)
    tail = fft_band(white(m), lo=300.0, hi=3000.0) * exp_env(m, 0.140, attack_s=0.004)
    place(out, norm_peak(tail) * db(-18.0), 0.010)
    return np.concatenate([np.zeros(int(0.005 * SR)), out])


# ───────────────────────────── 소리 3: 긴 날 휘두름 + 베기 ─────────────────────────────

def make_blade():
    """
    창 찌르기 / 장검 베기 공용(중립, 금속 울림 조금 더). 타격 신호 시점에 재생되므로 피크가 빨리 와야 한다.
      ① 휘두름 바람 0ms: 흰잡음 → 밴드패스(Q 1.5), 중심 900→3500Hz 120ms 스윕.
         어택 20ms · 피크 ≈35ms · ≈100ms 에 끝, 레벨 1.0 — '휙'
      ② 접촉 트랜지언트 45ms: 흰잡음 2ms, 2kHz 고역 통과, −3dB — 날이 닿는 '챙'의 순간
      ③ 금속 울림 45ms: 기본 1250Hz + 배음 ×2.76 · ×5.40 · ×8.93 · ×13.34, τ 95·70·50·35·25ms, −10dB
         (배수 1 : 2.76 : 5.40 : 8.93 : 13.34 는 '양끝이 자유로운 금속 막대'의 고유 진동 비율 → 금속성 울림.
          BRIEF 는 배음 3개에 τ 5개를 적었는데, 5번째 τ(25ms)를 이 비율의 다음 배음 ×13.34 에 배정했다 — 해석)
      ④ 저음 쿵 45ms: 사인 220→120Hz 40ms 하강, −12dB — 무게감
    """
    n = int(0.50 * SR)
    out = np.zeros(n)
    # ① 휘두름 바람: 엔벨로프는 0→20ms 상승, 20~35ms 정점 근처, 35→100ms 하강(코사인)
    m = int(0.110 * SR)
    t = tvec(m)
    fc = 900.0 * (3500.0 / 900.0) ** np.clip(t / 0.120, 0, 1)
    whoosh = svf_bandpass_sweep(white(m), fc, 1.5)
    env = np.interp(t, [0.0, 0.020, 0.035, 0.100, 0.110], [0.0, 0.85, 1.0, 0.0, 0.0])
    env = env ** 1.5                                          # 곡선을 살짝 오목하게 → 정점이 더 또렷
    place(out, norm_peak(whoosh * env) * db(0.0), 0.0)
    # ② 접촉 트랜지언트
    m = int(0.012 * SR)
    env = exp_env(m, 0.003)
    env[:int(0.002 * SR)] = 1.0
    click = biquad(white(m) * env, "hp", 2000.0)
    place(out, norm_peak(click) * db(-3.0), 0.045)
    # ③ 금속 울림 (배음마다 다른 τ — 높은 배음일수록 빨리 사라져 끝으로 갈수록 '웅—' 하는 기본음만 남는다)
    m = int(0.45 * SR)
    t = tvec(m)
    ratios = [1.0, 2.76, 5.40, 8.93, 13.34]
    # 튜닝(2차): 사양 τ 95ms·배음 비중 그대로면 기본음이 층 피크보다 훨씬 작아져 소리 구간 0.294초 →
    #   기본음 비중을 키우고(배음 비중 축소) 기본음 τ 를 늘려 목표 ≈0.38초에 맞춤
    taus = [0.120, 0.070, 0.050, 0.035, 0.025]
    amps = [1.0, 0.5, 0.3, 0.2, 0.1]
    ring = np.zeros(m)
    for r, tau, a in zip(ratios, taus, amps):
        ring += a * np.sin(2 * np.pi * 1250.0 * r * t + r) * exp_env(m, tau, attack_s=0.0005)
    place(out, norm_peak(ring) * db(-10.0), 0.045)
    # ④ 저음 쿵
    m = int(0.150 * SR)
    thump = sweep_sine(m, 220.0, 120.0, 0.040) * exp_env(m, 0.030, attack_s=0.001)
    place(out, norm_peak(thump) * db(-12.0), 0.045)
    return np.concatenate([np.zeros(int(0.005 * SR)), out])


def main():
    """명령줄에서 출력 폴더를 받아 효과음 3개를 정해진 순서로 만들고 wav 로 저장한다."""
    ap = argparse.ArgumentParser(description="효과음 wav(44.1kHz 16bit 모노)를 수학 공식으로 합성한다.")
    ap.add_argument("--out", "-o", type=Path, default=Path("assetgen_out"),
                    help="출력 폴더(기본: 현재 폴더 기준 ./assetgen_out). 없으면 만든다.")
    args = ap.parse_args()
    outdir = args.out.resolve()
    outdir.mkdir(parents=True, exist_ok=True)
    print(f"출력 폴더: {outdir}")
    # 순서 = 난수 소비 순서. 바꾸지 말 것(머리 주석 「재현성」 참고). 새 소리는 맨 뒤에 추가.
    jobs = [("sfx_ui_button_click.wav", make_click),
            ("sfx_gun_medium_attack.wav", make_gun),
            ("sfx_blade_medium_attack.wav", make_blade)]
    for name, fn in jobs:
        pcm, limited = finalize(fn())
        write_wav(outdir / name, pcm)
        print(f"{name}: samples={len(pcm)} limiter_passes={limited}")


if __name__ == "__main__":
    main()

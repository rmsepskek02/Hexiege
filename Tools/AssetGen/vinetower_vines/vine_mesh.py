# -*- coding: utf-8 -*-
"""
vine_mesh.py — 가시 덩굴 정적 모델 3종(A · B · C)과 색 텍스처를 계산식으로 만드는 모듈. 직접 실행하지 않고 render.py 가 불러 쓴다.

만드는 것:
  A 내리꽂기  : 굵고 끝이 갈고리처럼 굽은 줄기 (삼각형 234개)
  B 움켜쥐기  : 가는 줄기 두 가닥이 꼬인 초승달 모양 (삼각형 375개)
  C 채찍 연타 : 가늘고 S자로 휜 줄기 + 잎 5장 (삼각형 286개)
  D 잔가시    : 짧고 살짝 휜 가시 1개 (삼각형 40개) — 덩굴 탑 기본 공격용. build_small_thorns.py 가 쓴다

초보자를 위한 기본 개념:
  - 줄기 = 「중심선(curve)을 따라 원을 늘어놓고 이어 붙인 관(tube)」이다. 위로 갈수록 원이 작아져 끝이 뾰족해진다.
  - 가시(thorn) = 줄기 겉에 붙인 삼각뿔, 잎(leaf) = 가운데가 살짝 솟은 마름모.
  - 좌표는 Unity 기준이다: 원점 = 밑동 중심, +Y = 위, +Z = 맞은 유닛 쪽. 높이는 약 1이라 크기는 파티클에서 정한다.
  - 텍스처 한 장(128×128)을 세 칸으로 나눠 쓴다: 왼쪽 = 줄기(아래 갈색 → 위 초록), 가운데 = 가시, 오른쪽 = 잎.

난수는 build() 안의 seed 로 고정돼 있어 매번 같은 모델이 나온다.
의존성: numpy · Pillow
"""
import numpy as np
from PIL import Image

STYLE = {  # 줄기 아래색(lo) · 위색(hi) · 가시색 · 잎색 (0~255). 초록·갈색 자연색이고 팀 색은 없다
    'A': dict(lo=(92, 66, 38), hi=(104, 142, 52), thorn=(206, 178, 122), leaf=(120, 160, 60)),
    'B': dict(lo=(98, 64, 40), hi=(122, 118, 54), thorn=(236, 188, 120), leaf=(96, 120, 48)),
    'C': dict(lo=(84, 80, 36), hi=(122, 178, 58), thorn=(196, 160, 98), leaf=(140, 196, 70)),
    'D': dict(lo=(92, 74, 36), hi=(196, 208, 104), thorn=(226, 206, 150), leaf=(120, 160, 60)),
}


def curve(kind, t):
    """줄기 중심선. t=0 밑동 → 1 끝. (x, y, z)"""
    if kind == 'A':
        z = -0.13 * np.sin(np.pi * t) + 0.20 * t ** 4
        x = 0.025 * np.sin(2.3 * np.pi * t)
        y = t - 0.10 * t ** 6
    elif kind == 'B':
        z = -0.27 * np.sin(np.pi * t * 0.92) + 0.32 * t ** 2.4
        x = 0.05 * np.sin(1.5 * np.pi * t)
        y = np.sin(t * np.pi * 0.56)
    else:
        z = -0.20 * np.sin(1.55 * np.pi * t) + 0.20 * t ** 3
        x = 0.09 * np.sin(2.2 * np.pi * t)
        y = t - 0.16 * t ** 5
    return np.stack([x, y, z], -1)


def frames(P):
    """중심선의 점마다 진행 방향(T)과 그에 수직인 두 방향(N, B)을 구한다. 원을 어느 방향으로 그릴지 정하는 데 쓴다."""
    T = np.gradient(P, axis=0)
    T /= np.linalg.norm(T, axis=1, keepdims=True)
    N = np.zeros_like(P)
    n = np.array([1.0, 0, 0])
    for i, tt in enumerate(T):
        n = n - tt * n.dot(tt)
        n /= np.linalg.norm(n)
        N[i] = n
    return T, N, np.cross(T, N)


class Mesh:
    """꼭짓점(v) · 텍스처 좌표(uv) · 면(f)을 모아 두는 그릇. smooth 는 면을 부드럽게 보일지(줄기) 각지게 보일지(가시)이다."""
    def __init__(s):
        s.v, s.uv, s.f, s.smooth = [], [], [], []

    def add(s, v, uv, f, smooth):
        b = len(s.v)
        s.v += [tuple(map(float, p)) for p in v]
        s.uv += [tuple(map(float, p)) for p in uv]
        s.f += [tuple(b + i for i in q) for q in f]
        s.smooth += [smooth] * len(f)

    @property
    def tris(s):
        return sum(len(q) - 2 for q in s.f)


def tube(m, P, R, sides, phase=0.0, ridge=0.10):
    """중심선 P 를 따라 반지름 R 인 관을 만든다. ridge = 겉면의 울퉁불퉁한 정도"""
    T, N, B = frames(P)
    n = len(P)
    v, uv, f = [], [], []
    for i in range(n):
        for k in range(sides + 1):
            a = 2 * np.pi * k / sides + phase + i * 0.22
            r = R[i] * (1 + ridge * (1 if k % 2 == 0 else -1))
            if k == sides:
                r = R[i] * (1 + ridge)
            v.append(P[i] + r * (np.cos(a) * N[i] + np.sin(a) * B[i]))
            uv.append((0.02 + 0.46 * k / sides, 0.02 + 0.96 * i / (n - 1)))
    w = sides + 1
    for i in range(n - 1):
        for k in range(sides):
            f.append((i * w + k, i * w + k + 1, (i + 1) * w + k + 1, (i + 1) * w + k))
    m.add(v, uv, f, True)
    return T, N, B


def thorn(m, p, d, along, length, width):
    """점 p 에서 d 방향으로 뻗는 삼각뿔 가시. along = 줄기 방향(끝을 위로 살짝 휘게 한다)"""
    d = d / np.linalg.norm(d)
    a = np.cross(d, along); a /= np.linalg.norm(a)
    b = np.cross(d, a)
    base = [p + width * (np.cos(q) * a + 1.5 * np.sin(q) * b) for q in (0, 2 * np.pi / 3, 4 * np.pi / 3)]
    tip = p + d * length + along * length * 0.35
    m.add(base + [tip], [(.55, .1), (.62, .1), (.70, .1), (.62, .9)], [(0, 1, 3), (1, 2, 3), (2, 0, 3)], False)


def leaf(m, p, d, up, size):
    d = d / np.linalg.norm(d)
    s = np.cross(d, up); s /= np.linalg.norm(s)
    mid = p + d * size * .5 + up * size * .16
    tip = p + d * size - up * size * .05
    l, r = p + d * size * .45 + s * size * .27, p + d * size * .45 - s * size * .27
    # 양면: 앞뒤 삼각형을 함께 만든다(뒷면 컬링 재질에서도 보이게)
    fr = [(0, 1, 2), (0, 2, 3), (1, 4, 2), (2, 4, 3)]
    m.add([p, l, mid, r, tip], [(.8, .1), (.76, .5), (.87, .5), (.98, .5), (.87, .95)], fr + [q[::-1] for q in fr], False)


def spike(m, base, lean, h, r, bend, sides=5, n=5):
    """휘어진 가시 하나. lean = 기우는 수평 방향(x, z), h = 높이, r = 밑동 반지름, bend = 끝이 옆으로 밀리는 거리"""
    t = np.linspace(0, 1, n)
    L = np.array([lean[0], 0, lean[1]], float)
    P = np.array(base) + np.stack([0 * t, h * t, 0 * t], -1) + (bend * t ** 1.8)[:, None] * L
    tube(m, P, r * (1 - t) ** .85 + .004, sides, ridge=.06)


def build(kind):
    """kind('A' · 'B' · 'C' · 'D') 모델 하나를 만들어 돌려준다."""
    m = Mesh()
    if kind == 'D':
        spike(m, (0, 0, 0), (0, 1), 1, .17, .34)
        return m
    rng = np.random.default_rng({'A': 3, 'B': 5, 'C': 8}[kind])
    n = {'A': 13, 'B': 15, 'C': 16}[kind]
    t = np.linspace(0, 1, n)
    P = curve(kind, t)
    P[:, 1] /= P[:, 1].max()
    if kind == 'B':                       # 두 가닥 꼬임
        T, N, B = frames(P)
        for s in (0, 1):
            a = np.pi * s + t * 2 * np.pi * 1.6
            off = 0.034 * (1 - t) ** .6
            Q = P + (np.cos(a)[:, None] * N + np.sin(a)[:, None] * B) * off[:, None]
            tube(m, Q, 0.036 * (1 - t) ** .7 + 0.003, 6, s)
        R = 0.066 * (1 - t) ** .7 + .003
        cnt, ln, wd = 13, .115, .017
    else:
        r0, pw = (0.056, .75) if kind == 'A' else (0.044, .62)
        R = r0 * (1 - t) ** pw + .003
        T, N, B = tube(m, P, R, 8 if kind == 'A' else 7)
        cnt, ln, wd = (14, .125, .021) if kind == 'A' else (12, .075, .013)
    for i in range(cnt):
        u = .10 + .80 * i / (cnt - 1)
        q = np.array([np.interp(u, t, P[:, c]) for c in range(3)])
        k = min(int(u * (n - 1)), n - 1)
        a = i * 2.4 + rng.uniform(-.3, .3)
        d = np.cos(a) * N[k] + np.sin(a) * B[k]
        r = np.interp(u, t, R)
        s = (1 - .45 * u) * rng.uniform(.85, 1.15)
        thorn(m, q + d * r * .7, d, T[k], ln * s, wd * s)
    if kind == 'C':
        for i, u in enumerate((.22, .38, .52, .66, .80)):
            q = np.array([np.interp(u, t, P[:, c]) for c in range(3)])
            k = int(u * (n - 1)); a = 1.2 + i * 2.6
            d = np.cos(a) * N[k] + np.sin(a) * B[k]
            leaf(m, q, d + T[k] * .5, T[k], .20 - .02 * i)
    return m


def texture(kind, n=128):
    """kind 의 색 텍스처(n×n)를 만든다."""
    s = STYLE[kind]
    rng = np.random.default_rng(1)
    im = np.zeros((n, n, 3))
    V = (1 - (np.arange(n) + .5) / n)[:, None]        # 0 = 밑동
    U = ((np.arange(n) + .5) / n)[None, :]
    lo, hi = np.array(s['lo'], float), np.array(s['hi'], float)
    g = np.clip((V - .02) / .75, 0, 1) ** .8
    stem = lo + (hi - lo) * g[..., None]
    streak = np.repeat(rng.normal(0, 1, n)[None, :], n, 0)
    knot = np.sin(V * 60 + 3 * np.sin(U * 13)) * .5
    stem = stem * (1 + .10 * streak + .10 * knot)[..., None]
    th = np.array(s['thorn'], float) * (.55 + .5 * V[..., None])
    lf = np.array(s['leaf'], float) * (.80 + .3 * V[..., None]) * (1 - .25 * np.exp(-((U - .87) / .012) ** 2))[..., None]
    im[:] = np.where((U < .5)[..., None], stem, np.where((U < .73)[..., None], th, lf))
    return Image.fromarray(np.clip(im, 0, 255).astype(np.uint8))

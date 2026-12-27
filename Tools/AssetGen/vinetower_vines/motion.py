# -*- coding: utf-8 -*-
"""
motion.py — 시안별 움직임 값. Unity 파티클로 옮길 때 보는 원본 숫자다. 시간 단위는 초.

초보자를 위한 기본 개념:
  - 덩굴은 뼈대(리깅) 없이 「크기」와 「기울기」만 시간에 따라 바꿔서 솟고 내리치는 것처럼 보이게 한다.
  - 각 값은 [(시각, 값), ...] 목록이다. 두 시각 사이는 처음과 끝이 부드러운 곡선(접선 0)으로 잇는다.

값의 뜻 → Unity 파티클에서 넣는 곳:
  yaw · ring  덩굴이 놓이는 방향(도)과 유닛 중심에서의 거리 → 자식 오브젝트의 Transform
  scale       덩굴마다 다른 크기 배율(HEIGHT 0.8에 곱한다)   → Start Size
  sy          세로 크기(0 = 땅속, 1 = 다 솟음)               → Size over Lifetime 의 Y
  sxz         가로 굵기                                      → Size over Lifetime 의 X · Z
  tilt        유닛 쪽으로 숙인 각도(+ = 유닛 쪽)             → Rotation over Lifetime 의 X
  twist       세로축으로 비트는 각도                         → Rotation over Lifetime 의 Y
  ⚠️ Rotation over Lifetime 은 「각도」가 아니라 「1초에 몇 도 도는지」를 받는다. 각도 곡선의 기울기로 바꿔 넣는다.
"""
import numpy as np

HEIGHT = 0.8          # 다 솟았을 때 높이(월드 단위) — 덩굴 탑 Plan 13절 U-1
TOTAL = 0.8           # 전체 길이 상한 — 같은 Plan D-4

VARIANTS = {
    'A': dict(name='내리꽂기', vines=[
        dict(yaw=20, ring=.23, scale=1.0), dict(yaw=142, ring=.21, scale=.90), dict(yaw=262, ring=.23, scale=.95)],
        keys=dict(sy=[(0, 0), (.13, 1.08), (.18, 1), (.44, 1), (.70, 0)],
                  sxz=[(0, .55), (.13, 1), (.46, 1), (.70, .12)],
                  tilt=[(0, -4), (.14, -15), (.19, -17), (.29, 44), (.35, 37), (.70, 34)],
                  twist=[(0, 0), (.8, 0)])),
    'B': dict(name='움켜쥐기', vines=[
        dict(yaw=0, ring=.25, scale=1.0), dict(yaw=120, ring=.25, scale=.94), dict(yaw=240, ring=.25, scale=.97)],
        keys=dict(sy=[(0, 0), (.15, 1.05), (.20, 1), (.52, .96), (.76, 0)],
                  sxz=[(0, .55), (.15, 1), (.54, 1), (.76, .12)],
                  tilt=[(0, -6), (.16, -13), (.31, 27), (.37, 21), (.52, 28), (.76, 22)],
                  twist=[(0, -30), (.16, -24), (.34, 30), (.52, 44), (.76, 60)])),
    'C': dict(name='채찍 연타', vines=[
        dict(yaw=115, ring=.25, scale=1.0,
             keys=dict(sy=[(0, 0), (.14, 1.08), (.19, 1), (.40, 1), (.66, 0)],
                       sxz=[(0, .55), (.14, 1), (.42, 1), (.66, .12)],
                       tilt=[(0, -8), (.14, -26), (.18, -28), (.28, 78), (.33, 70), (.66, 72)],
                       twist=[(0, -10), (.18, -14), (.28, 10), (.8, 10)])),
        dict(yaw=245, ring=.25, scale=.95,
             keys=dict(sy=[(0, 0), (.04, 0), (.18, 1.08), (.23, 1), (.54, 1), (.78, 0)],
                       sxz=[(0, .55), (.18, 1), (.56, 1), (.78, .12)],
                       tilt=[(0, -8), (.18, -26), (.32, -32), (.42, 78), (.47, 70), (.78, 72)],
                       twist=[(0, 10), (.32, 14), (.42, -10), (.8, -10)]))],
        slam=[(.28, 0), (.42, 1)]),
}


def ev(keys, t):
    """[(시각, 값), ...] 곡선에서 시각 t 의 값을 읽는다."""
    if t <= keys[0][0]:
        return keys[0][1]
    for (a, x), (b, y) in zip(keys, keys[1:]):
        if t <= b:
            u = (t - a) / (b - a)
            return x + (y - x) * u * u * (3 - 2 * u)
    return keys[-1][1]


def vine_state(var, i, t):
    """시안 var 의 i 번째 덩굴이 시각 t 에 어떤 크기 · 기울기인지 돌려준다."""
    v = VARIANTS[var]; w = v['vines'][i]; k = w.get('keys') or v['keys']
    s = {c: ev(k[c], t) for c in ('sy', 'sxz', 'tilt', 'twist')}
    return dict(s, yaw=w['yaw'], ring=w['ring'], scale=w['scale'] * HEIGHT)


def dirt(var, t, seed=4):
    """흙먼지(puffs) · 흙덩이(clods). 좌표는 Unity(x, y, z). 모두 0.78초 안에 사라진다."""
    rng = np.random.default_rng(seed)
    puffs, clods = [], []
    vs = VARIANTS[var]['vines']
    per = 12 // len(vs)
    for w in vs:
        a = np.radians(w['yaw'])
        b = -w['ring'] * np.array([np.sin(a), 0, np.cos(a)])
        for _ in range(per):
            q = rng.uniform(0, 2 * np.pi); h = rng.uniform(.08, .34); u = rng.uniform(1.2, 2.3)
            life = rng.uniform(.42, .66); sz = rng.uniform(.022, .046); sp = rng.uniform(-900, 900, 3)
            if t < life:
                p = b + np.array([np.cos(q) * h * t, .02 + u * t - 3.6 * t * t, np.sin(q) * h * t])
                p[1] = max(p[1], .008)
                clods.append((p, sz * min(1, (life - t) / .12), sp * t))
        for _ in range(4):
            q = rng.uniform(0, 2 * np.pi); h = rng.uniform(.10, .30); life = rng.uniform(.45, .7); s0 = rng.uniform(.13, .2)
            if 0 < t < life:
                g = t / life; e = 1 - (1 - g) ** 2
                p = b + np.array([np.cos(q) * h * .45 * e, .05 + .14 * e, np.sin(q) * h * .45 * e])
                puffs.append((p, s0 * (.6 + .9 * e), .75 * (1 - g) ** 1.2, q * 57))
    for (t0, i) in VARIANTS[var].get('slam', []):      # C안만: 내리친 자리의 작은 먼지
        w = vs[i]; a = np.radians(w['yaw']); d = np.array([np.sin(a), 0, np.cos(a)])
        for _ in range(5):
            q = rng.uniform(0, 2 * np.pi); f = rng.uniform(.0, .34); life = .32
            if t0 < t < t0 + life:
                g = (t - t0) / life; e = 1 - (1 - g) ** 2
                p = d * f + np.array([np.cos(q) * .09 * e, .04 + .07 * e, np.sin(q) * .09 * e])
                puffs.append((p, .12 * (.6 + 1.0 * e), .7 * (1 - g), q * 57))
    return puffs, clods


def patch(t):
    """밑동 흙자국의 불투명도"""
    return ev([(0, 0), (.04, .9), (.5, .9), (.78, 0)], t)

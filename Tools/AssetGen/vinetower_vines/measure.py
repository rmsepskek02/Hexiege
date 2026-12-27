# -*- coding: utf-8 -*-
"""
measure.py — 움직이는 동안 덩굴이 실제로 닿는 높이와 반경(유닛 중심 기준, 월드 단위)을 잰다. 렌더 없이 계산만 한다.
실행 방법: python Tools/AssetGen/vinetower_vines/measure.py
"""
import vine_mesh as V, motion as M, numpy as np
for k in 'ABC':
    v = np.array(V.build(k).v); h = r1 = r2 = 0
    for t in np.arange(0, .8, 1 / 60):
        for i in range(len(M.VARIANTS[k]['vines'])):
            s = M.vine_state(k, i, t); p = v * [s['sxz'], s['sy'], s['sxz']] * s['scale']
            q, w = np.radians(s['tilt']), np.radians(s['twist'])
            y = p[:, 1] * np.cos(q) - p[:, 2] * np.sin(q); z = p[:, 1] * np.sin(q) + p[:, 2] * np.cos(q)
            r = np.hypot(p[:, 0] * np.cos(w) + z * np.sin(w), -p[:, 0] * np.sin(w) + z * np.cos(w) - s['ring']).max()
            h = max(h, y.max())
            if t < .22: r1 = max(r1, r)
            else: r2 = max(r2, r)
    print(k, '최대 높이 %.2f · 솟을 때 반경 %.2f · 내리친 뒤 반경 %.2f' % (h, r1, r2))

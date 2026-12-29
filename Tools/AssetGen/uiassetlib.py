# -*- coding: utf-8 -*-
"""
uiassetlib.py — make_ui_assets.py 전용 도우미(2026-12-20).
같은 폴더의 iconlib.py(스킬 아이콘 그리기 도구)를 고치지 않고 그대로 불러 쓰고, 그 위에 몇 가지만 더한다:
  - cel()       : 부품 하나를 「안쪽 경계선 → 기본색 → 그림자 띠 → 밝은 띠」 3톤 셀 셰이딩으로 칠함(make_icons.cel 과 같은 순서)
  - rrect()     : 모서리가 둥근 사각형 마스크
  - text_mask() : 글자 모양 마스크(로고 글자용, 프로젝트 글꼴 메이플스토리 Bold)
  - grad_fill() : 마스크 안을 세로 그라데이션으로 칠함(로고 금빛 글자에만 사용)
  - finish()    : 4096 → 1024 축소 + 완만한 세로 밝기 그라데이션 + 바깥 1px 투명
이 파일은 직접 실행하지 않는다. make_ui_assets.py 가 불러 쓴다(두 파일과 iconlib.py 는 같은 폴더에 있어야 한다).
"""
import math, re
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
from iconlib import (K, S, hexc, Canvas, new_mask, poly_mask, ellipse_mask, union, inter, sub, shift, dilate, erode, rim,
                     rot, ellipse_pts, catmull_rom, stroke_mask, arc_band_mask, sparkle_pts, subject_bbox, WHITE,
                     regular_poly_pts, round_rect_pts, star_pts, plus_pts, soft, scale_mask, vgrad, over)

OUT_W = 26     # 최종 바깥 외곽선(스킬 아이콘 최종값과 같음)
IN_W = 12      # 부품 사이 경계선
FONT_B = str(Path(__file__).resolve().parents[2] / 'Assets/_Project/Fonts/Maplestory Bold.ttf')   # 프로젝트 글꼴(저장소 루트 기준)

def cel(c, m, base, shade=None, hi=None, sh=(26, 26), hl=(-18, -18), inner=IN_W):
    """make_icons.cel 과 같은 순서: 안쪽 경계선 → 기본색 → 그림자 띠 → 밝은 띠 (3톤)."""
    if inner: c.outline(m, inner)
    c.paint(m, hexc(base))
    if shade: c.paint(rim(m, *sh), hexc(shade))
    if hi: c.paint(rim(m, *hl), hexc(hi))

def rrect(x0, y0, x1, y1, r):
    return poly_mask(round_rect_pts(x0, y0, x1, y1, r))

def text_mask(txt, cx, cy, size, font=FONT_B, track=0):
    """글자 마스크(4096). size = 1024 기준 글자 크기. 가운데 정렬. track = 글자 사이 추가 간격(1024 px)."""
    f = ImageFont.truetype(font, int(size * K))
    m = new_mask(); d = ImageDraw.Draw(m)
    widths = [d.textbbox((0, 0), ch, font=f) for ch in txt]
    adv = [f.getlength(ch) for ch in txt]
    total = sum(adv) + track * K * (len(txt) - 1)
    bb = d.textbbox((0, 0), txt, font=f)
    h = bb[3] - bb[1]
    x = cx * K - total / 2; y = cy * K - h / 2 - bb[1]
    for ch, a in zip(txt, adv):
        d.text((x, y), ch, font=f, fill=255)
        x += a + track * K
    return m

def grad_fill(c, mask, stops, y0, y1):
    """마스크 안을 세로 그라데이션으로 칠한다(stops = [(t, '#hex'), ...], y0~y1 은 1024 좌표). 로고 글자 금빛에만 쓴다."""
    yy = np.arange(S) / K
    t = np.clip((yy - y0) / (y1 - y0), 0, 1)
    ts = [s[0] for s in stops]; cols = np.array([hexc(s[1]) for s in stops], float)
    rgb = np.stack([np.interp(t, ts, cols[:, i]) for i in range(3)], 1)
    layer = np.zeros((S, S, 4), np.uint8)
    layer[:, :, :3] = rgb[:, None, :].astype(np.uint8)
    layer[:, :, 3] = 255
    L = Image.fromarray(layer, 'RGBA')
    c.im.paste(L, (0, 0), mask)

def finish(c, clear=True, grad=True):
    """4096 → 1024 축소 + 위 밝고 아래 어두운 완만한 그라데이션(그림이 차지한 위~아래 기준) + 바깥 1px 알파 0."""
    small = c.im.resize((1024, 1024), Image.LANCZOS)
    a = np.asarray(small).astype(np.float32)
    if grad:
        al = a[:, :, 3]; ys = np.nonzero((al > 16).any(1))[0]
        if len(ys):
            y = np.arange(1024, dtype=np.float32)
            k = np.clip((y - ys[0]) / max(1, ys[-1] - ys[0]), 0, 1)
            a[:, :, :3] *= (1.06 + (0.93 - 1.06) * k)[:, None, None]
    a = np.clip(np.round(a), 0, 255).astype(np.uint8)
    if clear: a[0, :, 3] = a[-1, :, 3] = a[:, 0, 3] = a[:, -1, 3] = 0
    return Image.fromarray(a, 'RGBA')


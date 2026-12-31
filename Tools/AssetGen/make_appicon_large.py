# -*- coding: utf-8 -*-
"""
make_appicon_large.py — 지금 앱 아이콘 그림(icon_app1.png)을 더 크게 보이게 다시 배치해 Android 아이콘 4장을 만든다.

예전 스크립트 make_appicon.py 와 다른 점:
  - 그림이 22% 크다(인물 기준).
  - 글자판만 82%로 줄여 조금 위로 올린다. 그래야 동그란 아이콘에서도 글자와 지팡이가 안 잘린다.
  - 글자판을 줄이면 비는 아래쪽 틀은, 위쪽 틀을 뒤집어 이어 붙인다. 인물은 새로 그리지 않는다.
  - 배경은 더 밝은 보라 그라데이션이다.

만드는 파일(모두 1024 × 1024):
  - icon_app_adaptive_bg.png : 적응형 배경 레이어. 불투명 RGB.
  - icon_app_adaptive_fg.png : 적응형 전경 레이어. 그림과 그림자. 바깥은 투명.
  - icon_app_legacy.png      : 안드로이드 7.1 이하용 네모 한 장. 불투명 RGB.
  - icon_app_round.png       : 안드로이드 7.1 원형용 한 장. 원 바깥은 투명.

초보자를 위한 기본 개념:
  - 폰은 적응형 아이콘 108칸 가운데 72칸만 보여 주고, 기기마다 원 · 둥근 네모로 자른다.
  - VIEW 는 「원본 그림에서 그 72칸에 들어갈 정사각형」이다. 한 변을 줄이면 그림이 커진다.

실행 방법(프로젝트 폴더에서):
  python Tools/AssetGen/make_appicon_large.py --out assetgen_out
      → 확인한 뒤 Assets/_Project/Sprites/UI/ 로 옮긴다. 이미 있는 파일의 .meta 는 그대로 둔다
        (GUID 가 바뀌면 아이콘 칸 연결이 끊긴다).

의존성: Python 3.9 이상 · Pillow · numpy
"""
import argparse
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter, ImageOps

ROOT = Path(__file__).resolve().parents[2]
SRC = ROOT / "Assets/_Project/Sprites/UI/icon_app1.png"

# ── 값(좌표는 원본 1024px 기준) ─────────────────────
N = 1024                                  # 저장 크기
W = 1536                                  # 작업 크기. 가운데 72/108 = 1024px
VIEW = (537, 463, 1030)                   # 폰에 보이는 정사각형의 가운데 x · y · 한 변
MID = 450                                 # 새 육각 틀의 위아래 가운데 높이
BANNER_SCALE, BANNER_TOP = .82, 672       # 글자판 배율 · 새 위쪽 높이(원래 690)
BG_IN, BG_OUT = (120, 84, 220), (24, 16, 66)          # 배경 가운데 · 바깥 색
BRIGHT, CONTRAST, COLOR = 1.07, 1.03, 1.04            # 작게 보여도 또렷하게 살짝 올린다

HEX_OUT = [(512, 8), (947, 250), (947, 2 * MID - 250), (512, 2 * MID - 8), (76, 2 * MID - 250), (76, 250)]
HEX_IN = [(512, 82), (886, 290), (886, 2 * MID - 290), (512, 2 * MID - 82), (135, 2 * MID - 290), (135, 290)]
HEX_BACK = [(512, 60), (900, 280), (900, 2 * MID - 280), (512, 2 * MID - 60), (120, 2 * MID - 280), (120, 280)]
# 틀 앞으로 나온 칼과 손
SWORD = [(58, 460), (100, 466), (178, 560), (206, 596), (236, 588), (250, 640), (214, 690), (168, 690),
         (118, 668), (112, 626), (136, 612), (84, 540)]
BANNER = [(50, 704), (92, 676), (204, 688), (216, 704), (300, 728), (498, 734), (503, 708), (545, 704), (556, 728),
          (700, 727), (745, 722), (800, 716), (882, 692), (944, 688), (975, 712), (945, 790), (945, 900), (840, 950),
          (700, 930), (512, 1024), (330, 930), (190, 950), (80, 900), (95, 790)]


# ── 도우미 ─────────────────────────────────────────
def poly(points, blur=0.0):
    """다각형 마스크. 4배로 그려 줄여서 가장자리가 매끄럽다."""
    m = Image.new("L", (N * 4, N * 4), 0)
    ImageDraw.Draw(m).polygon([(x * 4, y * 4) for x, y in points], fill=255)
    m = m.resize((N, N), Image.LANCZOS)
    return m.filter(ImageFilter.GaussianBlur(blur)) if blur else m


def rect(box, on, off, blur=0.0):
    m = Image.new("L", (N, N), off)
    ImageDraw.Draw(m).rectangle(box, fill=on)
    return m.filter(ImageFilter.GaussianBlur(blur)) if blur else m


def mul(a, b):
    return Image.fromarray((np.asarray(a, float) * np.asarray(b, float) / 255).astype("u1"))


def cut(im, mask):
    o = im.copy()
    o.putalpha(mul(im.getchannel("A"), mask))
    return o


def shadow(im, dx, dy, blur, opacity):
    """그림 모양의 부드러운 그림자. 거리와 번짐은 한 변에 대한 비율."""
    n = im.width
    s = Image.new("RGBA", im.size, (8, 4, 24, 0))
    s.putalpha(im.getchannel("A").filter(ImageFilter.GaussianBlur(blur * n)).point(lambda v: int(v * opacity)))
    o = Image.new("RGBA", im.size)
    o.paste(s, (int(dx * n), int(dy * n)))
    return o


# ── 그림 다시 배치하기 ─────────────────────────────
def emblem(src):
    """아래쪽까지 닫힌 육각 틀 + 인물 셋."""
    # 위 왼쪽 틀은 다른 그림에 안 가려 있다. 좌우 · 상하로 뒤집어 아래쪽 틀로 쓴다
    left = src.crop((0, 0, 512, MID))
    top = Image.new("RGBA", src.size)
    top.paste(left, (0, 0))
    top.paste(ImageOps.mirror(left), (512, 0))
    low = Image.new("RGBA", src.size)
    low.paste(ImageOps.flip(top.crop((0, 0, N, MID))), (0, MID))
    low = ImageEnhance.Brightness(low).enhance(.82)
    ring = np.clip(np.asarray(poly(HEX_OUT), int) - np.asarray(poly(HEX_IN), int), 0, 255).astype("u1")
    low = cut(low, mul(Image.fromarray(ring), rect((0, MID + 60, N, N), 255, 0, 3)))

    base = Image.new("RGBA", src.size)
    base.paste((22, 14, 20, 255), (0, 0, N, N), poly(HEX_BACK))
    inside = np.maximum(np.asarray(rect((0, 0, N, MID + 60), 255, 0)), np.asarray(poly(HEX_OUT)))
    art = cut(src, mul(Image.fromarray(inside), rect((0, 722, N, N), 0, 255, 5)))   # 원래 글자판은 지운다
    o = Image.alpha_composite(Image.alpha_composite(base, art), low)
    o = Image.alpha_composite(o, cut(src, poly(SWORD, 1)))
    return cut(o, rect((945, 470, N, N), 0, 255))          # 틀 오른쪽 바깥에 남은 조각을 지운다


def with_banner(src, body):
    """줄인 글자판을 육각 틀 앞에 얹는다."""
    size = round(N * BANNER_SCALE)
    b = cut(src, poly(BANNER, 1.2)).resize((size, size), Image.LANCZOS)
    layer = Image.new("RGBA", src.size)
    layer.paste(b, (round(512 - 512 * BANNER_SCALE), round(BANNER_TOP - 690 * BANNER_SCALE)))
    return Image.alpha_composite(Image.alpha_composite(body, shadow(layer, 0, .006, .008, .9)), layer)


def background():
    y, x = np.mgrid[0:W, 0:W] / W
    t = np.clip(np.hypot(x - .5, y - .45) / .62, 0, 1)[..., None]
    t = t * t * (3 - 2 * t)
    a = np.array(BG_IN) * (1 - t) + np.array(BG_OUT) * t
    a += np.random.default_rng(1).uniform(-.5, .5, a.shape)       # 그라데이션 띠 방지. 시드 고정
    return Image.fromarray(np.clip(np.round(a), 0, 255).astype("u1")).convert("RGBA")


def foreground(art):
    cx, cy, side = VIEW
    k = N / side
    r = art.resize((round(N * k),) * 2, Image.LANCZOS)
    o = Image.new("RGBA", (W, W))
    o.paste(r, (round(W / 2 - cx * k), round(W / 2 - cy * k)))
    return Image.alpha_composite(shadow(o, .004, .01, .012, .7), o)


def enhance(im, mean):
    """밝기 → 대비 → 채도. 두 레이어에 같은 값을 써야 겹쳤을 때 색이 맞는다."""
    a = np.asarray(im, float)
    c = a[..., :3] * BRIGHT
    c = np.clip(mean + (c - mean) * CONTRAST, 0, 255)
    g = (c @ np.array([.299, .587, .114]))[..., None]
    c = np.clip(g + (c - g) * COLOR, 0, 255)
    return Image.fromarray(np.dstack([np.round(c), a[..., 3]]).astype("u1"))


def main():
    ap = argparse.ArgumentParser(description="지금 앱 아이콘 그림을 더 크게 배치한 아이콘 4장을 만든다.")
    ap.add_argument("--out", type=Path, default=Path("assetgen_out"))
    out = ap.parse_args().out
    out.mkdir(parents=True, exist_ok=True)

    src = Image.open(SRC).convert("RGBA")
    bg, fg = background(), foreground(with_banner(src, emblem(src)))
    mean = float(np.asarray(Image.alpha_composite(bg, fg).convert("L"), float).mean()) * BRIGHT
    bg, fg = enhance(bg, mean), enhance(fg, mean)

    bg.resize((N, N), Image.LANCZOS).convert("RGB").save(out / "icon_app_adaptive_bg.png")
    fg.resize((N, N), Image.LANCZOS).save(out / "icon_app_adaptive_fg.png")
    c = (W - N) // 2
    full = Image.alpha_composite(bg, fg).crop((c, c, c + N, c + N)).convert("RGB")
    full.save(out / "icon_app_legacy.png")
    m = Image.new("L", (N * 4, N * 4), 0)
    ImageDraw.Draw(m).ellipse((0, 0, N * 4 - 1, N * 4 - 1), fill=255)
    rd = full.convert("RGBA")
    rd.putalpha(m.resize((N, N), Image.LANCZOS))
    rd.save(out / "icon_app_round.png")
    for p in sorted(out.glob("icon_app_*.png")):
        im = Image.open(p)
        a = np.asarray(im.convert("RGBA"))[..., 3]
        print(p.name, im.size, im.mode, "투명도", a.min(), "~", a.max())


if __name__ == "__main__":
    main()

# -*- coding: utf-8 -*-
"""
make_appicon.py — Android 앱 아이콘 4장 생성(적응형 배경 · 적응형 전경 · Legacy 네모 · Round 원형).

만드는 파일 (모두 1024 × 1024):
  - icon_app_adaptive_bg.png : 적응형 배경 레이어. 불투명 RGB(투명 픽셀 없음).
                               보라 → 남색 방사 그라데이션 + 은은한 육각 격자(2026-11-30 사용자 선택 「시안 A」).
  - icon_app_adaptive_fg.png : 적응형 전경 레이어. RGBA.
                               기존 아이콘 그림 icon_app1.png 를 다시 그리지 않고 「안전 배율」로 줄여 캔버스 정중앙에 둔다.
  - icon_app_legacy.png      : Legacy 칸용(안드로이드 7.1 이하 런처). 배경 위에 그림을 합친 네모 한 장. 불투명.
  - icon_app_round.png       : Round 칸용(안드로이드 7.1 원형 아이콘). 배경 + 그림을 원으로 자른 한 장. 원 바깥은 투명.

초보자를 위한 기본 개념 — 「적응형 아이콘」:
  - 안드로이드 8.0 이후 런처는 앱 아이콘을 「배경 한 장 + 전경 한 장」으로 받아 겹친 뒤,
    런처마다 다른 모양(원 · 둥근 사각 · 물방울 등)으로 잘라 보여 준다.
  - 그래서 배경은 캔버스 끝까지 꽉 차야 하고(투명이면 런처가 흰색 등으로 채운다),
    전경 그림은 「어떤 모양으로 잘려도 안 잘리는 안전 원」 안에 들어가야 한다.
  - 규격 숫자(일반 규격 — 외부 문서 미확인): 캔버스 전체 = 108 단위, 런처가 보여 주는 가운데 = 72 단위,
    어느 모양에서도 안 잘리는 안전 원 = 지름 66 단위.
    1024px 캔버스로 바꾸면 1 단위 ≈ 9.48px, 보이는 영역 ≈ 682.7px, 안전 원 반지름 = 1024 × 33 / 108 ≈ 312.9px.

배율 결정 (근거: Assets/_Project/Docs/_Tasks/2026-11-30/09_34_android-adaptive-app-icon/Plan.md):
  - 전경 「안전 배율」(사용자 결정 2026-11-30): 원본 중심(512, 512)에서 가장 먼 「조금이라도 보이는 픽셀(알파 ≥ 1)」까지 거리가
    안전 원 반지름 안에 들어가는 최대 크기. 계산값 312.89 / 573.64 = 0.5454 이지만, 축소(LANCZOS)의 가장자리 번짐 때문에
    1px 넘칠 수 있어 「붙인 결과가 안전 원 안에 들 때까지 1px 씩 줄이기」를 한다 → 실제 557px(유효 배율 0.5439).
    그림을 다시 가운데 맞춤(재중심)하지 않고 원본 중심 그대로 캔버스 중심에 둔다.
  - Legacy · Round 그림 배율 0.80: Plan 3-3 「제안 0.80~0.90(추정)」의 아래 끝(브리프 없음 — game-programmer 선택).
    Round 원(반지름 512) 안에 그림이 잘리지 않는 상한은 512 / 573.64 ≈ 0.8925 이므로 0.80 은 여유가 있다.
    두 장 모두 같은 배율이라 7.1 기기에서 네모 · 원형 어느 쪽으로 보여도 그림 크기가 같다.
  - Legacy 는 모서리를 깎지 않은 정사각(알파 전부 255). 모서리 처리는 브리프가 없어 하지 않았다.

실행 방법 (Windows 는 `python`, macOS/Linux 는 환경에 따라 `python3`):
  python Tools/AssetGen/make_appicon.py
      → ./assetgen_out/ 에 PNG 4장. 측정값은 화면에 출력된다.
  python Tools/AssetGen/make_appicon.py --out D:/tmp/appicon --src path/to/icon_app1.png

의존성: Python 3.9 이상 · Pillow · numpy   (설치: python -m pip install pillow numpy)

출력 폴더 주의:
  - 기본값은 「명령을 실행한 현재 폴더」 아래 assetgen_out/ 이다. 저장소 Assets/ 에 바로 쓰지 않도록 일부러 이렇게 정했다.
    확인 뒤 필요한 파일만 직접 Assets/_Project/Sprites/UI/ 로 옮긴다(이미 있는 파일의 .meta 는 그대로 둔다).
  - 저장소 루트에서 실행하면 루트에 assetgen_out/ 이 생기고 git status 에 '추적 안 됨'으로 보인다. 다 쓰면 지운다.
  - 입력 icon_app1.png 는 읽기만 한다.

재현성: 배경의 미세 잡음(디더링)은 난수 시드 1 로 고정되어 매번 같은 그림이 나온다. 나머지는 난수가 없다.
  2026-11-30 확인: Python 3.13 · Pillow 13.0.0 · numpy 2.5.3 에서 사용자가 고른 시안 bg_A · fg_safe 와 픽셀 값이 같았다.
  다른 버전/OS 에서는 PNG 압축 바이트나 LANCZOS 축소 결과가 조금 다를 수 있다(확인 안 함).
"""
import argparse
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

# 이 파일 위치(Tools/AssetGen/)에서 두 단계 위 = 저장소 루트
REPO_ROOT = Path(__file__).resolve().parents[2]
DEFAULT_SRC = REPO_ROOT / "Assets" / "_Project" / "Sprites" / "UI" / "icon_app1.png"

N = 1024                       # 출력 캔버스 한 변(px)
UNIT = N / 108.0               # 적응형 규격 1 단위 ≈ 9.48px
SAFE_R = 33 * UNIT             # 안전 원 반지름 ≈ 312.9px
LEGACY_SCALE = 0.80            # Legacy · Round 합성판의 그림 배율(위 설명 참고)

# 시안 A 색(HEX) — 2026-11-30 사용자 선택
BG_CENTER = "#4A2E8C"          # 가운데 보라
BG_EDGE = "#0D1033"            # 바깥 짙은 남색
BG_GRID = "#9C8CFF"            # 육각 격자 선(밝은 라벤더)


# ───────────────────────── 공용 도우미 ─────────────────────────

def hexc(h):
    """'#4A2E8C' 같은 16진 색 문자열 → (R, G, B) 튜플."""
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def radial_t(r):
    """각 픽셀(중심 기준)이 캔버스 중심에서 얼마나 떨어졌는지를 r 로 나눈 값(0 = 중심, 1 = 반지름 r)."""
    y, x = np.mgrid[0:N, 0:N].astype(np.float32)
    return np.hypot(x + 0.5 - N / 2, y + 0.5 - N / 2) / r


def lerp_color(c0, c1, t):
    """색 c0 → c1 을 t(0~1 배열) 비율로 섞는다. 결과는 (N, N, 3) float 배열."""
    t = np.clip(t, 0, 1)[..., None]
    return np.array(c0, np.float32) * (1 - t) + np.array(c1, np.float32) * t


def smoothstep(e0, e1, x):
    """e0~e1 구간에서 0 → 1 로 부드럽게(S 자 곡선) 오르는 값. 그라데이션 경계를 자연스럽게 만든다."""
    t = np.clip((x - e0) / (e1 - e0), 0, 1)
    return t * t * (3 - 2 * t)


def dither(arr, seed):
    """
    8비트로 저장할 때 어두운 그라데이션에 생기는 「계단 띠(banding)」를 막으려고
    ±0.5 정도의 아주 작은 무작위 값을 더한다(눈에는 안 보이고 띠만 흐려진다). 시드 고정 → 재현 가능.
    """
    rng = np.random.default_rng(seed)
    return arr + rng.uniform(-0.5, 0.5, arr.shape).astype(np.float32)


def hex_grid_lines(size_px, width_px, ss=2):
    """
    뾰족한 위(PointyTop) 육각 격자 선 마스크(0~1 float) — 게임 맵과 같은 육각 타일 느낌.
    ss 배로 크게 그린 뒤 줄여서 선 가장자리를 매끄럽게 한다. size_px = 육각형 중심에서 꼭짓점까지 거리.
    """
    W = N * ss
    img = Image.new("L", (W, W), 0)
    d = ImageDraw.Draw(img)
    s = size_px * ss
    w = math.sqrt(3) * s          # PointyTop 육각형의 가로 폭
    h = 1.5 * s                   # 줄 간격(세로)
    rows = int(W / h) + 3
    cols = int(W / w) + 3
    for r in range(-1, rows):
        for q in range(-1, cols):
            # 홀수 줄은 반 칸 밀어 벌집 모양을 만든다. (W/2 % w) 는 격자를 캔버스 중심에 맞추는 보정.
            cx = q * w + (w / 2 if r % 2 else 0) + (W / 2 % w)
            cy = r * h + (W / 2 % h)
            pts = [(cx + s * math.cos(math.radians(60 * i - 30)),
                    cy + s * math.sin(math.radians(60 * i - 30))) for i in range(7)]
            d.line(pts, fill=255, width=max(1, int(width_px * ss)))
    img = img.resize((N, N), Image.LANCZOS)
    return np.asarray(img, np.float32) / 255.0


# ───────────────────────── 레이어 만들기 ─────────────────────────

def make_background():
    """
    배경(시안 A): 가운데 보라 → 바깥 짙은 남색 방사 그라데이션 + 은은한 육각 격자.
    - 그라데이션 반지름은 캔버스의 0.62 배 — 모서리 쪽은 거의 남색.
    - 격자는 10~18% 만 비치게, 바깥으로 갈수록 조금 더 보이게(가운데는 전경 그림이 덮는다).
    반환: 1024 × 1024 RGB(불투명).
    """
    t = radial_t(N * 0.62)
    col = lerp_color(hexc(BG_CENTER), hexc(BG_EDGE), smoothstep(0.0, 1.0, t))
    grid = hex_grid_lines(size_px=58, width_px=2.2)
    grid_alpha = grid * (0.10 + 0.08 * smoothstep(0.4, 1.0, t))
    col = col * (1 - grid_alpha[..., None]) + np.array(hexc(BG_GRID), np.float32) * grid_alpha[..., None]
    col = dither(col, 1)
    return Image.fromarray(np.clip(np.round(col), 0, 255).astype(np.uint8), "RGB")


def max_visible_radius(img):
    """RGBA 이미지에서 알파 ≥ 1 인 픽셀 중 캔버스 중심에서 가장 먼 거리(px, 픽셀 중심 기준)."""
    a = np.asarray(img)[:, :, 3]
    ys, xs = np.nonzero(a >= 1)
    cx, cy = img.width / 2, img.height / 2
    return float(np.hypot(xs + 0.5 - cx, ys + 0.5 - cy).max())


def place_centered(src, new_size):
    """원본을 new_size × new_size 로 줄여(LANCZOS) 1024 투명 캔버스 정중앙에 붙인 RGBA."""
    small = src.resize((new_size, new_size), Image.LANCZOS)
    canvas = Image.new("RGBA", (N, N), (0, 0, 0, 0))
    off = (N - new_size) // 2
    canvas.alpha_composite(small, (off, off))
    return canvas


def make_foreground(src):
    """
    전경: 안전 배율로 줄인 그림을 정중앙에. 시작 크기 = int(1024 × 계산 배율)(내림),
    붙인 결과의 「알파 ≥ 1 픽셀 최대 반지름」이 안전 원 안이 될 때까지 1px 씩 줄인다.
    반환: (전경 RGBA, 붙인 한 변 px, 계산 배율, 원본 최대 반지름)
    """
    r_src = max_visible_radius(src)
    scale = SAFE_R / r_src
    new = int(N * scale)
    while True:
        fg = place_centered(src, new)
        if max_visible_radius(fg) <= SAFE_R:
            return fg, new, scale, r_src
        new -= 1


def make_composite(bg, src, scale):
    """배경 위에 그림을 scale 배로 줄여 정중앙에 합친 1024 RGBA(불투명). Legacy · Round 공용."""
    art = place_centered(src, int(round(N * scale)))
    comp = bg.convert("RGBA")
    comp.alpha_composite(art)
    return comp


def circle_mask(ss=4):
    """캔버스 전체 지름 원 마스크(L). ss 배로 그려 줄여 가장자리를 매끄럽게(안티에일리어싱) 한다."""
    S = N * ss
    m = Image.new("L", (S, S), 0)
    ImageDraw.Draw(m).ellipse([0, 0, S - 1, S - 1], fill=255)
    return m.resize((N, N), Image.LANCZOS)


# ───────────────────────── 실행 ─────────────────────────

def main():
    ap = argparse.ArgumentParser(description="Android 적응형 앱 아이콘(배경 · 전경 · Legacy · Round) PNG 를 만든다.")
    ap.add_argument("--out", "-o", type=Path, default=Path("assetgen_out"),
                    help="출력 폴더(기본: 현재 폴더 아래 assetgen_out). 저장소 Assets/ 를 직접 지정하지 말 것.")
    ap.add_argument("--src", type=Path, default=DEFAULT_SRC,
                    help="전경으로 쓸 원본 그림(기본: Assets/_Project/Sprites/UI/icon_app1.png — 읽기만 함)")
    args = ap.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)

    src = Image.open(args.src).convert("RGBA")
    if src.size != (N, N):
        raise SystemExit(f"원본이 {N}×{N} 이 아님: {src.size}")

    bg = make_background()
    fg, fg_size, fg_scale, r_src = make_foreground(src)
    legacy = make_composite(bg, src, LEGACY_SCALE).convert("RGB")
    round_icon = make_composite(bg, src, LEGACY_SCALE)
    round_icon.putalpha(circle_mask())

    outputs = {
        "icon_app_adaptive_bg.png": bg,
        "icon_app_adaptive_fg.png": fg,
        "icon_app_legacy.png": legacy,
        "icon_app_round.png": round_icon,
    }
    for name, img in outputs.items():
        img.save(args.out / name)

    # 측정 — 저장한 결과에서 다시 읽어 확인한다
    print(f"safe radius = {SAFE_R:.2f}px, source max radius(alpha>=1) = {r_src:.2f}px, calc scale = {fg_scale:.4f}")
    print(f"foreground placed {fg_size}px -> effective scale {fg_size / N:.4f}, "
          f"max radius after = {max_visible_radius(Image.open(args.out / 'icon_app_adaptive_fg.png')):.2f}px")
    art = place_centered(src, int(round(N * LEGACY_SCALE)))
    print(f"legacy/round art scale {LEGACY_SCALE} -> {int(round(N * LEGACY_SCALE))}px, "
          f"art max radius = {max_visible_radius(art):.2f}px (round circle radius {N / 2:.0f})")
    for name in outputs:
        im = Image.open(args.out / name)
        a = np.asarray(im.convert("RGBA"))[:, :, 3]
        print(f"{name}: {im.size} {im.mode}  alpha min {a.min()} max {a.max()}  "
              f"corner alpha {a[0, 0]},{a[0, -1]},{a[-1, 0]},{a[-1, -1]}")


if __name__ == "__main__":
    main()

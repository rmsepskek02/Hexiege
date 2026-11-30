# -*- coding: utf-8 -*-
"""
make_meteor_textures.py — 메테오 예고/착탄 VFX 용 알파 텍스처 3장 생성 + 저장된 PNG 를 다시 읽어 알파 프로파일 측정.

만드는 파일:
  - vfx_meteor_warning_ring.png (512×512) : 바닥 예고의 고정 링(착탄 충격파에도 같은 텍스처를 쓴다)
  - vfx_meteor_warning_fill.png (256×256) : 바닥 예고 안쪽을 채우는 원판
  - vfx_meteor_scorch.png       (512×512) : 착탄 뒤 그을음 자국(거친 가장자리 + 얼룩 + 방사 줄무늬)

초보자를 위한 기본 개념:
  - 모든 텍스처는 RGB 를 흰색(255)으로 두고 알파(투명도)만 모양을 가진다. 색은 Unity 파티클의 Start Color 가 입힌다.
    → 같은 텍스처를 색만 바꿔 여러 VFX 에 재사용할 수 있다.
  - r = (픽셀 중심과 텍스처 중심 사이 거리) / 반폭. 텍스처 가장자리 한가운데가 r=1, 모서리 쪽은 r>1 이다.
    모든 모양은 r 의 함수(동심원 기준)로 정의하고, r ≥ 0.98 은 알파 0 으로 둔다(가장자리 잘림·번짐 방지).
  - 측정(measure)은 「계산한 숫자」가 아니라 「저장된 PNG 파일」을 다시 읽어서 한다(저장 과정의 반올림까지 포함한 실제 값).
  사양(「BRIEF」 = 2026-11-29 시험 때 asset-prompt-crafter 가 준 브리프, 원본은 저장소에 없음)의 핵심은
  Assets/_Project/Docs/_Tasks/2026-11-29/10_47_procedural-asset-trial/Plan.md 4-3 · 4-4절에 있다.

실행 방법 (Windows 는 `python`, macOS/Linux 는 환경에 따라 `python3`):
  python Tools/AssetGen/make_meteor_textures.py
      → ./assetgen_out/ 에 PNG 3장 + 측정 결과 meteor_texture_profile.txt
  python Tools/AssetGen/make_meteor_textures.py --out D:/tmp/meteor --report D:/tmp/meteor/profile.txt

의존성: Python 3.9 이상 · Pillow · numpy   (설치: python -m pip install pillow numpy)

출력 폴더 주의:
  - 기본값은 「명령을 실행한 현재 폴더」 아래 assetgen_out/ 이다. 저장소 Assets/ 에 바로 쓰지 않도록 일부러 이렇게 정했다.
    확인 뒤 필요한 파일만 직접 Assets/_Project/Art/VFX/Meteor/ 로 옮긴다(이미 있는 파일의 .meta 는 그대로 둔다).
  - 저장소 루트에서 실행하면 루트에 assetgen_out/ 이 생기고 git status 에 '추적 안 됨'으로 보인다. 다 쓰면 지운다.

재현성: 그을음의 난수는 scorch_alpha(seed=7) 로 고정되어 매번 같은 그림이 나온다(링·원판은 난수 없음).
  scorch_alpha 안에서 난수를 꺼내는 순서(각도 잡음 → 얼룩 2겹 → 줄무늬)를 바꾸면 그림이 달라진다.
  2026-11-29 확인: Python 3.13 · Pillow 13.0.0 · numpy 2.5.3 에서 커밋 ce1cd2f 의 텍스처 3장과 sha256 까지 같았다.
  다른 버전/OS 에서는 PNG 압축 바이트가 다를 수 있다(확인 안 함).
"""
import argparse
from pathlib import Path
import numpy as np
from PIL import Image


def radius_grid(n):
    """n×n 텍스처의 픽셀마다 (r, 각도) 배열을 만든다. r = 픽셀 중심과 텍스처 중심의 거리 / 반폭(n/2)."""
    c = (np.arange(n) + 0.5) - n / 2.0
    x, y = np.meshgrid(c, c)
    return np.sqrt(x * x + y * y) / (n / 2.0), np.arctan2(y, x)


def smoothstep(e0, e1, v):
    """v 가 e0 → e1 로 갈 때 0 → 1 로 부드럽게(S 자 곡선) 오르는 값. 경계가 칼같지 않게 만들 때 쓴다."""
    t = np.clip((v - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def cos_fall(v, a, b):
    """a 에서 1 → b 에서 0 으로 내려가는 코사인 곡선 0.5(1+cos(π(r−a)/(b−a))). 바깥 가장자리 페이드용."""
    t = np.clip((v - a) / (b - a), 0.0, 1.0)
    return 0.5 * (1.0 + np.cos(np.pi * t))


def ring_alpha(r):
    """예고 링: r 0.83~0.87 에서 부드럽게 켜지고, 0.87~0.94 는 꽉 찬 띠(알파 1), 0.94~0.98 에서 꺼진다."""
    a = np.zeros_like(r)
    a = np.where((r >= 0.83) & (r < 0.87), smoothstep(0.83, 0.87, r), a)
    a = np.where((r >= 0.87) & (r <= 0.94), 1.0, a)
    a = np.where((r > 0.94) & (r < 0.98), cos_fall(r, 0.94, 0.98), a)
    return a


def fill_alpha(r):
    """예고 원판: r ≤ 0.90 은 알파 1, 0.90~0.98 에서 코사인으로 꺼진다(실제 투명도는 파티클 색 알파로 조절)."""
    a = np.where(r <= 0.90, 1.0, 0.0)
    a = np.where((r > 0.90) & (r < 0.98), cos_fall(r, 0.90, 0.98), a)
    return a


def periodic_noise(theta, rng, harmonics):
    """
    각도 방향으로 끊김 없는(한 바퀴 돌면 이어지는) 잡음: 정수 배 사인 여러 개의 합, 결과 −1~1 근처.
    정수 배(k)라서 0° 와 360° 의 값이 같다 → 가장자리에 이음매가 생기지 않는다. 위상은 rng 로 무작위.
    """
    v = np.zeros_like(theta)
    total = 0.0
    for k in harmonics:
        amp = 1.0 / k
        v += amp * np.sin(k * theta + rng.uniform(0, 2 * np.pi))
        total += amp
    return v / total


def value_noise_2d(n, cells, rng):
    """
    격자 값 잡음 — 그을음 내부 얼룩용. (cells+1)² 격자점에 0~1 난수를 두고, 그 사이를 부드럽게(smoothstep 가중)
    보간해 n×n 으로 펼친다. cells 가 작을수록 큰 얼룩, 클수록 잔 얼룩.
    """
    g = rng.uniform(0, 1, (cells + 1, cells + 1))
    t = (np.arange(n) + 0.5) / n * cells
    i = np.floor(t).astype(int)
    f = t - i
    f = f * f * (3 - 2 * f)
    i1 = np.minimum(i + 1, cells)
    gy0 = g[i][:, i] * (1 - f)[None, :] + g[i][:, i1] * f[None, :]
    gy1 = g[i1][:, i] * (1 - f)[None, :] + g[i1][:, i1] * f[None, :]
    return gy0 * (1 - f)[:, None] + gy1 * f[:, None]


def scorch_alpha(n, seed=7):
    """그을음 알파(n×n)와 r 배열을 돌려준다. seed 고정 → 재현 가능. 난수를 꺼내는 순서를 바꾸지 말 것."""
    rng = np.random.default_rng(seed)
    r, th = radius_grid(n)
    # 거친 가장자리: 평균 0.92, 각도 잡음 ±0.03 → 0.89~0.95
    edge = 0.92 + 0.03 * periodic_noise(th, rng, [3, 5, 7, 11, 17, 23])
    # 안쪽 밀도: 중심 0.85 → 가장자리 근처 0.65 로 완만히
    body = 0.85 - 0.20 * smoothstep(0.0, 0.9, r)
    # 내부 얼룩(값 잡음 두 겹) ±12%
    blot = 0.6 * value_noise_2d(n, 8, rng) + 0.4 * value_noise_2d(n, 20, rng)
    body = body * (0.88 + 0.24 * blot)
    # 방사 줄무늬 9개(각도·폭·세기 불균일): 줄무늬 사이를 조금 옅게 → 상대적으로 진한 빛살
    streak = np.zeros_like(r)
    count = 9
    base = np.sort(rng.uniform(0, 2 * np.pi, count))
    for ang in base:
        width = rng.uniform(0.05, 0.14)
        strength = rng.uniform(0.5, 1.0)
        d = np.angle(np.exp(1j * (th - ang)))
        streak = np.maximum(streak, strength * np.exp(-(d / width) ** 2))
    # 줄무늬는 바깥쪽에서 강하게(0.35 안쪽은 영향 적음)
    radial_w = smoothstep(0.30, 0.80, r)
    body = body * (1.0 - 0.30 * radial_w * (1.0 - streak))
    # 줄무늬 끝은 가장자리를 조금 넘어 뾰족하게(최대 +0.02, 단 0.98을 넘지 않음)
    edge_eff = np.minimum(edge + 0.02 * streak, 0.955)
    # 가장자리 페이드: edge_eff-0.05 에서 시작해 edge_eff+0.025 에서 0
    fade = 1.0 - smoothstep(edge_eff - 0.05, edge_eff + 0.025, r)
    a = np.clip(body, 0, 1) * fade
    a = np.where(r >= 0.98, 0.0, a)
    return a, r


def save_white_alpha(path, alpha):
    """알파 배열(0~1)을 RGB 흰색 + 알파 8bit RGBA PNG 로 저장한다(0~1 → 0~255 반올림)."""
    n = alpha.shape[0]
    rgba = np.zeros((n, n, 4), dtype=np.uint8)
    rgba[..., :3] = 255
    rgba[..., 3] = np.clip(np.round(alpha * 255.0), 0, 255).astype(np.uint8)
    Image.fromarray(rgba, "RGBA").save(path)


def measure(path, world_half, lines, name):
    """저장된 PNG를 다시 읽어 알파 프로파일 측정(q). world_half = 입자 크기/2."""
    img = np.asarray(Image.open(path)).astype(np.float64)
    a = img[..., 3] / 255.0
    n = a.shape[0]
    r, _ = radius_grid(n)
    lines.append(f"== {name} ({n}x{n}), world half-width {world_half:.4f}")
    lines.append(f"  corner alpha max (8x8 corners) = {max(a[:8,:8].max(), a[:8,-8:].max(), a[-8:,:8].max(), a[-8:,-8:].max()):.4f}")
    border = np.concatenate([a[:4, :].ravel(), a[-4:, :].ravel(), a[:, :4].ravel(), a[:, -4:].ravel()])
    lines.append(f"  outer 4px border alpha max = {border.max():.4f}")
    nz = r[a > 0]
    lines.append(f"  last nonzero r = {nz.max():.4f} -> world {nz.max()*world_half:.4f}")
    # 0.005 폭 방사 구간 평균
    edges = np.arange(0, 1.0001, 0.005)
    prof = []
    for i in range(len(edges) - 1):
        m = (r >= edges[i]) & (r < edges[i + 1])
        prof.append((edges[i], a[m].mean() if m.any() else 0.0))
    dense = [e for e, v in prof if v >= 0.99]
    if dense:
        lines.append(f"  dense(>=0.99) band r {min(dense):.3f}~{max(dense)+0.005:.3f} -> world {min(dense)*world_half:.4f}~{(max(dense)+0.005)*world_half:.4f}")
    # 바깥쪽에서 처음 0.5 아래로 떨어지는 r
    half = None
    for (e, v), (e2, v2) in zip(prof, prof[1:]):
        if v >= 0.5 > v2 and e > 0.5:
            half = e2
    if half is not None:
        lines.append(f"  outer alpha-0.5 crossing r ~ {half:.3f} -> world {half*world_half:.4f}")
    for lo, hi in [(0, 0.5), (0.5, 0.8), (0.8, 0.83), (0.83, 0.87), (0.87, 0.90), (0.90, 0.94), (0.94, 0.96), (0.96, 0.98), (0.98, 1.0)]:
        m = (r >= lo) & (r < hi)
        lines.append(f"  r {lo:.2f}-{hi:.2f}: mean {a[m].mean():.4f} max {a[m].max():.4f}")
    return prof


def main():
    """명령줄 인자를 읽어 텍스처 3장을 저장하고, 저장된 파일을 다시 재서 결과를 화면과 txt 에 적는다."""
    ap = argparse.ArgumentParser(description="메테오 VFX 알파 텍스처(흰색 + 알파)를 만들고 알파 프로파일을 잰다.")
    ap.add_argument("--out", "-o", type=Path, default=Path("assetgen_out"),
                    help="출력 폴더(기본: 현재 폴더 기준 ./assetgen_out). 없으면 만든다.")
    ap.add_argument("--report", type=Path, default=None,
                    help="측정 결과 txt 경로(기본: <출력 폴더>/meteor_texture_profile.txt)")
    args = ap.parse_args()
    out = args.out.resolve()
    out.mkdir(parents=True, exist_ok=True)
    report = (args.report or (out / "meteor_texture_profile.txt")).resolve()
    print(f"출력 폴더: {out}")
    lines = []
    # 예고 입자 크기: 링의 바깥 끝(r=0.94, 알파 1 띠의 끝)이 월드 반경 2.0 에 오도록 → 지름 2×2.0/0.94
    size_warn = 2 * 2.0 / 0.94  # 입자 크기 4.2553 (Unity 파티클 Start Size)
    r512, _ = radius_grid(512)
    save_white_alpha(out / "vfx_meteor_warning_ring.png", ring_alpha(r512))
    r256, _ = radius_grid(256)
    save_white_alpha(out / "vfx_meteor_warning_fill.png", fill_alpha(r256))
    sc, _ = scorch_alpha(512)
    save_white_alpha(out / "vfx_meteor_scorch.png", sc)
    lines.append(f"warning particle size = {size_warn:.4f}")
    measure(out / "vfx_meteor_warning_ring.png", size_warn / 2, lines, "ring")
    measure(out / "vfx_meteor_warning_fill.png", size_warn / 2, lines, "fill")
    measure(out / "vfx_meteor_scorch.png", 2.0, lines, "scorch (particle 4.0)")
    # 착탄 충격파: 링 텍스처를 끝 크기 4.49 로 사용
    measure(out / "vfx_meteor_warning_ring.png", 4.49 / 2, lines, "ring as shockwave end size 4.49")
    # 그을음 중심 알파
    img = np.asarray(Image.open(out / "vfx_meteor_scorch.png")).astype(np.float64)[..., 3] / 255
    lines.append(f"scorch center 32x32 mean alpha = {img[240:272,240:272].mean():.4f}")
    report.parent.mkdir(parents=True, exist_ok=True)
    report.write_text("\n".join(lines) + "\n", encoding="utf-8")
    print("\n".join(lines))


if __name__ == "__main__":
    main()

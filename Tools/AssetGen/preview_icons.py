# -*- coding: utf-8 -*-
"""
preview_icons.py — 아이콘 3장을 128 · 64 · 48px 로 줄여 밝은 배경 줄 / 어두운 배경 줄에 나란히 놓은 미리보기.
목적: 게임 UI 처럼 작게 보일 때 실루엣만으로 서로 구분되는지, 연한 색(바람 리본)이 밝은 배경에서도 떨어져 보이는지 확인.
축소는 LANCZOS(고품질). 실제 Unity 는 밉맵/Bilinear 로 줄이므로 결과가 조금 다를 수 있다(추정 — Unity 미실행).
이 그림은 확인용일 뿐 게임 에셋이 아니다 → 저장소에 넣지 않는다.

실행 방법 (Windows 는 `python`, macOS/Linux 는 환경에 따라 `python3`):
  python Tools/AssetGen/preview_icons.py
      → ./assetgen_out/ 에 있는 아이콘 3장을 읽어 ./assetgen_out/preview_icons_small.png 를 만든다
        (보통 make_icons.py 를 기본 출력 폴더로 돌린 직후에 쓴다)
  python Tools/AssetGen/preview_icons.py --icons Assets/_Project/Sprites/UI/Icons --out D:/tmp/preview
      → 저장소에 이미 있는 아이콘을 읽기만 하고, 미리보기는 저장소 밖 폴더에 쓴다

  --icons(읽을 폴더)와 --out(쓸 폴더)를 나눈 이유: 저장소 Assets/ 의 아이콘을 살펴볼 때 미리보기 PNG 가
  Assets/ 안에 생기면 Unity 가 임포트해 버리기 때문이다. --out 의 기본값은 ./assetgen_out 이다.

의존성: Python 3.9 이상 · Pillow   (설치: python -m pip install pillow numpy)
글꼴: DejaVuSans(리눅스) → Arial(윈도우) 순서로 찾고, 둘 다 없으면 Pillow 기본 글꼴로 크기 숫자만 적는다.
새 아이콘을 추가했으면 아래 NAMES 목록에 파일 이름을 더한다.
"""
import argparse
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

NAMES = ["ui_icon_skill_meteor.png", "ui_icon_skill_airstrike.png", "ui_icon_skill_foresttailwind.png"]
SIZES = [128, 64, 48]
BGS = [(242, 242, 242), (42, 42, 46)]   # 밝은 배경 줄, 어두운 배경 줄
GAP = 16


def load_font(size):
    """크기 표시용 글꼴을 찾는다. 운영체제마다 있는 글꼴이 달라 후보를 차례로 시도한다."""
    for cand in ("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", "DejaVuSans.ttf", "arial.ttf"):
        try:
            return ImageFont.truetype(cand, size)
        except OSError:
            continue
    return ImageFont.load_default()


def main():
    """아이콘 폴더에서 NAMES 의 PNG 를 읽어, 크기별 · 배경별로 나란히 붙인 미리보기 한 장을 저장한다."""
    ap = argparse.ArgumentParser(description="아이콘 축소 미리보기(밝은/어두운 배경)를 만든다.")
    ap.add_argument("--icons", type=Path, default=Path("assetgen_out"),
                    help="아이콘 PNG 를 읽을 폴더(기본: ./assetgen_out)")
    ap.add_argument("--out", "-o", type=Path, default=Path("assetgen_out"),
                    help="미리보기를 쓸 폴더(기본: ./assetgen_out). 없으면 만든다.")
    args = ap.parse_args()
    icon_dir = args.icons.resolve()
    icons = [Image.open(icon_dir / n).convert("RGBA") for n in NAMES]
    group_w = [3 * s + 4 * GAP for s in SIZES]           # 크기별 묶음 폭(아이콘 3개 + 여백)
    W = sum(group_w) + GAP
    row_h = max(SIZES) + 2 * GAP + 24
    img = Image.new("RGB", (W, row_h * len(BGS)), (255, 255, 255))
    dr = ImageDraw.Draw(img)
    font = load_font(14)
    for r, bg in enumerate(BGS):
        y0 = r * row_h
        dr.rectangle([0, y0, W, y0 + row_h], fill=bg)
        x = GAP
        for gi, s in enumerate(SIZES):
            dr.text((x, y0 + 4), f"{s}px", fill=(128, 128, 128), font=font)
            xx = x + GAP
            for ic in icons:
                small = ic.resize((s, s), Image.LANCZOS)
                img.paste(small, (xx, y0 + 24 + GAP + (max(SIZES) - s) // 2), small)
                xx += s + GAP
            x += group_w[gi]
    out_dir = args.out.resolve()
    out_dir.mkdir(parents=True, exist_ok=True)
    out = out_dir / "preview_icons_small.png"
    img.save(out)
    print(out, img.size)


if __name__ == "__main__":
    main()

# -*- coding: utf-8 -*-
"""
sfx_measure.py — 만들어진 wav 를 다시 읽어서(=생성 코드의 계산을 믿지 않고 파일 자체를) 측정하고,
파형 미리보기 그림(preview_waveforms.png)을 만든다.

측정 정의는 Unity 보정 도구 SfxNormalizeCore.cs 와 같다:
  - 샘플값 = 16bit 정수 / 32768
  - 피크 dBFS = 최대 |샘플| 의 dB
  - 체감 크기 = 50ms(2205 샘플) 창을 한 칸씩 밀며 잰 RMS 의 최댓값 → dB
  - 소리 구간 = 피크 대비 −40dB 보다 큰 첫 샘플 ~ 마지막 샘플 (끝 = 마지막 인덱스 + 1)

실행 방법 (Windows 는 `python`, macOS/Linux 는 환경에 따라 `python3`):
  python Tools/AssetGen/sfx_measure.py
      → ./assetgen_out/ 의 wav 3개를 재고, 파형 그림을 ./assetgen_out/preview_waveforms.png 로 저장
        (보통 sfx_synth.py 를 기본 출력 폴더로 돌린 직후에 쓴다)
  python Tools/AssetGen/sfx_measure.py Assets/_Project/Audio/SFX/UI Assets/_Project/Audio/SFX/Units --out D:/tmp/m
      → 저장소에 이미 있는 wav 를 읽기만 하고(폴더 여러 개 또는 wav 파일 경로를 직접 줘도 됨), 그림은 저장소 밖에 쓴다
  읽을 위치(위치 인자)와 그림을 쓸 폴더(--out)를 나눈 이유: Assets/ 안에 미리보기 PNG 가 생기면 Unity 가 임포트해 버린다.
  각 이름(FILES 표)을 주어진 폴더/파일 중에서 찾는다. 하나라도 못 찾으면 어디를 찾았는지 알려 주고 끝난다.
  새 효과음을 추가했으면 FILES 표에 (이름, 파일 길이 상한, 목표 소리 구간) 한 줄을 더한다.

의존성: Python 3.9 이상 · numpy · Pillow   (설치: python -m pip install pillow numpy)

판정(verdict) OK 조건: 모노 · 44100Hz · 16bit · 피크 ≤ −1dBFS · 체감 크기 −26±0.5dB · 파일 길이와 소리 구간 ≤ 상한.

Unity 보정 도구와의 교차 측정(선택 — 이 파이썬 측정이 도구와 정말 같은 값을 내는지 확인하고 싶을 때):
  Assets/Editor/Tools/SfxNormalizeCore.cs 는 System 이름공간만 쓰고 UnityEngine 을 참조하지 않는다.
  그래서 저장소 밖 임시 폴더에 .NET 콘솔 프로젝트(dotnet new console, net8.0)를 만들고 이 파일을 「복사」해 넣은 뒤,
  Program.cs 에서 SfxNormalizeCore.Normalize(File.ReadAllBytes(경로)) 를 불러 결과의 Before(PeakDbfs · LoudnessDb ·
  SoundStartSec · SoundEndSec)와 TargetGainDb · Outcome 을 출력하면(OutputBytes 는 버리고 파일은 쓰지 않음)
  도구와 같은 계산 코드로 잰 값이 나온다. 2026-11-29 시험 때 이 방법으로 이 스크립트와 값이 맞는 것을 확인했다.
  그 콘솔 프로젝트는 SfxNormalizeCore.cs 의 사본을 품게 되므로(원본과 중복 → 원본이 바뀌면 말없이 어긋남)
  저장소에 넣지 않는다. 필요할 때마다 임시 폴더에 새로 만들고, 그때의 원본을 복사한다.
"""
import argparse
import wave
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFont

FILES = [("sfx_ui_button_click.wav", 0.5, None),     # (이름, 길이 상한초, 목표 소리 구간초)
         ("sfx_gun_medium_attack.wav", 0.40, 0.30),
         ("sfx_blade_medium_attack.wav", 0.45, 0.38)]


def read(path):
    """wav 를 읽어 (실수 배열, 채널, 샘플레이트, 비트) 를 돌려준다. (16bit 모노 전제 — 아니면 판정에서 FAIL 로 드러난다)"""
    # wave.open 은 파이썬 버전에 따라 Path 객체를 못 받으므로 문자열로 바꿔 넘긴다.
    with wave.open(str(path), "rb") as w:
        ch, sw, sr, n = w.getnchannels(), w.getsampwidth(), w.getframerate(), w.getnframes()
        raw = w.readframes(n)
    x = np.frombuffer(raw, dtype="<i2").astype(np.float64) / 32768.0
    return x, ch, sr, sw * 8


def measure(x, sr):
    """길이·소리 구간·피크·50ms RMS 를 계산한다."""
    peak = np.max(np.abs(x))
    th = peak * 10 ** (-40 / 20)
    idx = np.nonzero(np.abs(x) > th)[0]
    first, last = idx[0], idx[-1]
    w = int(round(sr * 0.05))
    c = np.concatenate([[0.0], np.cumsum(x ** 2)])
    rms = np.sqrt((c[w:] - c[:-w]).max() / w)
    return dict(dur=len(x) / sr, start=first / sr, end=(last + 1) / sr,
                span=(last + 1 - first) / sr, peak=20 * np.log10(peak), rms=20 * np.log10(rms))


def find_wav(name, sources):
    """
    sources(폴더 또는 wav 파일 경로 목록)에서 name 과 같은 이름의 wav 를 찾는다.
    파일 경로를 직접 줬으면 파일 이름이 같은지, 폴더를 줬으면 그 폴더 바로 아래에 있는지 본다. 없으면 None.
    """
    for src in sources:
        if src.is_file() and src.name == name:
            return src
        if src.is_dir() and (src / name).is_file():
            return src / name
    return None


def main():
    """명령줄 인자로 받은 위치에서 FILES 의 wav 를 찾아 재고, 표와 파형 미리보기 그림을 만든다."""
    ap = argparse.ArgumentParser(description="효과음 wav 를 다시 읽어 측정하고 파형 미리보기를 그린다.")
    ap.add_argument("sources", nargs="*", type=Path,
                    help="wav 를 찾을 폴더 또는 wav 파일 경로(여러 개 가능). 생략하면 ./assetgen_out")
    ap.add_argument("--out", "-o", type=Path, default=Path("assetgen_out"),
                    help="preview_waveforms.png 를 쓸 폴더(기본: ./assetgen_out). 없으면 만든다.")
    args = ap.parse_args()
    sources = [p.resolve() for p in (args.sources or [Path("assetgen_out")])]
    paths = {}
    for name, _, _ in FILES:
        found = find_wav(name, sources)
        if found is None:
            ap.error(f"{name} 을(를) 찾지 못했습니다. 찾은 곳: {[str(p) for p in sources]}")
        paths[name] = found
    rows = []
    print(f"{'file':30s} {'ch':>2} {'sr':>6} {'bit':>3} {'len(s)':>7} {'start(ms)':>9} {'span(s)':>8} "
          f"{'peak':>7} {'rms50':>7}  verdict")
    for name, cap, tgt in FILES:
        x, ch, sr, bits = read(paths[name])
        m = measure(x, sr)
        ok = (ch == 1 and sr == 44100 and bits == 16 and m["peak"] <= -1.0
              and abs(m["rms"] + 26.0) <= 0.5 and m["dur"] <= cap and m["span"] <= cap)
        print(f"{name:30s} {ch:>2} {sr:>6} {bits:>3} {m['dur']:7.4f} {m['start']*1000:9.2f} {m['span']:8.4f} "
              f"{m['peak']:7.2f} {m['rms']:7.2f}  {'OK' if ok else 'FAIL'} (cap {cap}s, target span {tgt})")
        rows.append((name, x, sr, m))
    out_dir = args.out.resolve()
    out_dir.mkdir(parents=True, exist_ok=True)
    out = out_dir / "preview_waveforms.png"
    draw_preview(rows, out)
    print(f"파형 미리보기: {out}")


def load_font(size):
    """제목 · 눈금 글꼴을 찾는다. 운영체제마다 있는 글꼴이 달라 후보를 차례로 시도한다."""
    for cand in ("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", "DejaVuSans.ttf", "arial.ttf"):
        try:
            return ImageFont.truetype(cand, size)
        except OSError:
            continue
    return ImageFont.load_default()


def draw_preview(rows, path):
    """세 파일의 파형(위)과 dB 엔벨로프(아래, −60~0dB)를 같은 시간 축(0~0.45초)으로 그린다."""
    W, H, pad = 1800, 420, 60
    img = Image.new("RGB", (W, H * len(rows)), (250, 250, 250))
    dr = ImageDraw.Draw(img)
    font = load_font(22)
    tmax = 0.45
    for r, (name, x, sr, m) in enumerate(rows):
        y0 = r * H
        dr.rectangle([0, y0, W - 1, y0 + H - 1], outline=(180, 180, 180))
        dr.text((pad, y0 + 8), f"{name}  len {m['dur']:.3f}s  span {m['span']:.3f}s  peak {m['peak']:.2f} dBFS  "
                f"RMS50 {m['rms']:.2f} dB", fill=(0, 0, 0), font=font)
        # 시간 눈금 (50ms 마다)
        for k in range(0, 10):
            tx = pad + (W - 2 * pad) * (k * 0.05) / tmax
            dr.line([tx, y0 + 40, tx, y0 + H - 10], fill=(220, 220, 220))
            dr.text((tx + 2, y0 + H - 32), f"{k*50}ms", fill=(120, 120, 120), font=font)
        # 파형: 픽셀 열마다 최소~최대를 세로선으로
        top, mid_h = y0 + 45, 160
        cy = top + mid_h / 2
        cols = W - 2 * pad
        # 표시 배율: 파일 피크를 칸 높이의 90% 로 맞춘다(피크가 −10~−16dBFS 라 절대 눈금이면 파형이 너무 납작함).
        #   그래서 −1dBFS 상한선은 이 칸에 그리지 않고, 수치(peak)를 제목 줄에 적는다.
        disp = np.max(np.abs(x)) / 0.9
        dr.text((W - pad - 330, y0 + 50), "waveform: peak-normalized view", fill=(120, 120, 120), font=font)
        for c in range(cols):
            a = int(c / cols * tmax * sr)
            b = int((c + 1) / cols * tmax * sr)
            if a >= len(x):
                break
            seg = x[a:max(b, a + 1)]
            dr.line([pad + c, cy - seg.max() / disp * mid_h / 2, pad + c, cy - seg.min() / disp * mid_h / 2],
                    fill=(30, 90, 200))
        # dB 엔벨로프(5ms 창 RMS) — −60dB 아래는 바닥
        etop = top + mid_h + 20
        eh = H - (etop - y0) - 40
        win = int(0.005 * sr)
        pts = []
        for c in range(cols):
            a = int(c / cols * tmax * sr)
            if a >= len(x):
                break
            seg = x[a:a + win]
            v = 20 * np.log10(max(np.sqrt(np.mean(seg ** 2)), 1e-6))
            pts.append((pad + c, etop + eh * (min(max(-v, 0), 60) / 60)))
        dr.line(pts, fill=(20, 140, 60), width=2)
        dr.text((W - pad - 420, etop + 4), "green: 5ms RMS dBFS / orange: -26", fill=(120, 120, 120), font=font)
        for dbv in (0, -20, -26, -40, -60):
            yy = etop + eh * (-dbv / 60)
            dr.line([pad, yy, W - pad, yy], fill=(200, 200, 200) if dbv != -26 else (240, 160, 0))
            dr.text((5, yy - 12), f"{dbv}", fill=(100, 100, 100), font=font)
        # 소리 구간 표시
        for t in (m["start"], m["end"]):
            tx = pad + (W - 2 * pad) * t / tmax
            dr.line([tx, top, tx, etop + eh], fill=(160, 0, 160), width=2)
    img.save(path)


if __name__ == "__main__":
    main()

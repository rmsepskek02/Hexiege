# -*- coding: utf-8 -*-
"""
iconlib.py — 만화풍(카툰) 아이콘을 코드로 그리기 위한 공용 도구 모음 (Pillow + numpy 만 사용).

핵심 아이디어 (유니티 초급 개발자를 위한 설명):
  1) "마스크(mask)" = 흑백 그림. 흰색(255) = 그 부품이 차지하는 자리, 검정(0) = 빈 자리.
     운석의 돌, 불꽃, 비행기 날개 같은 부품을 각각 마스크로 만든 뒤, 마스크 모양대로 색을 칠한다.
     (포토샵의 '선택 영역'과 같은 개념)
  2) 4배 크게(4096×4096) 그린 뒤 마지막에 1024 로 줄인다(LANCZOS 축소).
     크게 그릴 때 생기는 계단 모양 가장자리가 줄이면서 평균되어 매끄러워진다(= 안티에일리어싱).
  3) 외곽선 = 마스크를 "팽창(dilate)"시켜 조금 더 뚱뚱하게 만든 모양을 검정으로 먼저 칠하고,
     그 위에 원래 모양을 색으로 칠한다. 팽창한 만큼이 검은 테두리로 남는다.
     팽창은 "가우시안 흐림 → 임계값" 방식으로 한다: 흐리게 번진 가장자리 중 아주 옅은 곳까지
     '안쪽'으로 쳐주면, 원래 모양보다 일정 거리만큼 넓어진 모양이 된다(모서리는 자연스럽게 둥글어짐).
  4) 셀 셰이딩(cel shading, 만화식 2~3단 명암) = 부품 마스크와 "조금 밀어낸 같은 마스크"의 차이로
     가장자리 띠(rim)를 얻어 그림자/하이라이트 색을 칠한다. 그라데이션 대신 경계가 분명한 색 띠.

좌표 규칙: 모든 함수는 최종 1024 캔버스 기준 좌표(px)를 받고, 내부에서 K(=4) 를 곱해 4096 에 그린다.
          y 는 아래로 갈수록 커진다(이미지 좌표).

이 파일은 직접 실행하지 않는다. make_icons.py 가 `from iconlib import ...` 로 불러 쓴다.
  - 두 파일은 반드시 같은 폴더(Tools/AssetGen/)에 있어야 한다.
    파이썬은 실행한 스크립트가 있는 폴더를 import 검색 경로 맨 앞에 넣기 때문에, 어느 폴더에서 실행하든
    `python Tools/AssetGen/make_icons.py ...` 처럼 부르면 이 파일을 찾는다(__init__.py 불필요).
  - 의존성: Python 3.9 이상 · Pillow · numpy   (설치: python -m pip install pillow numpy)
  - 새 아이콘을 그릴 때도 이 도구 모음(마스크 → 외곽선 → 기본색 → 그림자/하이라이트 띠)을 그대로 쓰면
    기존 스킬 아이콘 3장과 같은 화풍(굵은 검정 외곽선 + 셀 셰이딩)이 유지된다.
  - 이 파일의 숫자(K, 팽창 임계값 6/250, 그라데이션 1.06→0.93 등)를 바꾸면 이미 만든 아이콘과 결과가 달라진다.
    기존 아이콘을 다시 만들 일이 있으면 바꾸지 말고, 새 화풍이 필요하면 새 함수를 추가한다.
"""
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

K = 4                 # 확대 배율(4096 / 1024)
S = 1024 * K          # 작업 캔버스 한 변(px)


# ───────────────────────── 색 ─────────────────────────

def hexc(h):
    """'#FF5A1F' 같은 16진 색 문자열 → (R, G, B) 튜플."""
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


OUTLINE = hexc("#0A0A0A")   # BRIEF: 외곽선 #0A0A0A
WHITE = (255, 255, 255)


# ───────────────────────── 마스크 만들기 ─────────────────────────

def new_mask():
    """빈(전부 0) 4096 마스크."""
    return Image.new("L", (S, S), 0)


def _pts(pts):
    """1024 좌표 목록 → 4096 좌표 목록."""
    return [(x * K, y * K) for x, y in pts]


def poly_mask(pts):
    """다각형 하나를 채운 마스크."""
    m = new_mask()
    ImageDraw.Draw(m).polygon(_pts(pts), fill=255)
    return m


def ellipse_mask(cx, cy, rx, ry=None):
    """중심 (cx,cy), 반지름 rx·ry 타원 마스크."""
    ry = rx if ry is None else ry
    m = new_mask()
    ImageDraw.Draw(m).ellipse([(cx - rx) * K, (cy - ry) * K, (cx + rx) * K, (cy + ry) * K], fill=255)
    return m


def union(*ms):
    """여러 마스크의 합집합(어느 하나라도 칠해진 곳)."""
    out = ms[0]
    for m in ms[1:]:
        out = ImageChops.lighter(out, m)
    return out


def inter(a, b):
    """교집합(둘 다 칠해진 곳)."""
    return ImageChops.darker(a, b)


def sub(a, b):
    """차집합 a − b (a 에서 b 자리를 지운 것)."""
    return ImageChops.subtract(a, b)


def shift(m, dx, dy):
    """마스크를 (dx, dy) 만큼(1024 기준 px) 평행 이동. 밀려 나간 자리는 0."""
    out = new_mask()
    out.paste(m, (int(round(dx * K)), int(round(dy * K))))
    return out


def dilate(m, r):
    """
    마스크를 r px(1024 기준)만큼 바깥으로 넓힌다(팽창).
    가우시안 흐림 σ = r/2 후 '번진 값이 2.3% 이상인 곳'을 안쪽으로 치면, 곧은 가장자리 기준으로
    정확히 2σ = r 만큼 넓어진다(정규분포에서 −2σ 지점의 누적값 ≈ 2.3%).
    """
    if r <= 0:
        return m
    b = m.filter(ImageFilter.GaussianBlur(r * K / 2.0))
    return b.point(lambda v: 255 if v >= 6 else 0)


def erode(m, r):
    """마스크를 r px 만큼 안쪽으로 줄인다(수축) — 팽창의 반대."""
    if r <= 0:
        return m
    b = m.filter(ImageFilter.GaussianBlur(r * K / 2.0))
    return b.point(lambda v: 255 if v >= 250 else 0)


def rim(m, dx, dy):
    """
    가장자리 띠: 마스크 안의 점 p 중, p 에서 (dx,dy) 만큼 간 곳이 마스크 밖인 점들.
    예) rim(m, 40, 40) = 오른쪽 아래 가장자리 40px 두께의 초승달 띠 → 그림자 칠할 곳.
    """
    return sub(m, shift(m, -dx, -dy))


# ───────────────────────── 기하 도우미 ─────────────────────────

def rot(pts, ang_deg, cx, cy):
    """점 목록을 (cx,cy) 중심으로 ang_deg 만큼 회전(화면 기준 시계 방향이 +)."""
    a = math.radians(ang_deg)
    c, s = math.cos(a), math.sin(a)
    return [(cx + x * c - y * s, cy + x * s + y * c) for x, y in pts]


def ellipse_pts(cx, cy, rx, ry, n=90):
    """타원 둘레 점 목록(회전과 합치려고 다각형으로 만든다)."""
    return [(cx + rx * math.cos(2 * math.pi * i / n), cy + ry * math.sin(2 * math.pi * i / n)) for i in range(n)]


def catmull_rom(points, samples=24):
    """
    Catmull-Rom 스플라인: 조절점들을 매끄럽게 '지나가는' 곡선 점 목록을 만든다.
    바람 리본처럼 굽이치는 선을 손으로 찍은 몇 개 점으로 부드럽게 만들 때 쓴다.
    """
    p = [points[0]] + list(points) + [points[-1]]
    out = []
    for i in range(1, len(p) - 2):
        p0, p1, p2, p3 = (np.array(v, float) for v in (p[i - 1], p[i], p[i + 1], p[i + 2]))
        for j in range(samples):
            t = j / samples
            t2, t3 = t * t, t * t * t
            v = 0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3)
            out.append(tuple(v))
    out.append(tuple(points[-1]))
    return out


def stroke_mask(center_pts, widths):
    """
    굵기가 변하는 선(리본)을 마스크로 만든다. 선 위 점마다 수직 방향으로 ±굵기/2 만큼 벌린 두 줄을
    이어 다각형을 만들고, 꺾이는 곳 틈을 메우려고 점마다 원(둥근 이음)도 찍는다.
    widths: 점마다의 굵기(1024 px).
    """
    pts = np.array(center_pts, float)
    n = len(pts)
    tang = np.gradient(pts, axis=0)
    tang /= np.maximum(np.linalg.norm(tang, axis=1, keepdims=True), 1e-9)
    nor = np.stack([-tang[:, 1], tang[:, 0]], axis=1)
    w = np.asarray(widths, float)[:, None] / 2.0
    left = pts + nor * w
    right = pts - nor * w
    m = new_mask()
    d = ImageDraw.Draw(m)
    # 사각형 조각을 하나씩 칠한다(전체를 한 다각형으로 하면 급커브에서 자기 교차로 구멍이 날 수 있음)
    for i in range(n - 1):
        quad = [tuple(left[i]), tuple(left[i + 1]), tuple(right[i + 1]), tuple(right[i])]
        d.polygon(_pts(quad), fill=255)
    for i in range(n):
        r = w[i, 0]
        if r > 0.5:
            x, y = pts[i]
            d.ellipse([(x - r) * K, (y - r) * K, (x + r) * K, (y + r) * K], fill=255)
    return m


def arc_band_mask(cx, cy, radius, width, a0, a1, n=60):
    """
    호(arc) 모양 띠 — 하이라이트 반사 줄에 쓴다. 각도는 수학 방향(0°=오른쪽, 90°=위).
    양 끝은 둥글게(원 찍기).
    """
    pts = []
    for i in range(n + 1):
        a = math.radians(a0 + (a1 - a0) * i / n)
        pts.append((cx + radius * math.cos(a), cy - radius * math.sin(a)))
    return stroke_mask(pts, [width] * len(pts))


def sparkle_pts(cx, cy, R, r_ratio=0.22, rot_deg=0.0, n=160, sharp=5.0):
    """
    4갈래 반짝이(✦) 모양 점 목록. 반지름이 각도에 따라 R(뾰족 끝) ↔ r(오목한 허리)로 변한다.
    sharp 가 클수록 끝이 가늘고 허리가 더 오목하다.
    """
    out = []
    for i in range(n):
        t = 2 * math.pi * i / n
        k = abs(math.cos(2 * t)) ** sharp
        rad = R * (r_ratio + (1 - r_ratio) * k)
        a = t + math.radians(rot_deg)
        out.append((cx + rad * math.cos(a), cy + rad * math.sin(a)))
    return out


# ───────────────────────── 칠하기 ─────────────────────────

class Canvas:
    """투명 4096 RGBA 캔버스. paint(마스크, 색) 으로 마스크 자리에 색을 덮어 칠한다."""

    def __init__(self):
        self.im = Image.new("RGBA", (S, S), (0, 0, 0, 0))

    def paint(self, mask, rgb):
        """마스크 모양으로 불투명한 색을 칠한다(뒤에 칠한 것이 앞을 덮는다 = 레이어 순서)."""
        self.im.paste(tuple(rgb) + (255,), (0, 0, S, S), mask)

    def outline(self, mask, width):
        """마스크를 width px 팽창시킨 모양을 외곽선 색으로 칠한다(그 위에 원래 부품을 칠하면 테두리가 남음)."""
        self.paint(dilate(mask, width), OUTLINE)

    def finish(self, grad_top=1.06, grad_bottom=0.93, y_top=100, y_bottom=924):
        """
        1) 1024 로 LANCZOS 축소(Pillow 는 RGBA 를 알파 곱(premultiplied)으로 바꿔 줄이므로 가장자리 색이 번지지 않음).
        2) 위가 살짝 밝고 아래가 살짝 어두운 완만한 세로 그라데이션(기존 아이콘 관찰) — 밝기 배율 1.06 → 0.93.
           검정 외곽선은 배율을 곱해도 거의 검정이라 영향이 없다.
        3) 외곽 1px 테두리 알파를 0 으로 확정(배경 투명 보장).
        """
        small = self.im.resize((1024, 1024), Image.LANCZOS)
        a = np.asarray(small).astype(np.float32)
        y = np.arange(1024, dtype=np.float32)
        k = np.clip((y - y_top) / (y_bottom - y_top), 0, 1)
        f = grad_top + (grad_bottom - grad_top) * k
        a[:, :, :3] *= f[:, None, None]
        a = np.clip(np.round(a), 0, 255).astype(np.uint8)
        a[0, :, 3] = a[-1, :, 3] = a[:, 0, 3] = a[:, -1, 3] = 0
        return Image.fromarray(a, "RGBA")


def subject_bbox(img, thr=8):
    """알파가 thr 보다 큰 픽셀의 경계 상자(x0, y0, x1, y1) — 주체가 캔버스 어디까지 차지하는지 확인용."""
    a = np.asarray(img)[:, :, 3]
    ys, xs = np.nonzero(a > thr)
    return int(xs.min()), int(ys.min()), int(xs.max()), int(ys.max())


# ───────────────────────── 2026-12-02 추가 도우미 (스킬 아이콘 11장) ─────────────────────────
# 주의: 위의 기존 함수 · 상수는 그대로 두고 아래에 「추가만」 했다(기존 3장 sha256 재현 유지 — Plan 7-1).

def regular_poly_pts(cx, cy, R, n, rot_deg=0.0):
    """
    정 n 각형 꼭짓점 목록. R = 중심 → 꼭짓점 거리(외접 반지름).
    rot_deg = 0 이면 첫 꼭짓점이 오른쪽(0°)에 온다 → 육각형이면 FlatTop(위 · 아래 변이 평평).
    rot_deg = 30(육각형) 이면 PointyTop(위 · 아래가 뾰족).
    """
    return [(cx + R * math.cos(math.radians(rot_deg + 360.0 * i / n)),
             cy + R * math.sin(math.radians(rot_deg + 360.0 * i / n))) for i in range(n)]


def round_rect_pts(x0, y0, x1, y1, r, n=12):
    """
    모서리가 둥근 사각형의 점 목록. (x0,y0) = 왼쪽 위, (x1,y1) = 오른쪽 아래, r = 모서리 반지름.
    네 모서리마다 1/4 원을 n 조각으로 찍어 이어 붙인다.
    """
    corners = [(x1 - r, y0 + r, -90), (x1 - r, y1 - r, 0), (x0 + r, y1 - r, 90), (x0 + r, y0 + r, 180)]
    pts = []
    for cx, cy, a0 in corners:
        for i in range(n + 1):
            a = math.radians(a0 + 90.0 * i / n)
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def star_pts(cx, cy, R, r, n, rot_deg=-90.0):
    """
    뾰족한 별(폭발) 모양 점 목록: 바깥 끝 n 개(반지름 R)와 오목한 안쪽 점 n 개(반지름 r)를 번갈아 잇는다.
    rot_deg = −90 이면 첫 끝이 위를 향한다. 포구 화염 같은 「터지는」 모양에 쓴다.
    """
    pts = []
    for i in range(2 * n):
        rad = R if i % 2 == 0 else r
        a = math.radians(rot_deg + 180.0 * i / n)
        pts.append((cx + rad * math.cos(a), cy + rad * math.sin(a)))
    return pts


def plus_pts(cx, cy, size, arm_w):
    """
    더하기(+) 모양 회복 십자 점 목록. size = 전체 한 변 길이, arm_w = 팔 굵기.
    (게임에서 흔히 「회복」을 뜻하는 기호 — 재생의 뿌리 아이콘에서 쓴다)
    """
    h, a = size / 2.0, arm_w / 2.0
    return [(cx - a, cy - h), (cx + a, cy - h), (cx + a, cy - a), (cx + h, cy - a), (cx + h, cy + a),
            (cx + a, cy + a), (cx + a, cy + h), (cx - a, cy + h), (cx - a, cy + a), (cx - h, cy + a),
            (cx - h, cy - a), (cx - a, cy - a)]


# ───────────────────────── 2026-12-10 추가 도우미 (물안개 사당 아이콘 — 반투명 안개) ─────────────────────────
# 주의: 위의 기존 함수 · 상수는 그대로 두고 아래에 「추가만」 했다(기존 스킬 아이콘 15장이 바이트까지 그대로 나오게).
# 지금까지의 그리기(Canvas.paint)는 「불투명한 색을 마스크 모양으로 덮어 붙이기」뿐이라 반투명한 안개를 표현할 수 없다.
# 아래 네 함수는 「흐릿한 가장자리 · 옅은 정도 · 위아래로 옅어짐 · 아래 그림과 섞어 칠하기」를 더한다.
# 출처: 2026-12-10 물안개 시안 스크립트(scratchpad proto3.py)의 임시 도구를 그대로 옮김
#       (Assets/_Project/Docs/_Tasks/2026-12-10/08_49_mist-shrine-icon/Plan.md 4-1절).

def soft(mask, r):
    """
    마스크 가장자리를 r px(1024 기준)만큼 흐리게(가우시안 블러) 만든다.
    흑백이 딱 갈리던 경계가 회색 단계로 번져서, 칠하면 윤곽이 없는 「안개 같은」 가장자리가 된다.
    (dilate/erode 와 달리 마지막에 임계값으로 다시 흑백을 가르지 않는다 — 흐린 값을 그대로 쓴다)
    """
    return mask.filter(ImageFilter.GaussianBlur(r * K))


def scale_mask(mask, op):
    """
    마스크의 모든 값에 0~1 사이 배수 op 를 곱한다 = 그 마스크로 칠한 것 전체의 「불투명도」.
    예) op = 0.5 → 가장 진한 곳도 반쯤 비쳐 보인다.
    """
    return mask.point(lambda v: int(v * op))


def vgrad(ya, va, yb, vb):
    """
    세로 그라데이션 마스크(캔버스 전체 크기). 1024 기준 y 좌표 ya 에서 값 va, yb 에서 값 vb(둘 다 0~1)로
    직선으로 바뀌고, 그 범위 밖은 끝값을 그대로 유지한다.
    다른 마스크와 ImageChops.multiply 로 곱하면 「위로 갈수록 옅어지는 안개」 같은 효과가 난다.
    """
    yy = np.arange(S) / K
    v = np.interp(yy, [ya, yb], [va, vb])
    arr = np.repeat((v * 255).astype(np.uint8)[:, None], S, axis=1)
    return Image.fromarray(arr, "L")


def over(c, mask, rgb, op=1.0):
    """
    반투명 합성: 마스크 값(× op)을 알파(투명도)로 삼아 rgb 색을 캔버스 위에 「포개어」 칠한다.
    Canvas.paint 는 마스크 값이 옅은 가장자리에서도 색 자체를 그대로 붙여 넣어(아래 그림의 알파까지 덮어씀)
    반투명 안개를 칠하면 가장자리가 어둡게 뜬다. 여기서는 알파 합성(alpha_composite)으로 아래 그림과 자연스럽게 섞는다.
    c: iconlib.Canvas (c.im 을 새 합성 결과로 바꾼다), op: 0~1 전체 불투명도.
    """
    m = scale_mask(mask, op) if op < 1 else mask
    layer = Image.new("RGBA", (S, S), tuple(rgb) + (255,))
    layer.putalpha(m)
    c.im = Image.alpha_composite(c.im, layer)

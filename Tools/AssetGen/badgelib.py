# -*- coding: utf-8 -*-
"""
badgelib.py — 스킬 아이콘 「효과 배지」(오른쪽 위 둥근 디스크)를 그리는 도구 모음. make_icons.py 가 불러 쓴다.

배지 규칙(2026-12-08 사용자 확정, 사양 출처 = asset-prompt-crafter 브리프 BRIEF_v4_dictionary(저장소 밖) 1 · 2 · 10 · 11절,
요약은 이 파일 주석과 Assets/_Project/Docs/_Tasks/ 의 해당 task 문서에 남긴다):
  - 「화살표가 있으면 = 능력치 증감」: 왼쪽 글리프(능력치 그림) + 오른쪽 화살표 열(↑/↓), 흰 기호.
      · 빨강 디스크 = 아군에게 좋은 효과(아군 강화) / 파랑 디스크 = 적 약화. 화살표 방향 = 실제 능력치 증감.
      · 능력치 사전: 칼 = 공격력 · 부츠 = 이동속도 · 투구 = 방어력 · 하트 = 체력 회복.
  - 「화살표가 없으면 = 특수 효과」: 노랑 디스크 + 짙은 갈색 기호(가운데 정렬).
      · 방패 = 보호막 · 눈꽃 = 빙결(정지) · 포탑 + 번개 = EMP · 구름 = 연막.
  - 배지 없음 = 순수 피해 스킬(포격 · 공습 · 메테오).

좌표 약속:
  - 기호 좌표는 「디스크 중심 = (0,0)」, 1024 아이콘 단위(px), y 는 아래로 증가.
  - 디스크는 바깥 지름 380(외곽선 포함) · 외곽선 26 → 안쪽 채움 반지름 164. 아이콘 안 중심 (783,241)
    → 디스크 bbox (593,51)~(973,431) 로 아이콘 전체 bbox 의 오른쪽 위 모서리에 딱 맞는다.
  - 화살표 배지: 글리프 상자 140×190 의 중심이 (−50,0), 화살표 열이 x 50~126 · y ±68.
  - 노랑 배지: 기호 상자 220×220 을 디스크 중심에 둔다.
  - 그리기는 4배(380 → 1520px) 캔버스에서 하고 마지막에 LANCZOS 로 380 으로 줄인다(가장자리 계단 없애기).

색(브리프 제안값):
  빨강 #C22F3C / 그림자 #9B2430 / 하이라이트 #E0606B  — 흰 기호 명암비 5.6:1
  파랑 #1A5FB4 / #154C91 / #4A8AD8                 — 6.3:1
  노랑 #F2B90F / #C99408 / #FFD84A, 기호 짙은 갈색 #2B1A0C — 9.3:1 (흰색은 1.8:1 이라 쓰지 않음)

의존성: Pillow · numpy 만. 난수를 쓰지 않아 같은 라이브러리 버전이면 결과가 매번 같다.
"""
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

# ───────────────────────── 디스크 규격 ─────────────────────────
K = 4                         # 확대 배율(380 → 1520 에 그려 줄인다)
DISC_D = 380                  # 바깥 지름(외곽선 포함, 1024 아이콘 단위)
DISC_R = DISC_D // 2          # 190
DISC_OUTLINE = 26             # 검은 외곽선 두께
DISC_R_IN = DISC_R - DISC_OUTLINE   # 164 = 바탕색 원 반지름
DISC_CENTER = (783, 241)      # 아이콘(1024) 안에서 디스크 중심
S = DISC_D * K                # 작업 캔버스 한 변(1520)
C = S / 2                     # 작업 캔버스 중심(px)
GX = -50                      # 화살표 배지에서 글리프 상자 중심의 x

OUTLINE_RGB = (10, 10, 10)    # #0A0A0A — 아이콘 그림 외곽선과 같은 색
RED = ("#C22F3C", "#9B2430", "#E0606B")       # 아군 강화
BLUE = ("#1A5FB4", "#154C91", "#4A8AD8")      # 적 약화
YELLOW = ("#F2B90F", "#C99408", "#FFD84A")    # 특수 효과
WHITE_SYM = (255, 255, 255)
BROWN_SYM = (0x2B, 0x1A, 0x0C)                # #2B1A0C


# ───────────────────────── 마스크 도우미(디스크 원점 좌표) ─────────────────────────

def hexc(h):
    """'#RRGGBB' → (R, G, B)."""
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))


def P(x, y):
    """디스크 중심 원점 좌표(1024 단위) → 작업 캔버스 픽셀 좌표."""
    return (C + x * K, C + y * K)


def _new():
    return Image.new("L", (S, S), 0)


def poly(pts, dx=0, dy=0):
    """다각형 하나를 채운 마스크(L 이미지). (dx,dy) 만큼 옮겨서 그린다."""
    m = _new()
    ImageDraw.Draw(m).polygon([P(x + dx, y + dy) for x, y in pts], fill=255)
    return m


def circle(x, y, r):
    """원 하나를 채운 마스크(L 이미지)."""
    m = _new()
    ImageDraw.Draw(m).ellipse([P(x - r, y - r), P(x + r, y + r)], fill=255)
    return m


def A(m):
    """L 마스크 이미지 → bool 배열(합집합 · 차집합을 numpy 로 쉽게 하려고)."""
    return np.asarray(m) > 127


def M(a):
    """bool 배열 → L 마스크 이미지."""
    return Image.fromarray((a * 255).astype(np.uint8), "L")


def rr_pts(x0, y0, x1, y1, r, n=10):
    """모서리가 반경 r 로 둥근 사각형의 둘레 점 목록."""
    pts = []
    for cx, cy, a0 in ((x1 - r, y0 + r, -90), (x1 - r, y1 - r, 0), (x0 + r, y1 - r, 90), (x0 + r, y0 + r, 180)):
        for i in range(n + 1):
            a = math.radians(a0 + 90 * i / n)
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def rot(pts, deg):
    """점 목록을 원점 기준 deg 도 회전(화면은 y 가 아래라 +deg = 시계 방향)."""
    t = math.radians(deg)
    c, s = math.cos(t), math.sin(t)
    return [(x * c - y * s, x * s + y * c) for x, y in pts]


def round_convex(a, r):
    """
    볼록한 모서리를 반경 r 로 둥글게 한다(「열기」 = 수축 후 팽창).
    iconlib 의 erode/dilate 와 같은 방식: 가우시안 흐림 σ=r/2 뒤 거의 흰 곳(≥250)만 남기면 r 만큼 수축,
    다시 흐려 조금이라도 번진 곳(≥6)을 채우면 r 만큼 팽창. 원래 모양 밖으로 넘친 부분은 잘라낸다.
    """
    m = M(a)
    e = m.filter(ImageFilter.GaussianBlur(r * K / 2.0)).point(lambda v: 255 if v >= 250 else 0)
    d = e.filter(ImageFilter.GaussianBlur(r * K / 2.0)).point(lambda v: 255 if v >= 6 else 0)
    return A(d) & a


def recenter(a, cx, cy, cut=None):
    """마스크의 bbox 중심을 (cx,cy)(디스크 원점 좌표)로 옮긴다. 컷아웃(cut)이 있으면 같은 양만큼 같이 옮긴다."""
    ys, xs = np.nonzero(a)
    dx = int(round(C + cx * K - (xs.min() + xs.max()) / 2))
    dy = int(round(C + cy * K - (ys.min() + ys.max()) / 2))

    def mv(m):
        return np.roll(np.roll(m, dy, axis=0), dx, axis=1)
    return mv(a), (mv(cut) if cut is not None else None)


def bar(x0, y0, x1, y1, w):
    """끝이 둥근 막대(굵기 w) — 눈꽃 갈래 · 가지에 쓴다."""
    dx, dy = x1 - x0, y1 - y0
    L = math.hypot(dx, dy)
    nx, ny = -dy / L * w / 2, dx / L * w / 2
    m = A(poly([(x0 + nx, y0 + ny), (x1 + nx, y1 + ny), (x1 - nx, y1 - ny), (x0 - nx, y0 - ny)]))
    return m | A(circle(x0, y0, w / 2)) | A(circle(x1, y1, w / 2))


# ───────────────────────── 화살표 배지 글리프(왼쪽 상자, 흰색) ─────────────────────────
# 반환: (기호 마스크, 컷아웃 마스크 | None). 컷아웃 = 기호 안에서 바탕색으로 다시 칠하는 틈.

def glyph_sword():
    """칼(공격력): 칼날 오각형 + 가드 + 손잡이를 시계 방향 35° 기울임(세로 화살표와 평행 막대 「!!」 로 읽히지 않게)."""
    blade = [(0, -110), (22, -78), (22, 34), (-22, 34), (-22, -78)]
    guard = rr_pts(-50, 34, 50, 74, 8)
    grip = rr_pts(-20, 74, 20, 112, 10)
    a = np.zeros((S, S), bool)
    for p in (blade, guard, grip):
        a |= A(poly(rot(p, 35)))
    return recenter(a, GX, 0)[0], None


BOOT = [(-72, -95), (16, -95), (16, -60), (6, -60), (6, 6), (26, 28), (48, 40), (70, 52), (70, 95),
        (-62, 95), (-62, -60), (-72, -60)]


def glyph_boot():
    """
    부츠(이동속도): 「깔때기 부츠」 — 윗단이 몸통보다 넓고(부츠 목) 발등이 오목해 글자 L 과 구분.
    윗단 모서리 반경 8, 발끝(오른쪽 아래) 모서리만 반경 22 로 더 둥글게.
    (아치 홈을 판 「After」 안은 2026-12-08 사용자가 채택하지 않음)
    """
    a = round_convex(A(poly(BOOT, GX)), 8)
    toe = np.zeros_like(a)
    x0, y0 = P(GX + 20, 30)
    toe[int(y0):, int(x0):] = True
    a = np.where(toe, round_convex(a, 22), a)
    return a, None


def glyph_helmet(slit_h=30):
    """투구(방어력): 위 반원(r70, 중심 (0,−24)) + 곧은 옆변 + 아래가 살짝 좁아짐(모서리 12) + T 자 눈 틈 컷아웃(폭 30)."""
    top = [(70 * math.cos(math.radians(a)), -24 + 70 * math.sin(math.radians(a))) for a in range(180, 361, 4)]
    w = round_convex(A(poly(top + [(70, 62), (58, 82), (-58, 82), (-70, 62)], GX)), 12)
    cut = (A(poly([(-52, -20), (52, -20), (52, -20 + slit_h), (-52, -20 + slit_h)], GX))
           | A(poly([(-15, -20 + slit_h - 1), (15, -20 + slit_h - 1), (15, 40), (-15, 40)], GX)))
    return w, cut


def glyph_heart():
    """하트(체력 회복): 원 2개(r38) + 아래 꼭짓점 삼각형, 단색."""
    a = A(circle(GX - 32, -48, 38)) | A(circle(GX + 32, -48, 38)) | A(poly([(-67, -36), (67, -36), (0, 92)], GX))
    return a, None


def arrow(up):
    """오른쪽 화살표 열: 머리 삼각형(밑변 76 · 높이 50) + 줄기(폭 40). down 은 위아래만 뒤집는다."""
    head = [(88, -68), (126, -18), (50, -18)]
    shaft = [(68, -20), (108, -20), (108, 68), (68, 68)]
    a = np.zeros((S, S), bool)
    for p in (head, shaft):
        a |= A(poly(p if up else [(x, -y) for x, y in p]))
    return a


# ───────────────────────── 노랑(특수 효과) 기호 — 가운데 정렬, 짙은 갈색 ─────────────────────────

SHIELD = [(-70, -92), (70, -92), (70, 8), (52, 52), (0, 96), (-52, 52), (-70, 8)]


def glyph_shield():
    """방패(보호막): 윗변 평평 · 아래 뾰족한 방패 ×1.1, 안쪽을 ×0.46 방패 모양으로 파서 테두리만 남김."""
    w = A(poly([(x * 1.1, y * 1.1) for x, y in SHIELD]))
    cut = A(poly([(x * 0.46 * 1.1, (y * 0.46 - 6) * 1.1) for x, y in SHIELD]))
    return recenter(w, 0, 0, cut)


def glyph_snowflake(branch_len=46, branch_r=72):
    """
    눈꽃(빙결): 둥근 끝 갈래 6개(폭 40, 끝 반지름 110, 하나는 정확히 위) + 각 갈래 반지름 72 지점의 ±38° 가지(폭 40).
    가지 길이 38 은 43px(720 슬롯)에서 갈래와 붙어 꽃처럼 보여 46 으로 늘렸다(2026-12-08 시안 확인).
    """
    a = np.zeros((S, S), bool)
    for k in range(6):
        t = math.radians(90 + 60 * k)
        ux, uy = math.cos(t), -math.sin(t)
        a |= bar(0, 0, ux * 90, uy * 90, 40)           # 둥근 끝(반지름 20) 포함 끝 반지름 110
        bx, by = ux * branch_r, uy * branch_r
        for s in (-1, 1):
            tb = t + s * math.radians(38)
            a |= bar(bx, by, bx + math.cos(tb) * branch_len, by - math.sin(tb) * branch_len, 40)
    return a, None


def glyph_turret():
    """포탑 + 번개(EMP): 성가퀴 3개 + 몸통(모서리 8), 몸통 안에 번개 모양 컷아웃(7점 다각형 ×0.9, bbox 중심 (0,+18))."""
    body = A(poly([(-78, -71), (78, -71), (78, 112), (-78, 112)]))
    for x0 in (-90, -20, 50):
        body |= A(poly([(x0, -110), (x0 + 40, -110), (x0 + 40, -70), (x0, -70)]))
    body = round_convex(body, 8)
    bolt = [(-6, -66), (46, -66), (10, -6), (40, -6), (-34, 70), (-8, 12), (-42, 12)]
    xs, ys = [p[0] for p in bolt], [p[1] for p in bolt]
    cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
    bolt = [((x - cx) * 0.9, (y - cy) * 0.9 + 18) for x, y in bolt]
    return recenter(body, 0, 0, A(poly(bolt)))


CLOUD_PUFFS = ((-58, 14, 46), (4, -16, 64), (62, 10, 48))


def glyph_cloud():
    """
    구름(연막): 평평한 밑판(둥근 사각 x ±105 · y +8~+72, 반경 32) + 위로 둥근 봉우리 원 3개.
    브리프의 「연막통 + 연기 3뭉게」 는 43px 에서 덩어리로 읽혀, 사용자 결정(2026-12-08 「연막만 구름처럼」)에 따라
    일반 구름 모양으로 바꿨다.
    """
    a = A(poly(rr_pts(-105, 8, 105, 72, 32)))
    for cx, cy, r in CLOUD_PUFFS:
        a |= A(circle(cx, cy, r))
    return recenter(a, 0, 0)[0], None


# ───────────────────────── 배지 그리기 ─────────────────────────

# 배지 이름 → (글리프 함수, 표기('up'/'down'/None), 디스크 3색, 기호색)
BADGES = {
    "atk_up": (glyph_sword, "up", RED, WHITE_SYM),
    "spd_up": (glyph_boot, "up", RED, WHITE_SYM),
    "spd_down": (glyph_boot, "down", BLUE, WHITE_SYM),
    "def_up": (glyph_helmet, "up", RED, WHITE_SYM),
    "heal_up": (glyph_heart, "up", RED, WHITE_SYM),
    "shield": (glyph_shield, None, YELLOW, BROWN_SYM),
    "freeze": (glyph_snowflake, None, YELLOW, BROWN_SYM),
    "emp": (glyph_turret, None, YELLOW, BROWN_SYM),
    "smoke": (glyph_cloud, None, YELLOW, BROWN_SYM),
}


def render_badge(kind):
    """
    배지 하나를 작업 캔버스(1520×1520 RGBA, 디스크 바깥은 투명)에 그린다.
    칠하는 순서: 검은 외곽선 원 → 바탕색 원 → 오른쪽 아래 초승달 그림자(폭 ≈ 30) → 왼쪽 위 하이라이트 호(r132 · 굵기 26)
                → 기호 → 기호 안 컷아웃(바탕색).
    """
    fn, mark, colors, sym_rgb = BADGES[kind]
    base, shade, hi = (hexc(c) for c in colors)
    yy, xx = np.mgrid[0:S, 0:S]
    r = np.hypot(xx - C, yy - C) / K
    outer, disc = r <= DISC_R, r <= DISC_R_IN
    crescent = disc & ~(np.hypot(xx - C + 21 * K, yy - C + 21 * K) / K <= DISC_R_IN)
    ang = np.degrees(np.arctan2(-(yy - C), xx - C)) % 360
    hl = disc & (np.abs(r - 132) <= 13) & (ang >= 105) & (ang <= 165)
    w, cut = fn()
    sym = w | (arrow(mark == "up") if mark else np.zeros_like(w))
    img = np.zeros((S, S, 4), np.uint8)
    img[outer] = OUTLINE_RGB + (255,)
    img[disc, :3] = base
    img[crescent, :3] = shade
    img[hl, :3] = hi
    img[sym & disc, :3] = sym_rgb
    if cut is not None:
        img[cut & w & disc, :3] = base
    return Image.fromarray(img, "RGBA")


def badge_layer(kind, center=DISC_CENTER):
    """배지를 380px 로 줄여 1024 투명 레이어의 center 위치에 놓는다(그림 레이어 위에 alpha_composite 한다)."""
    small = render_badge(kind).resize((DISC_D, DISC_D), Image.LANCZOS)
    layer = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    layer.paste(small, (center[0] - DISC_R, center[1] - DISC_R))
    return layer


def disc_mask(center=DISC_CENTER):
    """1024 아이콘 좌표에서 배지 디스크(바깥 반지름 190)가 덮는 영역(bool) — 그림과의 겹침 비율 측정용."""
    ys, xs = np.mgrid[0:1024, 0:1024]
    return (xs - center[0]) ** 2 + (ys - center[1]) ** 2 <= DISC_R ** 2

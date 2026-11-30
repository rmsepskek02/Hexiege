# -*- coding: utf-8 -*-
"""
make_icons.py — 스킬 아이콘 3장(메테오 · 공습 · 숲의 순풍)을 코드로 그린다.
  출력: 1024×1024 RGBA PNG, 배경 알파 0.
  (주석의 「BRIEF」 = 2026-11-29 시험 때 asset-prompt-crafter 가 준 표현 사양 브리프. 브리프 원본은 저장소에 없고,
   핵심 사양은 Assets/_Project/Docs/_Tasks/2026-11-29/10_47_procedural-asset-trial/Plan.md 4-1절에 있다.)

그리는 순서(모든 아이콘 공통, 레이어처럼 뒤에 칠한 것이 위에 온다):
  1) 모든 부품을 합친 실루엣을 22px 팽창 → 검정으로 칠함 = 굵은 바깥 외곽선
  2) 부품을 뒤(먼 것) → 앞(가까운 것) 순서로:
       (앞 부품은) 12px 팽창 모양을 검정으로 = 부품 사이 안쪽 경계선
       기본색 → 그림자 띠(셀 셰이딩) → 하이라이트 띠/호
  3) 반짝이(✦) · 하이라이트 점
  4) 1024 로 축소 + 완만한 세로 그라데이션 (iconlib.Canvas.finish)

실행 방법 (Windows 는 `python`, macOS/Linux 는 환경에 따라 `python3`):
  python Tools/AssetGen/make_icons.py                         → 현재 폴더의 ./assetgen_out/ 에 3장 모두
  python Tools/AssetGen/make_icons.py --out D:/tmp/icons      → 지정한 폴더에 3장 모두
  python Tools/AssetGen/make_icons.py --out D:/tmp/icons meteor wind   → 고른 아이콘만
  고를 수 있는 이름: meteor · airstrike · wind  (아래 DRAWERS 표)

의존성: Python 3.9 이상 · Pillow · numpy   (설치: python -m pip install pillow numpy)
  같은 폴더의 iconlib.py 를 불러 쓴다(두 파일을 떨어뜨리면 안 됨).

출력 폴더 주의:
  - 기본값은 「명령을 실행한 현재 폴더」 아래 assetgen_out/ 이다. 저장소 Assets/ 에 바로 쓰지 않도록 일부러 이렇게 정했다.
    Unity 는 Assets/ 안에 생긴 파일을 즉시 임포트하고 .meta 를 만들기 때문에, 결과를 눈으로 확인한 뒤 필요한 파일만
    직접 Assets/_Project/Sprites/UI/Icons/ 로 옮긴다(이미 있는 아이콘의 .meta 는 그대로 두어야 GUID 가 유지된다).
  - 저장소 루트에서 실행하면 루트에 assetgen_out/ 이 생기고 git status 에 '추적 안 됨'으로 보인다. 다 쓰면 지운다.

재현성: 난수를 쓰지 않으므로 같은 코드 · 같은 라이브러리 버전이면 매번 같은 그림이 나온다.
  2026-11-29 확인: Python 3.13 · Pillow 13.0.0 · numpy 2.5.3 에서 커밋 ce1cd2f 의 아이콘 3장과 sha256 까지 같았다.
  다른 버전/OS 에서는 픽셀이나 PNG 압축 바이트가 조금 다를 수 있다(확인 안 함).
"""
import argparse
import math
from pathlib import Path
import numpy as np
from iconlib import (hexc, Canvas, poly_mask, ellipse_mask, union, inter, sub, shift, dilate, erode, rim,
                     rot, ellipse_pts, catmull_rom, stroke_mask, arc_band_mask, sparkle_pts, subject_bbox, WHITE)

OUTER_W = 24    # 바깥 외곽선 두께(1024 px) — BRIEF 20~24. (최종) 22 → 24: 48px 미리보기에서 외곽선이 1px 로 흐려져 상한으로 올림
INNER_W = 12    # 부품 사이 안쪽 경계선 두께


# ═════════════════════════ 1) 메테오 ═════════════════════════

def teardrop_pts(cx, cy, R, length, ang_deg, bend=0.0, power=1.15, n=70):
    """
    불꽃 혀(물방울 모양) 하나의 점 목록.
      (cx,cy): 둥근 머리 쪽 중심, R: 머리 반지름, length: 머리 중심 → 뾰족 끝 거리,
      ang_deg: 끝이 향하는 방향(화면 각도, 0°=오른쪽, -90°=위), bend: 옆으로 휘는 정도(px, S 자 곡선).
    머리 쪽 반원을 그린 뒤, 양옆 선이 (1−t)^power 로 가늘어지며 끝에서 만난다.
    """
    a = math.radians(ang_deg)
    u = (math.cos(a), math.sin(a))          # 끝 방향 단위벡터
    nv = (-u[1], u[0])                      # 옆 방향(수직)
    pts = []
    # 머리 반원: +옆 → 뒤(−u) → −옆
    for i in range(n + 1):
        phi = math.pi / 2 + math.pi * i / n
        pts.append((cx + R * (math.cos(phi) * u[0] + math.sin(phi) * nv[0]),
                    cy + R * (math.cos(phi) * u[1] + math.sin(phi) * nv[1])))
    side_a, side_b = [], []
    for i in range(1, n + 1):
        t = i / n
        off = bend * math.sin(math.pi * t) * t          # 끝으로 갈수록 휘어짐
        c = (cx + length * t * u[0] + off * nv[0], cy + length * t * u[1] + off * nv[1])
        w = R * (1 - t) ** power
        side_a.append((c[0] - w * nv[0], c[1] - w * nv[1]))
        side_b.append((c[0] + w * nv[0], c[1] + w * nv[1]))
    return pts + side_a + side_b[::-1]


def flame_mask(hx, hy, R, scale_len, tongues):
    """불꽃 혀 여러 개(tongues: (각도, 길이, 반지름배율, 휨))의 합집합."""
    ms = [poly_mask(teardrop_pts(hx, hy, R * rr, L * scale_len, ang, bend)) for ang, L, rr, bend in tongues]
    return union(*ms)


def draw_meteor(path):
    """
    불꽃 꼬리를 단 운석: 머리(돌) 왼쪽 아래 중심 (390,650) 반지름 190, 꼬리 끝 오른쪽 위 (860,180).
    불꽃 3겹(바깥 주황 #FF5A1F / 중간 #FF9A1F / 코어 노랑 #FFE14A), 혀 3개.
    돌 #6B4B7A + 그림자 #43305A + 크레이터 #2E2040, 하이라이트 #FFF3B0, 정령 표식 청백 반짝이 #8FE3FF.
    """
    c = Canvas()
    hx, hy, r = 390.0, 650.0, 190.0
    main_ang = math.degrees(math.atan2(180 - hy, 860 - hx))      # 꼬리 끝을 향하는 각도(≈ −45°)
    main_len = math.hypot(860 - hx, 180 - hy)                    # ≈ 664
    # 불꽃 머리 중심은 돌 중심에서 꼬리 쪽으로 조금 물려 둔다 → 돌 앞쪽(왼쪽 아래)은 돌이 드러나고 뒤쪽을 불이 감싼다
    fx = hx + 45 * math.cos(math.radians(main_ang))
    fy = hy + 45 * math.sin(math.radians(main_ang))
    tongues = [  # (각도, 길이, 머리 반지름 배율, 휨) — 가운데 긴 혀 1 + 양옆 짧은 혀 2 = 3개(BRIEF ≤3)
        (main_ang, main_len - 45, 1.0, 30.0),
        (main_ang + 27, 0.66 * main_len, 0.78, -20.0),
        (main_ang - 27, 0.62 * main_len, 0.78, 20.0),
    ]
    outer = flame_mask(fx, fy, 228, 1.0, tongues)
    mid = flame_mask(fx + 18, fy - 18, 180, 0.78, tongues)
    core = flame_mask(fx + 36, fy - 36, 130, 0.55, tongues)

    # 돌: 약간 울퉁불퉁한 원(완전한 원보다 '돌' 처럼 보임)
    rock_pts = []
    for i in range(180):
        t = 2 * math.pi * i / 180
        rr = r * (1 + 0.035 * math.sin(3 * t + 0.6) + 0.02 * math.sin(5 * t + 2.0))
        rock_pts.append((hx + rr * math.cos(t), hy + rr * math.sin(t)))
    rock = poly_mask(rock_pts)

    # 정령 표식 반짝이(청백 ✦) — 운석 앞쪽 위 빈 공간
    # (2차 수정) 1차에서는 (205,395) R78 이라 불꽃 외곽선과 붙어 한 덩어리로 보였음 → 왼쪽 위로 떼고 조금 작게
    # (3차) 2차 위치(168,322)는 주체 bbox 가 x=83 으로 사양(100~924)을 벗어남 → 오른쪽으로
    SPX, SPY, SPR = 205, 300, 66
    sp = poly_mask(sparkle_pts(SPX, SPY, SPR, r_ratio=0.24, rot_deg=0))

    # ① 바깥 외곽선
    c.outline(union(outer, rock, sp), OUTER_W)
    # ② 불꽃 3겹 (경계선 없이 색 띠만 — 불꽃의 셀 셰이딩)
    c.paint(outer, hexc("#FF5A1F"))
    c.paint(mid, hexc("#FF9A1F"))
    c.paint(core, hexc("#FFE14A"))
    # ③ 돌: 안쪽 경계선 → 기본색 → 그림자(왼쪽 아래 초승달) → 크레이터 → 하이라이트
    c.outline(rock, INNER_W)
    c.paint(rock, hexc("#6B4B7A"))
    c.paint(rim(rock, -62, 62), hexc("#43305A"))                    # 불에서 먼 쪽(왼쪽 아래)이 그림자
    for (cx_, cy_, rx_, ry_) in [(318, 712, 50, 44), (442, 772, 36, 32), (462, 612, 32, 29)]:   # (2차) 하이라이트 호 밑 크레이터를 오른쪽 위로 옮김
        cr = ellipse_mask(cx_, cy_, rx_, ry_)
        c.paint(cr, hexc("#2E2040"))
        c.paint(inter(rim(cr, 14, 14), cr), hexc("#43305A"))       # 크레이터 안쪽 오른쪽 아래 = 받은 빛 대신 반사(깊이감)
    # 불빛을 받는 돌 오른쪽 위 테두리 — 따뜻한 반사 띠
    # (2차) 1차 34px 는 돌의 보라 면적을 깎아 달걀처럼 보였음 → 16px
    c.paint(inter(rim(rock, 16, -16), rock), hexc("#FF9A1F"))
    # 하이라이트 호(왼쪽 위) + 점
    c.paint(inter(arc_band_mask(hx, hy, r - 46, 32, 125, 178), rock), hexc("#FFF3B0"))
    # 하이라이트 점: 호의 위쪽 끝에서 조금 떨어진 곳(1차는 호와 겹쳤음)
    c.paint(ellipse_mask(hx - 40, hy - 152, 17), hexc("#FFF3B0"))
    # ④ 반짝이
    c.paint(sp, hexc("#8FE3FF"))
    c.paint(poly_mask(sparkle_pts(SPX, SPY, SPR * 0.45, r_ratio=0.3)), WHITE)   # 가운데 흰 심(빛나는 느낌)
    img = c.finish()
    img.save(path)
    return img


# ═════════════════════════ 2) 공습 ═════════════════════════

PLANE_ANG = 15.0   # 기체 기울기(도). 기수가 오른쪽 위를 향하도록 시계 방향 15° 회전 — BRIEF 「−15° 기울임」의 해석
PLANE_POS = (520, 322)
BOMB_POS = [(322, 662), (502, 714), (682, 766)]
# ↑ (2차) 폭탄 줄의 기울기 = 날개 선 기울기(15°)와 같게: 52/180 ≈ tan 16°.
#   BRIEF 는 「진행 방향과 평행한 대각선 줄」인데, 평면도에서 진행 방향은 거의 세로(15°)라 220px 폭탄 3발을
#   그 방향으로 늘어놓으면 캔버스(아래 924)를 넘는다 → 날개와 평행한 엇갈린 줄로 대체(보고에 명시).


def to_world(local, ang, ox, oy):
    """지역 좌표 점 목록 → ang 회전 → (ox,oy) 이동한 화면 좌표 점 목록."""
    return [(x + ox, y + oy) for x, y in rot(local, ang, 0, 0)]


def plane_parts(px, py):
    """
    폭격기를 '위에서 내려다본 실루엣'(평면도)으로 만든다. 기수가 위를 향한 지역 좌표로 설계 → 15° 회전 → (px,py) 로 이동.
    평면도를 고른 이유: 날개를 좌우로 넓게(날개폭 ≥ 캔버스 50%) 보여 줄 수 있고, 64px 로 줄어도 '+' 자 비행기 실루엣이
    가장 잘 읽힌다(옆모습은 날개가 안 보여 작은 크기에서 막대처럼 보임).
    돌려주는 값: 부품별 마스크 dict.
    """
    def P(local):
        return poly_mask(to_world(local, PLANE_ANG, px, py))

    half_span = 290        # 날개 반폭 → 날개폭 580px (BRIEF: 폭 ≈560, 날개폭 ≥512)
    wing_l = [(-36, -58), (-half_span, 4), (-half_span - 14, 28), (-half_span, 54), (-36, 50)]
    wing_r = [(-x, y) for x, y in wing_l][::-1]
    tail_l = [(-30, 116), (-128, 156), (-134, 174), (-124, 192), (-26, 180)]
    tail_r = [(-x, y) for x, y in tail_l][::-1]
    # 동체: 아래(꼬리)는 좁아지고 위(기수)는 반타원. (2차) 1차보다 위아래로 짧게 → 기수가 y=100 안쪽에 들어오게
    fuselage = ([(46, -128), (46, 128), (22, 196), (-22, 196), (-46, 128), (-46, -128)]
                + [(46 * math.cos(math.pi * i / 30), -128 - 56 * math.sin(math.pi * i / 30)) for i in range(31)])
    # (2차) 엔진 덮개: 1차(38×74 타원)는 날개 위 '귀'처럼 보였음 → 가늘고 앞으로 튀어나온 모양(폭 60px = 최소 디테일 64 근처)
    # (3차) 2차 타원도 여전히 원반처럼 보였음 → 앞뒤로 긴 캡슐(앞전 앞으로 70px 튀어나오고 뒷전까지 이어짐)
    def capsule(cx, y0, y1, rx):
        top = [(cx - rx * math.cos(math.pi * i / 20), y0 + rx - 1.4 * rx * math.sin(math.pi * i / 20)) for i in range(21)]
        bot = [(cx + rx * math.cos(math.pi * i / 20), y1 - rx + 0.6 * rx * math.sin(math.pi * i / 20)) for i in range(21)]
        return top + bot
    nac_l = capsule(-150, -110, 62, 30)
    nac_r = capsule(150, -110, 62, 30)
    cockpit = ellipse_pts(0, -138, 24, 38, 60)
    return {
        "wings": union(P(wing_l), P(wing_r)),
        "tail": union(P(tail_l), P(tail_r)),
        "nacelles": union(P(nac_l), P(nac_r)),
        "fuselage": P(fuselage),
        "cockpit": P(cockpit),
    }


def bomb_parts(bx, by, ang):
    """
    폭탄 하나(약 110×220px): 기수(빨강 끝 #E8431A)가 아래, 꼬리 날개가 위. ang 만큼 회전 후 (bx,by) 로 이동.
    부품: 꼬리날개 fins, 몸통 body(직사각형 + 아래 반타원 + 위 사다리꼴), 띠 band, 끝 tip.
    """
    def P(local):
        return poly_mask(to_world(local, ang, bx, by))

    body = ([(-55, -45), (55, -45), (55, 40)]
            + [(55 * math.cos(math.pi * i / 30), 40 + 62 * math.sin(math.pi * i / 30)) for i in range(31)]
            + [(-55, 40)])
    taper = [(-55, -44), (-26, -92), (26, -92), (55, -44)]
    fins = [(-24, -82), (-62, -114), (-62, -128), (62, -128), (62, -114), (24, -82)]
    band = [(-70, -20), (70, -20), (70, 12), (-70, 12)]
    tip = [(-70, 62), (70, 62), (70, 140), (-70, 140)]
    b = union(P(body), P(taper))
    return {"fins": P(fins), "body": b, "band": inter(P(band), b), "tip": inter(P(tip), b)}


def draw_airstrike(path):
    """
    폭격기(위) + 아래로 떨어지는 폭탄 3발(아래). 위·아래 2단 구성이 64px 에서도 보이게 한다.
    기체 #8499AD / 그림자 #4C6074 / 하이라이트 #C9D6E2, 폭탄 #3B4652 / 띠 #FFC93C / 끝 #E8431A. 순청색 금지(팀색).
    """
    c = Canvas()
    px, py = PLANE_POS
    plane = plane_parts(px, py)
    plane_all = union(*plane.values())
    bombs = [bomb_parts(x, y, PLANE_ANG) for x, y in BOMB_POS]
    bombs_all = union(*[union(*b.values()) for b in bombs])

    c.outline(union(plane_all, bombs_all), OUTER_W)

    # ── 폭탄 (기체보다 뒤에 있으므로 먼저 칠함)
    bomb_dark = (38, 46, 56)            # 폭탄 그림자: #3B4652 를 어둡게 한 파생색(팔레트 외 — 보고에 명시)
    tip_dark = (176, 46, 18)            # 빨간 끝 그림자: #E8431A 파생색
    for b in bombs:
        c.outline(b["fins"], INNER_W)
        c.paint(b["fins"], hexc("#3B4652"))
        c.paint(rim(b["fins"], 16, 16), bomb_dark)
        c.outline(b["body"], INNER_W)
        c.paint(b["body"], hexc("#3B4652"))
        c.paint(rim(b["body"], 30, 0), bomb_dark)                     # 오른쪽 그림자 띠
        c.paint(b["band"], hexc("#FFC93C"))
        c.paint(b["tip"], hexc("#E8431A"))
        c.paint(inter(rim(b["tip"], 24, 0), b["tip"]), tip_dark)
    # 폭탄 하이라이트: 몸통 왼쪽 위의 작은 둥근 사각 반사
    for (x, y) in BOMB_POS:
        hl = poly_mask(to_world([(-38, -40), (-22, -40), (-22, -22), (-38, -22)], PLANE_ANG, x, y))
        c.paint(dilate(hl, 4), hexc("#C9D6E2"))

    # ── 폭격기: 날개 → 꼬리 → 엔진 → 동체 → 조종석 (앞 부품일수록 나중에)
    body_c, shade_c, hi_c = hexc("#8499AD"), hexc("#4C6074"), hexc("#C9D6E2")
    for key in ("wings", "tail", "nacelles", "fuselage"):
        m = plane[key]
        c.outline(m, INNER_W)
        c.paint(m, body_c)
        c.paint(rim(m, 26, 26), shade_c)                   # 오른쪽 아래 그림자 띠
        if key != "nacelles":                              # (3차) 엔진은 하이라이트 띠를 빼야 원반처럼 안 보임
            c.paint(inter(rim(m, -18, -18), m), hi_c)      # 왼쪽 위 하이라이트 띠
    c.outline(plane["cockpit"], 8)
    c.paint(plane["cockpit"], hi_c)
    c.paint(rim(plane["cockpit"], 12, 12), body_c)
    # 반짝이: 왼쪽 날개 위(지역 좌표 (-205, 18) 을 회전해서 실제 위치 계산 — 1차는 회전을 빠뜨려 기수 옆에 어긋나 찍혔음)
    (sx, sy), = to_world([(-205, 18)], PLANE_ANG, px, py)
    c.paint(poly_mask(sparkle_pts(sx, sy, 34, r_ratio=0.25)), WHITE)
    img = c.finish()
    img.save(path)
    return img

# ═════════════════════════ 3) 숲의 순풍 ═════════════════════════

# 바람 리본 2줄: 「물결 구간(손으로 찍은 점)」 + 「말림 구간(수식으로 만든 나선)」.
# (2차) 1차는 말림도 손으로 찍어서 반지름이 리본 굵기에 비해 너무 작았고, 안쪽 구멍이 막혀 덩어리('3' 자)처럼 보였음
#   → 나선을 수식으로: 중심 C, 반지름 r0 → r1 로 줄며 260° 회전(구멍이 열린 갈고리 모양 말림).
def spiral_pts(cx, cy, r0, r1, a0=-60.0, sweep=260.0, n=14):
    """
    화면 기준 반시계 방향으로 도는 나선 점 목록(수학 각도: 0°=오른쪽, 90°=위).
    a0=−60° 에서 출발하면 진행 방향이 '오른쪽 위' 라, 왼쪽에서 오는 물결과 자연스럽게 이어진다.
    """
    pts = []
    for i in range(n + 1):
        k = i / n
        a = math.radians(a0 + sweep * k)
        r = r0 + (r1 - r0) * k
        pts.append((cx + r * math.cos(a), cy - r * math.sin(a)))
    return pts


RIBBON_A = [(118, 450), (232, 390), (362, 380), (482, 424), (590, 442)] + spiral_pts(688, 318, 112, 58, sweep=245.0)
RIBBON_B = [(150, 728), (262, 660), (392, 648), (512, 694), (622, 712)] + spiral_pts(728, 604, 112, 58, sweep=245.0)
# (3차) 회전 260°→245°, 끝 반지름 52→58: 2차에서 말림 끝이 자기 물결 윗면에 닿아 검은 틈이 꼬집힌 것처럼 보였음


def ribbon(points, wmax, wend):
    """
    리본 마스크와 중심선을 만든다. 굵기: 시작 0 → (앞 22%) wmax → (60% 이후) wend 까지 줄어듦.
    시작이 뾰족해야 '바람이 스쳐 지나가는' 꼬리 느낌이 나고, 끝은 둥글게 말린 머리가 된다.
    """
    line = catmull_rom(points, samples=30)
    n = len(line)
    ws = []
    for i in range(n):
        t = i / (n - 1)
        if t < 0.22:
            w = wmax * math.sin(0.5 * math.pi * t / 0.22) ** 0.8
        elif t < 0.6:
            w = wmax
        else:
            w = wmax + (wend - wmax) * (t - 0.6) / 0.4
        ws.append(max(w, 2.0))
    return stroke_mask(line, ws), line


def leaf_parts(cx, cy, length, width, ang):
    """
    나뭇잎 한 장: 지역 좌표에서 +x 방향(끝)으로 뻗은 잎을 ang 만큼 회전 → 잎 가운데가 (cx,cy).
    부품: 잎 전체 leaf, 위쪽 절반(밝은 면) upper, 잎맥 vein, 줄기 stem.
    """
    L, W = length, width
    up, lo = [], []
    for i in range(41):
        t = i / 40
        # 잎 폭 곡선: 밑동 쪽이 조금 더 통통하고 끝이 뾰족(sin 의 t^0.75 비대칭)
        y = (W / 2) * math.sin(math.pi * t ** 0.75) ** 0.9
        up.append((t * L - L / 2, -y))
        lo.append((t * L - L / 2, y * 0.92))
    leaf = up + lo[::-1]
    upper = up + [(L / 2, 0), (-L / 2, 0)]
    vein = [(-L / 2 + 6, -5), (L * 0.28, -3), (L * 0.28, 3), (-L / 2 + 6, 5)]
    stem = [(-L / 2 + 14, -11), (-L / 2 - 46, -26), (-L / 2 - 52, -10), (-L / 2 + 14, 11)]

    def P(local):
        return poly_mask([(x + cx, y + cy) for x, y in rot(local, ang, 0, 0)])

    lm = P(leaf)
    return {"leaf": lm, "upper": inter(P(upper), lm), "vein": inter(P(vein), lm), "stem": P(stem)}


def draw_foresttailwind(path):
    """
    굵은 바람 리본 2줄(연한 민트 #EAFBF2, 그림자 #A8E6C8) + 잎 3장(#5BC236 / 밝음 #A6E65A / 그림자 #2F8F3A,
    잎맥·줄기 #8A5A33). 연한 리본도 검정 외곽선으로 배경과 분리한다.
    """
    c = Canvas()
    ra, _ = ribbon(RIBBON_A, 80, 40)    # (2차) 굵기 96→80: 말림 안쪽 구멍이 보이도록
    rb, _ = ribbon(RIBBON_B, 74, 38)
    leaves = [leaf_parts(312, 232, 236, 128, -32),      # 위 리본 위쪽에서 날림
              leaf_parts(452, 552, 210, 114, 10),       # 두 리본 사이 — (3차) 왼쪽으로: 2차는 아래 리본 말림과 붙어 검은 조각이 복잡했음
              leaf_parts(362, 836, 206, 112, -14)]      # 아래 리본 아래
    leaf_all = union(*[union(lf["leaf"], lf["stem"]) for lf in leaves])
    # 반짝이 위치 이력: 1차 (862,208) 리본 외곽선에 붙고 bbox 초과 → 2차 오른쪽 아래 빈 곳(842,842) →
    #   (최종) 48px 미리보기에서 빈 구석의 ✦ 가 '먼지 점' 처럼 보여 위쪽 잎 표면으로 옮김(외곽선 없는 흰 반짝이)
    sp = poly_mask(sparkle_pts(282, 214, 34, r_ratio=0.24))

    c.outline(union(ra, rb, leaf_all), OUTER_W)
    # 리본: 뒤(아래 리본) → 앞(위 리본). 기본색 → 아래쪽 그림자 띠 → 위쪽 흰 하이라이트 띠
    for m in (rb, ra):
        c.outline(m, INNER_W)
        c.paint(m, hexc("#EAFBF2"))
        c.paint(rim(m, 0, 30), hexc("#A8E6C8"))
        c.paint(inter(rim(m, 0, -12), erode(m, 2)), WHITE)
    # 잎: 줄기 → 잎 → 밝은 위 절반 → 그림자 띠 → 잎맥
    for lf in leaves:
        c.outline(lf["stem"], INNER_W)
        c.paint(lf["stem"], hexc("#8A5A33"))
        c.outline(lf["leaf"], INNER_W)
        c.paint(lf["leaf"], hexc("#5BC236"))
        c.paint(lf["upper"], hexc("#A6E65A"))
        c.paint(rim(lf["leaf"], 18, 18), hexc("#2F8F3A"))
        # (2차) 1차의 가는 갈색 잎맥 선(폭 ~10px)은 BRIEF 「가는 선 금지」에 걸리고 64px 에서 사라짐 → 제거.
        #   잎맥은 밝은 위 절반 / 진한 아래 절반의 색 경계로만 표현한다.
    # 위쪽 잎의 하이라이트 호(잎 왼쪽 위 가장자리 안쪽) + 반짝이(흰 ✦)
    top_leaf = leaves[0]["leaf"]
    c.paint(inter(rim(top_leaf, -16, -16), erode(top_leaf, 4)), (226, 248, 190))
    c.paint(sp, WHITE)
    img = c.finish()
    img.save(path)
    return img

DRAWERS = {"meteor": ("ui_icon_skill_meteor.png", draw_meteor),
           "airstrike": ("ui_icon_skill_airstrike.png", draw_airstrike),
           "wind": ("ui_icon_skill_foresttailwind.png", draw_foresttailwind)}


def main():
    """명령줄 인자를 읽어 고른 아이콘을 그리고, 저장된 그림의 기본 검사값(크기 · 주체 범위 · 테두리 알파)을 출력한다."""
    ap = argparse.ArgumentParser(description="스킬 아이콘 PNG(1024×1024 RGBA)를 코드로 그린다.")
    # choices= 를 nargs="*" 와 같이 쓰면 일부 파이썬 버전에서 「인자 없음」이 오류가 나므로, 이름 검사는 아래에서 직접 한다.
    ap.add_argument("icons", nargs="*", metavar="ICON",
                    help="그릴 아이콘 이름(meteor · airstrike · wind). 생략하면 전부.")
    ap.add_argument("--out", "-o", type=Path, default=Path("assetgen_out"),
                    help="출력 폴더(기본: 현재 폴더 기준 ./assetgen_out). 없으면 만든다.")
    args = ap.parse_args()
    unknown = [k for k in args.icons if k not in DRAWERS]
    if unknown:
        ap.error(f"모르는 아이콘 이름 {unknown} — 가능한 이름: {list(DRAWERS)}")
    outdir = args.out.resolve()
    outdir.mkdir(parents=True, exist_ok=True)
    print(f"출력 폴더: {outdir}")
    which = args.icons or list(DRAWERS)
    for key in which:
        name, fn = DRAWERS[key]
        img = fn(outdir / name)
        a = np.asarray(img)
        print(f"{name}: size={img.size} mode={img.mode} bbox={subject_bbox(img)} "
              f"corner_alpha={[int(a[y, x, 3]) for y, x in ((0, 0), (0, 1023), (1023, 0), (1023, 1023))]} "
              f"border_alpha_max={int(max(a[0,:,3].max(), a[-1,:,3].max(), a[:,0,3].max(), a[:,-1,3].max()))}")


if __name__ == "__main__":
    main()

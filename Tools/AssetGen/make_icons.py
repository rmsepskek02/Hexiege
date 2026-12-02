# -*- coding: utf-8 -*-
"""
make_icons.py — 스킬 아이콘 15장을 코드로 그린다.
  - 2026-11-29 시험 3장: 메테오 · 공습 · 숲의 순풍
  - 2026-12-02 추가 11장: 포격 지원 · EMP · 연막탄 · 전술 지령(인간) / 대지의 갑주 · 화염의 축복 · 서리 감옥 ·
    물결의 가호(정령) / 숲의 포효 · 재생의 뿌리 · 신목의 각성(초월)
  - 2026-12-02 추가 1장: 수액 늪(초월) — 처음엔 「쓰지 않는 스킬」이라 뺐다가 같은 날 사용자 결정 변경으로 추가
  출력: 1024×1024 RGBA PNG, 배경 알파 0.
  (주석의 「BRIEF」 = 2026-11-29 시험 때 asset-prompt-crafter 가 준 표현 사양 브리프. 브리프 원본은 저장소에 없고,
   핵심 사양은 Assets/_Project/Docs/_Tasks/2026-11-29/10_47_procedural-asset-trial/Plan.md 4-1절에 있다.
   2026-12-02 추가 11장의 사양 = 같은 방식의 2026-12-02 브리프(저장소 밖) — 대상 · 규격은
   Assets/_Project/Docs/_Tasks/2026-12-02/04_14_skill-icons-batch/Plan.md 4절.)

그리는 순서(모든 아이콘 공통, 레이어처럼 뒤에 칠한 것이 위에 온다):
  1) 모든 부품을 합친 실루엣을 22px 팽창 → 검정으로 칠함 = 굵은 바깥 외곽선
  2) 부품을 뒤(먼 것) → 앞(가까운 것) 순서로:
       (앞 부품은) 12px 팽창 모양을 검정으로 = 부품 사이 안쪽 경계선
       기본색 → 그림자 띠(셀 셰이딩) → 하이라이트 띠/호
  3) 반짝이(✦) · 하이라이트 점
  4) 1024 로 축소 + 완만한 세로 그라데이션 (iconlib.Canvas.finish)

실행 방법 (Windows 는 `python`, macOS/Linux 는 환경에 따라 `python3`):
  python Tools/AssetGen/make_icons.py                         → 현재 폴더의 ./assetgen_out/ 에 15장 모두
  python Tools/AssetGen/make_icons.py --out D:/tmp/icons      → 지정한 폴더에 15장 모두
  python Tools/AssetGen/make_icons.py --out D:/tmp/icons meteor wind   → 고른 아이콘만
  고를 수 있는 이름(아래 DRAWERS 표): meteor · airstrike · wind ·
    bombardment · emp · smokebomb · tacticalorder · eartharmor · flameblessing · frostprison · tideblessing ·
    forestroar · rootsofregeneration · sacredtreeawakening · sapswamp
  (15장 전부 그리는 데 약 1분 — 4096 캔버스에서 흐림(팽창) 계산을 여러 번 하기 때문)

의존성: Python 3.9 이상 · Pillow · numpy   (설치: python -m pip install pillow numpy)
  같은 폴더의 iconlib.py 를 불러 쓴다(두 파일을 떨어뜨리면 안 됨).

출력 폴더 주의:
  - 기본값은 「명령을 실행한 현재 폴더」 아래 assetgen_out/ 이다. 저장소 Assets/ 에 바로 쓰지 않도록 일부러 이렇게 정했다.
    Unity 는 Assets/ 안에 생긴 파일을 즉시 임포트하고 .meta 를 만들기 때문에, 결과를 눈으로 확인한 뒤 필요한 파일만
    직접 Assets/_Project/Sprites/UI/Icons/ 로 옮긴다(이미 있는 아이콘의 .meta 는 그대로 두어야 GUID 가 유지된다).
  - 저장소 루트에서 실행하면 루트에 assetgen_out/ 이 생기고 git status 에 '추적 안 됨'으로 보인다. 다 쓰면 지운다.

재현성: 난수를 쓰지 않으므로 같은 코드 · 같은 라이브러리 버전이면 매번 같은 그림이 나온다.
  2026-11-29 확인: Python 3.13 · Pillow 13.0.0 · numpy 2.5.3 에서 커밋 ce1cd2f 의 아이콘 3장과 sha256 까지 같았다.
  2026-12-02 확인: 11장 추가(iconlib.py 에는 새 도우미를 「추가만」) 뒤에도 같은 환경에서 기존 3장 sha256 이 그대로였고,
    새 11장과 수액 늪 1장은 두 번 생성해 sha256 이 같았다(저장소 Assets/_Project/Sprites/UI/Icons/ 의 PNG 와도 같음).
  다른 버전/OS 에서는 픽셀이나 PNG 압축 바이트가 조금 다를 수 있다(확인 안 함).
"""
import argparse
import math
from pathlib import Path
import numpy as np
from iconlib import (hexc, Canvas, poly_mask, ellipse_mask, union, inter, sub, shift, dilate, erode, rim,
                     rot, ellipse_pts, catmull_rom, stroke_mask, arc_band_mask, sparkle_pts, subject_bbox, WHITE,
                     regular_poly_pts, round_rect_pts, star_pts, plus_pts)   # 2026-12-02 추가 도우미 4개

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

# ═════════════════════════ 2026-12-02 추가: 스킬 아이콘 11장 공통 도우미 ═════════════════════════
# 사양 = 2026-12-02 asset-prompt-crafter 브리프(저장소 밖 scratchpad 파일). 핵심 사양은
#   Assets/_Project/Docs/_Tasks/2026-12-02/04_14_skill-icons-batch/Plan.md 4절 · 결과 절에 남긴다.
# 좌표는 브리프 「제안값」을 출발점으로 쓰되, 주체 범위(외곽선 포함 100~924px)를 넘는 곳은 고쳤다(각 함수 주석에 이유).

def cel(c, m, base, shade, hi=None, sh=(26, 26), hl=(-18, -18), inner=INNER_W):
    """
    부품 하나를 셀 셰이딩으로 칠한다(기존 공습 아이콘의 칠하는 순서를 함수로 묶은 것).
      1) inner px 팽창 모양을 검정으로 → 앞 부품과 뒤 부품 사이의 안쪽 경계선
      2) 기본색 → 3) sh 방향(기본: 오른쪽 아래) 그림자 띠 → 4) hl 방향(기본: 왼쪽 위) 밝은 띠
    부품당 색이 최대 3톤(기본 · 그림자 · 밝은 띠)이 되도록 묶었다(브리프 「3톤 이하」).
    """
    if inner:
        c.outline(m, inner)
    c.paint(m, hexc(base))
    if shade:
        c.paint(rim(m, *sh), hexc(shade))
    if hi:
        c.paint(rim(m, *hl), hexc(hi))


def spirit_sparkle(x, y, R):
    """정령 표식 반짝이(✦) 마스크 — 메테오와 같은 문법(청백 #8FE3FF + 가운데 흰 심). 칠하기는 paint_spirit_sparkle."""
    return poly_mask(sparkle_pts(x, y, R, r_ratio=0.24))


def paint_spirit_sparkle(c, x, y, R):
    """정령 반짝이를 칠한다: 청백 ✦ 위에 작은 흰 ✦ 심(메테오 아이콘과 같은 순서 · 비율)."""
    c.paint(spirit_sparkle(x, y, R), hexc("#8FE3FF"))
    c.paint(poly_mask(sparkle_pts(x, y, R * 0.45, r_ratio=0.3)), WHITE)


def white_sparkle(x, y, R):
    """인간 · 초월 표식 반짝이(흰 ✦) 마스크 — 공습 · 숲의 순풍과 같은 모양(외곽선 없이 부품 위에 얹는다)."""
    return poly_mask(sparkle_pts(x, y, R, r_ratio=0.25))


def line_pts(x0, y0, x1, y1, n=24):
    """두 점을 잇는 직선 위 점 n+1 개 — stroke_mask(굵기 있는 선)에 넘기려고 만든다."""
    return [(x0 + (x1 - x0) * i / n, y0 + (y1 - y0) * i / n) for i in range(n + 1)]


# ═════════════════════════ 4) 포격 지원 (인간) ═════════════════════════

def draw_bombardment(path):
    """
    포격 지원: 「대포 한 문 + 포구 화염」. 공습(떨어지는 폭탄)과 소재를 일부러 다르게 했다(브리프 ①).
      - 포신: 좌하 → 우상(약 −30°) 굵은 사다리꼴(뒤 150 → 앞 120), 황동 띠 #D9A441 가 포구 쪽에.
      - 바퀴: 좌하 둥근 바퀴(테 · 바퀴살 · 축). 받침(나무 꼬리)은 바퀴 뒤로 왼쪽 아래 바닥까지 뻗는다.
      - 화염: 우상 8 갈래 별 모양 폭발(바깥 #F28A1E → 중간 #FFC93C → 코어 #FFF3B0) + 불티 2.
    48px 에서 「좌하 둥근 바퀴 · 우상 별 화염 · 둘을 잇는 대각 포신」 세 덩어리가 읽히게 한다.
    """
    c = Canvas()
    # ── 포신: 지역 좌표(+x = 포구 쪽)로 설계 → 회전 → 이동. 뒤끝(약실)은 반원으로 둥글게.
    ANG = -30.0                 # 화면 각도(위로 30°)
    BX, BY = 250, 606           # 포신 뒤끝 중심(브리프 (250,640) → (2차) 34px 위로: 1차는 포신이 바퀴를 거의 덮었음)
    L = 440                     # 포신 길이(브리프 ≈440)
    back_h, front_h = 75, 60    # 반 두께(뒤 150 / 앞 120)
    barrel_local = ([(0, -back_h), (L, -front_h), (L, front_h), (0, back_h)]
                    + [(-back_h * math.sin(math.pi * i / 20), back_h * math.cos(math.pi * i / 20)) for i in range(21)])
    # 포구 테(조금 더 굵은 입술) — 포신 끝을 둘러 실루엣에서 「대포 입」이 보이게
    lip_local = [(L - 52, -front_h - 18), (L + 4, -front_h - 18), (L + 4, front_h + 18), (L - 52, front_h + 18)]
    # 황동 띠(브리프 폭 180 × 두께 60 → 포신을 가로지르는 띠, 포신 축 방향 60px)
    band_local = [(L - 150, -front_h - 14), (L - 90, -front_h - 14), (L - 90, front_h + 14), (L - 150, front_h + 14)]

    def P(local):
        return poly_mask(to_world(local, ANG, BX, BY))

    barrel = P(barrel_local)
    lip = P(lip_local)
    band = P(band_local)
    # 포구 중심(화면 좌표) — 화염 위치 계산용
    (mx, my), = to_world([(L, 0)], ANG, BX, BY)

    # ── 받침(나무 꼬리): 바퀴 축에서 왼쪽 아래 바닥으로 뻗는 굵은 막대(폭 96 ≥ 64)
    trail = stroke_mask(line_pts(336, 724, 190, 846), [96] * 25)    # 끝 x 190: 외곽선 포함 왼쪽 끝이 100 안에 들도록
    # ── 바퀴: 중심 (318,738) 반지름 140, 테 두께 36, 바퀴살 4개(폭 64), 축 반지름 48
    WX, WY, WR = 336, 752, 140
    wheel = ellipse_mask(WX, WY, WR)
    wheel_in = ellipse_mask(WX, WY, WR - 36)
    spokes = union(stroke_mask(line_pts(WX - 104, WY, WX + 104, WY), [64] * 25),
                   stroke_mask(line_pts(WX, WY - 104, WX, WY + 104), [64] * 25))
    hub = ellipse_mask(WX, WY, 48)

    # ── 포구 화염: 8 갈래 별 + 안쪽 별 + 코어 원. 포구 바로 앞(포신 방향으로 150px)에 중심.
    FX = mx + 128 * math.cos(math.radians(ANG))
    FY = my + 128 * math.sin(math.radians(ANG))
    flash = poly_mask(star_pts(FX, FY, 158, 90, 8, rot_deg=ANG))
    flash_mid = poly_mask(star_pts(FX, FY, 108, 62, 8, rot_deg=ANG + 22.5))
    flash_core = ellipse_mask(FX, FY, 50)
    # 불티 2(지름 ≥ 60). (2차) 1차는 둘 다 화염 위에 있어 「왕관 구슬」 처럼 보였음 → 왼쪽 위 · 오른쪽 아래로 흩어 놓음
    embers = [ellipse_mask(FX - 168, FY - 112, 34), ellipse_mask(FX + 100, FY + 150, 32)]

    c.outline(union(barrel, lip, band, trail, wheel, flash, *embers), OUTER_W)
    # 받침(가장 뒤) → 바퀴 → 포신(가장 앞, 바퀴 위에 얹힘) → 화염
    cel(c, trail, "#8A5A33", "#5E3B20", "#B07A44", sh=(0, 22), hl=(0, -16))
    c.outline(wheel, INNER_W)
    c.paint(wheel, hexc("#8A5A33"))
    c.paint(wheel_in, hexc("#5E3B20"))                         # 테 안쪽 = 그림자색(바퀴살 사이 빈 곳처럼 보임)
    c.paint(inter(spokes, wheel_in), hexc("#B07A44"))           # 바퀴살 = 밝은 나무
    c.paint(inter(rim(wheel, -22, -22), sub(wheel, wheel_in)), hexc("#B07A44"))   # 테 왼쪽 위 밝은 띠
    c.outline(hub, 8)
    c.paint(hub, hexc("#7C8594"))
    cel(c, barrel, "#4F5560", "#2F343C", "#7C8594", sh=(0, 30), hl=(0, -22))
    cel(c, lip, "#4F5560", "#2F343C", "#7C8594", sh=(0, 24), hl=(0, -18))
    c.paint(inter(band, barrel), hexc("#D9A441"))
    c.paint(inter(rim(band, 0, 20), inter(band, barrel)), hexc("#A87A2A"))   # 황동 띠 그림자(#D9A441 파생색)
    # 하이라이트 호(연한 크림, 굵기 26): 포신 위쪽 면을 따라 — 「주체 좌상단」 1개
    hl_line = to_world(line_pts(40, -back_h + 30, L - 190, -front_h + 26, 12), ANG, BX, BY)
    c.paint(inter(stroke_mask(hl_line, [26] * len(hl_line)), barrel), hexc("#F4F0DC"))
    # 화염(경계선 없이 색 띠만 — 메테오 불꽃과 같은 방식)
    c.paint(flash, hexc("#F28A1E"))
    c.paint(flash_mid, hexc("#FFC93C"))
    c.paint(flash_core, hexc("#FFF3B0"))
    for e in embers:
        c.paint(e, hexc("#FFC93C"))
        c.paint(rim(e, 12, 12), hexc("#F28A1E"))
    # 인간 표식 반짝이(흰 ✦): 포신 위(공습의 날개 위 반짝이와 같은 문법)
    (sx, sy), = to_world([(150, -12)], ANG, BX, BY)
    c.paint(white_sparkle(sx, sy, 34), WHITE)
    img = c.finish()
    img.save(path)
    return img


# ═════════════════════════ 5) EMP (인간) ═════════════════════════

def draw_emp(path):
    """
    EMP: 「마이크로칩(회로 부품) 위의 노란 번개」 — 전자기기를 끈다. 링 펄스는 서리 감옥(원형)과 겹쳐서 쓰지 않는다.
      - 칩: 둥근 정사각 560×560(모서리 반경 60), 사방에 핀 3개씩(70×90, 칩 밖으로 90px).
      - 번개: 칩 가운데를 덮는 굵은 지그재그(폭 ≥ 150), 노랑 #FFE14A / 밝음 #FFF8C0 / 그림자 #F0A81E.
      - 우상단 모서리 밖 작은 번개 불똥 1 + 흰 ✦.
    """
    c = Canvas()
    X0, Y0, X1, Y1 = 232, 232, 792, 792
    chip = poly_mask(round_rect_pts(X0, Y0, X1, Y1, 60))
    pins = []
    for off in (-140, 0, 140):
        p = 512 + off
        pins += [poly_mask(round_rect_pts(p - 35, Y0 - 90, p + 35, Y0 + 20, 14)),    # 위
                 poly_mask(round_rect_pts(p - 35, Y1 - 20, p + 35, Y1 + 90, 14)),    # 아래
                 poly_mask(round_rect_pts(X0 - 90, p - 35, X0 + 20, p + 35, 14)),    # 왼쪽
                 poly_mask(round_rect_pts(X1 - 20, p - 35, X1 + 90, p + 35, 14))]    # 오른쪽
    # 칩 위 안쪽 사각(다이) — 칩이 「전자 부품」으로 읽히게 하는 한 단 낮은 면
    die = poly_mask(round_rect_pts(312, 312, 712, 712, 36))
    bolt = poly_mask([(578, 262), (392, 548), (500, 548), (430, 770), (650, 450), (540, 450), (636, 262)])
    spark = poly_mask([(822, 150), (766, 228), (806, 228), (776, 300), (864, 206), (822, 206), (856, 150)])

    c.outline(union(chip, *pins, bolt, spark), OUTER_W)
    for pm in pins:                                           # 핀(뒤) → 칩(앞)
        cel(c, pm, "#C9D6E2", "#8499AD", None, sh=(14, 14))
    cel(c, chip, "#5C6E80", "#3B4652", "#8499AD", sh=(28, 28), hl=(-22, -22))
    c.paint(die, hexc("#3B4652"))                             # 다이(칩 그림자색과 같은 톤 — 색 수를 늘리지 않음)
    c.paint(inter(rim(die, -18, -18), die), hexc("#2C343D"))  # 다이 안쪽 위 · 왼쪽 그림자(움푹한 면, #3B4652 파생색)
    # 하이라이트 호(연한 크림, 굵기 28): 칩 왼쪽 위 모서리 둥근 부분을 따라
    c.paint(inter(arc_band_mask(X0 + 60, Y0 + 60, 32, 28, 95, 175), chip), hexc("#F4F0DC"))
    cel(c, bolt, "#FFE14A", "#F0A81E", "#FFF8C0", sh=(22, 18), hl=(-16, -12))
    cel(c, spark, "#FFE14A", "#F0A81E", None, sh=(12, 10))
    c.paint(white_sparkle(436, 384, 34), WHITE)               # 인간 표식 흰 ✦ — 칩 다이 왼쪽 위(번개와 겹치지 않게)
    img = c.finish()
    img.save(path)
    return img


# ═════════════════════════ 6) 연막탄 (인간) ═════════════════════════

def draw_smokebomb(path):
    """
    연막탄: 「좌하 연막통에서 피어오르는 큰 회백 구름 덩어리(우상)」. 구름이 면적의 대부분.
      - 구름 = 원 6개 합집합(반지름 차 ≥ 20 → 윤곽에 오목한 물결). 연기 #E6E9EE / 밝음 #F7F8FA / 그림자 #A9B1BC.
      - 통 = −12° 기운 원통(몸 #4C6074, 띠 #F28A1E), 위 덮개 · 손잡이 레버 · 고리 핀(#C9D6E2).
    브리프의 오른쪽 원 (800,500) r140 은 외곽선 포함 964px 로 범위(924)를 넘어 (752,500) r130 으로 당겼다.
    """
    c = Canvas()
    puffs = [(470, 410, 150), (650, 352, 175), (752, 500, 130), (612, 560, 160), (430, 560, 118), (340, 560, 76)]
    # ↑ (2차) 마지막 원을 (372,650) → (340,560): 1차는 구름이 통 오른쪽에 떨어져 「통에서 나오는」 느낌이 없었음 → 덮개 바로 위로
    cloud = union(*[ellipse_mask(x, y, r) for x, y, r in puffs])
    # 통: 지역 좌표(중심 기준)로 설계 → −12° 회전 → (300,742) 로 이동
    CA, CX, CY = -12.0, 300, 730    # (2차) y 742 → 730: 주체 아래 끝 928 이 범위(924)를 넘었음

    def P(local):
        return poly_mask(to_world(local, CA, CX, CY))

    can = P(round_rect_pts(-112, -150, 112, 150, 34))
    cap = P(round_rect_pts(-126, -196, 126, -136, 22))
    band = inter(P([(-140, -40), (140, -40), (140, 34), (-140, 34)]), can)
    lever = P([(40, -196), (150, -246), (174, -214), (96, -168)])    # 덮개 오른쪽에서 비스듬히 솟은 손잡이
    ring_o = P(ellipse_pts(-70, -246, 52, 52, 60))                  # 고리 핀: 바깥지름 104
    ring_i = P(ellipse_pts(-70, -246, 22, 22, 40))                  # 안지름 44(≥ 40)
    ring = sub(ring_o, ring_i)

    c.outline(union(cloud, can, cap, lever, ring_o), OUTER_W)
    c.paint(ring_i, hexc("#0A0A0A"))                                # 고리 안 구멍은 외곽선 안쪽이라 검정으로 남긴다
    # 구름(가장 뒤): 큰 원마다 안쪽 경계 없이 한 덩어리로, 그림자 띠는 오른쪽 아래
    c.paint(cloud, hexc("#E6E9EE"))
    c.paint(rim(cloud, 34, 34), hexc("#A9B1BC"))
    c.paint(inter(rim(cloud, -20, -20), erode(cloud, 2)), hexc("#F7F8FA"))
    # 하이라이트 호(흰색, 굵기 30): 가장 큰 원(650,352) 왼쪽 위
    c.paint(inter(arc_band_mask(650, 352, 128, 30, 100, 165), cloud), WHITE)
    # 통 → 띠 → 덮개 → 레버 · 핀
    cel(c, can, "#4C6074", "#2F3A46", "#8499AD", sh=(30, 0), hl=(-20, 0))
    c.paint(band, hexc("#F28A1E"))
    c.paint(inter(rim(band, 24, 0), band), hexc("#C9560F"))
    cel(c, cap, "#8499AD", "#4C6074", "#C9D6E2", sh=(0, 16), hl=(0, -12))
    cel(c, lever, "#C9D6E2", "#8499AD", None, sh=(10, 14))
    cel(c, ring, "#C9D6E2", "#8499AD", None, sh=(10, 10))
    (sx, sy), = to_world([(-50, -88)], CA, CX, CY)
    c.paint(white_sparkle(sx, sy, 30), WHITE)                       # 인간 표식 흰 ✦ — 통 몸 위
    img = c.finish()
    img.save(path)
    return img


# ═════════════════════════ 7) 전술 지령 (인간) ═════════════════════════

def draw_tacticalorder(path):
    """
    전술 지령: 「지령 깃발 + 깃발 안 위쪽 쉐브론 2단(↑↑ 강화)」. 유일한 세로형 실루엣.
      - 깃대: 약간 기운 막대(폭 70) + 꼭대기 금색 구슬 + 밑둥 납작한 받침돌.
      - 깃발: 화약 주황 #F28A1E / 밝음 #FFC27A / 그림자 #C9560F, 오른쪽 제비꼬리 홈(깊이 110).
      - 쉐브론: 크림 #FFF1C9, 획 두께 64, 폭 270, 두 단 간격 130(48px 에서 사이가 막히지 않게).
    브리프 좌표(구슬 위 95 · 받침 아래 954)는 외곽선 포함 범위를 넘어 전체를 안쪽으로 줄였다.
    """
    c = Canvas()
    pole = stroke_mask(line_pts(352, 846, 398, 196), [70] * 25)
    knob = ellipse_mask(400, 176, 48)
    base = ellipse_mask(360, 852, 112, 34)
    # 깃발: 위 변은 완만한 물결(catmull), 오른쪽은 제비꼬리
    top = catmull_rom([(406, 236), (520, 214), (640, 250), (800, 226)], samples=16)
    bottom = catmull_rom([(784, 566), (640, 586), (520, 552), (406, 574)], samples=16)
    flag = poly_mask(top + [(694, 398)] + bottom)
    # 쉐브론 2단(^): 꼭짓점 (548,272) · (548,402), 양 끝은 꼭짓점에서 좌우 135 · 아래 95
    chev = union(*[stroke_mask([(548 - 135, ay + 95), (548, ay), (548 + 135, ay + 95)], [64, 64, 64])
                   for ay in (272, 402)])
    chev = inter(chev, erode(flag, 10))

    c.outline(union(pole, knob, base, flag), OUTER_W)
    cel(c, base, "#4C6074", "#2F3A46", "#8499AD", sh=(0, 14), hl=(0, -10))
    cel(c, flag, "#F28A1E", "#C9560F", "#FFC27A", sh=(0, 34), hl=(0, -22))
    cel(c, pole, "#8499AD", "#4C6074", "#C9D6E2", sh=(20, 0), hl=(-16, 0))
    cel(c, knob, "#FFC93C", "#D9A441", None, sh=(16, 16))
    c.outline(chev, INNER_W)
    c.paint(chev, hexc("#FFF1C9"))
    # 하이라이트 호(연한 크림, 굵기 26): 깃발 왼쪽 위 — 위 물결 변 안쪽을 따라
    hl_line = catmull_rom([(432, 268), (470, 254), (508, 248)], samples=10)   # (2차) 쉐브론 꼭짓점과 겹쳐 왼쪽으로 짧게
    c.paint(inter(stroke_mask(hl_line, [26] * len(hl_line)), flag), hexc("#FFF7E4"))
    c.paint(white_sparkle(394, 160, 26), WHITE)              # 인간 표식 흰 ✦ — 금색 구슬 위(빛 받는 점)
    img = c.finish()
    img.save(path)
    return img


# ═════════════════════════ 8) 대지의 갑주 (정령) ═════════════════════════

def draw_eartharmor(path):
    """
    대지의 갑주: 「황토색 돌 방패 + 가운데 청백 육각 수정」.
      - 방패: 위 변 평평, 옆 변 곧게 내려오다 아래로 모여 뾰족. 왼쪽 절반 #E0B050 · 오른쪽 절반 #C48A34(입체감),
        안쪽 테두리 띠 50px #7A4E22, 볼트 2개.
      - 수정: PointyTop 육각(지름 230) #BFF3FF / #8FE3FF / 그림자 #5DB6D0 + 정령 표식 반짝이.
    """
    c = Canvas()
    side = catmull_rom([(794, 186), (796, 420), (760, 640), (650, 800), (512, 900)], samples=16)
    shield_pts = [(230, 186), (512, 170)] + side + [(1024 - x, y) for x, y in side[::-1][1:]]
    # 위쪽 가운데를 살짝 솟게(512,170) — 평평한 위 변 그대로보다 「방패」 윤곽이 잘 읽힘
    shield = poly_mask(shield_pts)
    face = erode(shield, 50)
    left = inter(face, poly_mask([(0, 0), (512, 0), (512, 1024), (0, 1024)]))
    gem = poly_mask(regular_poly_pts(512, 520, 115, 6, rot_deg=30))
    gem_l = inter(gem, poly_mask([(0, 0), (512, 0), (512, 1024), (0, 1024)]))
    bolts = [ellipse_mask(340, 300, 40), ellipse_mask(684, 300, 40)]
    sp_x, sp_y, sp_r = 600, 420, 56

    c.outline(union(shield, spirit_sparkle(sp_x, sp_y, sp_r)), OUTER_W)
    c.paint(shield, hexc("#7A4E22"))                          # 테두리 띠(짙은 흙색)
    c.outline(face, INNER_W)
    c.paint(face, hexc("#C48A34"))
    c.paint(left, hexc("#E0B050"))
    c.paint(rim(face, 0, 30), hexc("#7A4E22"))                # 방패 면 아래쪽 그림자 띠
    # 하이라이트 호(연한 크림, 굵기 28): 방패 면 왼쪽 위 모서리
    hl = catmull_rom([(300, 330), (300, 260), (380, 244)], samples=10)
    c.paint(inter(stroke_mask(hl, [28] * len(hl)), face), hexc("#FFF3D0"))
    for b in bolts:
        c.outline(b, INNER_W)
        c.paint(b, hexc("#7A4E22"))
        c.paint(inter(rim(b, -12, -12), b), hexc("#C48A34"))
    c.outline(gem, INNER_W)
    c.paint(gem, hexc("#8FE3FF"))
    c.paint(gem_l, hexc("#BFF3FF"))
    c.paint(rim(gem, 0, 26), hexc("#5DB6D0"))
    paint_spirit_sparkle(c, sp_x, sp_y, sp_r)
    img = c.finish()
    img.save(path)
    return img


# ═════════════════════════ 9) 화염의 축복 (정령) ═════════════════════════

def draw_flameblessing(path):
    """
    화염의 축복: 「똑바로 선 불꽃 한 송이(혀 3갈래) + 바닥의 금빛 축복 원판」.
      메테오(비스듬한 혜성 + 보라 암석)와 구분: 세로 · 암석 없음 · 바깥 불꽃을 더 붉게(#E8392B).
      불꽃 3겹: 바깥 #E8392B / 중간 #FF8A1F / 코어 #FFE14A(코어 폭 ≥ 150). 원판 #FFB02E / 그림자 #D9741A.
    """
    c = Canvas()
    HX, HY, R = 512, 560, 250              # 불꽃 머리(둥근 아래쪽) 중심 · 반지름 → 몸통 폭 500, 아래 끝 810
    tongues = [(-90, 410, 1.0, 0.0),       # 가운데 큰 혀: 끝 (512,150)
               (-128, 300, 0.62, -26.0),   # 왼 혀: 끝 ≈ (330,330)
               (-55, 270, 0.62, 26.0)]     # 오른 혀: 끝 ≈ (670,340)
    outer = flame_mask(HX, HY, R, 1.0, tongues)
    mid = flame_mask(HX, HY + 50, R * 0.74, 0.80, tongues)
    core = flame_mask(HX, HY + 110, R * 0.46, 0.62, tongues)
    disk = ellipse_mask(512, 838, 310, 56)
    sparks = [(196, 316, 56), (822, 262, 50)]

    c.outline(union(outer, disk, *[spirit_sparkle(*s) for s in sparks]), OUTER_W)
    cel(c, disk, "#FFB02E", "#D9741A", None, sh=(0, 22))
    c.outline(outer, INNER_W)
    c.paint(outer, hexc("#E8392B"))
    c.paint(mid, hexc("#FF8A1F"))
    c.paint(core, hexc("#FFE14A"))
    # 하이라이트 호(#FFF3B0, 굵기 28): 불꽃 몸통 왼쪽 위 — 바깥 불꽃 안쪽 가장자리를 따라
    c.paint(inter(arc_band_mask(HX, HY, R - 50, 28, 140, 195), outer), hexc("#FFF3B0"))
    for s in sparks:
        paint_spirit_sparkle(c, *s)
    img = c.finish()
    img.save(path)
    return img


# ═════════════════════════ 10) 서리 감옥 (정령) ═════════════════════════

def draw_frostprison(path):
    """
    서리 감옥: 「FlatTop 육각 얼음판(= 갇히는 구역) + 굵은 6방사 눈꽃」. 유일한 육각 실루엣.
      판 #B5C6EE / 밝음 #DCE8FA / 그림자 #8A9EDB, 눈꽃 흰색 #FFFFFF / #EAF8FF / 그림자 #9DB4F0.
    브리프 외접 반지름 400 은 외곽선 포함 88~936px 로 범위를 넘어 378 로 줄였다.
    """
    c = Canvas()
    CX, CY, HR = 512, 512, 378
    plate = poly_mask(regular_poly_pts(CX, CY, HR, 6, rot_deg=0))
    plate_in = erode(plate, 44)                     # 안쪽 판(테두리 띠 44px 를 남겨 「감옥 테」 처럼)
    arms = []
    for k in range(6):
        a = math.radians(60 * k + 30)               # 눈꽃 팔은 꼭짓점 사이(변 가운데) 방향 → 판 안에 들어간다
        ux, uy = math.cos(a), math.sin(a)
        L = 268
        arms.append(stroke_mask(line_pts(CX, CY, CX + ux * L, CY + uy * L, 16), [80] * 9 + [76] * 4 + [70] * 4))
        bx, by = CX + ux * L * 0.58, CY + uy * L * 0.58
        for s in (-1, 1):                           # 팔 58% 지점에서 ±45° 갈래(길이 112, 폭 64)
            b = a + s * math.radians(45)
            arms.append(stroke_mask(line_pts(bx, by, bx + math.cos(b) * 112, by + math.sin(b) * 112, 8), [64] * 9))
    flake = union(*arms)
    gem = poly_mask(regular_poly_pts(CX, CY, 78, 6, rot_deg=30))
    sp = (726, 262, 46)

    c.outline(plate, OUTER_W)
    c.paint(plate, hexc("#8A9EDB"))                 # 테두리 띠 = 그림자색
    c.paint(inter(rim(plate, -26, -26), plate), hexc("#DCE8FA"))
    c.outline(plate_in, INNER_W)
    c.paint(plate_in, hexc("#B5C6EE"))
    c.paint(rim(plate_in, 22, 22), hexc("#8A9EDB"))
    # 하이라이트 호(흰색, 굵기 26): 판 왼쪽 위 변을 따라
    c.paint(inter(stroke_mask(line_pts(252, 300, 380, 222, 8), [26] * 9), plate_in), WHITE)
    cel(c, flake, "#FFFFFF", "#9DB4F0", None, sh=(14, 14))
    cel(c, gem, "#EAF8FF", "#9DB4F0", "#FFFFFF", sh=(0, 18), hl=(0, -14))
    c.paint(white_sparkle(*sp), WHITE)              # 브리프: 이 아이콘만 청백 대신 흰 ✦(얼음 판 위)
    img = c.finish()
    img.save(path)
    return img


# ═════════════════════════ 11) 물결의 가호 (정령) ═════════════════════════

def draw_tideblessing(path):
    """
    물결의 가호: 「평평한 밑변의 큰 파도 덩어리 + 오른쪽 위로 솟아 왼쪽으로 말리는 크레스트 + 물방울 2 + 정령 반짝이」.
      물 #1FA9C9 / 밝음 #6FD6EC / 그림자 #137FA3, 거품 #F2FEFF. 순풍(얇은 리본 2줄)과 다르게 면이 큰 단일 덩어리.
    말림 만드는 법: 큰 원(크레스트 덩어리)에서 ① 안쪽 원(속 구멍)과 ② 왼쪽 아래 쐐기(구멍이 앞쪽으로 열리는 입구)를
      빼면, 원의 왼쪽 위 부분이 아래로 휘어 내려오는 「입술(lip)」 로 남는다 → 말려 올라가는 파도.
    (1차) 얇은 고리(두께 84)로 만들었더니 거품 띠가 고리를 다 덮어 흰 「?」 갈고리처럼 보였음 → 덩어리 원 방식으로 교체.
    """
    c = Canvas()
    CX, CY, R = 654, 372, 212            # 크레스트 덩어리 원(위 끝 160)
    HX, HY, HR = 608, 424, 72            # 속 구멍(지름 144 ≥ 120). (2차) 1차 반지름 96 · 원과 거의 같은 중심이라
    #                                      입술이 얇은 고리가 되어 「?」 갈고리처럼 보였음 → 구멍을 작게 · 왼쪽 아래로 옮겨 위쪽 덩어리를 두껍게
    # 몸통: 밑변 y 850 평평, 왼쪽 낮게(높이 ≈ 220) → 오른쪽으로 갈수록 솟아 크레스트 원 아래에 붙는다
    top_edge = catmull_rom([(132, 630), (290, 610), (420, 590), (530, 574), (620, 560)], samples=14)
    # 오른쪽 변은 크레스트 원의 오른쪽 끝(x 866)까지 매끄럽게 올라가 이어 붙인다((2차) 1차는 이음매에 움푹한 홈이 생겼음)
    right_edge = catmull_rom([(866, 372), (880, 470), (892, 620), (892, 850)], samples=10)
    body = poly_mask([(132, 850)] + top_edge + [(760, 540)] + right_edge)
    disc = ellipse_mask(CX, CY, R)
    hole = ellipse_mask(HX, HY, HR)
    # 입구 쐐기: 구멍 중심에서 수학 각도 196° ~ 250°(왼쪽 아래) 방향 부채꼴
    wedge = poly_mask([(HX, HY)] + [(HX + 300 * math.cos(math.radians(a)), HY - 300 * math.sin(math.radians(a)))
                                    for a in range(200, 256, 3)])
    crest = sub(disc, union(hole, wedge))
    water = union(body, crest)
    # 입술 끝을 둥글게: 쐐기 위쪽 경계(196°)가 원과 만나는 곳 근처에 작은 원을 더한다
    lip_r = 52                           # 입술 끝 둥근 마개 반지름
    lx = HX + (HR + lip_r) * math.cos(math.radians(200))
    ly = HY - (HR + lip_r) * math.sin(math.radians(200))
    water = union(water, ellipse_mask(lx, ly, lip_r * 0.92))
    # 거품 띠: 크레스트 원 바깥 가장자리 안쪽 폭 54, 위쪽 절반(수학 각도 −10° ~ 196°)에만
    top_half = poly_mask([(CX, CY)] + [(CX + 400 * math.cos(math.radians(a)), CY - 400 * math.sin(math.radians(a)))
                                       for a in range(-10, 200, 3)])
    foam = inter(inter(sub(disc, ellipse_mask(CX, CY, R - 44)), top_half), water)   # (2차) 폭 54 → 44

    def drop(x, y, w, h):
        """물방울: 위가 뾰족한 눈물 모양(아래 원 + 위 끝점)."""
        r = w / 2
        pts = [(x + r * math.cos(math.radians(a)), y + h / 2 - r + r * math.sin(math.radians(a))) for a in range(-20, 201, 6)]
        return poly_mask(pts + [(x, y - h / 2)])

    drops = [drop(852, 192, 84, 122), drop(206, 500, 86, 124)]
    sp = (214, 300, 54)

    c.outline(union(water, *drops, spirit_sparkle(*sp)), OUTER_W)
    c.paint(water, hexc("#1FA9C9"))
    c.paint(rim(water, 0, 34), hexc("#137FA3"))
    c.paint(inter(rim(hole, 0, -30), crest), hexc("#137FA3"))        # 구멍 안쪽 윗벽 = 그늘(말림 속이 깊어 보이게)
    c.paint(inter(rim(body, 0, -24), sub(body, disc)), hexc("#6FD6EC"))
    c.outline(foam, INNER_W)
    c.paint(foam, hexc("#F2FEFF"))
    # 하이라이트 호(#BFF3FF, 굵기 26): 몸통 왼쪽 위
    hl = catmull_rom([(190, 676), (300, 656), (420, 628)], samples=10)
    c.paint(inter(stroke_mask(hl, [26] * len(hl)), body), hexc("#BFF3FF"))
    for d in drops:
        cel(c, d, "#6FD6EC", "#1FA9C9", None, sh=(14, 14))
    paint_spirit_sparkle(c, *sp)
    img = c.finish()
    img.save(path)
    return img


# ═════════════════════════ 12) 숲의 포효 (초월) ═════════════════════════

def draw_forestroar(path):
    """
    숲의 포효: 「잎 갈기를 두른 맹수가 정면에서 입을 크게 벌린 얼굴」(사자풍 — 동물 종은 브리프 제안값).
      갈기 = 잎 10장 방사(#5BC236 / #2F8F3A 번갈아), 얼굴 #C9E64A / 밝음 #E4F58A / 그림자 #8FB82A,
      입 #3A1E1E · 송곳니 #FFF8E0 · 혀 #E0556A. 48px 에서 「톱니 원 + 큰 검은 입」 이 읽히게.
    중심은 (512,512) — 브리프 (512,520) 는 갈기 아래 끝이 외곽선 포함 924 에 딱 붙어 8px 올렸다.
    """
    c = Canvas()
    CX, CY = 512, 512
    petals = []
    for k in range(10):
        ang = -90 + 36 * k
        a = math.radians(ang)
        mid_r = 252                                    # 잎 가운데 반지름 → 잎 끝 ≈ 252 + 125 = 377
        petals.append(leaf_parts(CX + mid_r * math.cos(a), CY + mid_r * math.sin(a), 250, 136, ang))
    face = ellipse_mask(CX, CY, 230)
    # (2차) 귀 2개: 1차는 잎 갈기 + 얼굴만이라 「화난 꽃」 처럼 보였음 → 얼굴 위 좌우에 둥근 귀를 달아 짐승으로 읽히게
    ears = [ellipse_mask(CX + 200 * math.cos(math.radians(a)), CY + 200 * math.sin(math.radians(a)), 66) for a in (-130, -50)]
    ears_in = [ellipse_mask(CX + 206 * math.cos(math.radians(a)), CY + 206 * math.sin(math.radians(a)), 34) for a in (-130, -50)]
    eyes = [poly_mask([(366, 420), (474, 452), (448, 488), (380, 468)]),
            poly_mask([(1024 - 366, 420), (1024 - 474, 452), (1024 - 448, 488), (1024 - 380, 468)])]
    nose = poly_mask([(470, 514), (554, 514), (512, 562)])
    mouth = ellipse_mask(CX, 640, 130, 92)
    fangs = [poly_mask([(436, 560), (486, 560), (462, 640)]), poly_mask([(538, 560), (588, 560), (562, 640)])]
    tongue = inter(ellipse_mask(CX, 708, 80, 44), mouth)

    mane = union(*[p["leaf"] for p in petals])
    c.outline(union(mane, face), OUTER_W)
    for i, p in enumerate(petals):                     # 짝수 · 홀수 잎 색을 번갈아 → 갈기 톱니가 보임
        base = "#5BC236" if i % 2 == 0 else "#2F8F3A"
        c.outline(p["leaf"], INNER_W)
        c.paint(p["leaf"], hexc(base))
        if i % 2 == 0:
            c.paint(p["upper"], hexc("#A6E65A"))
    for e_, ei in zip(ears, ears_in):
        cel(c, e_, "#C9E64A", "#8FB82A", None, sh=(0, 18))
        c.paint(ei, hexc("#8FB82A"))
    cel(c, face, "#C9E64A", "#8FB82A", "#E4F58A", sh=(0, 30), hl=(-20, -20))
    # 하이라이트 호(연한 크림, 굵기 26): 얼굴 왼쪽 위
    c.paint(inter(arc_band_mask(CX, CY, 192, 26, 118, 160), face), hexc("#F7FCD8"))
    for e in eyes:
        c.paint(e, hexc("#3A1E1E"))
    c.paint(nose, hexc("#3A1E1E"))
    c.outline(mouth, 6)
    c.paint(mouth, hexc("#3A1E1E"))
    c.paint(tongue, hexc("#E0556A"))
    for f in fangs:
        c.paint(inter(f, mouth), hexc("#FFF8E0"))
    c.paint(white_sparkle(744, 236, 32), WHITE)        # 초월 표식 흰 ✦ — 갈기 오른쪽 위 잎 위
    img = c.finish()
    img.save(path)
    return img


# ═════════════════════════ 13) 재생의 뿌리 (초월) ═════════════════════════

def draw_rootsofregeneration(path):
    """
    재생의 뿌리: 「위 = 새싹 잎 2장(비대칭), 아래 = 갈색 뿌리 4갈래」 + 회복 십자(+) 2.
      잎 #5BC236 / 밝음 #A6E65A / 그림자 #2F8F3A, 뿌리 #8A5A33 / #B07A44 / #5E3B20, 십자 #EAFBF2.
    브리프의 뿌리 끝 y 890 · 오른쪽 십자 x 850 은 외곽선 포함 범위(924)를 넘어 안쪽으로 당겼다.
    """
    c = Canvas()
    SX, SY = 512, 486                                  # 줄기 위 끝(잎이 붙는 곳)
    stem = stroke_mask(line_pts(512, 640, SX, SY, 8), [80] * 9)

    def leaf_at(length, width, tip_x, tip_y):
        """줄기 끝에서 (tip_x, tip_y) 쪽으로 뻗는 잎 — leaf_parts(숲의 순풍 잎)를 재사용."""
        ang = math.degrees(math.atan2(tip_y - SY, tip_x - SX))
        a = math.radians(ang)
        return leaf_parts(SX + math.cos(a) * length / 2, SY + math.sin(a) * length / 2, length, width, ang)

    leaf_l = leaf_at(300, 150, 300, 276)
    leaf_r = leaf_at(380, 184, 760, 180)
    roots = []
    for pts in ([(512, 640), (420, 690), (300, 730), (196, 820)],
                [(512, 650), (470, 740), (392, 790), (360, 858)],
                [(512, 650), (560, 740), (640, 780), (664, 858)],
                [(512, 640), (610, 680), (740, 700), (830, 772)]):
        line = catmull_rom(pts, samples=12)
        n = len(line)
        roots.append(stroke_mask(line, [100 - 36 * i / (n - 1) for i in range(n)]))   # 시작 100 → 끝 64
    crown = ellipse_mask(512, 650, 96, 50)                                           # 뿌리가 모이는 흙 덩이
    root_all = union(*roots, crown)
    crosses = [poly_mask(plus_pts(222, 260, 140, 64)), poly_mask(plus_pts(816, 430, 124, 64))]
    leaves = [leaf_l, leaf_r]

    c.outline(union(root_all, stem, *[l["leaf"] for l in leaves], *crosses), OUTER_W)
    c.outline(root_all, INNER_W)
    c.paint(root_all, hexc("#8A5A33"))
    c.paint(rim(root_all, 0, 22), hexc("#5E3B20"))
    c.paint(inter(rim(root_all, 0, -16), root_all), hexc("#B07A44"))
    cel(c, stem, "#5BC236", "#2F8F3A", None, sh=(18, 0))
    for lf in leaves:
        c.outline(lf["leaf"], INNER_W)
        c.paint(lf["leaf"], hexc("#5BC236"))
        c.paint(lf["upper"], hexc("#A6E65A"))
        c.paint(rim(lf["leaf"], 18, 18), hexc("#2F8F3A"))
    # 하이라이트 호(연한 크림, 굵기 24): 오른쪽 큰 잎 왼쪽 위 가장자리(숲의 순풍 잎과 같은 방식)
    c.paint(inter(rim(leaf_r["leaf"], -16, -16), erode(leaf_r["leaf"], 4)), (226, 248, 190))
    for cr in crosses:
        cel(c, cr, "#EAFBF2", "#A8E6C8", None, sh=(14, 14))
    c.paint(white_sparkle(640, 330, 32), WHITE)        # 초월 표식 흰 ✦ — 오른쪽 잎 위
    img = c.finish()
    img.save(path)
    return img


# ═════════════════════════ 14) 신목의 각성 (초월) ═════════════════════════

def draw_sacredtreeawakening(path):
    """
    신목의 각성: 「금빛 보호 돔(= 쉴드) 안의 큰 나무(= 신목) + 흙 바닥」 + 금빛 흰 반짝이 2(= 각성).
      돔 #FFF4C2 / 밝음 #FFFAE0 / 아래 띠 #F5CF5A, 수관 #2FBF71 / #7EE3A0 / #1E8F55, 줄기 #8A5A33 계열, 바닥 #3E9E4F / #2A7A39.
    브리프의 「반원(반지름 380) + 그 아래 떨어진 흙 타원」 은 돔과 바닥 사이가 비어 보여,
      돔을 세로로 조금 긴 반타원(가로 반지름 384 · 세로 590)으로 하고 아래 끝을 바닥 타원 가운데에 묻었다.
    """
    c = Canvas()
    DX, DY, DRX, DRY = 512, 760, 384, 590
    dome_pts = [(DX + DRX * math.cos(math.radians(a)), DY - DRY * math.sin(math.radians(a))) for a in range(0, 181, 2)]
    dome = poly_mask(dome_pts)
    dome_in = erode(dome, 46)                                       # 유리 테두리 띠 46px
    ground = ellipse_mask(512, 774, 384, 84)
    trunk = poly_mask([(446, 790), (470, 560), (554, 560), (578, 790)])
    crown = union(ellipse_mask(388, 500, 132), ellipse_mask(512, 418, 160), ellipse_mask(636, 500, 132),
                  ellipse_mask(512, 540, 118))
    sparks = [(300, 360, 44), (726, 330, 44)]

    c.outline(union(dome, ground), OUTER_W)
    c.paint(dome, hexc("#F5CF5A"))                                  # 테두리 띠 = 금색
    c.paint(inter(rim(dome, -24, -24), dome), hexc("#FFFAE0"))
    c.outline(dome_in, INNER_W)
    c.paint(dome_in, hexc("#FFF4C2"))
    c.paint(rim(dome_in, 0, 30), hexc("#F5CF5A"))
    cel(c, ground, "#3E9E4F", "#2A7A39", None, sh=(0, 24))
    cel(c, trunk, "#8A5A33", "#5E3B20", "#B07A44", sh=(22, 0), hl=(-16, 0))
    cel(c, crown, "#2FBF71", "#1E8F55", "#7EE3A0", sh=(26, 30), hl=(-22, -22))
    # 하이라이트 호(흰색, 굵기 28): 돔 왼쪽 위
    hl = [(DX + (DRX - 22) * math.cos(math.radians(a)), DY - (DRY - 22) * math.sin(math.radians(a))) for a in range(118, 146, 2)]
    c.paint(inter(stroke_mask(hl, [28] * len(hl)), dome), WHITE)
    # (1차) 흰 ✦ 가 크림색 돔 위에서 사라져 → 금색 ✦ + 흰 심(「금빛 흰 십자」)으로, 외곽선을 둘러 분리
    for s in sparks:
        c.outline(white_sparkle(*s), 8)
        c.paint(white_sparkle(*s), hexc("#F5CF5A"))
        c.paint(poly_mask(sparkle_pts(s[0], s[1], s[2] * 0.45, r_ratio=0.3)), WHITE)
    img = c.finish()
    img.save(path)
    return img


# ═════════════════════════ 15) 수액 늪 (초월) ═════════════════════════
# 2026-12-02 추가 — 사용자 결정 변경(「수액의늪이 맞는거같고 그거 사용할거야 그것도 제작해서 적용하자」, 종전 「제외」 철회).
# 사양 = 같은 날 브리프 ⑫(저장소 밖).

def draw_sapswamp(path):
    """
    수액 늪: 「나무 껍질 조각에서 굵은 수액 줄기가 흘러내려(중간에 큰 방울) 납작한 호박색 웅덩이에 닿는 그림」 = 끈적한 바닥.
      수액 #EDA11F / 밝음 #FFD36A / 그림자 #B8650E, 껍질 #8A5A33 / #B07A44 / #5E3B20, 기포 #FFE7A3,
      하이라이트 호 #FFF3C4(웅덩이 왼쪽 위). 초록은 쓰지 않는다 — 초월의 초록 · 민트 4장과 색으로 갈라지게 하려는 것.
    48px 에서 「넓고 납작한 노란 웅덩이 + 위에서 떨어지는 굵은 줄기 · 방울」 이 읽히게 한다(줄기 폭 ≥ 90, 기포 지름 ≥ 75).
    """
    c = Canvas()
    # 웅덩이: 중심 (510,760), 가로 반지름 390 · 세로 반지름 130 의 타원 가장자리를 sin(3θ) 로 살짝 출렁이게(물결 3곳)
    pud_pts = []
    for i in range(180):
        t = 2 * math.pi * i / 180
        k = 1 + 0.05 * math.sin(3 * t + 0.4)
        pud_pts.append((510 + 370 * k * math.cos(t), 760 + 130 * k * math.sin(t)))
    # ↑ (2차) 가로 반지름 390 → 370: 1차는 물결 때문에 오른쪽 끝이 외곽선 포함 933px 로 범위(924)를 넘었음
    puddle = poly_mask(pud_pts)
    # 수액 줄기: 껍질 아래 (400,300) → 웅덩이 (400,660), 굵기 90 → 120 으로 점점 굵어짐(끈적하게 처지는 느낌)
    stream_line = line_pts(400, 300, 400, 660, 24)
    stream = stroke_mask(stream_line, [90 + 30 * i / 24 for i in range(25)])
    # 줄기 중간의 큰 방울(지름 190, 위가 뾰족한 눈물꼴): 아래 원 중심 (400,520)
    # (2차) 반지름 95 → 108, 뾰족 끝 380 → 352: 1차는 줄기의 「혹」 정도로만 보여 방울로 읽히지 않았음
    drop_pts = [(400 + 108 * math.cos(math.radians(a)), 522 + 108 * math.sin(math.radians(a))) for a in range(-30, 211, 5)]
    drop = poly_mask(drop_pts + [(400, 352)])
    sap_fall = union(stream, drop)
    # 껍질 조각 → (2차) 「잘린 통나무 토막」: 1차의 갈색 둥근 사각은 수도꼭지 · 파이프처럼 보였음 →
    #   왼쪽 끝에 밝은 나이테 단면(타원)을 붙여 「나무」 로 읽히게. 오른쪽 아래 혹 = 수액이 새어 나오는 자리.
    bark = union(poly_mask(round_rect_pts(196, 158, 480, 318, 40)), ellipse_mask(430, 318, 58))
    log_end = ellipse_mask(196, 238, 58, 82)              # 통나무 단면(밝은 나무색)
    log_ring = ellipse_mask(196, 238, 26, 40)             # 나이테 심(지름 52 × 80 — 가는 선 대신 면으로)
    bubbles = [ellipse_mask(650, 724, 50), ellipse_mask(752, 794, 38)]   # 지름 100 · 76(≥ 75)

    c.outline(union(puddle, sap_fall, bark, log_end), OUTER_W)
    # 웅덩이 → 줄기(웅덩이와 같은 재료라 사이 경계선 없이 이어지게) → 기포 → 껍질(가장 앞)
    # (3차) 브리프 ⑫ 「선택 대안」 적용: 대지의 갑주(황토 방패)와 주색 ΔE 가 20 으로 판정 2번(≥ 25, 따뜻한 색 5장)에
    #   못 미쳐 웅덩이 그림자 띠를 #B8650E → #9A4E0A 로 깊게, 떨어지는 줄기 · 방울을 밝은 #FFD36A 로 바꿨다.
    # (4차) 그래도 면적이 가장 큰 웅덩이 기본색이 그대로라 측정 주색 ΔE 가 16 에 머물렀음 → 웅덩이 기본색을
    #   브리프 #EDA11F(색상각 38°) → #FFB800(43°, 더 밝은 꿀색)으로. ΔE: 방패 황토 28.6 · 깃발 / 대포 화염 26.5 ·
    #   불꽃 66.7 · 포효 연두 46.2 — 모두 ≥ 25. 브리프 HEX 와 다른 값이라 보고에 명시(되돌리려면 이 한 값만 바꾸면 됨).
    cel(c, puddle, "#FFB800", "#9A4E0A", "#FFD36A", sh=(0, 30), hl=(0, -20))
    # (4차) 줄기를 웅덩이 밖에만 칠한다 — 웅덩이 안까지 밝은 색으로 덮으면 웅덩이 속에 연한 얼룩이 떠 보였음
    c.paint(sub(sap_fall, puddle), hexc("#FFD36A"))
    c.paint(inter(rim(sap_fall, 26, 0), sub(sap_fall, puddle)), hexc("#EDA11F"))      # 줄기 오른쪽 그림자 띠(밝은 줄기의 한 단 어두운 색)
    c.paint(inter(rim(sap_fall, -20, 0), sub(sap_fall, puddle)), hexc("#FFF3C4"))     # 줄기 왼쪽 밝은 띠
    for b in bubbles:
        c.outline(b, INNER_W)
        c.paint(b, hexc("#FFE7A3"))
        c.paint(rim(b, 10, 12), hexc("#EDA11F"))           # 기포 안쪽 아래 그늘(웅덩이보다 한 단 어두운 호박)
    cel(c, bark, "#8A5A33", "#5E3B20", "#B07A44", sh=(0, 28), hl=(0, -20))
    c.outline(log_end, INNER_W)
    c.paint(log_end, hexc("#B07A44"))
    c.paint(log_ring, hexc("#8A5A33"))
    # 하이라이트 호(#FFF3C4, 굵기 26): 웅덩이 왼쪽 위 가장자리 안쪽
    hl = catmull_rom([(190, 744), (232, 696), (300, 664)], samples=10)
    c.paint(inter(stroke_mask(hl, [26] * len(hl)), puddle), hexc("#FFF3C4"))
    c.paint(white_sparkle(330, 214, 32), WHITE)        # 초월 표식 흰 ✦ — 통나무 껍질 위
    img = c.finish()
    img.save(path)
    return img


DRAWERS = {"meteor": ("ui_icon_skill_meteor.png", draw_meteor),
           "airstrike": ("ui_icon_skill_airstrike.png", draw_airstrike),
           "wind": ("ui_icon_skill_foresttailwind.png", draw_foresttailwind),
           # ── 2026-12-02 추가 11장(키 = 파일 이름 토큰과 같음) ──
           "bombardment": ("ui_icon_skill_bombardment.png", draw_bombardment),
           "emp": ("ui_icon_skill_emp.png", draw_emp),
           "smokebomb": ("ui_icon_skill_smokebomb.png", draw_smokebomb),
           "tacticalorder": ("ui_icon_skill_tacticalorder.png", draw_tacticalorder),
           "eartharmor": ("ui_icon_skill_eartharmor.png", draw_eartharmor),
           "flameblessing": ("ui_icon_skill_flameblessing.png", draw_flameblessing),
           "frostprison": ("ui_icon_skill_frostprison.png", draw_frostprison),
           "tideblessing": ("ui_icon_skill_tideblessing.png", draw_tideblessing),
           "forestroar": ("ui_icon_skill_forestroar.png", draw_forestroar),
           "rootsofregeneration": ("ui_icon_skill_rootsofregeneration.png", draw_rootsofregeneration),
           "sacredtreeawakening": ("ui_icon_skill_sacredtreeawakening.png", draw_sacredtreeawakening),
           # ── 2026-12-02 추가(사용자 결정 변경 — 수액 늪 사용) ──
           "sapswamp": ("ui_icon_skill_sapswamp.png", draw_sapswamp)}


def main():
    """명령줄 인자를 읽어 고른 아이콘을 그리고, 저장된 그림의 기본 검사값(크기 · 주체 범위 · 테두리 알파)을 출력한다."""
    ap = argparse.ArgumentParser(description="스킬 아이콘 PNG(1024×1024 RGBA)를 코드로 그린다.")
    # choices= 를 nargs="*" 와 같이 쓰면 일부 파이썬 버전에서 「인자 없음」이 오류가 나므로, 이름 검사는 아래에서 직접 한다.
    ap.add_argument("icons", nargs="*", metavar="ICON",
                    help=f"그릴 아이콘 이름({' · '.join(DRAWERS)}). 생략하면 전부.")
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

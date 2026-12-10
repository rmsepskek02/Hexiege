# -*- coding: utf-8 -*-
"""
make_icons.py — 스킬 아이콘 15장 + 물안개 사당 사용 버튼 아이콘 1장(효과 배지 포함 최종본)을 코드로 그린다.
  - 그림: 2026-11-29 시험 3장(메테오 · 공습 · 숲의 순풍) + 2026-12-02 추가 12장, 이후 교체 3장
      (수액 늪 = 부츠 + 수액 줄기 2차 그림 · EMP = 번개 맞는 방어탑 · 재생의 뿌리 = 뿌리가 감싼 하트, 2026-12-08).
  - 배지: 2026-12-08 사용자 확정 「능력치 사전」 — badgelib.py(같은 폴더) 참조.
      빨강(아군 강화) 칼↑ · 부츠↑ · 투구↑ · 하트↑ / 파랑(적 약화) 부츠↓ / 노랑(특수 효과) 방패 · 눈꽃 · 포탑+번개 · 구름.
      배지 없음 = 순수 피해 스킬(포격 · 공습 · 메테오).
  - 물안개 사당 사용 버튼(2026-12-10, 스킬 아님): 수면 + 연꽃 + 반투명 물안개 그림 + 빨강 하트↑ 배지.
      다른 15장과 만드는 길이 다르다 — 아래 [C] 와 본문 「16) 물안개 사당」 절 참조.
  출력: 1024×1024 RGBA PNG, 배경 알파 0.
  (주석의 「BRIEF」 = asset-prompt-crafter 가 준 표현 사양 브리프. 원본은 저장소에 없고(scratchpad), 대상 · 규격 · 결정은
   Assets/_Project/Docs/_Tasks/2026-11-29/10_47_procedural-asset-trial/Plan.md 4-1절,
   Assets/_Project/Docs/_Tasks/2026-12-02/04_14_skill-icons-batch/Plan.md 4절과 그 뒤 결과 절에 남긴다.)

한 장을 만드는 순서:
  [A] 그림(pic_<이름> 함수 → 4096 캔버스). 모든 그림 공통, 레이어처럼 뒤에 칠한 것이 위에 온다:
      1) 모든 부품을 합친 실루엣을 outer_w 만큼 팽창 → 검정으로 칠함 = 굵은 바깥 외곽선
      2) 부품을 뒤(먼 것) → 앞(가까운 것) 순서로: (앞 부품은) 12px 팽창 모양을 검정으로 = 부품 사이 안쪽 경계선
         → 기본색 → 그림자 띠(셀 셰이딩) → 하이라이트 띠/호
      3) deco=True 일 때만 1차 사양의 종족 표식 반짝이(✦) · + — 최종 15장은 모두 deco=False(그리지 않음)
  [B] 크기 · 위치 맞추기(build_icon): 외곽선이 최종 26px 이 되도록 두 번 그린 뒤
      - 배지 없음: 장변 900 안팎으로 줄여 가운데 정렬
      - 배지 있음: 장변 820~880 으로 줄여 왼쪽 아래 정렬(필요하면 좌우 반전) + 오른쪽 위에 배지 디스크 합성
      그리고 「그림이 차지한 위~아래」 기준의 완만한 세로 그라데이션, 바깥 1px 알파 0.
  [C] 물안개 사당 아이콘만 예외(build_direct, DIRECT_ICONS 표): 그림을 처음부터 최종 1024 좌표 · 외곽선 26 으로 그리므로
      [B] 의 두 번 그리기 · 크기/위치 맞추기를 하지 않는다. 축소 → 「불투명 핵심부(알파 > 200)」 범위 세로 그라데이션 →
      검사(핵심부가 51~973 안 · 배지 겹침 ≤ 25% · 핵심부 겹침 0%) → 배지 합성 → 바깥 1px 알파 0.
      안개 부분은 외곽선 없이 반투명(iconlib 의 soft · vgrad · over)이고, 배지 뒤로도 옅게 흐른다.

실행 방법 (Windows 는 `python`, macOS/Linux 는 환경에 따라 `python3`):
  python Tools/AssetGen/make_icons.py                           → 현재 폴더의 ./assetgen_out/ 에 16장 모두
  python Tools/AssetGen/make_icons.py --out D:/tmp/icons        → 지정한 폴더에 16장 모두
  python Tools/AssetGen/make_icons.py --out D:/tmp/icons emp sapswamp   → 고른 아이콘만
  python Tools/AssetGen/make_icons.py --out D:/tmp/icons mistshrine     → 물안개 사당 아이콘만
  고를 수 있는 이름(아래 ICONS 표, 파일 이름 ui_icon_skill_<이름>.png 와 같음):
    bombardment · airstrike · emp · smokebomb · tacticalorder (인간)
    meteor · frostprison · flameblessing · eartharmor · tideblessing (정령)
    sapswamp · rootsofregeneration · sacredtreeawakening · forestroar · foresttailwind (초월)
    (예전 이름 wind 는 foresttailwind 로 받아 준다)
  그리고 DIRECT_ICONS 표의 mistshrine(물안개 사당 사용 버튼, 파일 이름 ui_icon_mistshrine.png — skill_ 이 붙지 않는다).
  16장 전부 약 2분 반(2026-12-10 실측 153초, 그중 물안개 1장 약 11초) — 4096 캔버스에서 흐림(팽창) 계산을 여러 번 하고,
  외곽선 맞추려 스킬 아이콘은 그림마다 두 번 그리기 때문.
  저장소에 __pycache__ 가 생기지 않게 `python -B` 로 실행하기를 권한다.

의존성: Python 3.9 이상 · Pillow · numpy   (설치: python -m pip install pillow numpy)
  같은 폴더의 iconlib.py(그리기 도우미) · badgelib.py(배지)를 불러 쓴다(세 파일을 떨어뜨리면 안 됨).

출력 폴더 주의:
  - 기본값은 「명령을 실행한 현재 폴더」 아래 assetgen_out/ 이다. 저장소 Assets/ 에 바로 쓰지 않도록 일부러 이렇게 정했다.
    Unity 는 Assets/ 안에 생긴 파일을 즉시 임포트하고 .meta 를 만들기 때문에, 결과를 눈으로 확인한 뒤 필요한 파일만
    직접 Assets/_Project/Sprites/UI/Icons/ 로 옮긴다(이미 있는 아이콘의 .meta 는 그대로 두어야 GUID 가 유지된다).
  - 저장소 루트에서 실행하면 루트에 assetgen_out/ 이 생기고 git status 에 '추적 안 됨'으로 보인다. 다 쓰면 지운다.

재현성: 난수를 쓰지 않으므로 같은 코드 · 같은 라이브러리 버전이면 매번 같은 그림이 나온다.
  2026-12-08 확인(Python 3.13 · Pillow 13.0.0 · numpy 2.5.3, Linux): 이 스크립트의 15장이 시안 단계 스크립트로 만든 최종 시안과
    PNG 바이트까지 같았고, 그 15장이 저장소 Assets/_Project/Sprites/UI/Icons/ 에 들어갔다.
  2026-12-10 확인(같은 환경): 물안개 사당 아이콘을 넣은 뒤에도 스킬 아이콘 15장이 저장소 PNG 와 바이트까지 같았고,
    물안개 아이콘은 시안 스크립트(V2 「높은 시점」)의 결과와 PNG 바이트까지 같았다.
  (2026-11-29 · 12-02 의 「배지 없는 1 · 2차 아이콘」 sha256 재현 기록은 그 아이콘들이 교체되어 더는 해당하지 않는다.)
  다른 버전/OS 에서는 픽셀이나 PNG 압축 바이트가 조금 다를 수 있다(확인 안 함).
"""
import argparse
import math
from pathlib import Path
import numpy as np
from PIL import Image, ImageOps, ImageChops
from iconlib import (hexc, Canvas, poly_mask, ellipse_mask, union, inter, sub, shift, dilate, erode, rim,
                     rot, ellipse_pts, catmull_rom, stroke_mask, arc_band_mask, sparkle_pts, subject_bbox, WHITE,
                     regular_poly_pts, round_rect_pts, star_pts,
                     soft, vgrad, over, S)   # 2026-12-10 물안개 아이콘용(반투명 안개) 도우미 · 작업 캔버스 한 변
import badgelib

OUTER_W = 24    # 바깥 외곽선 두께(1024 px) — BRIEF 20~24. (최종) 22 → 24: 48px 미리보기에서 외곽선이 1px 로 흐려져 상한으로 올림
INNER_W = 12    # 부품 사이 안쪽 경계선 두께

# 그림 함수(pic_<이름>) 공통 인자 — 모두 4096 캔버스(iconlib.Canvas)를 돌려준다(축소 · 저장은 build_icon 이 한다):
#   outer_w : 바깥 외곽선 두께(1024 기준 px). build_icon 이 「최종 26px」 이 되도록 26 ÷ 그림 배율 로 넘긴다.
#   deco    : True 면 1차 사양의 종족 표식 반짝이(✦) · 「+」 장식까지 그린다. 최종 15장은 모두 False 로 그린다
#             (배지 아이콘은 배지 기호와 헷갈려서 · 배지 없는 3장은 사용자 결정 2026-12-08 「불필요한 장식」).
#             True 는 1차 그림을 다시 볼 때만 쓴다. 반짝이가 없는 그림도 인자를 맞추려고 받기만 한다.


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


def pic_meteor(outer_w=OUTER_W, deco=True):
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
    c.outline(union(outer, rock, *([sp] if deco else [])), outer_w)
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
    if deco:
        c.paint(sp, hexc("#8FE3FF"))
        c.paint(poly_mask(sparkle_pts(SPX, SPY, SPR * 0.45, r_ratio=0.3)), WHITE)   # 가운데 흰 심(빛나는 느낌)
    return c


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


def pic_airstrike(outer_w=OUTER_W, deco=True):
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

    c.outline(union(plane_all, bombs_all), outer_w)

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
    if deco:
        c.paint(poly_mask(sparkle_pts(sx, sy, 34, r_ratio=0.25)), WHITE)
    return c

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


def pic_foresttailwind(outer_w=OUTER_W, deco=True):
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

    c.outline(union(ra, rb, leaf_all), outer_w)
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
    if deco:
        c.paint(sp, WHITE)
    return c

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

def pic_bombardment(outer_w=OUTER_W, deco=True):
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

    c.outline(union(barrel, lip, band, trail, wheel, flash, *embers), outer_w)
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
    if deco:
        c.paint(white_sparkle(sx, sy, 34), WHITE)
    return c


# ═════════════════════════ 5) EMP (인간) ═════════════════════════

def widths_line(pts, ws, n=12):
    """꺾은선 pts 를 구간마다 n 등분해 촘촘한 점 목록으로 만들고, 점마다 굵기를 ws(꼭짓점별 굵기)에서 선형 보간한다."""
    out_p, out_w = [], []
    for (x0, y0), (x1, y1), w0, w1 in zip(pts[:-1], pts[1:], ws[:-1], ws[1:]):
        for i in range(n):
            t = i / n
            out_p.append((x0 + (x1 - x0) * t, y0 + (y1 - y0) * t))
            out_w.append(w0 + (w1 - w0) * t)
    out_p.append(pts[-1])
    out_w.append(ws[-1])
    return out_p, out_w


def spark_piece(x, y, s=1.0):
    """작은 번개 조각(약 70×96) — 탑 옆으로 튀는 불똥."""
    pts = [(14, -48), (-22, 6), (2, 6), (-14, 48), (24, -10), (0, -10), (20, -48)]
    return poly_mask([(x + px * s, y + py * s) for px, py in pts])


def pic_emp(outer_w=OUTER_W, deco=True):
    """
    EMP(2026-12-08 교체): 「하늘에서 번개가 방어탑 꼭대기에 내리꽂히는 순간」 + 탑 몸통을 휘감는 전류 띠.
      종전 「마이크로칩 + 번개」 는 서리 감옥(육각판)과 실루엣이 비슷하고 「탑 무력화」 의미가 약해 폐기.
      - 탑(강철): 성가퀴 3 · 몸통 · 받침 · 화살 구멍 · 리벳 4. 몸통 #8499AD / 밝은 띠(왼쪽 40) #C9D6E2 / 그림자(오른쪽 40) #4C6074.
      - 번개(노랑 #FFE14A / 밝음 #FFF8C0 / 그림자 #F0A81E): 왼쪽 위에서 비스듬히 내려와 가운데 성가퀴에 닿는다(폭 110 → 70).
        배지 디스크가 오른쪽 위를 덮으므로 브리프 7절 좌표의 x 를 1024 − x 로 뒤집었다(11-4). 탑은 좌우 대칭이라 그대로.
      - 충격 섬광(✦ 모양, 그림의 일부): 번개 끝 (512,300).
    deco 는 다른 그림과 인자를 맞추려고 받기만 한다(이 그림에는 표식 반짝이가 없음).
    """
    X = lambda x: 1024 - x
    c = Canvas()
    merlons = [poly_mask([(x0, 300), (x0 + 100, 300), (x0 + 100, 392), (x0, 392)]) for x0 in (310, 462, 614)]
    body = poly_mask([(320, 380), (704, 380), (704, 850), (320, 850)])
    base = poly_mask([(270, 850), (754, 850), (754, 930), (270, 930)])
    slit = poly_mask([(484, 460), (540, 460), (540, 580), (484, 580)])
    rivets = [ellipse_mask(x, y, 18) for x, y in ((360, 420), (664, 420), (360, 830), (664, 830))]
    bpts, bws = widths_line([(X(700), 50), (X(610), 150), (X(655), 172), (X(545), 252), (X(578), 270), (512, 318)],
                            [110, 104, 96, 90, 84, 70])
    bolt = stroke_mask(bpts, bws)
    flash = poly_mask(sparkle_pts(512, 300, 100, r_ratio=0.28))
    flash_core = poly_mask(sparkle_pts(512, 300, 45, r_ratio=0.3))
    wpts = catmull_rom([(X(262), 560), (X(374), 520), (X(450), 592), (X(560), 528), (X(644), 598), (X(762), 548)],
                       samples=10)
    wrap = stroke_mask(wpts, [52] * len(wpts))
    sparks = [spark_piece(X(205), 430), spark_piece(X(815), 640)]
    tower = union(*merlons, body, base)
    c.outline(union(tower, bolt, flash, wrap, *sparks), outer_w)
    # 탑(강철): 받침 → 몸통 → 성가퀴
    cel(c, base, "#71828F", "#4C6074", None, sh=(0, 20))          # 받침 = 몸통 #8499AD × 0.85
    cel(c, body, "#8499AD", "#4C6074", "#C9D6E2", sh=(40, 0), hl=(-40, 0))
    for m in merlons:
        cel(c, m, "#8499AD", "#4C6074", "#C9D6E2", sh=(26, 0), hl=(-26, 0))
    c.paint(slit, hexc("#1F2A36"))
    for r in rivets:
        c.paint(r, hexc("#C9D6E2"))
    # 감김 띠(몸통 앞) → 불똥 → 내리꽂는 번개 → 섬광
    cel(c, wrap, "#FFE14A", "#F0A81E", "#FFF8C0", sh=(0, 16), hl=(0, -14))
    for sp in sparks:
        cel(c, sp, "#FFE14A", "#F0A81E", None, sh=(10, 10))
    cel(c, bolt, "#FFE14A", "#F0A81E", "#FFF8C0", sh=(22, 0), hl=(-24, 0))
    c.paint(flash, hexc("#FFF8C0"))
    c.paint(flash_core, WHITE)
    return c


# ═════════════════════════ 6) 연막탄 (인간) ═════════════════════════

def pic_smokebomb(outer_w=OUTER_W, deco=True):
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

    c.outline(union(cloud, can, cap, lever, ring_o), outer_w)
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
    if deco:
        c.paint(white_sparkle(sx, sy, 30), WHITE)                   # 인간 표식 흰 ✦ — 통 몸 위
    return c


# ═════════════════════════ 7) 전술 지령 (인간) ═════════════════════════

def pic_tacticalorder(outer_w=OUTER_W, deco=True):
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

    c.outline(union(pole, knob, base, flag), outer_w)
    cel(c, base, "#4C6074", "#2F3A46", "#8499AD", sh=(0, 14), hl=(0, -10))
    cel(c, flag, "#F28A1E", "#C9560F", "#FFC27A", sh=(0, 34), hl=(0, -22))
    cel(c, pole, "#8499AD", "#4C6074", "#C9D6E2", sh=(20, 0), hl=(-16, 0))
    cel(c, knob, "#FFC93C", "#D9A441", None, sh=(16, 16))
    c.outline(chev, INNER_W)
    c.paint(chev, hexc("#FFF1C9"))
    # 하이라이트 호(연한 크림, 굵기 26): 깃발 왼쪽 위 — 위 물결 변 안쪽을 따라
    hl_line = catmull_rom([(432, 268), (470, 254), (508, 248)], samples=10)   # (2차) 쉐브론 꼭짓점과 겹쳐 왼쪽으로 짧게
    c.paint(inter(stroke_mask(hl_line, [26] * len(hl_line)), flag), hexc("#FFF7E4"))
    if deco:
        c.paint(white_sparkle(394, 160, 26), WHITE)          # 인간 표식 흰 ✦ — 금색 구슬 위(빛 받는 점)
    return c


# ═════════════════════════ 8) 대지의 갑주 (정령) ═════════════════════════

def pic_eartharmor(outer_w=OUTER_W, deco=True):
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

    c.outline(union(shield, *([spirit_sparkle(sp_x, sp_y, sp_r)] if deco else [])), outer_w)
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
    if deco:
        paint_spirit_sparkle(c, sp_x, sp_y, sp_r)
    return c


# ═════════════════════════ 9) 화염의 축복 (정령) ═════════════════════════

def pic_flameblessing(outer_w=OUTER_W, deco=True):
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

    c.outline(union(outer, disk, *([spirit_sparkle(*s) for s in sparks] if deco else [])), outer_w)
    cel(c, disk, "#FFB02E", "#D9741A", None, sh=(0, 22))
    c.outline(outer, INNER_W)
    c.paint(outer, hexc("#E8392B"))
    c.paint(mid, hexc("#FF8A1F"))
    c.paint(core, hexc("#FFE14A"))
    # 하이라이트 호(#FFF3B0, 굵기 28): 불꽃 몸통 왼쪽 위 — 바깥 불꽃 안쪽 가장자리를 따라
    c.paint(inter(arc_band_mask(HX, HY, R - 50, 28, 140, 195), outer), hexc("#FFF3B0"))
    for s in (sparks if deco else []):
        paint_spirit_sparkle(c, *s)
    return c


# ═════════════════════════ 10) 서리 감옥 (정령) ═════════════════════════

def pic_frostprison(outer_w=OUTER_W, deco=True):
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

    c.outline(plate, outer_w)
    c.paint(plate, hexc("#8A9EDB"))                 # 테두리 띠 = 그림자색
    c.paint(inter(rim(plate, -26, -26), plate), hexc("#DCE8FA"))
    c.outline(plate_in, INNER_W)
    c.paint(plate_in, hexc("#B5C6EE"))
    c.paint(rim(plate_in, 22, 22), hexc("#8A9EDB"))
    # 하이라이트 호(흰색, 굵기 26): 판 왼쪽 위 변을 따라
    c.paint(inter(stroke_mask(line_pts(252, 300, 380, 222, 8), [26] * 9), plate_in), WHITE)
    cel(c, flake, "#FFFFFF", "#9DB4F0", None, sh=(14, 14))
    cel(c, gem, "#EAF8FF", "#9DB4F0", "#FFFFFF", sh=(0, 18), hl=(0, -14))
    if deco:
        c.paint(white_sparkle(*sp), WHITE)          # 브리프: 이 아이콘만 청백 대신 흰 ✦(얼음 판 위)
    return c


# ═════════════════════════ 11) 물결의 가호 (정령) ═════════════════════════

def pic_tideblessing(outer_w=OUTER_W, deco=True):
    """
    물결의 가호: 「평평한 밑변의 큰 파도 덩어리 + 오른쪽 위로 솟아 왼쪽으로 말리는 크레스트 + 물방울 2 + 정령 반짝이」.
      물 #1FA9C9 / 밝음 #6FD6EC / 그림자 #137FA3, 거품 #F2FEFF. 순풍(얇은 리본 2줄)과 다르게 면이 큰 단일 덩어리.
    말림 만드는 법: 큰 원(크레스트 덩어리)에서 ① 안쪽 원(속 구멍)과 ② 왼쪽 아래 쐐기(구멍이 앞쪽으로 열리는 입구)를
      빼면, 원의 왼쪽 위 부분이 아래로 휘어 내려오는 「입술(lip)」 로 남는다 → 말려 올라가는 파도.
    (1차) 얇은 고리(두께 84)로 만들었더니 거품 띠가 고리를 다 덮어 흰 「?」 갈고리처럼 보였음 → 덩어리 원 방식으로 교체.
    (2026-12-08) 최종 아이콘은 배지 때문에 좌우 반전해 쓴다(크레스트가 왼쪽 위 — build_icon 의 mirror).
    """
    c = Canvas()
    CX, CY, R = 654, 372, 212            # 크레스트 덩어리 원(위 끝 160)
    HX, HY, HR = 608, 424, 72            # 속 구멍(지름 144 ≥ 120). (2차) 구멍을 작게 · 왼쪽 아래로 옮겨 위쪽 덩어리를 두껍게
    # 몸통: 밑변 y 850 평평, 왼쪽 낮게(높이 ≈ 220) → 오른쪽으로 갈수록 솟아 크레스트 원 아래에 붙는다
    top_edge = catmull_rom([(132, 630), (290, 610), (420, 590), (530, 574), (620, 560)], samples=14)
    right_edge = catmull_rom([(866, 372), (880, 470), (892, 620), (892, 850)], samples=10)
    body = poly_mask([(132, 850)] + top_edge + [(760, 540)] + right_edge)
    disc = ellipse_mask(CX, CY, R)
    hole = ellipse_mask(HX, HY, HR)
    # 입구 쐐기: 구멍 중심에서 수학 각도 200° ~ 253°(왼쪽 아래) 방향 부채꼴
    wedge = poly_mask([(HX, HY)] + [(HX + 300 * math.cos(math.radians(a)), HY - 300 * math.sin(math.radians(a)))
                                    for a in range(200, 256, 3)])
    crest = sub(disc, union(hole, wedge))
    water = union(body, crest)
    lip_r = 52                           # 입술 끝 둥근 마개 반지름
    lx = HX + (HR + lip_r) * math.cos(math.radians(200))
    ly = HY - (HR + lip_r) * math.sin(math.radians(200))
    water = union(water, ellipse_mask(lx, ly, lip_r * 0.92))
    # 거품 띠: 크레스트 원 바깥 가장자리 안쪽 폭 44, 위쪽 절반(수학 각도 −10° ~ 196°)에만
    top_half = poly_mask([(CX, CY)] + [(CX + 400 * math.cos(math.radians(a)), CY - 400 * math.sin(math.radians(a)))
                                       for a in range(-10, 200, 3)])
    foam = inter(inter(sub(disc, ellipse_mask(CX, CY, R - 44)), top_half), water)

    def drop(x, y, w, h):
        """물방울: 위가 뾰족한 눈물 모양(아래 원 + 위 끝점)."""
        r = w / 2
        pts = [(x + r * math.cos(math.radians(a)), y + h / 2 - r + r * math.sin(math.radians(a))) for a in range(-20, 201, 6)]
        return poly_mask(pts + [(x, y - h / 2)])

    drops = [drop(852, 192, 84, 122), drop(206, 500, 86, 124)]
    sp = (214, 300, 54)

    c.outline(union(water, *drops, *([spirit_sparkle(*sp)] if deco else [])), outer_w)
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
    if deco:
        paint_spirit_sparkle(c, *sp)
    return c


# ═════════════════════════ 12) 숲의 포효 (초월) ═════════════════════════

def pic_forestroar(outer_w=OUTER_W, deco=True):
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
    c.outline(union(mane, face), outer_w)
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
    if deco:
        c.paint(white_sparkle(744, 236, 32), WHITE)    # 초월 표식 흰 ✦ — 갈기 오른쪽 위 잎 위
    return c


# ═════════════════════════ 13) 재생의 뿌리 (초월) ═════════════════════════

def tapered(pts, w0, w1, samples=10):
    """조절점을 지나는 매끄러운 곡선(catmull) 위에 굵기가 w0 → w1 로 일정하게 변하는 띠를 만든다(뿌리 줄기)."""
    line = catmull_rom(pts, samples=samples)
    n = len(line)
    return stroke_mask(line, [w0 + (w1 - w0) * i / (n - 1) for i in range(n)])


def leaf_toward(bx, by, tx, ty, L, W):
    """잎: 밑동 (bx,by) 에서 끝 (tx,ty) 방향으로 뻗은 길이 L · 폭 W 의 잎(leaf_parts 재사용)."""
    ang = math.degrees(math.atan2(ty - by, tx - bx))
    a = math.radians(ang)
    return leaf_parts(bx + math.cos(a) * L / 2, by + math.sin(a) * L / 2, L, W, ang)


def lobe_hull(cx, cy, r, ax, ay):
    """원(cx,cy,r) 과 점(ax,ay) 를 감싸는 볼록 껍질 = 원 ∪ (그 점과 원의 두 접선점이 만드는 삼각형)."""
    dx, dy = cx - ax, cy - ay
    d = math.hypot(dx, dy)
    base = math.atan2(dy, dx)
    off = math.asin(r / d)
    L = math.sqrt(d * d - r * r)
    pts = [(ax + L * math.cos(base + s * off), ay + L * math.sin(base + s * off)) for s in (1, -1)]
    return union(ellipse_mask(cx, cy, r), poly_mask([(ax, ay)] + pts))


ROOT_SEP_W = 26 * 0.93   # 뿌리 · 잎 둘레 분리선 폭(그릴 때). 최종 아이콘에서 약 26 이 되도록(그림 배율 ≈ 1.08) 정한 값


def pic_rootsofregeneration(outer_w=OUTER_W, deco=True):
    """
    재생의 뿌리(2026-12-08 교체, 사용자 선택 「C」): 「생명색 초록 하트를 나무뿌리 두 줄이 X 자로 감싸 안음」.
      종전 「새싹 + 퍼지는 뿌리 + 회복 십자」 는 사용자가 다른 그림을 요청해 폐기(대안 A 그루터기 새순과 비교 후 C 선택).
      - 하트: 원 2개(r150, 중심 (315,430)·(545,430)) 각각과 아래 꼭짓점 (430,810) 의 볼록 껍질을 합친 것.
        (브리프는 「셋 전체의 볼록 껍질」 이었으나 그러면 두 로브 사이 오목이 메워져 하트가 아니게 되어 로브별로 감쌌다)
        기본 #A6E65A / 그림자 #5BC236 / 하이라이트 호 #EAFBF2.
      - 뿌리 2줄(폭 76 → 56): B(오른쪽 아래 → 왼쪽 위)가 아래, A(왼쪽 아래 → 오른쪽 위)가 위. #8A5A33 / #B07A44 / #5E3B20.
        뿌리 A 끝은 배지 디스크와 닿지 않게 (670,360) → (640,390) 으로 내렸다(브리프 12-3 제안).
      - 뿌리 위 작은 잎 2(생명 표시). 반짝이 · 십자 없음(deco 는 인자만 받음).
    """
    c = Canvas()
    heart = union(lobe_hull(315, 430, 150, 430, 810), lobe_hull(545, 430, 150, 430, 810))
    rootA = tapered([(120, 880), (190, 780), (280, 690), (400, 610), (520, 540), (620, 450), (640, 390)], 76, 56)
    rootB = tapered([(760, 890), (690, 790), (590, 710), (470, 630), (350, 550), (250, 460), (200, 380)], 76, 56)
    leaves = [leaf_toward(250, 700, 160, 640, 120, 70), leaf_toward(610, 700, 710, 630, 120, 70)]
    c.outline(union(heart, rootA, rootB, *[lf["leaf"] for lf in leaves]), outer_w)
    c.paint(heart, hexc("#A6E65A"))
    c.paint(inter(rim(heart, 36, 36), heart), hexc("#5BC236"))
    c.paint(inter(arc_band_mask(315, 430, 112, 28, 100, 165), heart), hexc("#EAFBF2"))
    for r in (rootB, rootA):                                     # B(아래) → A(위) — 둘레 분리선이 교차를 보여 줌
        c.outline(r, ROOT_SEP_W)
        c.paint(r, hexc("#8A5A33"))
        c.paint(inter(rim(r, 0, -24), r), hexc("#B07A44"))
        c.paint(inter(rim(r, 0, 20), r), hexc("#5E3B20"))
    for lf in leaves:
        c.outline(lf["leaf"], ROOT_SEP_W)
        c.paint(lf["leaf"], hexc("#5BC236"))
        c.paint(lf["upper"], hexc("#A6E65A"))
        c.paint(rim(lf["leaf"], 12, 12), hexc("#2F8F3A"))
    return c


# ═════════════════════════ 14) 신목의 각성 (초월) ═════════════════════════

def pic_sacredtreeawakening(outer_w=OUTER_W, deco=True):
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

    c.outline(union(dome, ground), outer_w)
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
    for s in (sparks if deco else []):
        c.outline(white_sparkle(*s), 8)
        c.paint(white_sparkle(*s), hexc("#F5CF5A"))
        c.paint(poly_mask(sparkle_pts(s[0], s[1], s[2] * 0.45, r_ratio=0.3)), WHITE)
    return c


# ═════════════════════════ 15) 수액 늪 (초월) ═════════════════════════
# 2026-12-02 추가 — 사용자 결정 변경(「수액의늪이 맞는거같고 그거 사용할거야 그것도 제작해서 적용하자」, 종전 「제외」 철회).
# 사양 = 같은 날 브리프 ⑫(저장소 밖).

# 수액 늪 팔레트 — 1차 그림(2026-12-02 「통나무 + 흐르는 수액」 4차)의 최종값을 이어 씀: 웅덩이 #FFB800 / 그림자 #9A4E0A / 밝음 #FFD36A
SAP_BASE, SAP_SHADE, SAP_LIGHT, SAP_HL = "#FFB800", "#9A4E0A", "#FFD36A", "#FFF3C4"
SAP_STEM_SHADE = "#EDA11F"
BOOT_BASE, BOOT_LIGHT, BOOT_SHADE = "#7A6A62", "#A08C80", "#52443D"
BOOT_ROT = (-8.0, 480, 350)


def _boot_pts(pts):
    # iconlib.rot 은 점을 「회전 중심 기준 상대 좌표」로 받는다 → 중심을 빼서 넘긴다
    a, cx, cy = BOOT_ROT
    return rot([(x - cx, y - cy) for x, y in pts], a, cx, cy)


def _sole_bottom_y(x):
    """기울인 부츠 밑창 아래 선(원래 y=585~590)의 x 위치에서 y — 줄기 위 끝을 밑창에 붙이려고 쓴다."""
    a = math.radians(BOOT_ROT[0])
    # 원래 선 y=588 위의 점 (u,588) 을 회전 → x 를 맞추는 u 를 1차식으로 푼다
    cx, cy = BOOT_ROT[1], BOOT_ROT[2]
    c, s = math.cos(a), math.sin(a)
    dy = 588 - cy
    u = (x - cx + dy * s) / c + cx
    return cy + (u - cx) * s + dy * c


def hourglass(top, waist, bot, n=12):
    """모래시계 줄기: (y, x0, x1) 세 단면을 지나는 매끈한 좌우 가장자리로 다각형."""
    left = catmull_rom([(top[1], top[0]), (waist[1], waist[0]), (bot[1], bot[0])], samples=n)
    right = catmull_rom([(top[2], top[0]), (waist[2], waist[0]), (bot[2], bot[0])], samples=n)
    return poly_mask(left + right[::-1])


def pic_sapswamp(outer_w=OUTER_W, deco=True, stem_overlap=18, stem_ext=40):
    """
    수액 늪(2026-12-02 2차 그림): 「호박색 수액 웅덩이 + 모래시계 줄기 2개에 붙잡힌 회갈색 부츠(−8° 기울임)」.
      = 적의 발이 끈적한 수액에 붙잡혀 느려짐. 종전 1차(통나무에서 흐르는 수액)는 「느려짐」 이 읽히지 않아 교체.
      초록은 쓰지 않는다(초월의 초록 · 민트 그림들과 색으로 갈라지게). 반짝이 없음(deco 는 인자만 받음).
      stem_overlap: 줄기 위 끝이 밑창 아래 선보다 위로 파고드는 양 / stem_ext: 줄기 아래 끝이 웅덩이 안으로 들어가는 양.
    """
    c = Canvas()
    # 웅덩이: 중심 (500,790), 가로 반지름 350 · 세로 120, 가장자리 물결 3곳(sin 3θ)
    pud = []
    for i in range(180):
        t = 2 * math.pi * i / 180
        k = 1 + 0.045 * math.sin(3 * t + 0.4)
        pud.append((500 + 350 * k * math.cos(t), 790 + 120 * k * math.sin(t)))
    puddle = poly_mask(pud)
    # 줄기 위 끝은 기울어진 밑창 아래 선보다 stem_overlap 만큼 위(밑창 앞을 수액이 감싸 붙은 모양)
    # 아래 끝은 웅덩이 안쪽으로 stem_ext 만큼 더 내려 합집합 시 이음매가 생기지 않게
    yA = _sole_bottom_y(360) - stem_overlap
    yB = _sole_bottom_y(630) - stem_overlap
    stemA = hourglass((yA, 300, 420), (640, 330, 390), (700, 270, 450))
    stemB = hourglass((yB, 560, 700), (648, 600, 656), (705, 540, 720))
    stemA = union(stemA, poly_mask([(270, 700), (450, 700), (470, 700 + stem_ext), (250, 700 + stem_ext)]))
    stemB = union(stemB, poly_mask([(540, 705), (720, 705), (740, 705 + stem_ext), (520, 705 + stem_ext)]))
    # (시안 2회차) 줄기 위 끝에 밑창 가장자리를 감싸는 납작한 수액 덩어리 — 1회차는 줄기가 밑창 밑에 꽂힌
    #   「깔때기 · 꽃병」 처럼 보여 「발에 들러붙어 당긴다」 가 약했음. 덩어리는 밑창 기울기(−8°)를 따라 눕힌 타원.
    def glob(x, w, h):
        y = _sole_bottom_y(x) - 6
        pts = [(x + w / 2 * math.cos(2 * math.pi * i / 60), y + h / 2 * math.sin(2 * math.pi * i / 60)) for i in range(60)]
        return poly_mask(rot([(px - x, py - y) for px, py in pts], BOOT_ROT[0], x, y))
    stemA = union(stemA, glob(360, 170, 54))
    stemB = union(stemB, glob(630, 190, 54))
    sap = union(puddle, stemA, stemB)
    stems_only = sub(union(stemA, stemB), puddle)
    bubbles = [ellipse_mask(690, 800, 45), ellipse_mask(780, 850, 35)]

    # 부츠(기울이기 전 좌표 → −8° 회전). 볼록 모서리 반경 ≈ 24
    boot_poly = [(250, 200), (455, 200), (462, 400), (560, 420), (690, 470), (745, 540), (735, 585), (235, 585), (240, 400)]
    boot = poly_mask(_boot_pts(boot_poly))
    boot = dilate(erode(boot, 24), 24)
    cuff = inter(boot, poly_mask(_boot_pts([(200, 150), (500, 150), (500, 255), (200, 255)])))
    sole = inter(boot, poly_mask(_boot_pts([(200, 535), (800, 535), (800, 640), (200, 640)])))
    upper = sub(boot, union(cuff, sole))

    c.outline(union(sap, boot), outer_w)
    # 부츠(뒤) → 수액(앞: 밑창 아래를 감싸 붙음)
    cel(c, upper, BOOT_BASE, BOOT_SHADE, BOOT_LIGHT, sh=(22, 22), hl=(-16, -16), inner=0)
    cel(c, cuff, BOOT_LIGHT, BOOT_BASE, None, sh=(0, 16))
    cel(c, sole, BOOT_SHADE, None, None)
    # 수액: 웅덩이 + 줄기 합집합에 한 번만 안쪽 경계선(부츠와 맞닿는 곳만 선이 보인다)
    c.outline(sap, INNER_W)
    c.paint(sap, hexc(SAP_BASE))
    c.paint(inter(rim(puddle, 0, 30), puddle), hexc(SAP_SHADE))
    c.paint(inter(rim(puddle, 0, -20), sub(puddle, dilate(stems_only, 6))), hexc(SAP_LIGHT))
    # 줄기: 밝은 꿀색 몸 + 오른쪽 한 단 어두운 띠 + 왼쪽 밝은 띠(폭 24)
    c.paint(stems_only, hexc(SAP_LIGHT))
    c.paint(inter(rim(union(stemA, stemB), 24, 0), stems_only), hexc(SAP_STEM_SHADE))
    c.paint(inter(rim(union(stemA, stemB), -24, 0), stems_only), hexc(SAP_HL))
    for b in bubbles:
        c.outline(b, INNER_W)
        c.paint(b, hexc("#FFE7A3"))
        c.paint(rim(b, 10, 12), hexc(SAP_STEM_SHADE))
    hl = catmull_rom([(200, 790), (236, 748), (300, 722)], samples=10)
    c.paint(inter(stroke_mask(hl, [26] * len(hl)), puddle), hexc(SAP_HL))
    return c


# ═════════════════════════ 16) 물안개 사당 사용 버튼 (초월 회복 건물, 2026-12-10) ═════════════════════════
# 스킬 아이콘이 아니라 「물안개 사당(MistShrine) 패널의 사용 버튼」 그림이다. 파일 이름도 ui_icon_mistshrine.png.
# 사용자가 2026-12-10 시안을 비교해 고른 V2 「높은 시점」 을 그대로 옮겼다(시안 스크립트 proto3/4/5.py, scratchpad):
#   넓은 물웅덩이(수면) 가운데 연분홍 연꽃 → 그 위를 반투명한 물안개 막이 덮고 → 수면 뒤쪽으로 안개가 피어오른다.
#   오른쪽 위 배지 = 빨강 하트↑(heal_up, 아군 체력 회복 — 물안개는 아군 유닛 · 건물을 회복시킨다).
# 다른 15장과 다른 점(그래서 ICONS 표 · build_icon 을 거치지 않고 아래 DIRECT_ICONS · build_direct 로 만든다):
#   - 처음부터 「최종 1024 좌표」 에 그린다. build_icon 처럼 장변 860 으로 줄여 왼쪽 아래에 붙이면 시안과 달라진다.
#   - 바깥 외곽선은 두 번 그리기 없이 26 고정(MIST_OUTER) — 축소 배율이 1(4096 → 1024 한 번)이라 그대로 26 이 된다.
#   - 안개 부분은 외곽선이 없고 반투명하다(외곽선을 두르면 「막」 이 아니라 「덩어리」 로 보인다). 그래서
#     iconlib 의 soft · vgrad · over(2026-12-10 추가) 로 흐릿하게 섞어 칠한다.
#   - 안전 범위(51~973)와 배지 겹침 0% 검사는 「불투명 핵심부(알파 > 200)」 기준이다. 옅은 안개는 가장자리 쪽 · 배지 뒤로
#     퍼져도 된다(시안 실측: 핵심부 (70,451)~(909,958) — 아래쪽 여유가 15px 뿐이라 숫자를 바꾸면 꼭 다시 잴 것).
# 상세: Assets/_Project/Docs/_Tasks/2026-12-10/08_49_mist-shrine-icon/Plan.md 3절 · Research.md 5-2절.

MIST_OUTER = 26                     # 수면 바깥 외곽선(1024 기준) = FINAL_OUTER 와 같은 값
MIST_CORE_THR = 200                 # 「불투명 핵심부」 로 칠 알파 하한(안전 범위 · 핵심부 겹침 검사용)
MIST_SAFE = (51, 973)               # 핵심부가 들어가야 하는 범위(다른 아이콘의 전체 bbox 범위와 같은 값)

# 수면 색(청록) — 기본 / 아래쪽 그늘 띠 / 위쪽 밝은 테두리 / 잔물결 링
POOL_TEAL, POOL_TEAL_D, POOL_TEAL_L = hexc("#1F8F95"), hexc("#16676F"), hexc("#5EC7C4")
POOL_RIPPLE = hexc("#4DB7B7")
# 안개 색 — 기본 안개(아주 옅은 민트 흰색) / 안개 속 더 밝은 결
MIST_COL = hexc("#E4FBF5")
MIST_HI = hexc("#F4FFFC")
# 연꽃 색 — 팀 색(순청 #1A5FB4 · 순적 #C22F3C)과 헷갈리지 않는 연분홍 · 크림 (사용자 결정 2026-12-10)
LOTUS_OUT, LOTUS_OUT_D = hexc("#F59AB5"), hexc("#D9708F")    # 바깥 꽃잎 / 그 아래쪽 그늘
LOTUS_IN, LOTUS_IN_D = hexc("#FFE3EA"), hexc("#F2B6C7")      # 안쪽 꽃잎(옅은 크림 분홍) / 그늘
LOTUS_SEED = hexc("#F6CF4E")                                 # 가운데 꽃술(노랑)


def mist_pool(c, cx, cy, rx, ry, ow):
    """
    검정 외곽선 + 셀 셰이딩 수면(타원). 다른 아이콘과 같은 화풍(굵은 외곽선 + 경계가 분명한 명암 띠).
      1) 외곽선(ow) → 2) 기본 청록 → 3) 아래쪽 40px 그늘 띠 → 4) 위쪽 26px 밝은 테두리(3px 안쪽으로).
    반환: 수면 마스크(잔물결 · 결을 수면 안쪽에만 칠할 때 쓴다).
    """
    pool = ellipse_mask(cx, cy, rx, ry)
    c.outline(pool, ow)
    c.paint(pool, POOL_TEAL)
    c.paint(rim(pool, 0, 40), POOL_TEAL_D)
    c.paint(inter(rim(pool, 0, -26), erode(pool, 3)), POOL_TEAL_L)
    return pool


def mist_wave_band(x0, x1, yc, h, amp, waves, phase=0.0, n=60, p=0.7):
    """
    가로로 흐르는 물결 줄기 마스크. x0 → x1 로 가면서 위아래로 amp 만큼 waves 번 출렁이고,
    굵기는 h·sin(πt)^p — 가운데가 가장 굵고 양 끝이 가늘어지며 사라진다(t = 0~1, 줄기 위 위치).
    """
    pts, ws = [], []
    for i in range(n + 1):
        t = i / n
        pts.append((x0 + (x1 - x0) * t, yc + amp * math.sin(2 * math.pi * waves * t + phase)))
        ws.append(max(2.0, h * math.sin(math.pi * t) ** p))
    return stroke_mask(pts, ws)


def lotus_petal_pts(cx, cy, ang_deg, length, width, sq, base_r=0.0, lift=0.0):
    """
    연꽃 꽃잎 하나(아래가 넓고 끝이 뾰족한 렌즈 모양)의 점 목록.
      (cx,cy): 꽃 중심, ang_deg: 꽃잎이 뻗는 방향(0° = 오른쪽, 시계 방향 +), length/width: 길이 · 최대 반폭,
      sq: 세로 눌림 배율(1 보다 작을수록 위에서 비스듬히 내려다본 것처럼 납작), lift: 꽃잎 전체를 위로 올리는 양
      (안쪽 꽃잎이 더 높이 솟아 보이게).
    꽃잎 축 방향으로 점을 찍어 한쪽 가장자리 → 반대쪽 가장자리를 돌아오는 다각형을 만든 뒤 회전 · 눌림을 적용한다.
    """
    pts = []
    n = 24
    for side in (1, -1):
        for i in range(n + 1):
            t = i / n if side == 1 else 1 - i / n
            w = width * (math.sin(math.pi * t ** 0.85) ** 0.85) * (1 - 0.15 * t)   # 아래 넓고 끝 뾰족
            u = base_r + (length - base_r) * t                                       # 축 방향 거리
            pts.append((u, side * w))
    a = math.radians(ang_deg)
    out = []
    for u, v in pts:
        x = u * math.cos(a) - v * math.sin(a)
        y = u * math.sin(a) + v * math.cos(a)
        out.append((cx + x, cy + y * sq - lift))
    return out


def mist_lotus(c, cx, cy, scale=1.0, sq=0.46):
    """
    연꽃 — 물안개 사당 건물 스프라이트(bld_mistshrine_*.png)의 꽃을 단순화한 것: 바깥 꽃잎 8장 + 안쪽 꽃잎 5장 + 꽃술.
    그리는 순서가 곧 앞뒤 관계다: 화면 위쪽(먼 쪽) 꽃잎부터 그려야 아래쪽(가까운 쪽) 꽃잎이 그 위를 덮는다
    → sin(각도) 가 작은(위쪽) 것부터 정렬해 그린다. 꽃잎마다 12px 안쪽 경계선(INNER_W) + 기본색 + 아래쪽 그늘 띠.
    """
    ow = INNER_W

    def draw(m, col, dark, shade):
        c.outline(m, ow)
        c.paint(m, col)
        c.paint(rim(m, 0, shade), dark)

    for a in sorted(range(22, 382, 45), key=lambda t: math.sin(math.radians(t))):            # 바깥 8장(22°부터 45° 간격)
        draw(poly_mask(lotus_petal_pts(cx, cy, a, 190 * scale, 58 * scale, sq)), LOTUS_OUT, LOTUS_OUT_D, 16)
    for a in sorted((-90 + 72 * k for k in range(5)), key=lambda t: math.sin(math.radians(t))):  # 안쪽 5장(위로 솟음)
        draw(poly_mask(lotus_petal_pts(cx, cy + 6 * scale, a, 112 * scale, 38 * scale, sq + 0.12, lift=26 * scale)),
             LOTUS_IN, LOTUS_IN_D, 12)
    seed = ellipse_mask(cx, cy - 14 * scale, 22 * scale, 16 * scale)
    c.outline(seed, 8)
    c.paint(seed, LOTUS_SEED)


_MIST_EDGE = None   # 가장자리 창 마스크(처음 쓸 때 한 번만 만들어 재사용 — 스킬 아이콘만 그릴 때는 만들지 않음)


def mist_edge_window():
    """
    캔버스 가장자리 창 마스크: 바깥 6px 에서 0 → 60px 안쪽에서 1 로 오른다.
    안개에 곱하면 안개가 캔버스 끝에서 칼로 자른 듯 끊기지 않고 부드럽게 사라진다.
    (1024 크기로 계산한 뒤 4096 작업 캔버스로 BILINEAR 확대)
    """
    global _MIST_EDGE
    if _MIST_EDGE is None:
        yy, xx = np.mgrid[0:1024, 0:1024]
        d = np.minimum(np.minimum(xx, 1023 - xx), np.minimum(yy, 1023 - yy)).astype(np.float32)
        w = np.clip((d - 6) / 54.0, 0, 1)
        _MIST_EDGE = Image.fromarray((w * 255).astype(np.uint8), "L").resize((S, S), Image.BILINEAR)
    return _MIST_EDGE


def mist_fog(c, mask, rgb, op):
    """안개 한 겹 칠하기: 마스크에 가장자리 창을 곱한 뒤, op 불투명도로 반투명 합성(iconlib.over)."""
    over(c, ImageChops.multiply(mask, mist_edge_window()), rgb, op)


def pic_mistshrine():
    """
    물안개 사당 사용 버튼 그림(시안 V2 「높은 시점」). 1024 최종 좌표 그대로, 4096 캔버스를 돌려준다.
    그리는 순서(뒤에 그린 것이 위):
      1) 수면 타원 (490,705) 반지름 395×228, 외곽선 26
      2) 잔물결 링 2개(수면 안쪽에만, 외곽선 없음)
      3) 연꽃 (490,715) 배율 1.32 · 세로 눌림 0.58
      4) 수면 위 안개 막 — 위(뒤)는 진하고 아래(앞)는 옅게, 연꽃을 살짝 덮는다(사용자 선택 「B2 — 안개에 덮인 꽃」)
      5) 안개 속 밝은 결 4줄 — 수면 타원 안쪽만
      6) 수면 뒤로 피어오르는 안개 — 위로 갈수록 옅어지고, 배지 뒤로도 흐른다
    """
    c = Canvas()
    cx, cy = 490, 705
    pool = mist_pool(c, cx, cy, 395, 228, MIST_OUTER)
    # 2) 잔물결 링: 바깥 타원 − 안쪽 타원 = 고리. 세로 두께는 가로 두께의 0.62 배(납작한 타원이라)
    for rx, ry, w in ((300, 168, 16), (195, 108, 12)):
        ring = sub(ellipse_mask(cx, cy + 14, rx, ry), ellipse_mask(cx, cy + 14, rx - w, ry - w * 0.62))
        c.paint(inter(ring, pool), POOL_RIPPLE)
    # 3) 연꽃(안개보다 먼저 그려서 4)의 안개 막이 꽃을 덮게 한다)
    mist_lotus(c, cx, cy + 10, 1.32, 0.58)
    # 4) 안개 막: 흐린 타원 × 세로 그라데이션(y 460 → 1.0, y 930 → 0.55), 전체 불투명도 0.58
    lay = ellipse_mask(cx, cy - 20, 430, 250)
    veil = ImageChops.multiply(soft(lay, 30), vgrad(460, 1.0, 930, 0.55))
    mist_fog(c, veil, MIST_COL, 0.58)
    # 5) 밝은 결: (시작 x, 끝 x, 높이 y, 굵기, 위상, 불투명도) — 수면보다 조금 큰 흐린 타원 안쪽만 남긴다
    pool_soft = soft(ellipse_mask(cx, cy, 410, 238), 4)
    for x0, x1, y, h, ph, op in ((100, 880, 540, 60, 0.0, 0.50), (90, 890, 660, 70, 2.0, 0.42),
                                  (130, 850, 790, 60, 0.8, 0.32), (200, 780, 885, 40, 3.0, 0.25)):
        mist_fog(c, inter(soft(mist_wave_band(x0, x1, y, h, 14, 1.2, ph), 12), pool_soft), MIST_HI, op)
    # 6) 피어오르는 안개: 타원 4개를 합친 더미를 크게 흐리고, 위(y 110 → 0.10)로 갈수록 옅게(y 470 → 1.0)
    rise = union(ellipse_mask(430, 430, 470, 80), ellipse_mask(400, 330, 400, 70),
                 ellipse_mask(470, 235, 340, 60), ellipse_mask(430, 140, 260, 50))
    mist_fog(c, ImageChops.multiply(soft(rise, 40), vgrad(110, 0.10, 470, 1.0)), MIST_COL, 0.50)
    return c


# ═════════════════════════ 최종 합성: 그림 레이어 + 효과 배지 (2026-12-08) ═════════════════════════
# 규칙(사양 = asset-prompt-crafter 브리프 BRIEF_v4_dictionary 6 · 11 · 12절, 저장소 밖):
#   - 배지 없는 아이콘(순수 피해: 포격 · 공습 · 메테오): 그림 장변 900(허용 890~910), bbox 중심 (512,512).
#       표식 반짝이 · + 는 처음엔 남겼다가 사용자 결정(2026-12-08 「불필요한거같으니까 없애자」)으로 이 3장도 뺀다.
#   - 배지 아이콘 12장: 그림 장변 860(허용 820~880), 그림 bbox 왼쪽 아래 모서리를 (51,973) 에 맞춤.
#       배지 디스크(badgelib, 지름 380 · 중심 (783,241))가 오른쪽 위를 덮는다 → 전체 bbox ≈ (51,51)~(973,973).
#       그림과 디스크가 겹쳐도 된다(면적 ≤ 25%, 그림의 「이름을 말하는 부분」은 가리지 않음). 작은 반짝이 · + 는 빼고 그린다.
#   - 방향 의미가 없는 그림은 좌우 반전해 핵심부를 디스크에서 비켜 놓는다(전술 지령 · 물결의 가호 · 연막탄).
#   - 외곽선은 최종 26px 이 되도록 「그림 배율」 을 먼저 재고 외곽선 두께를 26 ÷ 배율 로 다시 그린다(2회 그리기).
#   - 15장 불투명 면적이 평균 ±20% 안에 들도록 일부 장변을 허용 범위 안에서 조정(LONG 열 주석).

FINAL_OUTER = 26        # 최종(1024) 바깥 외곽선 목표 폭
ALPHA_THR = 16          # bbox · 면적 측정 때 「그림이 있다」 로 칠 알파 하한
BADGE_OVERLAP_MAX = 0.25

# 아이콘 이름 → (그림 함수, 배지 종류 | None, 좌우 반전, 그림 장변). 순서 = 종족별(인간 · 정령 · 초월), 패널 칸 순서와 같다.
ICONS = {
    # 인간
    "bombardment": (pic_bombardment, None, False, 910),           # 900 → 910: 가늘고 흩어진 그림이라 면적이 작음
    "airstrike": (pic_airstrike, None, False, 910),               # 〃
    "emp": (pic_emp, "emp", False, 860),                          # 그림 자체가 반전 좌표로 그려져 있음
    "smokebomb": (pic_smokebomb, "smoke", True, 860),             # 구름이 디스크 밑에 깔리지 않게 반전
    "tacticalorder": (pic_tacticalorder, "atk_up", True, 880),    # 깃발(쉐브론)을 디스크에서 비킴 · 홀쭉해 880
    # 정령
    "meteor": (pic_meteor, None, False, 900),
    "frostprison": (pic_frostprison, "freeze", False, 860),
    "flameblessing": (pic_flameblessing, "atk_up", False, 860),
    "eartharmor": (pic_eartharmor, "def_up", False, 860),
    "tideblessing": (pic_tideblessing, "heal_up", True, 840),     # 크레스트를 왼쪽 위로 · 면이 커서 840
    # 초월
    "sapswamp": (pic_sapswamp, "spd_down", False, 860),
    "rootsofregeneration": (pic_rootsofregeneration, "heal_up", False, 820),   # 하트 오른쪽 로브와 배지 겹침을 줄이려 820(사용자 결정)
    "sacredtreeawakening": (pic_sacredtreeawakening, "shield", False, 840),   # 돔 면적이 커서 840
    "forestroar": (pic_forestroar, "atk_up", False, 860),
    "foresttailwind": (pic_foresttailwind, "spd_up", False, 860),
}
ALIASES = {"wind": "foresttailwind"}   # 2026-11-29 시험 때 쓰던 명령줄 이름


# 「최종 1024 좌표에 직접 그린」 아이콘 — ICONS 표의 build_icon(두 번 그리기 · 크기/위치 맞추기)을 거치지 않는다.
# 이름 → (그림 함수, 배지 종류). 스킬 아이콘이 아니라서 파일 이름에 skill_ 이 붙지 않는다(file_name 참조).
DIRECT_ICONS = {
    "mistshrine": (pic_mistshrine, "heal_up"),    # 물안개 사당 사용 버튼(2026-12-10) — 위 16) 절
}


def file_name(key):
    """
    아이콘 이름 → 저장 파일 이름(Unity 쪽 스프라이트 이름과 같음).
    스킬 아이콘 = ui_icon_skill_<이름>.png, DIRECT_ICONS(스킬이 아닌 건물 버튼 등) = ui_icon_<이름>.png
    (UIAssetGuide 「에셋 명명 규칙」 ui_icon_[이름]).
    """
    if key in DIRECT_ICONS:
        return f"ui_icon_{key}.png"
    return f"ui_icon_skill_{key}.png"


def alpha_bbox(img):
    """알파 > 16 인 픽셀의 경계 상자 (x0, y0, x1, y1) — 끝점 포함."""
    return subject_bbox(img, ALPHA_THR)


def gradient(img, y_top, y_bottom, g0=1.06, g1=0.93):
    """
    위가 살짝 밝고 아래가 살짝 어두운 세로 그라데이션(Canvas.finish 와 같은 배율 1.06 → 0.93).
    finish 는 고정 범위(100~924)였지만, 여기서는 「그림이 실제로 차지한 위~아래」 에 맞춘다(그림 크기 · 위치가 아이콘마다 달라서).
    """
    a = np.asarray(img).astype(np.float32)
    y = np.arange(a.shape[0], dtype=np.float32)
    k = np.clip((y - y_top) / max(1, (y_bottom - y_top)), 0, 1)
    f = g0 + (g1 - g0) * k
    a[:, :, :3] *= f[:, None, None]
    return Image.fromarray(np.clip(np.round(a), 0, 255).astype(np.uint8), "RGBA")


def clear_border(img):
    """맨 바깥 1px 테두리의 알파를 0 으로(배경 투명 보장 — Canvas.finish 와 같은 처리)."""
    a = np.asarray(img).copy()
    a[0, :, 3] = a[-1, :, 3] = a[:, 0, 3] = a[:, -1, 3] = 0
    return Image.fromarray(a, "RGBA")


def long_side(c):
    """4096 캔버스를 1024 로 줄였을 때 그림 bbox 의 긴 변(px)."""
    x0, y0, x1, y1 = alpha_bbox(c.im.resize((1024, 1024), Image.LANCZOS))
    return max(x1 - x0 + 1, y1 - y0 + 1)


def draw_two_pass(pic, target_long, deco):
    """
    외곽선이 최종 26px 이 되도록 그림을 두 번 그린다.
      1회차: 기본 외곽선(24)으로 그려 1024 기준 장변 L 을 잰다 → 배율 f = target_long / L.
      2회차: 외곽선을 26 / f 로 다시 그린다(그림을 f 배로 줄이거나 키우면 외곽선도 같이 바뀌기 때문).
    반환: (4096 Canvas, 2회차 외곽선 두께).
    """
    c = pic(OUTER_W, deco)
    f = target_long / long_side(c)
    ow = FINAL_OUTER / f
    return pic(ow, deco), ow


def fit_center(c, long):
    """배지 없는 아이콘: 4096 그림을 장변 long 으로 한 번에 줄이고 bbox 중심을 (512,512) 에 맞춘 1024 레이어 + 배율."""
    L = long_side(c)
    n = round(1024 * long / L)
    small = c.im.resize((n, n), Image.LANCZOS)
    sx0, sy0, sx1, sy1 = alpha_bbox(small)
    layer = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    layer.paste(small, (round(512 - (sx0 + sx1) / 2), round(512 - (sy0 + sy1) / 2)))
    bx = alpha_bbox(layer)
    return gradient(layer, bx[1], bx[3]), long / L


def place_bottom_left(c, mirror, long):
    """배지 아이콘의 그림 레이어: (필요하면 좌우 반전 후) 장변 long 으로 줄여 bbox 왼쪽 아래를 (51,973) 에 맞춤 + 배율."""
    im = ImageOps.mirror(c.im) if mirror else c.im
    x0, y0, x1, y1 = alpha_bbox(im.resize((1024, 1024), Image.LANCZOS))
    L = max(x1 - x0 + 1, y1 - y0 + 1)
    n = round(1024 * long / L)
    small = im.resize((n, n), Image.LANCZOS)
    sx0, sy0, sx1, sy1 = alpha_bbox(small)
    layer = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    layer.paste(small, (51 - sx0, 973 - sy1))
    bx = alpha_bbox(layer)
    return gradient(layer, bx[1], bx[3]), long / L


def overlap_ratio(layer, center):
    """그림 레이어 중 배지 디스크가 덮는 비율(그림 면적 기준)."""
    pic = np.asarray(layer)[:, :, 3] > ALPHA_THR
    return float((pic & badgelib.disc_mask(center)).sum() / pic.sum())


def build_icon(key):
    """
    아이콘 한 장을 완성한다. 반환: (1024 RGBA 이미지, 정보 dict).
    배지 아이콘은 겹침이 25% 를 넘으면 브리프 조정 순서대로 다시 시도한다: 장변 840 → 820 → 배지를 (793,231)(오른쪽 위로 10px).
    """
    pic, badge, mirror, long = ICONS[key]
    if badge is None:
        c, ow = draw_two_pass(pic, long, False)          # 반짝이 없이 그린 뒤 장변 · 중심을 다시 맞춘다
        layer, f = fit_center(c, long)
        return clear_border(layer), dict(scale=f, outer=ow * f, long=long, mirror=False, center=None, overlap=0.0)
    tries = [(L, badgelib.DISC_CENTER) for L in (long, 840, 820) if L <= long]
    tries.append((820, (badgelib.DISC_CENTER[0] + 10, badgelib.DISC_CENTER[1] - 10)))
    for L, center in tries:
        c, ow = draw_two_pass(pic, L, False)
        layer, f = place_bottom_left(c, mirror, L)
        ov = overlap_ratio(layer, center)
        if ov <= BADGE_OVERLAP_MAX:
            img = Image.alpha_composite(layer, badgelib.badge_layer(badge, center))
            return clear_border(img), dict(scale=f, outer=ow * f, long=L, mirror=mirror, center=center, overlap=ov)
    raise RuntimeError(f"{key}: 배지 겹침이 {BADGE_OVERLAP_MAX:.0%} 를 넘는다 — 그림 사양을 확인할 것")


def build_direct(key):
    """
    DIRECT_ICONS 아이콘 한 장을 완성한다(물안개 사당 시안의 마무리 단계 finish 를 그대로 옮김). 반환: (1024 RGBA 이미지, 정보 dict).
      1) 4096 그림을 1024 로 한 번에 LANCZOS 축소(그림이 이미 최종 좌표라 위치 · 크기는 바꾸지 않는다)
      2) 세로 그라데이션을 「불투명 핵심부(알파 > 200) 위~아래」 범위에 적용 — 옅은 안개까지 범위에 넣으면
         그라데이션이 늘어져 수면 · 꽃의 명암이 시안과 달라진다
      3) 검사: 핵심부가 안전 범위 51~973 안 · 배지 겹침(알파 > 16) 25% 이하 · 핵심부 겹침 0% — 어기면 멈춘다
      4) 오른쪽 위에 배지 합성(badgelib 기본 위치 (783,241), 지름 380) → 바깥 1px 알파 0
    """
    pic, badge = DIRECT_ICONS[key]
    small = pic().im.resize((1024, 1024), Image.LANCZOS)
    core = subject_bbox(small, MIST_CORE_THR)
    layer = gradient(small, core[1], core[3])
    check = clear_border(layer)            # 검사는 배지 없는 그림만으로(바깥 1px 까지 최종본과 같은 조건)
    alpha = np.asarray(check)[:, :, 3]
    disc = badgelib.disc_mask(badgelib.DISC_CENTER)
    core_px = alpha > MIST_CORE_THR
    info = dict(
        core_bbox=subject_bbox(check, MIST_CORE_THR),
        overlap=overlap_ratio(check, badgelib.DISC_CENTER),
        core_overlap=float((core_px & disc).sum() / core_px.sum()),
        pic_area=float((alpha > ALPHA_THR).mean()),
    )
    x0, y0, x1, y1 = info["core_bbox"]
    lo, hi = MIST_SAFE
    if min(x0, y0) < lo or max(x1, y1) > hi:
        raise RuntimeError(f"{key}: 핵심부 bbox {info['core_bbox']} 가 안전 범위 {lo}~{hi} 를 벗어난다")
    if info["overlap"] > BADGE_OVERLAP_MAX or info["core_overlap"] > 0:
        raise RuntimeError(f"{key}: 배지 겹침 {info['overlap']:.3f} / 핵심부 겹침 {info['core_overlap']:.3f} — "
                           f"상한 {BADGE_OVERLAP_MAX:.0%} / 0% 를 넘는다")
    img = Image.alpha_composite(layer, badgelib.badge_layer(badge))
    return clear_border(img), info


def main():
    """명령줄 인자를 읽어 고른 아이콘을 완성해 저장하고, 검사값(bbox · 중심 · 배율 · 외곽선 · 겹침 · 불투명 면적)을 출력한다."""
    ap = argparse.ArgumentParser(description="스킬 아이콘 · 물안개 사당 버튼 아이콘 PNG(1024×1024 RGBA, 효과 배지 포함)를 코드로 그린다.")
    # choices= 를 nargs="*" 와 같이 쓰면 일부 파이썬 버전에서 「인자 없음」이 오류가 나므로, 이름 검사는 아래에서 직접 한다.
    ap.add_argument("icons", nargs="*", metavar="ICON",
                    help=f"그릴 아이콘 이름({' · '.join(list(ICONS) + list(DIRECT_ICONS))}). 생략하면 전부.")
    ap.add_argument("--out", "-o", type=Path, default=Path("assetgen_out"),
                    help="출력 폴더(기본: 현재 폴더 기준 ./assetgen_out). 없으면 만든다.")
    args = ap.parse_args()
    names = list(ICONS) + list(DIRECT_ICONS)
    which = [ALIASES.get(k, k) for k in args.icons] or names
    unknown = [k for k in which if k not in names]
    if unknown:
        ap.error(f"모르는 아이콘 이름 {unknown} — 가능한 이름: {names}")
    outdir = args.out.resolve()
    outdir.mkdir(parents=True, exist_ok=True)
    print(f"출력 폴더: {outdir}")
    for key in which:
        if key in DIRECT_ICONS:
            # 최종 좌표에 직접 그린 아이콘: 배율 · 외곽선 맞추기가 없으므로 대신 핵심부 검사값을 출력한다
            img, info = build_direct(key)
            img.save(outdir / file_name(key))
            x0, y0, x1, y1 = alpha_bbox(img)
            area = float((np.asarray(img)[:, :, 3] > ALPHA_THR).mean())
            print(f"{file_name(key)}: bbox=({x0},{y0},{x1},{y1}) direct=True badge={DIRECT_ICONS[key][1]} "
                  f"coreBbox={info['core_bbox']} overlap={info['overlap']:.4f} coreOverlap={info['core_overlap']:.4f} "
                  f"picArea={info['pic_area']:.3f} area={area:.3f}")
            continue
        img, info = build_icon(key)
        img.save(outdir / file_name(key))
        x0, y0, x1, y1 = alpha_bbox(img)
        area = float((np.asarray(img)[:, :, 3] > ALPHA_THR).mean())
        print(f"{file_name(key)}: bbox=({x0},{y0},{x1},{y1}) long={max(x1 - x0, y1 - y0) + 1} "
              f"center=({(x0 + x1) / 2:.1f},{(y0 + y1) / 2:.1f}) scale={info['scale']:.3f} outer={info['outer']:.1f} "
              f"picLong={info['long']} mirror={info['mirror']} badge={ICONS[key][1]} overlap={info['overlap']:.4f} "
              f"area={area:.3f}")


if __name__ == "__main__":
    main()

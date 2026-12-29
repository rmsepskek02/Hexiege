# -*- coding: utf-8 -*-
"""
make_ui_assets.py — 2026-12-20 「빈 UI 그림 + 서든데스 · 원소 공명 그림」 18장 + 2026-12-27 무승부 배너 1장 = 19장을 코드로 그린다(Claude 코드 제작 경로).
  근거 · 결정: Assets/_Project/Docs/_Tasks/2026-12-20/11_26_ui-art-and-suddendeath-assets/ (Research.md · Plan.md)

그리는 그림(이름 = 저장 파일 이름 · Unity 스프라이트 이름)과 들어가는 폴더(Assets/_Project/Sprites/UI/…):
  UI/          ui_logo_hexiege                      로그인 제목 로고(앱 아이콘 그림 icon_app1.png 윗부분 + 금색 HEXIEGE 글자)
  Bars/        ui_slider_track · ui_slider_fill      볼륨 슬라이더 홈 · 채움(채움은 흰색 — 코드가 초록/빨강을 입힘), 9-slice 300
  Icons/       ui_slider_handle                     슬라이더 손잡이(금색 육각)
  Icons/       ui_icon_research_attack · _defense · _movespeed · _regen   연구소 강화 아이콘(칼 · 투구 · 부츠 · 하트)
  Decorations/ ui_banner_victory · ui_banner_defeat · ui_banner_draw  결과 화면 배너(승리 · 패배 · 무승부, 글자는 TMP 가 씀)
  Icons/       ui_icon_skill_elementalresonance     원소 공명(보류 스킬) — 같은 모양 결정 3개 + 울림 물결, 배지 없음
  (서든데스 — 기능이 없어 아직 연결 안 함)
  Bars/        ui_gauge_tile_frame · ui_gauge_tile_fill   타일 점유율 게이지 테두리(가운데 투명) · 채움(흰색), 9-slice 300
  Icons/       ui_gauge_tile_marker_blue · _red     70% 승리선 핀(머리 = 그 팀 색)
  Decorations/ ui_fx_suddendeath_border             화면 테두리 빨간 빛, 9-slice 256
  Decorations/ ui_banner_warning                    「서든데스 30초 전!」 경고 띠, 9-slice 가로 330 · 세로 230
  Icons/       ui_icon_suddendeath                  불타는 모래시계

실행(Windows 는 python): python -B Tools/AssetGen/make_ui_assets.py --out D:/tmp/ui            → 19장 모두
                         python -B Tools/AssetGen/make_ui_assets.py --out D:/tmp/ui ui_slider_handle → 고른 것만
  기본 출력은 현재 폴더의 ./assetgen_out/ — Assets/ 에 바로 쓰지 않는다(이미 있는 그림의 .meta 를 지키려고).
  다시 만들 때는 같은 이름으로 덮어써서 .meta(GUID)를 유지한다(씬 · 스킬 자산 연결이 GUID 로 걸려 있음).
의존성: Python 3.9+ · Pillow · numpy. 같은 폴더의 uiassetlib.py · iconlib.py 를 불러 쓴다(iconlib 는 고치지 않음).
재현성: 난수 없음. 2026-12-20 Python 3.13 · Pillow 13.0.0 · numpy 2.5.3(Linux)에서 저장소 PNG 와 바이트까지 같은지 확인(처음 18장).
"""
import argparse, math
from pathlib import Path
from uiassetlib import *   # 같은 폴더의 도우미(iconlib 를 불러 씀)

ASSETS = {}
def asset(name):
    def deco(fn): ASSETS[name] = fn; return fn
    return deco

# ═════════ 연구소 강화 아이콘 4장 ═════════
@asset('ui_icon_research_attack')
def research_attack():
    """칼(배지 사전 「칼 = 공격력」). 왼쪽 아래 손잡이 → 오른쪽 위 칼끝, 45°."""
    c = Canvas(); cx, cy = 512, 560; A = 45
    P = lambda pts: [(x + 46, y - 44) for x, y in rot([((x - cx) * 1.38, (y - cy + 70) * 1.38) for x, y in pts], A, 512, 512)]
    blade = poly_mask(P([(cx-62, cy-70), (cx+62, cy-70), (cx+62, cy-330), (cx, cy-430), (cx-62, cy-330)]))
    guard = poly_mask(P(round_rect_pts(cx-190, cy-82, cx+190, cy-8, 30)))
    grip = poly_mask(P(round_rect_pts(cx-34, cy-12, cx+34, cy+250, 18)))
    pommel = poly_mask(P(ellipse_pts(cx, cy+290, 62, 62)))
    gem = poly_mask(P(ellipse_pts(cx, cy-45, 26, 26)))
    allm = union(blade, guard, grip, pommel)
    c.outline(allm, OUT_W)
    cel(c, grip, '#7A4520', '#4E2A12', '#A8652F')
    for i in range(4):
        y = cy + 30 + i*55
        c.paint(poly_mask(P([(cx-34, y), (cx+34, y+22), (cx+34, y+34), (cx-34, y+12)])), hexc('#4E2A12'))
    cel(c, pommel, '#F2B90F', '#C98A0B', '#FFE27A')
    cel(c, blade, '#DCE5EE', '#98A7B8', '#FFFFFF', sh=(30, 0), hl=(-22, 0))
    fuller = poly_mask(P([(cx-10, cy-90), (cx+10, cy-90), (cx+10, cy-320), (cx, cy-345), (cx-10, cy-320)]))
    c.paint(fuller, hexc('#98A7B8'))
    cel(c, guard, '#F2B90F', '#C98A0B', '#FFE27A', sh=(0, 22), hl=(0, -16))
    cel(c, gem, '#3FC6E8', '#1F8DB3', '#BFF3FF', sh=(10, 10), hl=(-8, -8), inner=8)
    return finish(c)

@asset('ui_icon_research_defense')
def research_defense():
    """투구(배지 사전 「투구 = 방어력」). 정면 기사 투구, 가운데 금 띠, 가로 눈구멍."""
    c = Canvas(); cx = 512
    dome = poly_mask([(cx-330, 560), *[(cx + 330*math.cos(math.radians(a)), 470 - 360*math.sin(math.radians(a))) for a in range(180, -1, -6)], (cx+330, 560),
                      (cx+300, 820), (cx+150, 900), (cx-150, 900), (cx-300, 820)])
    visor = rrect(cx-250, 520, cx+250, 610, 40)
    crest = poly_mask([(cx-48, 110), (cx+48, 110), (cx+56, 900), (cx-56, 900)])
    crest = inter(crest, dilate(dome, 0))
    rivets = union(*[ellipse_mask(cx+dx, 720, 22) for dx in (-210, 210)])
    breath = union(*[rrect(cx+dx-14, 680, cx+dx+14, 820, 12) for dx in (-120, -70, 70, 120)])
    c.outline(dome, OUT_W)
    cel(c, dome, '#C9D3DE', '#8796A8', '#F2F6FA', sh=(34, 30), hl=(-26, -26), inner=0)
    c.paint(breath, hexc('#2A3340'))
    cel(c, crest, '#F2B90F', '#C98A0B', '#FFE27A', sh=(18, 0), hl=(-14, 0))
    c.outline(visor, IN_W); c.paint(visor, hexc('#1C222B'))
    c.paint(rim(visor, 0, -16), hexc('#46505E'))
    cel(c, rivets, '#F2B90F', '#C98A0B', '#FFE27A', sh=(8, 8), hl=(-6, -6), inner=8)
    return finish(c)

@asset('ui_icon_research_movespeed')
def research_movespeed():
    """날개 달린 부츠(배지 사전 「부츠 = 이동 속도」). 옆모습, 발목 뒤에 흰 날개."""
    c = Canvas()
    boot = poly_mask(catmull_rom([(330, 150), (560, 150), (575, 520), (620, 600), (820, 660), (900, 740), (895, 840),
                                  (300, 840), (290, 700), (330, 150)], 16))
    sole = rrect(270, 800, 915, 880, 34)
    cuff = rrect(300, 130, 600, 250, 40)
    wing_feathers = []
    for i, (L, ang) in enumerate([(250, -14), (225, 6), (195, 26), (160, 46)]):
        bx, by = 330, 320 + i*34
        pts = [(bx, by-34), (bx - L*0.55, by-60), (bx - L, by - 10), (bx - L*0.6, by + 40), (bx, by + 34)]
        wing_feathers.append(poly_mask(rot([(x - bx, y - by) for x, y in catmull_rom(pts + [pts[0]], 10)], ang, bx, by)))
    wing = union(*wing_feathers)
    boot, sole, cuff, wing = [shift(m, -3, 0) for m in (boot, sole, cuff, wing)]
    wing_feathers = [shift(m, -3, 0) for m in wing_feathers]
    allm = union(boot, sole, cuff, wing)
    c.outline(allm, OUT_W)
    for f in reversed(wing_feathers):
        cel(c, f, '#FFFFFF', '#C7D3E0', None, sh=(0, 20))
    cel(c, boot, '#8A4B22', '#5A2D12', '#B9713A', sh=(30, 26), hl=(-24, -20))
    cel(c, sole, '#3B2416', None, '#5E3A22', hl=(0, -14))
    cel(c, cuff, '#F2B90F', '#C98A0B', '#FFE27A', sh=(0, 20), hl=(0, -14))
    lace = union(*[stroke_mask([(397, 330+i*80), (537, 300+i*80)], [22, 22]) for i in range(3)])
    c.paint(lace, hexc('#F2E3C6'))
    return finish(c)

@asset('ui_icon_research_regen')
def research_regen():
    """자연회복(배지 사전 「하트 = 체력 회복」 + 초월=자연): 새싹이 돋은 초록 하트 + 흰 「+」."""
    c = Canvas(); cx = 512
    heart = union(ellipse_mask(cx-175, 430, 215), ellipse_mask(cx+175, 430, 215),
                  poly_mask([(cx-372, 520), (cx+372, 520), (cx, 930)]))
    heart = erode(dilate(heart, 30), 30)
    _sp = catmull_rom([(cx, 300), (cx+10, 210), (cx+40, 150)], 10)
    stem = stroke_mask(_sp, np.linspace(34, 18, len(_sp)))
    leafL = shift(poly_mask([(cx + x, 230 + y) for x, y in catmull_rom([(0, 0), (-100, -70), (-220, -40), (-110, 40), (0, 0)], 12)]), 0, 0)
    leafR = poly_mask([(cx + 40 + x, 170 + y) for x, y in catmull_rom([(0, 0), (90, -90), (220, -100), (130, 10), (0, 0)], 12)])
    plus = poly_mask(plus_pts(cx, 600, 300, 100))
    allm = union(heart, stem, leafL, leafR)
    c.outline(allm, OUT_W)
    cel(c, stem, '#4E8F2A', None, None)
    cel(c, leafL, '#6CC24A', '#3E8F2E', '#B6EE8E', sh=(0, 18), hl=(0, -14))
    cel(c, leafR, '#6CC24A', '#3E8F2E', '#B6EE8E', sh=(0, 18), hl=(0, -14))
    cel(c, heart, '#4FB848', '#2C8236', '#A6E88A', sh=(34, 34), hl=(-28, -28))
    c.outline(plus, 14); c.paint(plus, WHITE)
    c.paint(rim(plus, 14, 14), hexc('#D6EFD0'))
    return finish(c)

# ═════════ 볼륨 슬라이더 3장 ═════════
@asset('ui_slider_track')
def slider_track():
    """슬라이더 홈: 나무 테 + 어두운 홈. 정사각형 둥근 사각(모서리 반지름 240)으로 그려 9-slice(경계 300)로 가로로 늘인다."""
    c = Canvas()
    outer = rrect(40, 40, 984, 984, 300)
    groove = rrect(150, 150, 874, 874, 200)
    c.outline(outer, OUT_W)
    cel(c, outer, '#9A6232', '#633A18', '#C98B4E', sh=(0, 46), hl=(0, -40), inner=0)
    c.outline(groove, 16)
    c.paint(groove, hexc('#3A2418'))
    c.paint(rim(groove, 0, -60), hexc('#24150D'))   # 위쪽 안쪽 그늘(홈이 파인 느낌)
    return finish(c, grad=False)

@asset('ui_slider_fill')
def slider_fill():
    """채움 막대: 흰색 · 회색 명암만(코드가 초록/빨강을 곱해 입힌다 — Sound 규칙 26). 9-slice(경계 300)."""
    c = Canvas()
    bar = rrect(40, 40, 984, 984, 300)
    c.outline(bar, 22)
    c.paint(bar, hexc('#E6E6E6'))
    c.paint(rim(bar, 0, 120), hexc('#A8A8A8'))
    gloss = rrect(170, 150, 854, 400, 120)
    c.paint(gloss, hexc('#FFFFFF'))
    return finish(c, grad=False)

@asset('ui_slider_handle')
def slider_handle():
    """손잡이: 금색 육각(PointyTop) + 안쪽 육각 + 가운데 청록 보석 — 게임 이름의 육각을 살림."""
    c = Canvas()
    hexo = poly_mask(regular_poly_pts(512, 512, 450, 6, 30))
    hexi = poly_mask(regular_poly_pts(512, 512, 300, 6, 30))
    gem = poly_mask(regular_poly_pts(512, 512, 150, 6, 30))
    c.outline(hexo, OUT_W + 4)
    cel(c, hexo, '#F2B90F', '#B87A08', '#FFE27A', sh=(40, 40), hl=(-34, -34), inner=0)
    cel(c, hexi, '#D99A0C', '#A86E06', '#F7CF52', sh=(-24, -24), hl=(24, 24), inner=0)
    cel(c, gem, '#3FC6E8', '#1F8DB3', '#BFF3FF', sh=(18, 18), hl=(-16, -16), inner=14)
    return finish(c, grad=False)


# ═════════ 결과 배너 3장 ═════════
def _ribbon(c, face, face_sh, face_hi, tail, tail_sh, yc=560, h=230):
    """가운데 띠 + 양쪽 접힌 꼬리(V자 홈). 글자는 TMP 가 띠 위에 쓴다."""
    y0, y1 = yc - h / 2, yc + h / 2
    tl = poly_mask([(150, y0 + 70), (30, y0 + 70), (100, (y0 + y1) / 2 + 35), (30, y1 + 70), (150, y1 + 70)])
    tr = poly_mask([(874, y0 + 70), (994, y0 + 70), (924, (y0 + y1) / 2 + 35), (994, y1 + 70), (874, y1 + 70)])
    fl = poly_mask([(150, y1 + 70), (150, y1), (210, y1)])
    fr = poly_mask([(874, y1 + 70), (874, y1), (814, y1)])
    band = poly_mask([(110, y0), (914, y0), (914, y1), (110, y1)])
    return band, (tl, tr, fl, fr), (face, face_sh, face_hi, tail, tail_sh)

def paint_ribbon(c, band, tails, cols, extra_outline=None):
    face, face_sh, face_hi, tail, tail_sh = cols
    tl, tr, fl, fr = tails
    allm = union(band, tl, tr)
    c.outline(allm, OUT_W)
    for t in (tl, tr): cel(c, t, tail, tail_sh, None, sh=(0, 26))
    cel(c, band, face, face_sh, face_hi, sh=(0, 34), hl=(0, -28))
    inner = sub(erode(band, 34), union(rim(band, 0, 40), rim(band, 0, -40)))

@asset('ui_banner_victory')
def banner_victory():
    """승리: 금색 띠 + 위에 왕관 + 띠 뒤로 펼친 월계수 두 가지."""
    c = Canvas()
    band, tails, cols = _ribbon(c, '#F7C53A', '#C98A0B', '#FFE79A', '#D98E0B', '#9C5F05')
    # 왕관
    crown = poly_mask([(372, 420), (352, 250), (432, 320), (512, 200), (592, 320), (672, 250), (652, 420)])
    crown_band = rrect(360, 390, 664, 445, 16)
    jewels = [ellipse_mask(x, y, r) for x, y, r in ((352, 250, 30), (512, 200, 34), (672, 250, 30))]
    gem = poly_mask(regular_poly_pts(512, 330, 44, 6, 30))
    # 월계수: 띠 뒤 양옆으로 올라가는 잎 줄기
    leaves = []
    for side in (-1, 1):
        for i in range(7):
            t = i / 6
            x = 512 + side * (250 + 140 * t); y = 470 - 190 * t
            ang = side * (25 + 30 * t)
            pts = rot([(px, py) for px, py in catmull_rom([(0, 40), (-30, 0), (0, -60), (30, 0), (0, 40)], 10)], ang, x, y)
            leaves.append(poly_mask(pts))
    laurel = union(*leaves)
    c.outline(union(crown, crown_band, laurel, *jewels), OUT_W)
    for lf in leaves: cel(c, lf, '#5BAE3A', '#357A22', '#A2DE77', sh=(14, 14), hl=(-10, -10))
    cel(c, crown, '#F2B90F', '#B87A08', '#FFE27A', sh=(26, 20), hl=(-20, -16))
    for j in jewels: cel(c, j, '#FFFFFF', '#BFD9EA', None, sh=(10, 10), inner=10)
    cel(c, gem, '#3FC6E8', '#1F8DB3', '#BFF3FF', sh=(10, 10), hl=(-8, -8), inner=10)
    cel(c, crown_band, '#D99A0C', '#A86E06', '#F7CF52', sh=(0, 14), hl=(0, -10))
    paint_ribbon(c, band, tails, cols)
    return finish(c, grad=False)

@asset('ui_banner_defeat')
def banner_defeat():
    """패배: 짙은 쇠빛 띠(아래로 처짐 없이 수평) + 위에 금 간 방패. 글자(빨강)가 읽히게 띠 가운데는 밝은 회색."""
    c = Canvas()
    band, tails, cols = _ribbon(c, '#8E97A3', '#5A626D', '#B8C0CA', '#59606B', '#3A3F47')
    shield = poly_mask([(372, 215), (652, 215)] + catmull_rom([(652, 215), (646, 340), (600, 420), (512, 478)], 10)[1:] + catmull_rom([(512, 478), (424, 420), (378, 340), (372, 215)], 10)[1:])
    boss = poly_mask([(404, 245), (620, 245)] + catmull_rom([(620, 245), (614, 340), (575, 405), (512, 445)], 10)[1:] + catmull_rom([(512, 445), (449, 405), (410, 340), (404, 245)], 10)[1:])
    crack = stroke_mask([(530, 218), (492, 285), (540, 335), (498, 405), (512, 470)], [24, 22, 20, 16, 12])
    swordL = poly_mask(rot([(-18, -180), (18, -180), (18, 120), (0, 160), (-18, 120)], -50, 380, 380))
    swordR = poly_mask(rot([(-18, -180), (18, -180), (18, 40), (0, 70), (-18, 40)], 50, 650, 380))  # 부러진 칼
    c.outline(union(shield, swordL, swordR), OUT_W)
    cel(c, swordL, '#B8C0CA', '#7C8592', '#E4E8EE')
    cel(c, swordR, '#B8C0CA', '#7C8592', '#E4E8EE')
    cel(c, shield, '#6E7682', '#474D57', '#9AA2AD', sh=(26, 26), hl=(-20, -20))
    cel(c, boss, '#565D68', '#3E434B', None, sh=(-14, -14), inner=0)
    c.paint(crack, hexc('#1C1F24'))
    paint_ribbon(c, band, tails, cols)
    return finish(c, grad=False)

@asset('ui_banner_draw')
def banner_draw():
    """무승부(2026-12-27): 보라 띠 + 위에 온전한 방패(왼쪽 파랑 · 오른쪽 빨강 = 두 팀) + 똑같은 칼 두 자루. 어느 쪽도 부러지지 않아 패배 배너와 구별된다."""
    c = Canvas()
    band, tails, cols = _ribbon(c, '#8A63D2', '#5E3FA0', '#B59AF0', '#6C4AB8', '#47307F')
    outer = poly_mask([(372, 215), (652, 215)] + catmull_rom([(652, 215), (646, 340), (600, 420), (512, 478)], 10)[1:] + catmull_rom([(512, 478), (424, 420), (378, 340), (372, 215)], 10)[1:])
    face = poly_mask([(404, 245), (620, 245)] + catmull_rom([(620, 245), (614, 340), (575, 405), (512, 445)], 10)[1:] + catmull_rom([(512, 445), (449, 405), (410, 340), (404, 245)], 10)[1:])
    left = inter(face, poly_mask([(0, 0), (512, 0), (512, 1024), (0, 1024)]))
    right = inter(face, poly_mask([(512, 0), (1024, 0), (1024, 1024), (512, 1024)]))
    seam = inter(face, poly_mask([(504, 0), (520, 0), (520, 1024), (504, 1024)]))
    swordL = poly_mask(rot([(-18, -180), (18, -180), (18, 120), (0, 160), (-18, 120)], -50, 380, 380))
    swordR = poly_mask(rot([(-18, -180), (18, -180), (18, 120), (0, 160), (-18, 120)], 50, 644, 380))
    c.outline(union(outer, swordL, swordR), OUT_W)
    cel(c, swordL, '#D7DEE8', '#8F9AA8', '#F4F7FB')
    cel(c, swordR, '#D7DEE8', '#8F9AA8', '#F4F7FB')
    cel(c, outer, '#F2B90F', '#B87A08', '#FFE27A', sh=(22, 22), hl=(-18, -18))
    cel(c, left, '#2F6BD6', '#1D4699', '#6E9BF0', sh=(18, 18), hl=(-14, -14), inner=10)
    cel(c, right, '#D6453A', '#982C24', '#F0847A', sh=(18, 18), hl=(-14, -14), inner=10)
    c.paint(seam, hexc('#1C1F24'))
    paint_ribbon(c, band, tails, cols)
    return finish(c, grad=False)

# ═════════ 서든데스 6장 ═════════
@asset('ui_gauge_tile_frame')
def gauge_frame():
    """점유율 게이지 테두리: 짙은 쇠 테 + 금 테두리, 가운데 창은 투명(아래 채움이 비쳐 보임). 9-slice 경계 300."""
    c = Canvas()
    outer = rrect(40, 40, 984, 984, 300)
    window = rrect(170, 170, 854, 854, 190)
    ring = sub(outer, window)
    c.outline(outer, OUT_W)
    cel(c, ring, '#4A505A', '#2E333A', '#727A86', sh=(0, 40), hl=(0, -36), inner=0)
    gold = sub(rrect(120, 120, 904, 904, 236), window)
    c.paint(sub(gold, erode(gold, 22)), hexc('#F2B90F'))
    c.paint(dilate(window, 14), hexc('#0A0A0A'))
    c.im.paste((0, 0, 0, 0), (0, 0, S, S), window)       # 창은 완전 투명
    return finish(c, grad=False)

@asset('ui_gauge_tile_fill')
def gauge_fill():
    """게이지 채움: 흰색 명암만(코드가 파랑 · 빨강을 곱해 입힌다). 외곽선 없음(테두리 창 안에 들어감). 9-slice 경계 300."""
    c = Canvas()
    bar = rrect(0, 0, 1024, 1024, 200)
    c.paint(bar, hexc('#E8E8E8'))
    c.paint(rim(bar, 0, 160), hexc('#B0B0B0'))
    c.paint(rrect(140, 120, 884, 380, 110), hexc('#FFFFFF'))
    return finish(c, grad=False, clear=False)

@asset('ui_fx_suddendeath_border')
def suddendeath_border():
    """화면 테두리 빨간 빛: 가장자리 진하게 → 안쪽으로 부드럽게 사라짐(형체 없는 표현 — 블러 · 반투명 허용).
    9-slice 경계 256 으로 전체 화면에 늘이면 테두리 두께는 그대로, 가운데는 투명. 펄스는 코드가 Image 알파를 오르내린다."""
    n = 1024
    y, x = np.mgrid[0:n, 0:n].astype(np.float32)
    d = np.minimum(np.minimum(x, n - 1 - x), np.minimum(y, n - 1 - y))      # 가장 가까운 가장자리까지 거리
    a = np.clip(1 - d / 230.0, 0, 1) ** 1.8
    rgb = np.zeros((n, n, 3), np.float32)
    core = np.clip(1 - d / 60.0, 0, 1)
    rgb[:] = np.array(hexc('#E8231A'), np.float32)
    rgb = rgb * (1 - core[..., None]) + np.array(hexc('#FF6A3D'), np.float32) * core[..., None]
    out = np.dstack([rgb, a * 235]).astype(np.uint8)
    return Image.fromarray(out, 'RGBA')

@asset('ui_banner_warning')
def banner_warning():
    """「서든데스 30초 전!」 경고 띠: 짙은 바탕 + 빨간 테 + 양끝 노랑 · 검정 빗금. 9-slice 가로 경계 330 · 세로 230."""
    c = Canvas()
    plate = rrect(30, 200, 994, 824, 90)
    inner = rrect(90, 260, 934, 764, 50)
    c.outline(plate, OUT_W)
    cel(c, plate, '#C8261C', '#8E1610', '#F05A45', sh=(0, 30), hl=(0, -26), inner=0)
    c.paint(inner, hexc('#1E1414'))
    for side in (0, 1):
        zone = rrect(90, 260, 300, 764, 50) if side == 0 else rrect(724, 260, 934, 764, 50)
        stripes = union(*[poly_mask([(x0, 260), (x0 + 42, 260), (x0 - 98, 764), (x0 - 140, 764)]) for x0 in range(-100, 1200, 84)])
        c.paint(inter(zone, rrect(0, 0, 1024, 1024, 0)), hexc('#F2B90F'))
        c.paint(inter(zone, stripes), hexc('#1E1414'))
    c.paint(rim(inner, 0, -40), hexc('#000000'))
    return finish(c, grad=False)

@asset('ui_icon_suddendeath')
def icon_suddendeath():
    """불타는 모래시계: 서든데스(남은 시간 압박) 표시."""
    c = Canvas(); cx = 512
    flame = poly_mask(catmull_rom([(cx-330, 760), (cx-390, 480), (cx-300, 520), (cx-330, 260), (cx-180, 340), (cx-140, 120), (cx-40, 260), (cx+20, 60),
                                   (cx+110, 250), (cx+200, 140), (cx+220, 330), (cx+330, 260), (cx+310, 500), (cx+390, 470), (cx+330, 760)], 14))
    flame_in = poly_mask(catmull_rom([(cx-260, 740), (cx-300, 540), (cx-220, 560), (cx-240, 380), (cx-120, 430), (cx-60, 230), (cx+30, 380), (cx+110, 230), (cx+160, 420), (cx+250, 380), (cx+240, 560), (cx+300, 560), (cx+260, 740)], 14))
    capT = rrect(cx-230, 170, cx+230, 250, 30)
    capB = rrect(cx-230, 820, cx+230, 900, 30)
    glass = poly_mask(catmull_rom([(cx-180, 250), (cx-170, 380), (cx-40, 530), (cx-170, 690), (cx-180, 820), (cx+180, 820), (cx+170, 690), (cx+40, 530), (cx+170, 380), (cx+180, 250)], 10))
    sandT = inter(glass, poly_mask([(0, 400), (1024, 400), (1024, 530), (0, 530)]))
    sandB = inter(glass, poly_mask([(cx-200, 820), (cx-60, 690), (cx+60, 690), (cx+200, 820)]))
    stream = rrect(cx-10, 520, cx+10, 700, 8)
    posts = union(rrect(cx-215, 240, cx-175, 830, 14), rrect(cx+175, 240, cx+215, 830, 14))
    c.outline(union(flame, capT, capB, glass, posts), OUT_W)
    cel(c, flame, '#FF6A1F', '#D8401A', None, inner=0)
    c.paint(flame_in, hexc('#FFC83A'))
    cel(c, glass, '#D8F3FF', '#9CCFE6', '#FFFFFF', sh=(20, 0), hl=(-18, 0))
    c.paint(sandT, hexc('#F2B90F')); c.paint(sandB, hexc('#F2B90F')); c.paint(stream, hexc('#F2B90F'))
    cel(c, posts, '#8A4B22', '#5A2D12', '#B9713A', sh=(14, 0), hl=(-10, 0))
    cel(c, capT, '#D99A0C', '#A86E06', '#F7CF52', sh=(0, 18), hl=(0, -14))
    cel(c, capB, '#D99A0C', '#A86E06', '#F7CF52', sh=(0, 18), hl=(0, -14))
    return finish(c)

# ═════════ 원소 공명 스킬 아이콘 · 서든데스 팀색 핀 (2026-12-20 검토 반영) ═════════
@asset('ui_icon_skill_elementalresonance')
def icon_resonance_v2():
    """원소 공명 v2: 「같은 속성끼리 울려 강해진다」. 같은 모양 · 같은 색의 정령 결정 세 개(가운데 큰 것 + 양옆 작은 메아리)와
    가운데 결정에서 퍼지는 울림 물결. 결정 색은 정령 표식 청백(특정 속성 하나로 정하지 않음 — 불 · 물 · 땅 어느 쪽에나 쓰는 스킬이라서).
    배지 없음 — 효과(어떤 능력치를 올리는지)가 정해지면 배지 사전에서 붙인다."""
    c = Canvas(); cx, cy = 512, 560
    def crystal(x, y, h, w):
        return poly_mask([(x, y - h / 2), (x + w / 2, y - h / 5), (x + w / 2, y + h / 4), (x, y + h / 2), (x - w / 2, y + h / 4), (x - w / 2, y - h / 5)])
    big = crystal(cx, cy, 520, 300)
    sL = crystal(cx - 300, cy + 110, 300, 170)
    sR = crystal(cx + 300, cy + 110, 300, 170)
    # 울림 물결: 가운데 결정 둘레 호 두 겹(좌우)
    waves = []
    for r in (230, 310):
        for a0, a1 in ((115, 165), (15, 65), (195, 245), (295, 345)):
            waves.append(arc_band_mask(cx, cy, r, 26, a0, a1))
    wv = union(*waves)
    over(c, soft(ellipse_mask(cx, cy, 230), 50), hexc('#8FE3FF'), 0.7)
    c.outline(union(big, sL, sR, wv), OUT_W)
    c.paint(wv, hexc('#B9F0FF'))
    for m in (sL, sR):
        cel(c, m, '#5FC8F0', '#2E8FC4', '#C8F4FF', sh=(22, 0), hl=(-18, 0))
    cel(c, big, '#7FD8FF', '#3AA0D8', '#E2FAFF', sh=(34, 0), hl=(-28, 0))
    # 결정 면 나눔(가운데 세로선 + 윗면) — 같은 모양이라는 것을 강조
    for (x, y, h, w) in ((cx, cy, 520, 300), (cx - 300, cy + 110, 300, 170), (cx + 300, cy + 110, 300, 170)):
        c.paint(poly_mask([(x, y - h / 2), (x + w / 2, y - h / 5), (x, y - h / 10), (x - w / 2, y - h / 5)]), hexc('#E2FAFF'))
        c.paint(stroke_mask([(x, y - h / 10), (x, y + h / 2 - 10)], [10, 10]), hexc('#2E8FC4'))
    c.paint(poly_mask(sparkle_pts(cx - 60, cy - 90, 60, r_ratio=0.25)), WHITE)
    return finish(c)

def _marker(head_col, head_sh, head_hi):
    """70% 승리선 핀 v2: 머리에 팀 색을 넣어 어느 팀의 승리선인지 바로 보이게(사용자 2026-12-20). 테두리 · 핀은 금색."""
    c = Canvas()
    head = poly_mask([(512, 70), (720, 300), (512, 530), (304, 300)])
    face = poly_mask([(512, 140), (656, 300), (512, 460), (368, 300)])
    pin = poly_mask([(462, 490), (562, 490), (540, 940), (484, 940)])
    c.outline(union(head, pin), OUT_W + 6)
    cel(c, pin, '#D99A0C', '#A86E06', '#F7CF52', sh=(20, 0), hl=(-16, 0))
    cel(c, head, '#F2B90F', '#B87A08', '#FFE27A', sh=(30, 30), hl=(-26, -26))
    cel(c, face, head_col, head_sh, head_hi, sh=(24, 24), hl=(-20, -20), inner=14)
    return finish(c, grad=False)

@asset('ui_gauge_tile_marker_blue')
def marker_blue():
    return _marker('#2F6BD6', '#1F4FA8', '#8DB4F5')

@asset('ui_gauge_tile_marker_red')
def marker_red():
    return _marker('#D6453A', '#A42D25', '#F5A099')

# ═════════ 로고 v2 (2026-12-20 사용자: 글자는 유지, 위 그림은 앱 아이콘 그림 재활용) ═════════
APP_ICON = str(Path(__file__).resolve().parents[2] / 'Assets/_Project/Sprites/UI/icon_app1.png')   # 저장소 루트 기준

def _logo_text_layer(cy):
    """로고 v1 의 금색 「HEXIEGE」 글자만 같은 방식으로 그린 1024 레이어(외곽선 · 금빛 그라데이션 · 위쪽 밝은 띠)."""
    c = Canvas()
    txt = text_mask('HEXIEGE', 512, cy, 212, track=-2)
    c.outline(dilate(txt, 30), OUT_W)
    c.paint(shift(dilate(txt, 30), 0, 22), hexc('#0A0A0A'))
    c.paint(dilate(txt, 30), hexc('#3A1F0A'))
    c.paint(dilate(txt, 12), hexc('#8A4B12'))
    grad_fill(c, txt, [(0, '#FFF1A6'), (0.45, '#FFC83A'), (0.55, '#F2A51A'), (1, '#C66A10')], cy - 70, cy + 70)
    c.paint(rim(txt, 0, -10), hexc('#FFFBE0'))
    return finish(c, grad=False)

@asset('ui_logo_hexiege')
def logo_v2():
    """앱 아이콘 그림(icon_app1.png)의 위쪽(육각 틀 + 세 종족 캐릭터, 아이콘 자체의 글자판 위까지)을 잘라 위에 두고,
    아래쪽은 부드럽게 사라지게 한 뒤 그 위에 로고 v1 의 금색 글자를 얹는다. 그림은 다시 그리지 않고 원본 픽셀 그대로 축소만 한다."""
    app = Image.open(APP_ICON).convert('RGBA')
    art = app.crop((55, 8, 989, 700))                        # 아이콘의 글자판(약 y 680~) 바로 위까지
    w = 800; h = round(art.height * w / art.width)
    art = art.resize((w, h), Image.LANCZOS)
    a = np.asarray(art).astype(np.float32)
    fade = np.clip((h - np.arange(h)) / 60.0, 0, 1)          # 아래 90px 를 서서히 투명하게(잘린 경계가 글자 뒤에서 사라지게)
    a[:, :, 3] *= fade[:, None]
    art = Image.fromarray(a.astype(np.uint8), 'RGBA')
    out = Image.new('RGBA', (1024, 1024), (0, 0, 0, 0))
    top = 40
    out.alpha_composite(art, ((1024 - w) // 2, top))
    out.alpha_composite(_logo_text_layer(top + h + 40))
    a = np.asarray(out).copy(); a[0, :, 3] = a[-1, :, 3] = a[:, 0, 3] = a[:, -1, 3] = 0
    return Image.fromarray(a, 'RGBA')

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('names', nargs='*'); ap.add_argument('--out', type=Path, default=Path('assetgen_out'))
    a = ap.parse_args(); a.out.mkdir(parents=True, exist_ok=True)
    for n in (a.names or list(ASSETS)):
        im = ASSETS[n]()
        im.save(a.out / f'{n}.png')
        print(n, subject_bbox(im))

if __name__ == '__main__':
    main()

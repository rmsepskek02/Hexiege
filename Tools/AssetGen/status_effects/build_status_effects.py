# -*- coding: utf-8 -*-
"""
build_status_effects.py — 상태 이펙트(독 · 힐 · 화상) 새 모습에 필요한 유니티 파일을 한 번에 만드는 스크립트.

새 모습(사용자 선택 2026-12-28):
  독   = 끈끈한 독이 머리와 어깨에서 몸을 타고 흘러내리고, 방울이 떨어져 바닥에 자국이 남고, 몸 옆에서 옅은 김이 난다. 테두리는 보라색 빛
         (같은 날 먼저 넣었던 「몸 둘레에서 올라오는 방울」은 v2 프리팹으로 남아 있다: --poison-v2)
  힐   = 입체 잎 · 꽃이 몸 둘레를 돌며 올라오고, 몸 테두리에 초록색 빛
  화상 = 몸이 검게 그을리고, 몸 위에 작은 불꽃 · 연기 · 불티, 테두리에 끊어졌다 이어지는 잔불

만드는 파일(실행할 때마다 같은 내용 · 같은 GUID로 다시 쓴다):
  Art/VFX/StatusEffects/      텍스처 9장(tex_vfx_status_*.png) · 모델 2개(mesh_vfx_status_leaf / flower.asset)
  Materials/VFX/              파티클 재질 8개(Mat_VFX_Status_*.mat) · 몸 재질 8개(Mat_VFX_StatusBody_* / StatusOutline_*.mat)
  Prefabs/VFX/Units/          vfx_mushroombomber_poison_v3(지금 독) · v2(먼저 넣었던 독) · vfx_bloomfairy_heal_v2 · vfx_infernospirit_burn_v3
손대는 기존 파일:
  Resources/Config/EffectPresets/EffectPreset_{MushroomBomber_Poison, BloomFairy_Heal, InfernoSpirit_Burn}.asset
    → 가리키는 프리팹 · 배율 · 당김 · 몸 재질만 바꾼다. 예전 프리팹 3개는 지우지 않는다(되돌리기: --restore).

⚠ 유니티 에디터에서 프리팹 · 재질을 직접 고친 뒤에 이 스크립트를 돌리면 고친 내용이 지워진다.
   그때는 바꾼 값을 아래 「값」 부분에 먼저 옮겨 적는다.

초보자를 위한 기본 개념:
  - 유니티의 .prefab · .mat · .asset 은 글자로 된 파일(YAML)이라 스크립트로 쓸 수 있다.
  - 파일마다 고유 번호(GUID)가 .meta 에 있고, 다른 파일은 그 번호로 서로를 가리킨다.
  - 파티클 항목이 수천 줄이라 처음부터 쓰지 않고, 저장소의 기존 프리팹에서 항목 하나를 틀로 복사해 값만 바꾼다.
  - 프리팹의 길이는 「키 1m · 몸통 반경 0.25m인 유닛」 기준이다. 게임이 재생할 때 실제 유닛 키를 곱하고,
    나오는 자리의 반지름은 실제 몸통 반경에 맞춘다(EffectPreset 「Recipient Ring Fit」).

실행 방법(프로젝트 폴더에서):
  python Tools/AssetGen/status_effects/build_status_effects.py            파일 만들기 + 프리셋을 새 모습으로
  python Tools/AssetGen/status_effects/build_status_effects.py --restore  프리셋 3개만 예전 모습으로 되돌리기
  python Tools/AssetGen/status_effects/build_status_effects.py --poison-v2  독 프리셋만 「몸 둘레에서 올라오는 방울」(v2)로 바꾸기
의존성: numpy · Pillow
"""
import hashlib
import math
import os
import re
import struct
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, '..', '..', '..'))
P = 'Assets/_Project/'
ART, MAT, PRE, SET = P + 'Art/VFX/StatusEffects/', P + 'Materials/VFX/', P + 'Prefabs/VFX/Units/', P + 'Resources/Config/EffectPresets/'
# 틀로 복사해 쓰는 기존 파일(읽기만 한다)
T_PREFAB = P + 'Prefabs/VFX/Skills/vfx_meteor_impact.prefab'          # 파티클 항목
T_RENDER = P + 'Prefabs/VFX/Units/vfx_cannon_tracer.prefab'           # Mesh 모드로 그리는 설정
T_UNLIT = MAT + 'Mat_VFX_Smoke.mat'                                   # 빛을 받지 않는 반투명 파티클 재질
T_LIT = MAT + 'Mat_VFX_Cannonball.mat'                                # 빛을 받는 불투명 파티클 재질
T_MESH = P + 'Art/VFX/Meshes/mesh_vfx_beam_cross.asset'               # 모델 파일 형식
T_TEX_META = P + 'Art/VFX/VineTower/tex_vfx_vinetower_vine_a.png.meta'
F_BODY, F_LINE, F_MARK, F_HLSL = P + 'Shaders/StatusBody.shader', P + 'Shaders/StatusOutline.shader', P + 'Shaders/StatusGroundMark.shader', P + 'Shaders/StatusBodyCommon.hlsl'   # 셰이더 글은 손으로 쓴 파일이고 .meta만 만든다
GLOW = 'b1f440112c09e2f49a405b0846430fbd'                             # Mat_VFX_GlowAdditive(공용 재질. 고치지 않고 가리키기만 한다)

# ───────────────────────── 값 ─────────────────────────
# 테두리 · 몸 재질 값. 색은 화면에서 고르는 값(sRGB) 그대로다. 유니티가 선형 색으로 바꿔 쓴다.
WIDTH = .011                                                          # 테두리 선 굵기(월드 미터). 기본 확대에서 약 2픽셀
BODY = dict(
    Poison=dict(rim=('9a22ee', 'e07cff'), strength=.45, start=.35, power=2.2, pulse=.12, char=0, char_noise=0, glow_break=0),
    PoisonDrip=dict(rim=('6a18a8', 'd070ff'), strength=0, start=.35, power=2.2, pulse=0, char=0, char_noise=0, glow_break=0,
                    stain=dict(color='6a1ea6', edge_color='d45cff', gloss='e8b0ff', opacity=.84, start=.76, edge=.45)),
    Heal=dict(rim=('2fc83e', 'c8ff64'), strength=.45, start=.35, power=2.2, pulse=.12, char=0, char_noise=0, glow_break=0),
    Burn=dict(rim=('ff5a14', 'ff5a14'), strength=.75, start=.45, power=2.4, pulse=0, char=.50, char_noise=.45, glow_break=1),
)
LINE = dict(Poison=dict(rim=('9a22ee', 'e07cff'), opacity=.95, broken=0), PoisonDrip=dict(rim=('6a18a8', 'd070ff'), opacity=.95, broken=0), Heal=dict(rim=('2fc83e', 'c8ff64'), opacity=.95, broken=0),
            Burn=dict(rim=('6a1004', 'ff6a1c'), opacity=1, broken=1))


def guid(path):
    """파일 경로로 정해지는 고유 번호. 다시 실행해도 같은 번호라 연결이 끊기지 않는다."""
    return hashlib.md5(('hexiege-status:' + path).encode()).hexdigest()


def read(path):
    return open(os.path.join(ROOT, path), encoding='utf-8').read()


def write(path, text):
    os.makedirs(os.path.dirname(os.path.join(ROOT, path)), exist_ok=True)
    with open(os.path.join(ROOT, path), 'w', encoding='utf-8', newline='\n') as f:
        f.write(text)


def native_meta(path, main_id):
    write(path + '.meta', f'fileFormatVersion: 2\nguid: {guid(path)}\nNativeFormatImporter:\n  externalObjects: {{}}\n'
          f'  mainObjectFileID: {main_id}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')


def g(x):
    """숫자를 YAML 에 쓸 글자로 바꾼다(소수 7자리, 끝의 0 제거)."""
    s = f'{float(x):.7f}'.rstrip('0').rstrip('.')
    return '0' if s in ('-0', '') else s


def rgba(hexcode, a=1.0):
    return '{r: %s, g: %s, b: %s, a: %s}' % (*[g(int(hexcode[i:i + 2], 16) / 255) for i in (0, 2, 4)], g(a))


class Block:
    """YAML 한 덩어리를 줄 목록으로 들고 'InitialModule.startSize.scalar' 같은 경로로 값을 바꾼다."""

    def __init__(self, text):
        self.lines = text.rstrip('\n').split('\n')

    def find(self, path):
        lo, hi, indent = 0, len(self.lines), 0
        for key in path.split('.'):
            hit = None
            for i in range(lo, hi):
                m = re.match(r'( *)%s:(?: |$)' % re.escape(key), self.lines[i])
                if m and len(m[1]) == indent + 2:
                    hit = i
                    break
            if hit is None:
                raise KeyError(path)
            indent += 2
            j = hit + 1
            while j < hi:                              # 이 항목에 딸린 줄이 끝나는 곳
                body = self.lines[j].lstrip()
                n = len(self.lines[j]) - len(body)
                if n > indent or (n == indent and body.startswith('- ')):
                    j += 1
                else:
                    break
            lo, hi = hit, j
            start, lo = lo, lo + 1
        return start, hi, indent

    def set(self, path, value):
        i, _, _ = self.find(path)
        self.lines[i] = self.lines[i].split(':', 1)[0] + ': ' + str(value)

    def replace(self, path, body):
        """항목에 딸린 줄 전체를 body(들여쓰기 없는 줄 목록)로 바꾼다."""
        i, j, n = self.find(path)
        self.lines[i + 1:j] = [' ' * (n + 2) + b for b in body]

    def text(self):
        return '\n'.join(self.lines) + '\n'


def documents(path):
    """유니티 YAML 파일을 '--- !u!종류 &번호' 덩어리로 나눈다."""
    return re.split(r'(?m)^(?=--- )', read(path))[1:]


# ───────────────────────── 곡선 · 값 넣기 ─────────────────────────
def curve_body(keys):
    """직선으로 이어지는 곡선(양쪽 기울기를 이웃 키 사이의 기울기로 둔다)."""
    out = ['serializedVersion: 2', 'm_Curve:']
    slope = [(b[1] - a[1]) / (b[0] - a[0]) for a, b in zip(keys, keys[1:])]
    for i, (t, v) in enumerate(keys):
        ins, outs = slope[max(i - 1, 0)], slope[min(i, len(slope) - 1)]
        out += ['- serializedVersion: 3', f'  time: {g(t)}', f'  value: {g(v)}', f'  inSlope: {g(ins)}', f'  outSlope: {g(outs)}',
                '  tangentMode: 0', '  weightedMode: 0', '  inWeight: 0.33333334', '  outWeight: 0.33333334']
    return out + ['m_PreInfinity: 2', 'm_PostInfinity: 2', 'm_RotationOrder: 4']


def set_const(b, path, v):
    b.set(path + '.minMaxState', 0); b.set(path + '.scalar', g(v)); b.set(path + '.minScalar', g(v))


def set_range(b, path, lo, hi):
    """lo ~ hi 사이에서 입자마다 다르게(minMaxState 3 = 두 상수 사이 무작위)"""
    b.set(path + '.minMaxState', 3); b.set(path + '.scalar', g(hi)); b.set(path + '.minScalar', g(lo))


def set_curve(b, path, keys):
    """시간에 따른 곡선. 유니티는 곡선 값을 0~1 로 두고 최댓값을 scalar 에 따로 적으므로 나눠 넣는다."""
    top = max(abs(k[1]) for k in keys) or 1
    b.set(path + '.minMaxState', 1); b.set(path + '.scalar', g(top)); b.set(path + '.minScalar', g(top))
    b.replace(path + '.maxCurve', curve_body([(t, v / top) for t, v in keys]))


def set_alpha(b, keys, gain=1.0):
    """수명에 따른 색: 흰색(시작 색을 그대로 씀) + 불투명도 키(시각 0~1, 값)"""
    q = 'ColorModule.gradient.maxGradient.'
    b.set('ColorModule.enabled', 1); b.set('ColorModule.gradient.minMaxState', 1)
    for i in range(8):
        a = keys[i][1] * gain if i < len(keys) else 0
        c = 1 if i < 2 else 0
        b.set(f'{q}key{i}', f'{{r: {c}, g: {c}, b: {c}, a: {g(a)}}}')
        b.set(f'{q}atime{i}', round(65535 * keys[i][0]) if i < len(keys) else 0)
    b.set(q + 'ctime0', 0); b.set(q + 'ctime1', 65535)
    b.set(q + 'm_NumColorKeys', 2); b.set(q + 'm_NumAlphaKeys', len(keys))


# ───────────────────────── 텍스처 ─────────────────────────
def shrink(im, size):
    """투명한 가장자리에 어두운 테가 생기지 않게, 색에 불투명도를 곱한 상태로 줄인 뒤 되돌린다."""
    a = np.asarray(im.convert('RGBA'), np.float32) / 255
    pre = np.dstack([a[..., :3] * a[..., 3:], a[..., 3]])
    ch = [np.asarray(Image.fromarray(pre[..., i]).resize(size, Image.LANCZOS)) for i in range(4)]
    al = np.clip(ch[3], 0, 1)
    rgb = np.dstack([np.where(al > .004, c / np.maximum(al, .004), 0) for c in ch[:3]])
    return bleed(np.dstack([np.clip(rgb, 0, 1), al]))


def bleed(a):
    """투명한 칸에 가까운 색을 채운다(불투명도는 그대로). 압축 · 보간 때 검은 테가 배어 나오지 않는다."""
    rgb, al = a[..., :3].copy(), a[..., 3]
    known = al > .02
    for _ in range(24):
        if known.all() or not known.any():
            break
        s = np.zeros_like(rgb); n = np.zeros(al.shape)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            k = np.roll(known, (dy, dx), (0, 1)); s += np.roll(rgb, (dy, dx), (0, 1)) * k[..., None]; n += k
        new = ~known & (n > 0); rgb[new] = (s / np.maximum(n, 1)[..., None])[new]; known |= new
    return np.dstack([rgb, al])


def save(name, a, alpha=True, repeat=False, linear=False):
    path = ART + name + '.png'
    os.makedirs(os.path.join(ROOT, ART), exist_ok=True)
    im = Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8))
    (im if alpha else im.convert('RGB')).save(os.path.join(ROOT, path), optimize=True)
    m = re.sub(r'(?m)^guid: .*', 'guid: ' + guid(path), read(T_TEX_META))
    m = m.replace('maxTextureSize: 128', f'maxTextureSize: {max(im.size)}')
    m = re.sub(r'enableMipMap: .', 'enableMipMap: 1', m)              # 멀리서 볼 때 자글거리지 않게
    m = re.sub(r'alphaUsage: .', f'alphaUsage: {int(alpha)}', m)
    m = re.sub(r'alphaIsTransparency: .', f'alphaIsTransparency: {int(alpha)}', m)
    if repeat: m = re.sub(r'wrap([UVW]): .', r'wrap\1: 0', m)
    if linear: m = re.sub(r'sRGBTexture: .', 'sRGBTexture: 0', m)
    write(path + '.meta', m)
    return guid(path)


def src(name): return Image.open(os.path.join(HERE, 'source', name + '.png'))


def textures():
    t = {}
    # 방울: 왼쪽 칸 = 방울, 오른쪽 칸 = 터지는 순간
    t['bubble'] = save('tex_vfx_status_bubble', np.hstack([shrink(src('bubble'), (64, 64)), shrink(src('pop'), (64, 64))]))
    # 불꽃: 가로 16칸(움직임) × 세로 4줄(모양). 원본 3줄에 첫 줄을 좌우로 뒤집은 넷째 줄을 더해 2의 거듭제곱 크기로 맞춘다
    f = src('flame'); cells = [[f.crop((c * 128, r * 128, c * 128 + 128, r * 128 + 128)) for c in range(16)] for r in range(3)]
    cells.append([q.transpose(Image.FLIP_LEFT_RIGHT) for q in cells[0]])
    t['flame'] = save('tex_vfx_status_flame', np.vstack([np.hstack([shrink(q, (64, 64)) for q in row]) for row in cells]))
    s = [src(f'smoke{i}') for i in range(3)]; s.append(s[0].transpose(Image.FLIP_LEFT_RIGHT))
    t['smoke'] = save('tex_vfx_status_smoke', np.hstack([shrink(q, (64, 64)) for q in s]))
    # 흘러내리는 독: 방울 가로 8칸(출렁임) × 세로 2줄(모양) · 바닥 자국 2칸 · 옅은 김 4칸. 한 칸 128을 64로 줄인다
    for n, cols, rows in (('drop', 8, 2), ('splat', 2, 1), ('vapour', 4, 1)):
        f = src('poison_' + n)
        t[n] = save('tex_vfx_status_' + n, np.vstack([np.hstack([shrink(f.crop((c * 128, q * 128, c * 128 + 128, q * 128 + 128)), (64, 64)) for c in range(cols)]) for q in range(rows)]))
    for n in ('leaf', 'flower'):
        t[n] = save(f'tex_vfx_status_{n}', np.asarray(src(n).convert('RGBA'), np.float32) / 255, alpha=False)
    # 그을음 · 잔불 무늬: 사방으로 이어 붙여도 이음새가 없는 부드러운 잡음(회색 1장)
    rng = np.random.default_rng(7); n = 128; z = np.zeros((n, n), np.float32)
    for cell, w in ((8, 1.), (16, .5), (32, .25)):
        q = rng.random((cell, cell)); u = np.arange(n) * cell / n; i = u.astype(int); f_ = u - i; f_ = f_ * f_ * (3 - 2 * f_); j = (i + 1) % cell
        a = q[i][:, i] * (1 - f_) + q[i][:, j] * f_; b = q[j][:, i] * (1 - f_) + q[j][:, j] * f_
        z += w * (a * (1 - f_[:, None]) + b * f_[:, None])
    z = np.clip((z / 1.75 - .5) * 1.9 + .5, 0, 1)
    t['noise'] = save('tex_vfx_status_noise', np.dstack([z] * 3 + [np.ones_like(z)]), alpha=False, repeat=True, linear=True)
    return t


# ───────────────────────── 모델(잎 · 꽃) ─────────────────────────
class Shape:
    """점 · 법선 · 텍스처 좌표 · 삼각형. 만들 때는 z가 위(블렌더 방식)이고 저장할 때 유니티(y가 위)로 바꾼다."""

    def __init__(s): s.v, s.n, s.uv, s.t = [], [], [], []

    def sheet(s, grid, uv):
        """점 격자 → 앞뒤 두 면이 있는 얇은 판(두께 0.024)"""
        a, b = grid.shape[:2]
        n = np.cross(np.gradient(grid, axis=0), np.gradient(grid, axis=1)); n /= np.linalg.norm(n, axis=2, keepdims=True) + 1e-9
        for sign in (1, -1):
            o = len(s.v)
            s.v += list((grid + n * .012 * sign).reshape(-1, 3)); s.n += list((n * sign).reshape(-1, 3)); s.uv += list(uv.reshape(-1, 2))
            for i in range(a - 1):
                for j in range(b - 1):
                    p = o + i * b + j
                    s.t += [(p, p + b, p + b + 1), (p, p + b + 1, p + 1)]

    def ball(s, center, r, n, m, uv, squash):
        o = len(s.v)
        for i in range(m + 1):
            for j in range(n + 1):
                t, p = math.pi * i / m, 2 * math.pi * j / n
                d = np.array([math.sin(t) * math.cos(p), math.sin(t) * math.sin(p), math.cos(t)])
                s.v.append(np.array(center) + r * d * [1, 1, squash]); q = d * [1, 1, 1 / squash]; s.n.append(q / np.linalg.norm(q))
                s.uv.append((uv[0] + (uv[2] - uv[0]) * j / n, uv[1] + (uv[3] - uv[1]) * (1 - i / m)))
        for i in range(m):
            for j in range(n):
                p = o + i * (n + 1) + j
                s.t += [(p, p + n + 1, p + n + 2), (p, p + n + 2, p + 1)]

    def unity(s):
        """긴 쪽 길이가 1이 되게 줄이고(시작 크기 = 화면 크기), y가 위인 좌표로 바꾸고, 바깥이 앞면이 되게 정리한다."""
        swap = [0, 2, 1]
        v, n = np.array(s.v)[:, swap] / 2, np.array(s.n)[:, swap]
        t = []
        for a, b, c in s.t:
            f = np.cross(v[b] - v[a], v[c] - v[a])
            if np.linalg.norm(f) < 1e-9: continue                    # 공의 꼭대기처럼 넓이가 없는 삼각형은 뺀다
            t.append((a, b, c) if f @ (n[a] + n[b] + n[c]) > 0 else (a, c, b))
        return v, n, np.array(s.uv), np.array(t)


def leaf():
    """가운데 잎맥에서 V자로 접히고 끝이 휘는 잎"""
    m = Shape(); u = np.linspace(0, 1, 8); w = np.array([-1, -.5, 0, .5, 1]); wide = .50 * np.sin(np.pi * u ** .82) ** .8 + .012
    m.sheet(np.array([[(x * a, -1 + 2 * t - .12 * t ** 3, .26 * abs(x) * a / .5 - .42 * (t - .45) ** 2 + .12) for x in w] for t, a in zip(u, wide)]),
            np.array([[((x + 1) / 2, t) for x in w] for t in u]))
    return m.unity()


def flower():
    """꽃잎 5장이 오목하게 벌어지고 가운데 노란 수술이 있는 꽃. 위를 본다"""
    m = Shape()
    for k in range(5):
        q = k * 2 * math.pi / 5; r = np.linspace(.10, 1, 5); x = np.linspace(-1, 1, 3); wide = .52 * np.sin(np.pi * (.16 + .80 * (r - .1) / .9)) ** .7
        p = np.array([[(a * b, rr, .05 + .34 * (rr ** 1.7) - .16 * max(0, rr - .72) * 3 + .16 * abs(a) ** 2 * b) for a in x] for rr, b in zip(r, wide)])
        c, z = math.cos(q), math.sin(q)
        m.sheet(np.stack([p[..., 0] * c - p[..., 1] * z, p[..., 0] * z + p[..., 1] * c, p[..., 2] + .012 * (k % 2)], -1),
                np.array([[((a + 1) / 4, (rr - .1) / .9) for a in x] for rr in r]))
    m.ball((0, 0, .12), .25, 7, 4, (.55, .05, .95, .95), .75)
    return m.unity()


def write_mesh(name, shape):
    path = ART + name + '.asset'; v, n, uv, tri = shape; lo, hi = v.min(0), v.max(0)
    box = ['{x: %s, y: %s, z: %s}' % tuple(map(g, q)) for q in ((lo + hi) / 2, (hi - lo) / 2)]
    t = read(T_MESH)

    def sub(pat, rep, count=1):
        nonlocal t
        t, k = re.subn(pat, lambda m: m[1] + rep, t)
        assert k == count, (pat, k)

    data = b''.join(struct.pack('<8f', *a, *b, *c) for a, b, c in zip(v, n, uv))
    sub(r'(m_Name: ).*', name)
    sub(r'(indexCount: ).*', str(tri.size)); sub(r'(    vertexCount: ).*', str(len(v))); sub(r'(m_VertexCount: ).*', str(len(v)))
    sub(r'(m_Center: ).*', box[0], 2); sub(r'(m_Extent: ).*', box[1], 2)
    sub(r'(m_IndexBuffer: ).*', tri.astype('<u2').tobytes().hex())
    sub(r'(m_DataSize: ).*', str(len(data))); sub(r'(_typelessdata: ).*', data.hex())
    write(path, t); native_meta(path, 4300000)
    print(f'  {name}: 점 {len(v)} · 삼각형 {len(tri)}')
    return guid(path)


# ───────────────────────── 재질 ─────────────────────────
def edit(text, *pairs):
    for a, b in pairs:
        text, k = re.subn(a, lambda m: b, text)
        assert k == 1, (a, k)
    return text


def materials(tex):
    out = {}

    def put(name, text):
        path = MAT + name + '.mat'; write(path, text); native_meta(path, 2100000); out[name] = guid(path)

    for kind in ('bubble', 'flame', 'smoke', 'drop', 'vapour'):                         # 빛을 받지 않는 반투명 그림
        name = 'Mat_VFX_Status_' + kind.capitalize()
        put(name, edit(read(T_UNLIT), (r'm_Name: Mat_VFX_Smoke', 'm_Name: ' + name), (r'(?<=- _BaseMap:\n        m_Texture: ).*', f'{{fileID: 2800000, guid: {tex[kind]}, type: 3}}')))
    for kind in ('leaf', 'flower'):                                   # 게임 조명을 받는 입체 조각. 그늘진 면이 너무 어둡지 않게 자기 색을 조금 더한다
        name = 'Mat_VFX_Status_' + kind.capitalize(); ref = f'{{fileID: 2800000, guid: {tex[kind]}, type: 3}}'
        put(name, edit(read(T_LIT), (r'm_Name: Mat_VFX_Cannonball', 'm_Name: ' + name), (r'(?<=- _BaseMap:\n        m_Texture: ).*', ref),
                       (r'(?<=- _EmissionMap:\n        m_Texture: ).*', ref), (r'm_ValidKeywords: \[\]', 'm_ValidKeywords:\n  - _EMISSION'),
                       (r'm_LightmapFlags: .*', 'm_LightmapFlags: 2'), (r'- _EmissionColor: .*', '- _EmissionColor: {r: 0.5, g: 0.5, b: 0.5, a: 1}'),
                       (r'- _Metallic: .*', '- _Metallic: 0'), (r'- _Smoothness: .*', '- _Smoothness: 0.35'),
                       (r'- _BaseColor: .*', '- _BaseColor: {r: 1, g: 1, b: 1, a: 1}'), (r'- _Color: .*', '- _Color: {r: 1, g: 1, b: 1, a: 1}')))

    def custom(name, shader, queue, floats, colors, slot='_NoiseTex', image='noise', keyword=None):
        tex_line = f'    - {slot}:\n        m_Texture: {{fileID: 2800000, guid: {tex[image]}, type: 3}}\n        m_Scale: {{x: 1, y: 1}}\n        m_Offset: {{x: 0, y: 0}}\n'
        put(name, '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &2100000\nMaterial:\n  serializedVersion: 8\n  m_ObjectHideFlags: 0\n'
            '  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n'
            f'  m_Name: {name}\n  m_Shader: {{fileID: 4800000, guid: {guid(shader)}, type: 3}}\n  m_Parent: {{fileID: 0}}\n  m_ModifiedSerializedProperties: 0\n'
            + (f'  m_ValidKeywords:\n  - {keyword}\n' if keyword else '  m_ValidKeywords: []\n') + '  m_InvalidKeywords: []\n  m_LightmapFlags: 4\n  m_EnableInstancingVariants: 0\n  m_DoubleSidedGI: 0\n'
            f'  m_CustomRenderQueue: {queue}\n  stringTagMap: {{}}\n  disabledShaderPasses: []\n  m_LockedProperties: \n  m_SavedProperties:\n    serializedVersion: 3\n'
            '    m_TexEnvs:\n' + tex_line + '    m_Ints: []\n    m_Floats:' + (''.join(f'\n    - {k}: {g(v)}' for k, v in sorted(floats.items())) or ' []')
            + '\n    m_Colors:' + (''.join(f'\n    - {k}: {v}' for k, v in sorted(colors.items())) or ' []') + '\n  m_BuildTextureStacks: []\n  m_AllowLocking: 1\n')

    for k, v in BODY.items():
        s = v.get('stain'); more = dict(_StainOn=1, _StainOpacity=s['opacity'], _StainStart=s['start'], _StainEdge=s['edge']) if s else {}
        tint = dict(_StainColor=rgba(s['color']), _StainEdgeColor=rgba(s['edge_color']), _StainGlossColor=rgba(s['gloss'])) if s else {}
        custom('Mat_VFX_StatusBody_' + k, F_BODY, 2990, dict(more, _RimStrength=v['strength'], _RimStart=v['start'], _RimPower=v['power'], _Pulse=v['pulse'],
               _CharBase=v['char'], _CharNoise=v['char_noise'], _CharDark=.26, _RimBreak=v['glow_break']), dict(tint, _RimColorA=rgba(v['rim'][0]), _RimColorB=rgba(v['rim'][1])), keyword='_STAIN_ON' if s else None)
    for k, v in LINE.items():
        custom('Mat_VFX_StatusOutline_' + k, F_LINE, 2991, dict(_Width=WIDTH, _Opacity=v['opacity'], _LineBreak=v['broken']), dict(_RimColorA=rgba(v['rim'][0]), _RimColorB=rgba(v['rim'][1])))
    custom('Mat_VFX_Status_Splat', F_MARK, 3000, {}, {}, '_BaseMap', 'splat')         # 바닥 자국: 유닛 몸을 피해서 그리는 셰이더
    return out


# ───────────────────────── 프리팹 ─────────────────────────
def template_system():
    """운석 프리팹의 Flash_Ground(가장 단순한 파티클) 항목을 틀로 꺼낸다."""
    docs = documents(T_PREFAB)
    go = next(re.match(r'--- !u!1 &(\d+)', d)[1] for d in docs if 'm_Name: Flash_Ground' in d)
    return next(d for d in docs if d.startswith('--- !u!198') and f'm_GameObject: {{fileID: {go}}}' in d)


def template_renderer():
    return next(d for d in documents(T_RENDER) if d.startswith('--- !u!199') and 'm_RenderMode: 4' in d)


class Layer:
    """
    오브젝트 1개 = 이름 · 파티클 · 그리기 설정.
    상태 이펙트 재생 계약(VFXSFXGuide): 반복 재생 · 멈춤 동작 없음 · 유닛을 따라가는 좌표(Local) · 크기 상속(Hierarchy) ·
    한꺼번에 터뜨리기(Burst) 없음 · 바깥으로 나가는 시작 속도 0(위로 가는 움직임은 「수명에 따른 속도」의 y로만).
    """

    def __init__(s, prefab, name, rate, life, size, ring, y, rise, alpha, grow, material, prewarm=0, thick=0, color='ffffff', gain=1., nearer=0):
        s.prefab, s.name = prefab, name
        s.ps, s.rd = Block(template_system()), Block(template_renderer())
        b = s.ps
        b.lines[0] = f'--- !u!198 &{s.fid("/ps")}'
        b.set('m_GameObject', f'{{fileID: {s.fid()}}}')
        for k, v in (('lengthInSec', 2), ('looping', 1), ('prewarm', prewarm), ('stopAction', 0), ('scalingMode', 0), ('moveWithTransform', 0), ('useUnscaledTime', 0)): b.set(k, v)
        b.set('InitialModule.maxNumParticles', math.ceil(rate * life[1]) + 2)
        set_range(b, 'InitialModule.startLifetime', *life); set_const(b, 'InitialModule.startSpeed', 0)
        set_range(b, 'InitialModule.startSize', *size); set_const(b, 'InitialModule.startRotation', 0); set_const(b, 'InitialModule.gravityModifier', 0)
        b.set('InitialModule.startColor.minMaxState', 0); b.set('InitialModule.startColor.maxColor', rgba(color))
        set_const(b, 'EmissionModule.rateOverTime', rate); b.set('EmissionModule.m_BurstCount', 0); b.replace('EmissionModule.m_Bursts', [])
        i, _, _ = b.find('EmissionModule.m_Bursts'); b.lines[i] = '    m_Bursts: []'
        # 나오는 자리: 세워 놓은 원기둥(Cone Volume, 각도 0). 반지름 ring, 높이 y[0] ~ y[1]. thick 0 = 둘레에서만, 1 = 속까지
        b.set('ShapeModule.enabled', 1); b.set('ShapeModule.type', 8); b.set('ShapeModule.angle', 0); b.set('ShapeModule.length', g(y[1] - y[0]))
        b.set('ShapeModule.radiusThickness', g(thick)); b.set('ShapeModule.radius.value', g(ring)); b.set('ShapeModule.m_Rotation', '{x: -90, y: 0, z: 0}')
        b.set('ShapeModule.m_Position', f'{{x: 0, y: {g(y[0])}, z: 0}}')
        # 유니티 규칙: 속도 x · y · z는 같은 종류의 값이어야 한다 → 셋 다 상수
        b.set('VelocityModule.enabled', 1)
        for k, v in (('x', 0), ('y', rise), ('z', 0), ('orbitalX', 0), ('orbitalY', 0), ('orbitalZ', 0), ('radial', 0)): set_const(b, 'VelocityModule.' + k, v)
        set_alpha(b, alpha, gain)
        b.set('SizeModule.enabled', 1); set_curve(b, 'SizeModule.curve', grow)
        r = s.rd
        r.lines[0] = f'--- !u!199 &{s.fid("/rd")}'
        r.set('m_GameObject', f'{{fileID: {s.fid()}}}'); r.set('m_SortingFudge', g(-nearer))      # 같은 자리의 층끼리 그리는 순서: nearer가 클수록 나중에(위에) 그린다
        i, _, _ = r.find('m_Materials'); r.lines[i + 1] = f'  - {{fileID: 2100000, guid: {material}, type: 2}}'
        r.set('m_RenderMode', 0); r.set('m_RenderAlignment', 0); r.set('m_Mesh', '{fileID: 0}')      # 카메라를 보는 납작한 그림(Billboard)

    def fid(s, part=''):
        """프리팹 안의 오브젝트 번호(양수 64비트). 이름으로 정해져 늘 같다."""
        return int(hashlib.md5(f'{s.prefab}:{s.name}{part}'.encode()).hexdigest()[:15], 16)

    def sheet(s, cols, rows, fps=0, frames=None):
        """그림 여러 칸짜리 텍스처. fps > 0 = 줄 하나를 무작위로 골라 계속 넘긴다, frames = 수명에 따른 칸(0~1), 둘 다 없으면 무작위 칸 하나로 멈춘다"""
        b = s.ps; q = 'UVModule.'
        b.set(q + 'enabled', 1); b.set(q + 'tilesX', cols); b.set(q + 'tilesY', rows); b.set(q + 'cycles', 1)
        b.set(q + 'animationType', 1 if fps else 0); b.set(q + 'rowMode', 1); b.set(q + 'timeMode', 2 if fps else 0); b.set(q + 'fps', fps or 30)
        if frames: set_curve(b, q + 'frameOverTime', frames); set_const(b, q + 'startFrame', 0)
        else: set_const(b, q + 'frameOverTime', 0); set_range(b, q + 'startFrame', 0, .9999)
        return s

    def solid(s, mesh, spin):
        """입체 모델로 그린다. 시작 방향은 제각각이고 세 축으로 천천히 돈다(라디안/초). 유닛을 따라 둘레를 돈다"""
        b = s.ps; r = s.rd
        r.set('m_RenderMode', 4); r.set('m_RenderAlignment', 2); r.set('m_Mesh', f'{{fileID: 4300000, guid: {mesh}, type: 2}}')
        b.set('InitialModule.rotation3D', 1)
        for k, a in (('startRotationX', .6), ('startRotationY', math.pi), ('startRotation', .6)): set_range(b, 'InitialModule.' + k, -a, a)
        b.set('RotationModule.enabled', 1); b.set('RotationModule.separateAxes', 1)
        for k, (lo, hi) in zip(('x', 'y', 'curve'), spin): set_range(b, 'RotationModule.' + k, lo, hi)
        set_const(b, 'VelocityModule.orbitalY', 1.7)
        return s

    def tilt(s, rad):
        set_range(s.ps, 'InitialModule.startRotation', -rad, rad); return s

    def fall(s, keys):
        """위아래 속도를 수명에 따른 곡선으로(음수 = 아래). 유니티 규칙대로 x · z도 같은 종류(곡선)로 맞춘다"""
        for k in ('x', 'z'): set_curve(s.ps, 'VelocityModule.' + k, [(0, 0), (1, 0)])
        set_curve(s.ps, 'VelocityModule.y', keys); return s

    def flat(s):
        """바닥에 눕힌 그림(Horizontal Billboard)"""
        s.rd.set('m_RenderMode', 2); return s

    def drift(s, x, noise=0):
        """옆으로 흐름. 유닛이 돌아서도 같은 쪽으로 가게 월드 방향을 쓴다"""
        set_const(s.ps, 'VelocityModule.x', x); s.ps.set('VelocityModule.inWorldSpace', 1)
        if noise: s.ps.set('NoiseModule.enabled', 1); set_const(s.ps, 'NoiseModule.strength', noise); s.ps.set('NoiseModule.frequency', .8)
        return s

    def text(s, root, children=()):
        none = ''.join(f'  {k}: {{fileID: 0}}\n' for k in ('m_CorrespondingSourceObject', 'm_PrefabInstance', 'm_PrefabAsset'))
        me, tr = s.fid(), s.fid('/tr')
        kids = '\n' + '\n'.join(f'  - {{fileID: {c.fid("/tr")}}}' for c in children) if children else ' []'
        father = 0 if s is root else root.fid('/tr')
        return (f'--- !u!1 &{me}\nGameObject:\n  m_ObjectHideFlags: 0\n{none}  serializedVersion: 6\n  m_Component:\n'
                f'  - component: {{fileID: {tr}}}\n  - component: {{fileID: {s.fid("/ps")}}}\n  - component: {{fileID: {s.fid("/rd")}}}\n'
                f'  m_Layer: 0\n  m_Name: {s.name}\n  m_TagString: Untagged\n  m_Icon: {{fileID: 0}}\n  m_NavMeshLayer: 0\n'
                f'  m_StaticEditorFlags: 0\n  m_IsActive: 1\n'
                f'--- !u!4 &{tr}\nTransform:\n  m_ObjectHideFlags: 0\n{none}  m_GameObject: {{fileID: {me}}}\n  serializedVersion: 2\n'
                '  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}\n  m_LocalPosition: {x: 0, y: 0, z: 0}\n  m_LocalScale: {x: 1, y: 1, z: 1}\n'
                f'  m_ConstrainProportionsScale: 0\n  m_Children:{kids}\n  m_Father: {{fileID: {father}}}\n'
                '  m_LocalEulerAnglesHint: {x: 0, y: 0, z: 0}\n' + s.ps.text() + s.rd.text())


# 수명(0~1)에 따른 불투명도와 크기
SOLID = [(0, 0), (.08, 1), (.90, 1), (1, 0)]
POP = [(0, .3), (.18, 1), (.86, 1.05), (.90, 1.25), (1, 1.45)]        # 방울: 끝에 살짝 부풀며 터진다
DROP = [(0, 0), (.12, 1), (.90, 1), (1, 0)]
LEAF = [(0, .3), (.18, 1), (.80, 1), (1, .1)]
FLARE = [(0, .25), (.16, 1), (.34, .82), (.52, 1.05), (.78, .7), (1, .12)]
FIRE = [(0, 0), (.10, 1), (.85, 1), (1, 0)]
FULL = [(0, 1), (1, 1)]


def prefabs(mat, mesh):
    """
    값의 기준은 키 1m · 몸통 반경 0.25m. 루트에도 파티클을 둔다(게임이 루트로 재생 상태를 안다).
    나오는 자리의 반지름은 몸통 반경의 몇 배인지로 정했다: 방울 0.80배 · 잎과 꽃 1.06배 · 불꽃 0.74 ~ 0.82배.
    """
    n = 'vfx_mushroombomber_poison_v2'
    bubble = Layer(n, n, 2.94, (1., 1.35), (.19, .333), .20, (.19, .62), .643, SOLID, POP, mat['Mat_VFX_Status_Bubble'])
    bubble.sheet(2, 1, frames=[(0, 0), (.899, 0), (.9, .6), (1, .6)])                  # 마지막 10%는 터지는 그림
    save_prefab(n, [bubble])
    n = 'vfx_mushroombomber_poison_v3'                                                  # 흘러내리는 독 + 옅은 김. 몸을 덮은 독은 몸 재질(StatusBody_PoisonDrip)이 그린다
    save_prefab(n, [
        # 머리 · 어깨 높이에서 맺혀 점점 빨리 떨어진다. 수명이 끝날 때 발밑 근처에 닿게 높이와 속도를 맞췄다
        Layer(n, n, 3.4, (1.1, 1.3), (.202, .345), .20, (.72, .97), 0, DROP, [(0, .25), (.35, 1), (1, .9)], mat['Mat_VFX_Status_Drop'], thick=.5, nearer=.1).sheet(8, 2, 9.6).fall([(0, -.07), (1, -1.24)]),
        Layer(n, 'Splats', 1.6, (1., 1.5), (.238, .381), .2375, (.02, .021), 0, [(0, 0), (.06, 1), (.6, 1), (1, 0)], [(0, .3), (.12, 1), (1, 1.06)], mat['Mat_VFX_Status_Splat'], thick=.42, nearer=-.1).sheet(2, 1).flat(),
        # 김은 몸 옆 낮은 곳에서만 난다. 머리 위로 올리면 구름이나 오라처럼 보인다
        Layer(n, 'Vapour', 3.2, (1.1, 1.6), (.36, .56), .26, (.02, .38), .33, [(0, 0), (.3, 1), (.6, .8), (1, 0)], [(0, .55), (1, 1.2)], mat['Mat_VFX_Status_Vapour'], thick=.2, gain=.68).sheet(4, 1)])
    n = 'vfx_bloomfairy_heal_v2'
    save_prefab(n, [
        Layer(n, n, 2.24, (1.1, 1.4), (.345, .417), .265, (0, .24), .762, FULL, LEAF, mat['Mat_VFX_Status_Leaf']).solid(mesh['leaf'], ((2., 3.5), (1., 2.), (-1., 1.))),
        Layer(n, 'Flowers', 1.33, (1.1, 1.4), (.298, .357), .265, (0, .24), .762, FULL, LEAF, mat['Mat_VFX_Status_Flower']).solid(mesh['flower'], ((-.8, .8), (3.5, 5.), (-.8, .8)))])
    n = 'vfx_infernospirit_burn_v3'                                                     # Prewarm: 처음부터 이미 타고 있는 모습으로 시작(v2와 같다)
    save_prefab(n, [
        Layer(n, n, 1.5, (.55, 1.05), (.429, .571), .185, (.41, .83), .167, FIRE, FLARE, mat['Mat_VFX_Status_Flame'], 1, .5, nearer=.1).sheet(16, 4, 27).tilt(.17),
        Layer(n, 'Small_Flames', 4., (.55, 1.05), (.214, .357), .205, (.19, .81), .167, FIRE, FLARE, mat['Mat_VFX_Status_Flame'], 1, .5, nearer=.1).sheet(16, 4, 27).tilt(.17),
        Layer(n, 'Heat_Glow', 3., (.6, 1.), (.30, .48), .16, (.30, .80), .167, FIRE, [(0, .6), (.3, 1), (1, .6)], GLOW, 1, .5, 'ff4a0c', .24),
        Layer(n, 'Smoke', 3.8, (1., 1.5), (.571, .81), .0875, (.62, .98), 1., [(0, 0), (.22, 1), (.55, .8), (1, 0)], [(0, .45), (1, 1.25)], mat['Mat_VFX_Status_Smoke'], 1, 1, gain=.78, nearer=-.1).sheet(4, 1).tilt(1.2).drift(.24),
        Layer(n, 'Embers', 2.4, (.7, 1.), (.083, .131), .125, (.8, 1.5), 1.07, FIRE, [(0, 1), (1, .3)], GLOW, 1, 1, 'ff9a30', nearer=.1).drift(0, .1)])


def save_prefab(name, layers):
    path = PRE + name + '.prefab'
    write(path, '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n' + layers[0].text(layers[0], layers[1:]) + ''.join(x.text(layers[0]) for x in layers[1:]))
    write(path + '.meta', f'fileFormatVersion: 2\nguid: {guid(path)}\nPrefabImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
    PREFABS[name] = f'{{fileID: {layers[0].fid()}, guid: {guid(path)}, type: 3}}'
    print(f'  {name}: 파티클 {len(layers)}개, 동시에 최대 {sum(int(x.ps.lines[x.ps.find("InitialModule.maxNumParticles")[0]].split(":")[1]) for x in layers)}개')


PREFABS = {}
# 예전 값(되돌리기용). 예전 프리팹 파일은 그대로 남아 있다
OLD = dict(
    MushroomBomber_Poison=('{fileID: 1417173321000833334, guid: b26778bdfea3e174791e8fc01a003ffd, type: 3}', 2),
    BloomFairy_Heal=('{fileID: 8266672880827664662, guid: ff068a5e9b80f3043a0517ebb1cfb00f, type: 3}', 2),
    InfernoSpirit_Burn=('{fileID: 5117097879088260611, guid: fcdce88228c7b2d41b8cc869e75a5344, type: 3}', 1))
NEW = dict(MushroomBomber_Poison=('vfx_mushroombomber_poison_v3', 'PoisonDrip', 1.75), BloomFairy_Heal=('vfx_bloomfairy_heal_v2', 'Heal', 0),
           InfernoSpirit_Burn=('vfx_infernospirit_burn_v3', 'Burn', 1.75))
POISON_V2 = ('vfx_mushroombomber_poison_v2', 'Poison', 0)            # 먼저 넣었던 독(--poison-v2)


def preset(name, prefab, scale, pull, ring, body, line):
    path = SET + f'EffectPreset_{name}.asset'
    keep = [x for x in read(path).rstrip('\n').split('\n') if not re.match(r'  _(vfxPrefab|scaleMultiplier|widthFitEnabled|widthFitMaxCount|viewPullRadiusRatio|ringFitEnabled|bodyOverlayMaterial|bodyOutlineMaterial):', x)]
    i = next(k for k, x in enumerate(keep) if x.startswith('  m_EditorClassIdentifier'))
    keep.insert(i + 1, '  _vfxPrefab: ' + prefab)
    i = next(k for k, x in enumerate(keep) if x.startswith('  _eulerRotationOffset'))
    keep.insert(i + 1, f'  _scaleMultiplier: {{x: {scale}, y: {scale}, z: {scale}}}')
    ref = lambda q: f'{{fileID: 2100000, guid: {q}, type: 2}}' if q else '{fileID: 0}'
    keep += ['  _widthFitEnabled: 0', '  _widthFitMaxCount: 3', f'  _viewPullRadiusRatio: {g(pull)}', f'  _ringFitEnabled: {ring}', '  _bodyOverlayMaterial: ' + ref(body), '  _bodyOutlineMaterial: ' + ref(line)]
    write(path, '\n'.join(keep) + '\n')


def shader_meta(path):
    write(path + '.meta', f'fileFormatVersion: 2\nguid: {guid(path)}\nShaderImporter:\n  externalObjects: {{}}\n  defaultTextures: []\n  nonModifiableTextures: []\n'
          '  preprocessorOverride: 0\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')


def main():
    if '--restore' in sys.argv:
        for k, (prefab, scale) in OLD.items(): preset(k, prefab, scale, 0, 0, None, None)
        print('프리셋 3개를 예전 모습으로 되돌렸다. 새 파일은 지우지 않았다.'); return
    if '--poison-v2' in sys.argv: NEW['MushroomBomber_Poison'] = POISON_V2
    folder = ART.rstrip('/')
    tex = textures()
    write(folder + '.meta', f'fileFormatVersion: 2\nguid: {guid(folder)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
    shader_meta(F_BODY); shader_meta(F_LINE); shader_meta(F_MARK)
    write(F_HLSL + '.meta', f'fileFormatVersion: 2\nguid: {guid(F_HLSL)}\nShaderIncludeImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
    mesh = {k: write_mesh('mesh_vfx_status_' + k, f()) for k, f in (('leaf', leaf), ('flower', flower))}
    mat = materials(tex); prefabs(mat, mesh)
    for k, (prefab, kind, pull) in NEW.items():
        preset(k, PREFABS[prefab], 1, pull, 1, mat['Mat_VFX_StatusBody_' + kind], mat['Mat_VFX_StatusOutline_' + kind])


if __name__ == '__main__':
    main()

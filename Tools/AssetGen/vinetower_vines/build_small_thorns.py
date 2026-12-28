# -*- coding: utf-8 -*-
"""
build_small_thorns.py — 덩굴 탑(VineTower) 기본 공격 「잔가시」에 필요한 유니티 파일을 한 번에 만드는 스크립트.

이펙트 내용: 맞은 유닛 발밑에서 작은 가시 6개가 차례로 튀어나와 유닛 쪽으로 살짝 찌르고 약 0.5초 만에 들어간다.

만드는 파일(실행할 때마다 같은 내용 · 같은 GUID로 다시 쓴다):
  Art/VFX/VineTower/mesh_vfx_vinetower_thorn.asset        가시 1개 모델(삼각형 40개, 높이 1)
  Art/VFX/VineTower/mesh_vfx_vinetower_thorn_holes.asset  가시 밑동 6곳의 흙자국 판(삼각형 12개)
  Art/VFX/VineTower/tex_vfx_vinetower_thorn.png           가시 색 텍스처(128×128)
  Materials/VFX/Mat_VFX_VineTower_Vine.mat                가시 재질(대포알 재질 설정을 본뜬 새 파일)
  Prefabs/VFX/Buildings/vfx_vinetower_attack.prefab       파티클 이펙트
  Resources/Config/EffectPresets/EffectPreset_VineTower_Attack.asset  이펙트를 게임에 등록하는 설정
  (BuildingEffectConfig.asset 의 덩굴 탑 행은 이 스크립트가 만들지 않는다. 이미 넣어 두었다)

⚠ 유니티 에디터에서 프리팹 · 재질을 직접 고친 뒤에 이 스크립트를 돌리면 고친 내용이 지워진다.
   그때는 바꾼 값을 아래 「값」 부분에 먼저 옮겨 적는다.

초보자를 위한 기본 개념:
  - 유니티의 .prefab · .mat · .asset 은 글자로 된 파일(YAML)이라 스크립트로 쓸 수 있다.
  - 파일마다 고유 번호(GUID)가 .meta 에 있고, 다른 파일은 그 번호로 서로를 가리킨다.
  - 가시 1개 = 파티클 시스템 1개(입자 1개, 모델을 그리는 Mesh 모드). 위치와 방향은 자식 오브젝트에 두고,
    솟았다 들어가는 것은 「수명에 따른 크기」, 찌르는 것은 「수명에 따른 회전」 곡선으로 만든다.
  - 파티클 항목이 수천 줄이라 처음부터 쓰지 않고, 저장소의 운석 이펙트 프리팹에서 항목 하나를 틀로 복사해 값만 바꾼다.

실행 방법(프로젝트 폴더에서):  python Tools/AssetGen/vinetower_vines/build_small_thorns.py
의존성: numpy · Pillow
"""
import hashlib
import os
import re
import struct

import numpy as np

import vine_mesh as VM

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
P = 'Assets/_Project/'
F_MESH = P + 'Art/VFX/VineTower/mesh_vfx_vinetower_thorn.asset'
F_HOLES = P + 'Art/VFX/VineTower/mesh_vfx_vinetower_thorn_holes.asset'
F_TEX = P + 'Art/VFX/VineTower/tex_vfx_vinetower_thorn.png'
F_MAT = P + 'Materials/VFX/Mat_VFX_VineTower_Vine.mat'
F_PREFAB = P + 'Prefabs/VFX/Buildings/vfx_vinetower_attack.prefab'
F_PRESET = P + 'Resources/Config/EffectPresets/EffectPreset_VineTower_Attack.asset'
# 틀로 복사해 쓰는 기존 파일(읽기만 한다)
T_PREFAB = P + 'Prefabs/VFX/Skills/vfx_meteor_impact.prefab'          # 파티클 항목
T_RENDER = P + 'Prefabs/VFX/Units/vfx_cannon_tracer.prefab'           # Mesh 모드로 그리는 설정
T_MAT = P + 'Materials/VFX/Mat_VFX_Cannonball.mat'                    # 빛을 받는 파티클 재질
T_MESH = P + 'Art/VFX/Meshes/mesh_vfx_beam_cross.asset'               # 모델 파일 형식
T_PRESET = P + 'Resources/Config/EffectPresets/EffectPreset_RuneSpire_Attack.asset'
T_TEX_META = P + 'Art/VFX/VineTower/tex_vfx_vinetower_vine_a.png.meta'
# 기존 공용 재질(고치지 않고 가리키기만 한다)
M_SCORCH, M_PUFF, M_GRAIN = '691a90bb45aa9c8f9a911b3ce8d39602', '57ea1457050b69944bde29737d15203b', 'acabf6f152881cc4e86ab77810894804'

# ───────────────────────── 값 (길이 = 월드 단위, 시간 = 초, 각도 = 도) ─────────────────────────
# 가시 6개: (유닛을 도는 방향, 유닛 중심에서 떨어진 거리, 높이, 늦게 나오는 시간)
THORNS = [(10, .19, .23, 0), (195, .19, .21, .02), (75, .20, .18, .04), (255, .20, .22, .05), (135, .19, .22, .07), (318, .20, .19, .09)]
UP, HOLD, END = .07, .26, .42          # 다 솟는 시각 · 들어가기 시작하는 시각 · 사라지는 시각(늦게 나오는 시간은 따로 더한다)
OVER = 1.12                            # 솟는 순간 살짝 더 커지는 배율
LEAN0, LEAN1 = -6, 14                  # 처음에는 바깥으로 6도 기울고, 찌를 때 유닛 쪽 14도까지 간다(= 20도 회전)
JAB = .07                              # 찌르는 데 걸리는 시간
DUR = .60                              # 이펙트 전체 길이. 모든 입자는 이 안에 끝난다(계획 상한 0.8초)
HOLE = .17                             # 흙자국 한 개의 지름


def guid(path):
    """파일 경로로 정해지는 고유 번호. 다시 실행해도 같은 번호라 연결이 끊기지 않는다."""
    return hashlib.md5(('hexiege-vinetower:' + path).encode()).hexdigest()


def fid(name):
    """프리팹 안의 오브젝트 번호(양수 64비트). 이름으로 정해져 늘 같다."""
    return int(hashlib.md5(('vfx_vinetower_attack:' + name).encode()).hexdigest()[:15], 16)


def read(path):
    return open(os.path.join(ROOT, path), encoding='utf-8').read()


def write(path, text):
    with open(os.path.join(ROOT, path), 'w', encoding='utf-8', newline='\n') as f:
        f.write(text)


def native_meta(path, main_id):
    write(path + '.meta', f'fileFormatVersion: 2\nguid: {guid(path)}\nNativeFormatImporter:\n  externalObjects: {{}}\n'
          f'  mainObjectFileID: {main_id}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')


def g(x):
    """숫자를 YAML 에 쓸 글자로 바꾼다(소수 7자리, 끝의 0 제거)."""
    s = f'{float(x):.7f}'.rstrip('0').rstrip('.')
    return '0' if s in ('-0', '') else s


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
            while j < hi:                              # 이 항목에 딸린 줄(더 들여 쓴 줄, 같은 칸의 '- ' 목록)이 끝나는 곳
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
def key(t, v, ins=0, outs=0):
    return ['- serializedVersion: 3', f'  time: {g(t)}', f'  value: {g(v)}', f'  inSlope: {g(ins)}', f'  outSlope: {g(outs)}',
            '  tangentMode: 0', '  weightedMode: 0', '  inWeight: 0.33333334', '  outWeight: 0.33333334']


def curve_body(keys):
    out = ['serializedVersion: 2', 'm_Curve:']
    for k in keys:
        out += key(*k)
    return out + ['m_PreInfinity: 2', 'm_PostInfinity: 2', 'm_RotationOrder: 4']


def set_const(b, path, v):
    b.set(path + '.minMaxState', 0); b.set(path + '.scalar', g(v)); b.set(path + '.minScalar', g(v))


def set_range(b, path, lo, hi):
    """lo ~ hi 사이에서 입자마다 다르게(minMaxState 3 = 두 상수 사이 무작위)"""
    b.set(path + '.minMaxState', 3); b.set(path + '.scalar', g(hi)); b.set(path + '.minScalar', g(lo))


def set_curve(b, path, keys):
    """시간에 따른 곡선. 유니티는 곡선 값을 0~1 로 두고 최댓값을 scalar 에 따로 적으므로 나눠 넣는다."""
    top = max(abs(k[1]) for k in keys) or 1
    top = max([top] + [abs(peak) for peak in getattr(keys, 'peaks', [])])
    b.set(path + '.minMaxState', 1); b.set(path + '.scalar', g(top)); b.set(path + '.minScalar', g(top))
    b.replace(path + '.maxCurve', curve_body([(k[0], k[1] / top) + tuple(s / top for s in k[2:]) for k in keys]))


def set_color(b, path, rgb, a=1.0):
    b.set(path + '.minMaxState', 0)
    b.set(path + '.maxColor', '{r: %s, g: %s, b: %s, a: %s}' % (*[g(c / 255) for c in rgb], g(a)))


def set_alpha(b, keys):
    """수명에 따른 색: 흰색(시작 색을 그대로 씀) + 불투명도 키(시각 0~1, 값)"""
    q = 'ColorModule.gradient.maxGradient.'
    b.set('ColorModule.enabled', 1); b.set('ColorModule.gradient.minMaxState', 1)
    for i in range(8):
        a = keys[i][1] if i < len(keys) else 0
        c = 1 if i < 2 else 0
        b.set(f'{q}key{i}', f'{{r: {c}, g: {c}, b: {c}, a: {g(a)}}}')
        b.set(f'{q}atime{i}', round(65535 * keys[i][0]) if i < len(keys) else 0)
    b.set(q + 'ctime0', 0); b.set(q + 'ctime1', 65535)
    b.set(q + 'm_NumColorKeys', 2); b.set(q + 'm_NumAlphaKeys', len(keys))


def thorn_size(delay, life):
    """
    가시 세로 · 가로 크기 곡선. 나오는 시각이 늦은 가시는 곡선 앞에 크기 0 구간을 둔다(시작 지연 기능 대신).

    [2026-12-28 번쩍임 수정] 세로만 0 이고 가로는 0.5 인 순간이 있으면 안 된다.
      예전에는 숨어 있는 동안(나오기 전)과 다 들어간 순간에 세로만 0 이라, 가시가 안 보이는 것이 아니라
      「종이처럼 납작한 원반」으로 그려졌다. 납작해진 모델은 빛 계산에 쓰는 면의 방향(법선)이 망가져
      밝기가 수만 배로 튀고, 화면 번짐 효과(Bloom)가 그것을 크고 하얀 번쩍임으로 키웠다.
      그래서 숨을 때는 가로도 함께 0 으로 만든다. 솟는 처음 0.03초와 사라지는 마지막 0.05초만 가로가
      0 에서 이어지고, 그 사이의 크기 · 시간 · 찌르기는 예전 곡선과 똑같다.
    """
    head = [(0, 0)] if delay else []
    sy = head + [(delay, 0), (delay + UP, OVER), (delay + UP + .05, 1), (delay + HOLD, 1), (life, 0)]

    def old_width(t, t0, v0, t1, v1):
        """예전 가로 곡선의 (값, 기울기). 키 사이를 부드럽게 잇는 유니티 곡선은 smoothstep 과 같다."""
        u = (t - t0) / (t1 - t0)
        return v0 + (v1 - v0) * u * u * (3 - 2 * u), (v1 - v0) * 6 * u * (1 - u) / (t1 - t0)

    rise, sink = delay + .03, life - .05                                # 이 두 시각 사이는 예전 곡선 그대로
    up_v, up_s = old_width(rise, delay, .5, delay + UP, 1)
    down_v, down_s = old_width(sink, delay + HOLD, 1, life, .2)
    sxz = head + [(delay, 0), (rise, up_v, up_s, up_s), (delay + UP, 1), (delay + HOLD, 1), (sink, down_v, down_s, down_s), (life, 0)]
    # 유니티 곡선의 시각은 수명 대비 0~1 이라 시각은 나누고 기울기는 곱한다.
    return [(k[0] / life, k[1]) + tuple(s * life for s in k[2:]) for k in sy], [(k[0] / life, k[1]) + tuple(s * life for s in k[2:]) for k in sxz]


class Spin(list):
    peaks = ()


def thorn_spin(delay, life):
    """
    찌르기 회전. 유니티의 「수명에 따른 회전」은 각도가 아니라 1초에 도는 각(라디안)을 받는다.
    20도를 부드럽게 도는 각도 곡선(smoothstep)의 빠르기는 위로 볼록한 포물선이고, 최고 빠르기 = 1.5 × 각도 ÷ 시간이다.
    """
    a, w = (delay + UP) / life, JAB / life
    peak = 1.5 * np.radians(LEAN1 - LEAN0) / JAB
    keys = Spin([(0, 0), (a, 0, 0, 4 * peak / w), (a + w, 0, -4 * peak / w, 0), (1, 0)])
    keys.peaks = (peak,)
    return keys


# ───────────────────────── 모델 파일 ─────────────────────────
def thorn_mesh():
    """vine_mesh 의 가시(D)를 삼각형으로 펴고, 바깥을 향하는 부드러운 법선을 계산한다."""
    m = VM.build('D')
    v, uv = np.array(m.v), np.array(m.uv)
    tri = np.array([t for q in m.f for t in ((q[0], q[1], q[2]), (q[0], q[2], q[3]))])
    fn = np.cross(v[tri[:, 1]] - v[tri[:, 0]], v[tri[:, 2]] - v[tri[:, 0]])
    ring = v.reshape(-1, 6, 3)[:, :5].mean(1).repeat(6, 0)              # 각 꼭짓점 높이의 줄기 중심
    out = ((v[tri].mean(1) - ring[tri].mean(1)) * fn).sum(1)
    if out.sum() < 0:                                                   # 유니티는 시계 방향이 앞면 → 바깥이 앞면이 되게 뒤집는다
        tri, fn = tri[:, ::-1], -fn
    n = np.zeros_like(v)
    for k in range(3):
        np.add.at(n, tri[:, k], fn)
    for i in range(0, len(v), 6):                                       # 텍스처 이음새(첫 점 · 끝 점은 같은 자리)의 법선을 합친다
        n[i] = n[i + 5] = n[i] + n[i + 5]
    return v, n / np.linalg.norm(n, axis=1, keepdims=True), uv, tri


def base_position(yaw, ring):
    """가시 밑동 위치. 가시는 자기 +Z 쪽으로 찌르므로 유닛 중심의 반대편에 세운다."""
    a = np.radians(yaw)
    return np.array([-ring * np.sin(a), 0, -ring * np.cos(a)])


def holes_mesh():
    """가시 밑동 6곳에 놓는 납작한 네모 판. 바닥과 겹쳐 깜빡이지 않게 1cm 띄우고 서로도 조금씩 어긋나게 한다."""
    v, uv, tri = [], [], []
    for i, (yaw, ring, _, _) in enumerate(THORNS):
        c, r = base_position(yaw, ring) + [0, .010 + .0005 * i, 0], i * 1.9
        for x, z in ((-1, -1), (-1, 1), (1, 1), (1, -1)):
            dx, dz = x * HOLE / 2, z * HOLE / 2
            v.append(c + [dx * np.cos(r) + dz * np.sin(r), 0, -dx * np.sin(r) + dz * np.cos(r)])
            uv.append(((x + 1) / 2, (z + 1) / 2))
        tri += [(4 * i, 4 * i + 1, 4 * i + 2), (4 * i, 4 * i + 2, 4 * i + 3)]
    return np.array(v), np.tile([0., 1, 0], (len(v), 1)), np.array(uv), np.array(tri)


def write_mesh(path, v, n, uv, tri):
    lo, hi = v.min(0), v.max(0)
    box = ['{x: %s, y: %s, z: %s}' % tuple(map(g, q)) for q in ((lo + hi) / 2, (hi - lo) / 2)]
    t = read(T_MESH)

    def sub(pat, rep, count=1):
        nonlocal t
        t, k = re.subn(pat, lambda m: m[1] + rep, t)
        assert k == count, (pat, k)

    data = b''.join(struct.pack('<8f', *a, *b, *c) for a, b, c in zip(v, n, uv))
    sub(r'(m_Name: ).*', os.path.basename(path)[:-6])
    sub(r'(indexCount: ).*', str(tri.size)); sub(r'(    vertexCount: ).*', str(len(v))); sub(r'(m_VertexCount: ).*', str(len(v)))
    sub(r'(m_Center: ).*', box[0], 2); sub(r'(m_Extent: ).*', box[1], 2)
    sub(r'(m_IndexBuffer: ).*', tri.astype('<u2').tobytes().hex())
    sub(r'(m_DataSize: ).*', str(len(data))); sub(r'(_typelessdata: ).*', data.hex())
    write(path, t); native_meta(path, 4300000)


# ───────────────────────── 프리팹 ─────────────────────────
def template_system():
    """운석 프리팹의 Flash_Ground(가장 단순한 1회성 파티클) 항목을 틀로 꺼낸다."""
    docs = documents(T_PREFAB)
    go = next(re.match(r'--- !u!1 &(\d+)', d)[1] for d in docs if 'm_Name: Flash_Ground' in d)
    return next(d for d in docs if d.startswith('--- !u!198') and f'm_GameObject: {{fileID: {go}}}' in d)


def template_renderer():
    return next(d for d in documents(T_RENDER) if d.startswith('--- !u!199') and 'm_RenderMode: 4' in d)


class Layer:
    """오브젝트 1개 = 이름 · 위치 · 회전 · 파티클 · 그리기 설정"""

    def __init__(self, name, pos=(0, 0, 0), euler_yx=(0, 0), life=DUR, count=1):
        self.name, self.pos, self.euler = name, pos, euler_yx
        self.ps, self.rd = Block(template_system()), Block(template_renderer())
        b = self.ps
        b.lines[0] = f'--- !u!198 &{fid(name + "/ps")}'
        b.set('m_GameObject', f'{{fileID: {fid(name)}}}')
        b.set('lengthInSec', g(DUR)); b.set('looping', 0); b.set('stopAction', 0); b.set('scalingMode', 0)
        b.set('InitialModule.maxNumParticles', count)
        set_const(b, 'InitialModule.startLifetime', life); set_const(b, 'InitialModule.startSpeed', 0)
        set_const(b, 'InitialModule.startRotation', 0)
        self.life = life
        i, j, _ = b.find('EmissionModule.m_Bursts')                     # 0초에 count 개를 한꺼번에
        k = next(x for x in range(i, j) if b.lines[x].strip().startswith('scalar:'))
        b.lines[k] = b.lines[k].split(':')[0] + f': {count}'
        b.lines[k + 1] = b.lines[k + 1].split(':')[0] + f': {count}'
        b.set('ColorModule.enabled', 0)
        r = self.rd
        r.lines[0] = f'--- !u!199 &{fid(name + "/rd")}'
        r.set('m_GameObject', f'{{fileID: {fid(name)}}}')

    def draw(self, material, mesh=None):
        i, _, _ = self.rd.find('m_Materials')
        self.rd.lines[i + 1] = f'  - {{fileID: 2100000, guid: {material}, type: 2}}'
        if mesh:                                                        # 모델을 프리팹 방향 그대로(Local) 그린다
            self.rd.set('m_RenderMode', 4); self.rd.set('m_RenderAlignment', 2)
            self.rd.set('m_Mesh', f'{{fileID: 4300000, guid: {guid(mesh)}, type: 2}}')
        else:                                                           # 카메라를 보는 납작한 그림(Billboard)
            self.rd.set('m_RenderMode', 0); self.rd.set('m_RenderAlignment', 0); self.rd.set('m_Mesh', '{fileID: 0}')

    def spray(self, y_radius, angle):
        """가시 고리 위에서 위쪽으로 퍼지며 튀는 방출 모양(원뿔을 위로 눕힌다). 두께 0 = 고리 가장자리에서만"""
        b = self.ps
        b.set('ShapeModule.enabled', 1); b.set('ShapeModule.type', 4); b.set('ShapeModule.angle', g(angle))
        b.set('ShapeModule.radiusThickness', 0); b.set('ShapeModule.radius.value', g(y_radius))
        b.set('ShapeModule.m_Rotation', '{x: -90, y: 0, z: 0}')

    def text(self, children=()):
        y, x = np.radians(self.euler[0]) / 2, np.radians(self.euler[1]) / 2       # 회전 = Y(방향) 다음에 X(기울기)
        q = (np.cos(y) * np.sin(x), np.sin(y) * np.cos(x), -np.sin(y) * np.sin(x), np.cos(y) * np.cos(x))
        none = ''.join(f'  {k}: {{fileID: 0}}\n' for k in ('m_CorrespondingSourceObject', 'm_PrefabInstance', 'm_PrefabAsset'))
        me, tr = fid(self.name), fid(self.name + '/tr')
        kids = '\n' + '\n'.join(f'  - {{fileID: {fid(c.name + "/tr")}}}' for c in children) if children else ' []'
        father = 0 if children else fid(ROOT_NAME + '/tr')
        return (f'--- !u!1 &{me}\nGameObject:\n  m_ObjectHideFlags: 0\n{none}  serializedVersion: 6\n  m_Component:\n'
                f'  - component: {{fileID: {tr}}}\n  - component: {{fileID: {fid(self.name + "/ps")}}}\n  - component: {{fileID: {fid(self.name + "/rd")}}}\n'
                f'  m_Layer: 0\n  m_Name: {self.name}\n  m_TagString: Untagged\n  m_Icon: {{fileID: 0}}\n  m_NavMeshLayer: 0\n'
                f'  m_StaticEditorFlags: 0\n  m_IsActive: 1\n'
                f'--- !u!4 &{tr}\nTransform:\n  m_ObjectHideFlags: 0\n{none}  m_GameObject: {{fileID: {me}}}\n  serializedVersion: 2\n'
                '  m_LocalRotation: {x: %s, y: %s, z: %s, w: %s}\n' % tuple(map(g, q))
                + '  m_LocalPosition: {x: %s, y: %s, z: %s}\n' % tuple(map(g, self.pos))
                + f'  m_LocalScale: {{x: 1, y: 1, z: 1}}\n  m_ConstrainProportionsScale: 0\n  m_Children:{kids}\n  m_Father: {{fileID: {father}}}\n'
                + f'  m_LocalEulerAnglesHint: {{x: {g(self.euler[1])}, y: {g(self.euler[0])}, z: 0}}\n'
                + self.ps.text() + self.rd.text())


ROOT_NAME = 'vfx_vinetower_attack'


def build_layers():
    # 루트 = 밑동 흙자국. 루트에 파티클이 있어야 게임이 자식까지 묶어 「끝났는지」를 안다(계획 K-5).
    root = Layer(ROOT_NAME, life=DUR)
    set_const(root.ps, 'InitialModule.startSize', 1)
    set_color(root.ps, 'InitialModule.startColor', (66, 44, 26))
    set_alpha(root.ps, [(0, 0), (.04 / DUR, .9), (.64, .9), (1, 0)])
    root.draw(M_SCORCH, F_HOLES)
    layers = [root]
    for i, (yaw, ring, height, delay) in enumerate(THORNS):
        life = delay + END
        t = Layer(f'Thorn_{i + 1}', base_position(yaw, ring), (yaw, LEAN0), life)
        set_const(t.ps, 'InitialModule.startSize', height)               # 모델 높이가 1이라 시작 크기 = 가시 높이
        set_color(t.ps, 'InitialModule.startColor', (255, 255, 255))
        sy, sxz = thorn_size(delay, life)
        t.ps.set('SizeModule.enabled', 1); t.ps.set('SizeModule.separateAxes', 1)
        set_curve(t.ps, 'SizeModule.curve', sxz); set_curve(t.ps, 'SizeModule.y', sy); set_curve(t.ps, 'SizeModule.z', sxz)
        t.ps.set('RotationModule.enabled', 1); t.ps.set('RotationModule.separateAxes', 1)
        set_curve(t.ps, 'RotationModule.x', thorn_spin(delay, life))
        set_const(t.ps, 'RotationModule.y', 0); set_const(t.ps, 'RotationModule.curve', 0)
        t.draw(guid(F_MAT), F_MESH)
        layers.append(t)
    clod = Layer('Dirt_Clods', (0, .02, 0), life=.45, count=6)           # 흙덩이: 위로 튀었다가 떨어진다
    set_range(clod.ps, 'InitialModule.startLifetime', .28, .45); set_range(clod.ps, 'InitialModule.startSpeed', .85, 1.6)
    set_range(clod.ps, 'InitialModule.startSize', .02, .036); set_const(clod.ps, 'InitialModule.gravityModifier', .73)
    set_color(clod.ps, 'InitialModule.startColor', (120, 82, 48)); set_alpha(clod.ps, [(0, 1), (.75, 1), (1, 0)])
    clod.spray(.19, 10); clod.draw(M_GRAIN)
    puff = Layer('Dust_Puffs', (0, .05, 0), life=.47, count=6)           # 흙먼지: 커지면서 옅어진다
    set_range(puff.ps, 'InitialModule.startLifetime', .30, .47); set_range(puff.ps, 'InitialModule.startSpeed', .25, .45)
    set_range(puff.ps, 'InitialModule.startSize', .10, .15); set_range(puff.ps, 'InitialModule.startRotation', 0, 2 * np.pi)
    set_color(puff.ps, 'InitialModule.startColor', (150, 112, 72)); set_alpha(puff.ps, [(0, .75), (.5, .33), (1, 0)])
    puff.ps.set('SizeModule.enabled', 1); set_curve(puff.ps, 'SizeModule.curve', [(0, .4), (1, 1)])
    puff.spray(.19, 35); puff.draw(M_PUFF)
    return layers + [clod, puff]


def main():
    write_mesh(F_MESH, *thorn_mesh())
    write_mesh(F_HOLES, *holes_mesh())
    VM.texture('D').save(os.path.join(ROOT, F_TEX))
    write(F_TEX + '.meta', re.sub(r'(?m)^guid: .*', 'guid: ' + guid(F_TEX), read(T_TEX_META)))
    # 재질: 대포알 재질과 같은 셰이더(빛을 받는 불투명 파티클). 금속 느낌을 없애고 가시 텍스처를 넣는다.
    m = read(T_MAT)
    for a, b in ((r'm_Name: Mat_VFX_Cannonball', 'm_Name: Mat_VFX_VineTower_Vine'), (r'c51cec33c94f2e84aaccdee7be80105a', guid(F_TEX)),
                 (r'- _Metallic: .*', '- _Metallic: 0'), (r'- _Smoothness: .*', '- _Smoothness: 0.2'),
                 (r'- _BaseColor: .*', '- _BaseColor: {r: 1, g: 1, b: 1, a: 1}'), (r'- _Color: .*', '- _Color: {r: 1, g: 1, b: 1, a: 1}')):
        m, k = re.subn(a, b, m)
        assert k == 1, a
    write(F_MAT, m); native_meta(F_MAT, 2100000)
    layers = build_layers()
    write(F_PREFAB, '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n' + layers[0].text(layers[1:]) + ''.join(x.text() for x in layers[1:]))
    write(F_PREFAB + '.meta', f'fileFormatVersion: 2\nguid: {guid(F_PREFAB)}\nPrefabImporter:\n  externalObjects: {{}}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
    s = read(T_PRESET)
    for a, b in ((r'm_Name: EffectPreset_RuneSpire_Attack', 'm_Name: EffectPreset_VineTower_Attack'),
                 (r'_vfxPrefab: .*', f'_vfxPrefab: {{fileID: {fid(ROOT_NAME)}, guid: {guid(F_PREFAB)}, type: 3}}'),
                 (r'_localPositionOffset: .*', '_localPositionOffset: {x: 0, y: 0, z: 0}')):
        s, k = re.subn(a, b, s)
        assert k == 1, a
    write(F_PRESET, s); native_meta(F_PRESET, 11400000)
    print('BuildingEffectConfig 덩굴 탑 행의 launchPreset guid =', guid(F_PRESET))
    for x in layers:
        print(f'  {x.name:22} 끝나는 시각 {x.life:.2f}초')


if __name__ == '__main__':
    main()

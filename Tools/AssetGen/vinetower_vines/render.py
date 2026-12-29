# -*- coding: utf-8 -*-
"""
render.py — (1) 덩굴 모델을 FBX · PNG 로 저장하고, (2) 게임 카메라 각도로 미리보기 장면을 한 장씩 그린다.

실행 방법 (저장소 루트에서. Windows 는 `python`, macOS/Linux 는 환경에 따라 `python3`):
  python Tools/AssetGen/vinetower_vines/render.py --export assetgen_out/vines
      → mesh_vfx_vinetower_vine_a/b/c.fbx + tex_vfx_vinetower_vine_a/b/c.png
  python Tools/AssetGen/vinetower_vines/render.py --repo . --out assetgen_out/frames --var A --frames 0:48 --size 480 --samples 12
      → A_000.png ~ A_047.png (1초 60장 기준). 끝낸 뒤 compose.py 로 GIF · MP4 · 비교 그림을 만든다.
  옵션: --unit SpearMan|BearGuard|LittleKnight (맞는 유닛)

의존성: bpy(Blender 의 Python 판 — `python -m pip install bpy`, Blender 프로그램은 필요 없음) · numpy · Pillow

주의:
  - 저장소 Assets/ 에 바로 쓰지 않는다. 확인한 뒤 필요한 파일만 Assets/_Project/Art/VFX/VineTower/ 로 옮긴다(이미 있는 .meta 는 그대로 둔다).
  - 미리보기는 Unity 화면이 아니다. 재질과 조명이 달라 색 · 밝기 · 그림자는 Unity 에서 다시 봐야 한다.
  - FBX 는 axis_forward='Z' 로 저장한다. Blender 와 Unity 는 좌우가 반대인 좌표를 써서, 기본값('-Z')으로 저장하면
    Unity 에서 덩굴이 반 바퀴 돌아가 유닛 반대쪽으로 굽는다.
"""
import argparse, math, os, sys
import numpy as np
import bpy
from mathutils import Matrix, Vector, Euler
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import vine_mesh as VM, motion as MO

ap = argparse.ArgumentParser()
for k, d in dict(repo='', out='', var='A', frames='0:48', view='close', unit='SpearMan', size='540', samples='20', fps='60', export='', team='red').items():
    ap.add_argument('--' + k, default=d)
a = ap.parse_args()
U2B = Matrix(((1, 0, 0, 0), (0, 0, 1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))      # Unity → Blender 축
u2b = lambda p: Vector((p[0], p[2], p[1]))


def vine_object(kind, texdir):
    m = VM.build(kind)
    me = bpy.data.meshes.new('mesh_vfx_vinetower_vine_' + kind.lower())
    # 축을 맞바꾸면 앞뒤가 뒤집히므로 면 순서를 되돌린다
    me.from_pydata([u2b(p) for p in m.v], [], [q[::-1] for q in m.f])
    uv = me.uv_layers.new(name='UVMap')
    for l in me.loops:
        uv.data[l.index].uv = m.uv[l.vertex_index]
    for p, s in zip(me.polygons, m.smooth):
        p.use_smooth = s
    me.update()
    path = os.path.join(texdir, f'tex_vfx_vinetower_vine_{kind.lower()}.png')
    VM.texture(kind).save(path)
    me.materials.append(mat_tex('vine' + kind, path, .75))
    o = bpy.data.objects.new(me.name, me)
    bpy.context.scene.collection.objects.link(o)
    return o, m


def nodes(name):
    m = bpy.data.materials.new(name); m.use_nodes = True
    n = m.node_tree.nodes; n.clear()
    return m, n, m.node_tree.links, n.new('ShaderNodeOutputMaterial')


def mat_tex(name, path, rough=.7, gain=1.0):
    m, n, l, out = nodes(name)
    b = n.new('ShaderNodeBsdfPrincipled'); b.inputs['Roughness'].default_value = rough
    b.inputs['Specular IOR Level'].default_value = .2
    t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.abspath(path))
    l.new(t.outputs['Color'], b.inputs['Base Color']); l.new(b.outputs[0], out.inputs[0])
    return m


def mat_flat(name, rgb):
    m, n, l, out = nodes(name)
    b = n.new('ShaderNodeBsdfPrincipled'); b.inputs['Roughness'].default_value = .9
    b.inputs['Specular IOR Level'].default_value = .1
    b.inputs['Base Color'].default_value = (*[(c / 255) ** 2.2 for c in rgb], 1); l.new(b.outputs[0], out.inputs[0])
    return m


def mat_alpha(name, path, rgb):
    """알파 텍스처 × 물체 색 알파 — 투명 파티클"""
    m, n, l, out = nodes(name)
    t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.abspath(path))
    oi = n.new('ShaderNodeObjectInfo'); mu = n.new('ShaderNodeMath'); mu.operation = 'MULTIPLY'
    d = n.new('ShaderNodeBsdfDiffuse'); d.inputs[0].default_value = (*[(c / 255) ** 2.2 for c in rgb], 1)
    tr = n.new('ShaderNodeBsdfTransparent'); mx = n.new('ShaderNodeMixShader')
    l.new(t.outputs['Alpha'], mu.inputs[0]); l.new(oi.outputs['Alpha'], mu.inputs[1])
    l.new(mu.outputs[0], mx.inputs[0]); l.new(tr.outputs[0], mx.inputs[1]); l.new(d.outputs[0], mx.inputs[2]); l.new(mx.outputs[0], out.inputs[0])
    return m


def link(name, me):
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o


def import_fbx(path, tex, height=None, width=None, pos=(0, 0, 0), yaw=0):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    bpy.context.scene.frame_set(8); bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    m = mat_tex(os.path.basename(path), tex, .7)
    vs, fs, uvs = [], [], []
    for o in new:
        if o.type != 'MESH':
            continue
        e = o.evaluated_get(dg); me = bpy.data.meshes.new_from_object(e); me.transform(e.matrix_world)
        q = link('baked', me); me.materials.clear(); me.materials.append(m); vs.append(q)
    for o in new:
        bpy.data.objects.remove(o)
    P = np.array([v.co for q in vs for v in q.data.vertices]); lo, hi = P.min(0), P.max(0)
    s = height / (hi[2] - lo[2]) if height else width / max(hi[0] - lo[0], hi[1] - lo[1])
    c = Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]))
    for q in vs:
        q.matrix_world = Matrix.Translation(u2b(pos)) @ Matrix.Rotation(math.radians(yaw), 4, 'Z') @ Matrix.Scale(s, 4) @ Matrix.Translation(-c)


def setup():
    sc = bpy.context.scene
    R = a.repo + '/Assets/_Project/'
    top = {c: mat_flat('top' + c, v) for c, v in dict(g=(150, 144, 137), r=(170, 72, 66), b=(72, 104, 172)).items()}
    edge = mat_flat('edge', (52, 50, 48))
    hexv = [(.5 * math.cos(math.radians(60 * k)), .5 * math.sin(math.radians(60 * k))) for k in range(6)]
    def hexm(s, z0, z1, mt):
        me = bpy.data.meshes.new('hex')
        me.from_pydata([(x * s, y * s, z) for z in (z0, z1) for x, y in hexv], [],
                       [tuple(range(6, 12))] + [(k, (k + 1) % 6, 6 + (k + 1) % 6, 6 + k) for k in range(6)])
        me.materials.append(mt); return me
    E_ = hexm(1, -.1, -.002, edge); T_ = {c: hexm(.955, -.05, 0, top[c]) for c in top}
    N = 4 if a.view == 'close' else 14
    for i in range(-N, N + 1):
        for j in range(-N - 6, N + 7):
            x, y = .75 * i, .866 * j + (.433 if i % 2 else 0)
            c = 'r' if a.team == 'red' and (y > -.3 and abs(x) < 1.6 and not (x < -.4 and y < 0)) else ('b' if x < -.4 and y < 0 else 'g')
            for me in (E_, T_[c]):
                link('t', me).location = (x, y, 0)
    # 탑 모델: 프리팹 배율(30 × FBX cm)에서 가로 약 0.56
    import_fbx(R + 'Models/Buildings/Transcendence/VineTower.fbx',
               R + 'Texture/Buildings/Transcendence/VineTower/VineTower/tex_vinetower_blue_base.png', width=.56 * 1.0, pos=(-.75, 0, -.433), yaw=0)
    H = dict(SpearMan=('Human', .422, 'tex_spearman_red_base'), BearGuard=('Transcendence', .53, 'tex_bearguard_base_red'), LittleKnight=('Human', .334, 'tex_littleknight_red_base'))[a.unit]
    import_fbx(R + f'Models/Units/{H[0]}/{a.unit}/{a.unit}.fbx', R + f'Texture/Units/{H[0]}/{a.unit}/{H[2]}.png', height=H[1], yaw=-20)
    # 카메라 · 조명 (Game 씬 값)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.rotation_euler = (math.radians(35), 0, 0)
    look = Vector((-.10, .10, .12)) if a.view == 'close' else Vector((0, -.4, 0))
    cam.location = look - Vector((0, math.cos(math.radians(55)), -math.sin(math.radians(55)))) * 12
    cam.data.clip_end = 60
    w = int(a.size); sc.render.resolution_x = w; sc.render.resolution_y = w
    cam.data.ortho_scale = 1.75 if a.view == 'close' else w / (2340 / 14)     # real = 기본 줌(7) 실제 픽셀 크기
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(sun)
    p, y = math.radians(50), math.radians(-30)
    d = Vector((math.sin(y) * math.cos(p), math.cos(y) * math.cos(p), -math.sin(p)))
    sun.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler(); sun.data.energy = 2.7; sun.data.color = (1, .97, .92); sun.data.angle = .02
    wd = bpy.data.worlds.new('w'); sc.world = wd; wd.use_nodes = True
    wd.node_tree.nodes['Background'].inputs[0].default_value = (.62, .68, .8, 1); wd.node_tree.nodes['Background'].inputs[1].default_value = .55
    sc.view_settings.view_transform = 'Standard'
    sc.render.engine = 'CYCLES'; c = sc.cycles
    c.samples = int(a.samples); c.use_denoising = True; c.max_bounces = 3; c.transparent_max_bounces = 24; c.use_adaptive_sampling = True
    sc.render.use_persistent_data = True; sc.render.threads_mode = 'FIXED'; sc.render.threads = 1
    sc.render.image_settings.file_format = 'PNG'


def main():
    if a.export:
        os.makedirs(a.export, exist_ok=True)
        for k in 'ABC':
            bpy.ops.wm.read_factory_settings(use_empty=True)
            o, m = vine_object(k, a.export)
            bpy.ops.object.select_all(action='DESELECT'); o.select_set(True)
            bpy.ops.export_scene.fbx(filepath=f'{a.export}/{o.name}.fbx', use_selection=True, bake_space_transform=True,
                                     axis_forward='Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL', bake_anim=False, path_mode='STRIP', mesh_smooth_type='FACE')
            print(o.name, m.tris)
        return
    os.makedirs(a.out, exist_ok=True); a.out = os.path.abspath(a.out); a.repo = os.path.abspath(a.repo)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    setup()
    sc = bpy.context.scene; art = a.repo + '/Assets/_Project/Art/VFX/'
    src, _ = vine_object(a.var, a.out)
    vines = [src] + [link('v', src.data) for _ in MO.VARIANTS[a.var]['vines'][1:]]
    q = bpy.data.meshes.new('quad'); q.from_pydata([(-.5, -.5, 0), (.5, -.5, 0), (.5, .5, 0), (-.5, .5, 0)], [], [(0, 1, 2, 3)])
    uv = q.uv_layers.new()
    for l, c in zip(uv.data, [(0, 0), (1, 0), (1, 1), (0, 1)]):
        l.uv = c
    qp = q.copy(); q.materials.append(mat_alpha('puff', art + 'ZoneSkills/tex_vfx_smoke_puff.png', (150, 112, 72)))
    qp.materials.append(mat_alpha('patch', art + 'Meteor/vfx_meteor_scorch.png', (66, 44, 26)))
    clod = bpy.data.meshes.new('clod')
    g = (1 + 5 ** .5) / 2
    clod.from_pydata([Vector(p).normalized() * (.8 + .2 * (i % 3)) * .5 for i, p in enumerate([(-1, g, 0), (1, g, 0), (-1, -g, 0), (1, -g, 0), (0, -1, g), (0, 1, g), (0, -1, -g), (0, 1, -g), (g, 0, -1), (g, 0, 1), (-g, 0, -1), (-g, 0, 1)])], [],
                     [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)])
    clod.materials.append(mat_flat('clod', (120, 82, 48)))
    puffs = [link('p', q) for _ in range(24)]; clods = [link('c', clod) for _ in range(14)]
    pats = [link('s', qp) for _ in vines]
    cr = sc.camera.rotation_euler.to_matrix().to_4x4()
    f = a.frames.split(':'); fr = range(int(f[0]), int(f[1]), int(f[2]) if len(f) > 2 else 1)
    for i in fr:
        t = i / float(a.fps)
        for k, o in enumerate(vines):
            s = MO.vine_state(a.var, k, t)
            yaw = math.radians(s['yaw']); base = (-s['ring'] * math.sin(yaw), 0, -s['ring'] * math.cos(yaw))
            # Unity: R = Ry(yaw) · Ry(twist) · Rx(tilt), 크기 먼저. 왼손 좌표 회전행렬을 그대로 쓰고 축만 바꾼다
            def ry(q): c_, s_ = math.cos(q), math.sin(q); return Matrix(((c_, 0, s_, 0), (0, 1, 0, 0), (-s_, 0, c_, 0), (0, 0, 0, 1)))
            def rx(q): c_, s_ = math.cos(q), math.sin(q); return Matrix(((1, 0, 0, 0), (0, c_, -s_, 0), (0, s_, c_, 0), (0, 0, 0, 1)))
            M = Matrix.Translation(base) @ ry(yaw) @ ry(math.radians(s['twist'])) @ rx(math.radians(s['tilt'])) @ Matrix.Diagonal((s['sxz'] * s['scale'], max(s['sy'], 1e-4) * s['scale'], s['sxz'] * s['scale'], 1))
            o.matrix_world = U2B @ M @ U2B; o.hide_render = s['sy'] < .01
            al = MO.patch(t); b = u2b(base)
            pats[k].matrix_world = Matrix.Translation(b + Vector((0, 0, .004 + .001 * k))) @ Matrix.Rotation(k * 1.9, 4, 'Z') @ Matrix.Scale(.34 * (.7 + .3 * min(1, t / .06)), 4)
            pats[k].color = (1, 1, 1, al); pats[k].hide_render = al < .01
        P, C = MO.dirt(a.var, t)
        for k, o in enumerate(puffs):
            o.hide_render = k >= len(P)
            if k < len(P):
                p, s, al, r = P[k]; o.matrix_world = Matrix.Translation(u2b(p)) @ cr @ Matrix.Rotation(math.radians(r), 4, 'Z') @ Matrix.Scale(s, 4); o.color = (1, 1, 1, al)
        for k, o in enumerate(clods):
            o.hide_render = k >= len(C)
            if k < len(C):
                p, s, r = C[k]; o.matrix_world = Matrix.Translation(u2b(p)) @ Euler([math.radians(x) for x in r]).to_matrix().to_4x4() @ Matrix.Scale(s, 4)
        sc.render.filepath = f'{a.out}/{a.var}_{i:03d}.png'
        bpy.ops.render.render(write_still=True)


main()

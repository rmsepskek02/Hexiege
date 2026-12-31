# -*- coding: utf-8 -*-
"""
make_appicon_fox.py — Android 앱 아이콘 4장(여우 마법사)을 게임 3D 모델로 만드는 스크립트.

그림 내용: 주황 배경 위 금테 보라 육각판, 그 앞에 여우 마법사 상반신.

만드는 파일(모두 1024 × 1024, 이름은 make_appicon.py 와 같다):
  - icon_app_adaptive_bg.png : 적응형 배경 레이어. 그라데이션 + 육각판. 불투명 RGB.
  - icon_app_adaptive_fg.png : 적응형 전경 레이어. 여우와 여우 그림자. 바깥은 투명.
  - icon_app_legacy.png      : 안드로이드 7.1 이하용 네모 한 장. 불투명 RGB.
  - icon_app_round.png       : 안드로이드 7.1 원형용 한 장. 원 바깥은 투명.

초보자를 위한 기본 개념:
  - 폰은 적응형 아이콘 108칸 가운데 72칸만 보여 주고, 기기마다 원 · 둥근 네모로 자른다.
    그래서 이 스크립트는 화면 폭을 108칸으로 놓고, 얼굴 · 모자 · 육각판을 가운데 66칸 원 근처에 둔다.
  - 여우 모델은 걷는 동작의 한 순간을 굳혀 source/fox_magician_pose.npz 에 넣어 두었다
    (v = 점 위치, t = 삼각형, u = 그림 좌표 / 0 = 몸, 1 = 지팡이). Unity 좌표(위쪽이 y)다.
  - 색 그림은 프로젝트의 파랑 팀 텍스처를 그대로 읽는다. 파일을 고치지 않는다.

실행 방법(프로젝트 폴더에서):
  python Tools/AssetGen/appicon_fox/make_appicon_fox.py --out assetgen_out
      → 출력 폴더에 PNG 4장. 확인한 뒤 Assets/_Project/Sprites/UI/ 로 옮긴다.
        이미 있는 파일의 .meta 는 그대로 둔다(GUID 가 바뀌면 아이콘 칸 연결이 끊긴다).

의존성: Python 3.11 이상 · bpy(Blender 5.x 파이썬 모듈) · Pillow · numpy
"""
import argparse
import math
import tempfile
from pathlib import Path

import bpy
import numpy as np
from mathutils import Matrix, Vector
from PIL import Image, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
TEX = ROOT / "Assets/_Project/Texture/Units/Transcendence"

# ── 값 ──────────────────────────────────────────────
N = 1024                         # 저장 크기(px)
R = 1536                         # 그리는 크기. 가운데 72/108 을 잘라도 1024 가 되게 1.5배로 그린다
SAMPLES = 96
YAW, SIZE, FOX_Y = 192, 232, -50.5   # 여우 회전(도) · 배율 · 발 높이(108칸 기준)
HEX_R, HEX_W = 34.5, 5.0         # 육각판 중심~꼭짓점 · 테두리 폭(108칸 기준)
SKY_IN, SKY_OUT = (255, 206, 110), (214, 92, 40)   # 배경 가운데 · 바깥 색
PLATE = (.36, .17, .72)          # 육각판 보라
GOLD = (1, .74, .26)             # 테두리 금색


# ── Blender 장면 ───────────────────────────────────
def setup_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.type, cam.data.ortho_scale, cam.data.clip_end = "ORTHO", 108, 2000
    p = math.radians(4)          # 살짝 위에서 내려다본다
    d = Vector((0, -math.cos(p), math.sin(p)))
    cam.location = d * 600
    cam.rotation_euler = (-d).to_track_quat("-Z", "Y").to_euler()
    sc.view_settings.view_transform = "Standard"
    sc.render.engine = "CYCLES"
    sc.cycles.samples, sc.cycles.use_denoising, sc.cycles.max_bounces = SAMPLES, True, 5
    sc.render.film_transparent = True
    sc.render.resolution_x = sc.render.resolution_y = R
    w = bpy.data.worlds.new("w")
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (.55, .6, .85, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = .55
    sc.world = w
    return sc, cam.rotation_euler.to_matrix()


def add_light(sc, view, pos, energy, color, size):
    """화면 기준 위치(오른쪽 · 위 · 앞)에 면 조명을 두고 가운데를 비춘다."""
    lamp = bpy.data.lights.new("l", "AREA")
    lamp.energy, lamp.color, lamp.size = energy, color, size
    o = bpy.data.objects.new("l", lamp)
    sc.collection.objects.link(o)
    o.location = view @ Vector(pos)
    o.rotation_euler = (-o.location).to_track_quat("-Z", "Y").to_euler()


def plain_material(name, rgb, metal, rough):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*[x ** 2.2 for x in rgb], 1)
    b.inputs["Metallic"].default_value = metal
    b.inputs["Roughness"].default_value = rough
    return m


def texture_material(folder, name, smooth):
    """프로젝트 텍스처로 재질을 만든다. 작게 줄여도 또렷하게 채도 1.2배 · 밝기 1.15배."""
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    b = n["Principled BSDF"]
    base = n.new("ShaderNodeTexImage")
    base.image = bpy.data.images.load(str(TEX / folder / f"tex_{name}_base_blue.png"))
    hsv = n.new("ShaderNodeHueSaturation")
    hsv.inputs["Saturation"].default_value, hsv.inputs["Value"].default_value = 1.2, 1.15
    l.new(base.outputs["Color"], hsv.inputs["Color"])
    l.new(hsv.outputs["Color"], b.inputs["Base Color"])
    met = n.new("ShaderNodeTexImage")
    met.image = bpy.data.images.load(str(TEX / folder / f"tex_{name}_metallic.png"))
    met.image.colorspace_settings.name = "Non-Color"
    sep = n.new("ShaderNodeSeparateColor")
    l.new(met.outputs["Color"], sep.inputs["Color"])
    l.new(sep.outputs["Red"], b.inputs["Metallic"])
    b.inputs["Roughness"].default_value = 1 - smooth * .9
    b.inputs["Specular IOR Level"].default_value = .4
    return m


def add_fox(sc, view):
    data = np.load(HERE / "source" / "fox_magician_pose.npz")
    mats = [texture_material("FoxMagician", "foxmagician", .3), texture_material("FoxStaff", "foxstaff", .5)]
    pts = np.concatenate([data["v0"], data["v1"]])
    lo, hi = pts.min(0), pts.max(0)
    origin = np.array([(lo[0] + hi[0]) / 2, lo[1], (lo[2] + hi[2]) / 2])   # 발밑 가운데
    out = []
    for i, m in enumerate(mats):
        v = (data[f"v{i}"] - origin) * SIZE
        me = bpy.data.meshes.new("fox")
        # Unity(y 위) → Blender(z 위): y 와 z 를 바꾸고, 그래서 뒤집힌 면 방향도 되돌린다
        me.from_pydata(v[:, [0, 2, 1]].tolist(), [], data[f"t{i}"][:, ::-1].tolist())
        me.uv_layers.new().data.foreach_set("uv", data[f"u{i}"][:, ::-1].reshape(-1))
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
        me.materials.append(m)
        me.set_sharp_from_angle(angle=math.radians(50))
        o = bpy.data.objects.new("fox", me)
        o.rotation_euler = (0, 0, math.radians(YAW))
        o.location = view @ Vector((0, FOX_Y, 0))
        sc.collection.objects.link(o)
        out.append(o)
    return out


def hexagon(r):
    return [(r * math.cos(math.radians(90 + 60 * k)), r * math.sin(math.radians(90 + 60 * k))) for k in range(6)]


def add_solid(sc, view, loops, depth, bevel, mat, z):
    """윤곽선(바깥 + 구멍)을 두께 있는 판으로 만들어 화면과 나란히 놓는다."""
    cu = bpy.data.curves.new("c", "CURVE")
    cu.dimensions, cu.fill_mode = "2D", "BOTH"
    cu.extrude, cu.bevel_depth, cu.bevel_resolution, cu.offset = depth / 2 - bevel, bevel, 4, -bevel
    for loop in loops:
        s = cu.splines.new("POLY")
        s.points.add(len(loop) - 1)
        s.use_cyclic_u = True
        for q, (x, y) in zip(s.points, loop):
            q.co = (x, y, 0, 1)
    cu.materials.append(mat)
    o = bpy.data.objects.new("c", cu)
    sc.collection.objects.link(o)
    o.matrix_world = Matrix.Translation(view @ Vector((0, 0, z))) @ view.to_4x4()
    return o


def render(sc, path):
    sc.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    return Image.open(path).convert("RGBA")


# ── 합치기 ─────────────────────────────────────────
def gradient():
    y, x = np.mgrid[0:R, 0:R] / R
    t = np.clip(np.hypot(x - .5, y - .42) / .62, 0, 1)[..., None]
    t = t * t * (3 - 2 * t)
    a = np.array(SKY_IN) * (1 - t) + np.array(SKY_OUT) * t
    a += np.random.default_rng(1).uniform(-.5, .5, a.shape)   # 그라데이션 띠 방지. 시드 고정
    return Image.fromarray(np.clip(np.round(a), 0, 255).astype("u1")).convert("RGBA")


def with_shadow(im, dx, dy, blur, opacity):
    """그림 뒤에 부드러운 그림자를 깐다. 거리와 번짐은 한 변에 대한 비율."""
    a = im.getchannel("A").filter(ImageFilter.GaussianBlur(blur * R)).point(lambda v: int(v * opacity))
    s = Image.new("RGBA", im.size, (8, 4, 24, 0))
    s.putalpha(a)
    base = Image.new("RGBA", im.size)
    base.paste(s, (int(dx * R), int(dy * R)))
    return Image.alpha_composite(base, im)


def main():
    ap = argparse.ArgumentParser(description="여우 마법사 앱 아이콘 4장을 만든다.")
    ap.add_argument("--out", type=Path, default=Path("assetgen_out"))
    out = ap.parse_args().out
    out.mkdir(parents=True, exist_ok=True)

    sc, view = setup_scene()
    add_light(sc, view, (-70, 90, 120), 260000, (1, .95, .86), 70)
    add_light(sc, view, (80, 10, 90), 70000, (.8, .86, 1), 90)
    add_light(sc, view, (80, 60, -70), 240000, (.55, .7, 1), 40)
    add_light(sc, view, (-90, 20, -60), 150000, (.55, .7, 1), 40)
    fox = add_fox(sc, view)
    plate = [
        add_solid(sc, view, [hexagon(HEX_R), hexagon(HEX_R - HEX_W)[::-1]], 8, 1.6, plain_material("gold", GOLD, .55, .3), -60),
        add_solid(sc, view, [hexagon(HEX_R - HEX_W + .5)], 3, .5, plain_material("plate", PLATE, 0, .6), -63),
    ]
    with tempfile.TemporaryDirectory() as tmp:
        for o in plate:
            o.hide_render = True
        fg = render(sc, Path(tmp) / "fg.png")
        for o in plate:
            o.hide_render = False
        for o in fox:
            o.hide_render = True
        pl = render(sc, Path(tmp) / "plate.png")

    bg = Image.alpha_composite(gradient(), with_shadow(pl, .006, .012, .012, .55))
    fg = with_shadow(fg, .008, .014, .012, .6)
    small = lambda im: im.resize((N, N), Image.LANCZOS)
    small(bg).convert("RGB").save(out / "icon_app_adaptive_bg.png")
    small(fg).save(out / "icon_app_adaptive_fg.png")
    cut = (R - N) // 2           # 폰이 보여 주는 가운데 72/108
    full = Image.alpha_composite(bg, fg).crop((cut, cut, cut + N, cut + N)).convert("RGB")
    full.save(out / "icon_app_legacy.png")
    m = Image.new("L", (N * 4, N * 4), 0)
    ImageDraw.Draw(m).ellipse((0, 0, N * 4 - 1, N * 4 - 1), fill=255)
    rd = full.convert("RGBA")
    rd.putalpha(m.resize((N, N), Image.LANCZOS))
    rd.save(out / "icon_app_round.png")
    for p in sorted(out.glob("icon_app_*.png")):
        im = Image.open(p)
        a = np.asarray(im.convert("RGBA"))[..., 3]
        print(p.name, im.size, im.mode, "투명도", a.min(), "~", a.max())


if __name__ == "__main__":
    main()

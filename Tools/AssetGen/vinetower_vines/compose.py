# -*- coding: utf-8 -*-
"""
compose.py — render.py 가 그린 장면들을 GIF(시안별) · MP4(3안 함께) · 비교 그림 한 장으로 묶는다.

실행 방법: python Tools/AssetGen/vinetower_vines/compose.py <저장소 폴더> <장면 폴더> <출력 폴더> [gif] [video] [sheet]
  - 끝의 종류를 적지 않으면 셋 다 만든다. 한 장면 폴더에 A_000.png ~ C_047.png 가 모두 있어야 한다.
  - 비교 그림(sheet)에는 A_small.png(작은 유닛) · A_big.png(큰 유닛) 처럼 시안마다 정지 그림 2장이 더 필요하다.
    render.py 를 --unit LittleKnight / --unit BearGuard 로 한 장씩 그려 이름을 바꿔 넣는다.
의존성: Pillow · ffmpeg(video 만)
"""
import sys, os, subprocess, tempfile
from PIL import Image, ImageDraw, ImageFont
R, F, O = sys.argv[1:4]
fb = R + '/Assets/_Project/Fonts/Maplestory Bold.ttf'; fl = R + '/Assets/_Project/Fonts/Maplestory Light.ttf'
ft = lambda s, b=1: ImageFont.truetype(fb if b else fl, s)
BG, INK, SUB, ACC = (20, 21, 28), (244, 244, 240), (176, 180, 190), (150, 205, 96)
fr = lambda v, i, s=None: (lambda im: im.resize((s, s), Image.LANCZOS) if s else im)(Image.open(f'{F}/{v}_{i:03d}.png').convert('RGB'))
INFO = {
    'A': ('A안 내리꽂기', '굵은 덩굴 3개가 솟았다가 한꺼번에 내리꽂혀요', [8, 11, 18, 34], ['솟구침', '젖힘', '내리꽂힘', '들어감']),
    'B': ('B안 움켜쥐기', '꼬인 덩굴 3개가 벌어졌다가 비틀며 조여요', [9, 14, 20, 38], ['솟구침', '오므림', '조임', '들어감']),
    'C': ('C안 채찍 연타', '긴 덩굴 2개가 차례로 바닥까지 후려쳐요', [10, 17, 25, 36], ['솟구침', '첫 타격', '둘째 타격', '들어감']),
}


def gifs():
    for v, (name, desc, _, _) in INFO.items():
        W, H0 = 480, 84
        def page(i, tag):
            p = Image.new('RGB', (W, H0 + W), BG); d = ImageDraw.Draw(p)
            d.text((16, 12), name, font=ft(28), fill=INK); d.text((16, 50), desc, font=ft(18, 0), fill=SUB)
            d.text((W - 16, 18), tag, font=ft(20), fill=ACC, anchor='ra')
            p.paste(fr(v, i), (0, H0)); return p
        seq = []
        for _ in range(2):
            seq += [(page(47, '보통 속도'), 350)] + [(page(i, '보통 속도'), 33.34) for i in range(1, 48, 2)] + [(page(47, '보통 속도'), 350)]
        seq += [(page(47, '4배 느리게'), 350)] + [(page(i, '4배 느리게'), 66.7) for i in range(1, 48)] + [(page(47, '4배 느리게'), 500)]
        # 모든 프레임에 같은 팔레트를 써서 깜빡임을 막는다
        pal = Image.new('RGB', (W * 4, H0 + W))
        for k, i in enumerate((0, 10, 18, 30)): pal.paste(page(i, '4배 느리게'), (k * W, 0))
        pal = pal.quantize(255, method=Image.MEDIANCUT)
        ims = [p.quantize(palette=pal, dither=Image.Dither.NONE) for p, _ in seq]
        acc, dur = 0.0, []                      # GIF 시간은 0.01초 단위라 누적 오차를 나눠 넣는다
        for _, ms in seq:
            a = round(acc / 10); acc += ms; dur.append((round(acc / 10) - a) * 10)
        ims[0].save(f'{O}/{v}_{name[3:].replace(" ", "_")}.gif', save_all=True, append_images=ims[1:], duration=dur, loop=0, optimize=False, disposal=1)



def video():
    """3안을 위아래로 놓고 같은 시각에 함께 재생(MP4, 60fps). 보통 속도 2번 → 4배 느리게 1번."""
    W, h, top = 720, 480, 52
    H = 3 * (h + top)
    def page(i, tag):
        p = Image.new('RGB', (W, H), BG); d = ImageDraw.Draw(p)
        for r, (v, (name, desc, _, _)) in enumerate(INFO.items()):
            y = r * (h + top); d.text((16, y + 10), name, font=ft(28), fill=INK); d.text((W - 16, y + 16), tag, font=ft(20), fill=ACC, anchor='ra')
            p.paste(fr(v, i, W).crop((0, 88, W, 88 + h)), (0, y + top))
        return p.tobytes()
    ff = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', f'{W}x{H}', '-r', '60', '-i', '-',
                           '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '20', '-movflags', '+faststart', f'{O}/3안_함께보기.mp4'], stdin=subprocess.PIPE)
    N, S = '보통 속도', '4배 느리게'
    n = [page(i, N) for i in range(48)]; sl = [page(i, S) for i in range(48)]
    seq = []
    for _ in range(2): seq += [n[47]] * 24 + n[1:] + [n[47]] * 18
    seq += [sl[47]] * 24 + [x for x in sl[1:] for _ in range(4)] + [sl[47]] * 36
    for b in seq: ff.stdin.write(b)
    ff.stdin.close(); ff.wait()


def sheet():
    W, M, C = 1080, 24, 252
    H = 118 + 3 * (C + 116) + 76 + 3 * 330 + 10
    p = Image.new('RGB', (W, H), BG); d = ImageDraw.Draw(p)
    d.text((M, 22), '덩굴 방어탑 공격 이펙트 시안', font=ft(40), fill=INK)
    d.text((M, 74), '게임과 같은 카메라 각도로 그린 그림이에요. Unity 화면은 아니에요.', font=ft(22, 0), fill=SUB)
    y = 118
    for v, (name, desc, ix, st) in INFO.items():
        d.text((M, y + 8), name, font=ft(30), fill=ACC); d.text((M + 230, y + 14), desc, font=ft(22, 0), fill=INK)
        for k, i in enumerate(ix):
            x = M + k * (C + 8); p.paste(fr(v, i, C), (x, y + 50))
            d.text((x + 4, y + 54 + C), f'{st[k]} {i / 60:.2f}초', font=ft(20, 0), fill=SUB)
        y += C + 116
    d.text((M, y + 4), '크기 비교', font=ft(30), fill=ACC)
    d.text((M + 150, y + 10), '작은 유닛, 큰 유닛, 게임 기본 줌에서 보이는 크기', font=ft(22, 0), fill=INK); y += 56
    S = 280
    for v, (name, _, ix, _) in INFO.items():
        d.text((M, y + 110), name[:2], font=ft(34), fill=INK)
        for k, (im, lab) in enumerate([(Image.open(f'{F}/{v}_small.png').convert('RGB').resize((S, S), Image.LANCZOS), '작은 유닛 (LittleKnight)'),
                                       (Image.open(f'{F}/{v}_big.png').convert('RGB').resize((S, S), Image.LANCZOS), '큰 유닛 (BearGuard)'),
                                       (fr(v, ix[2], 292).crop((6, 6, 286, 286)), '기본 줌 실제 크기')]):
            x = 120 + k * (S + 24); p.paste(im, (x, y)); d.text((x + 4, y + S + 6), lab, font=ft(20, 0), fill=SUB)
        y += 330
    p.save(f'{O}/비교_3안.png')


os.makedirs(O, exist_ok=True)
want = set(sys.argv[4:]) or {'gif', 'video', 'sheet'}
for k, fn in dict(gif=gifs, video=video, sheet=sheet).items():
    if k in want: fn()

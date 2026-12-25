#!/usr/bin/env python3
# ============================================================================
# 2차 판정기 — 18_20_balancing-ai-stall-cause/Plan.md 5절 「2차」 = 06_30_balancing-race-paid-buildings/Plan.md 3-3 표 그대로.
# 결과를 보기 전에 작성(2026-12-24). 지표 · 칸 · 결론 셈은 racerun/analyze_s2.py 의 것을 그대로 옮겼다.
#   python3 -I analyze_stall2.py test                               가짜 자료 시험
#   python3 -I analyze_stall2.py real <폴더> <팔> <회귀 ok|fail>     실제 판정(폴더 = stallrun/final, 팔 = 1차에서 고른 조합 예: FA · FAE)
# 끝나는 코드: 0 = 결론을 냈다(중단 · 판단 필요 포함), 3 = 판정 거부
#
# 지난 2차 판정기와 다른 점
#   - 비교 기준 팔이 없다. 그래서 「비교하는 팔의 갱신 간격 15%」 중단 조건은 적용할 짝이 없고, 여섯 묶음의 간격 범위를 기록만 한다.
#   - 규칙 줄(RULES), 순서 파일 지문을 자료 조건에 넣었다. 재건 수와 F 동작 자료는 기록만 한다(Plan 표에서 F 동작은 1차 기준이다).
# 표가 답을 주지 않아 「판단 필요」가 되는 곳(지난번과 같음)
#   ① 중앙값이 419 ~ 420초 또는 540 ~ 541초 사이의 소수  ② 무승부 때문에 어느 종족의 승으로 보느냐에 따라 상성 칸이 달라질 때
# ============================================================================
import contextlib, io, itertools, json, os, sys, tempfile
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from stallcommon import *
PAIRS = ((H, S), (H, T), (S, T))
OK, HOLD, REDO, ASK, STOP = '통과', '보류', '재조정', '판단 필요', '중단'
LISTS = [f's2-{h}-{i}' for h in 'ab' for i in (1, 2, 3)]
wins_ = lambda G, race: sum(won(m) == race for m in G)
draws_ = lambda G: sum(m['winner'] == 'Draw' for m in G)
games = lambda D: [m for l in LISTS for r in (next(v for k, v in D.items() if k[1] == l),) for m in r['g']]

# ── 3-3 지표 ────────────────────────────────────────────────────────────────
# 아래 함수들은 「가능한 칸의 묶음」을 돌려준다. 보통 하나이고, 표가 답을 주지 않으면 여럿이다(= 판단 필요).
def two_sided(x, ok, hold):
    """양쪽으로 벗어날 수 있는 지표. ok · hold 는 (아래 끝, 위 끝), 끝값 포함. 정수 셈용."""
    return {OK} if ok[0] <= x <= ok[1] else {HOLD} if hold[0] <= x <= hold[1] else {REDO}
c_race = lambda x: two_sided(x, (72, 88), (64, 96))
c_pair = lambda x: two_sided(x, (28, 52), (24, 56))
c_low = lambda x, ok, hold: {OK} if x <= ok else {HOLD} if x <= hold else {REDO}    # 적을수록 좋은 지표
c_mid = lambda x: {OK} if x >= 132 else {HOLD} if x >= 120 else {REDO}              # 300 ~ 600초 판은 많을수록 좋다
c_blue = lambda x: {OK} if 94 <= x <= 146 else {REDO}                               # 보류 칸이 없다
def c_median(x):
    """중앙값(초). 경기 길이는 소수라서 표의 정수 칸 사이에 빈틈(419 ~ 420, 540 ~ 541)이 있다."""
    if 420 <= x <= 540: return {OK}
    if 390 <= x <= 419 or 541 <= x <= 570: return {HOLD}
    if 419 < x < 420 or 540 < x < 541: return {OK, HOLD, REDO}   # 표에 없는 값 → 반올림 등을 임의로 하지 않는다
    return {REDO}
def metrics(G):
    """(지표 이름, 값을 적은 글, 가능한 칸의 묶음) 목록"""
    o = []
    for r in RACES:
        X = [m for m in G if r in races(m)]; w = wins_(X, r)
        o.append((f'종족 승 {KO[r]}', f'{pct(w, len(X))}, 무승부 {draws_(X)}', c_race(w)))
    for a, b in PAIRS:
        X = [m for m in G if races(m) == {a, b}]; x, y = wins_(X, a), wins_(X, b)
        # 무승부가 없으면 x + y = 80 이고 구간이 대칭이라 두 종족의 칸이 늘 같다. 무승부가 있으면 달라질 수 있어 둘 다 본다.
        o.append((f'상성 {KO[a]}-{KO[b]}', f'{x} 대 {y}, 무승부 {draws_(X)}', c_pair(x) | c_pair(y)))
    d = [m['durationGameSec'] for m in G]; n = len(G)
    s, mid, l, f = sum(x < 300 for x in d), sum(300 <= x < 600 for x in d), sum(x >= 600 for x in d), sum(map(forced, G))
    o += [('300초 미만', pct(s, n), c_low(s, 36, 48)), ('300 ~ 600초', pct(mid, n), c_mid(mid)),
          ('600초 이상', pct(l, n), c_low(l, 72, 84)), ('강제 종료', pct(f, n), c_low(f, 36, 48)),
          ('중앙값', f'{st.median(d):.3f}초', c_median(st.median(d)))]
    b = sum(m['winner'] == 'Blue' for m in G)
    o.append(('Blue 승', f'{pct(b, n)}, 무승부 {draws_(G)}', c_blue(b)))
    return o
show = lambda c: next(iter(c)) if len(c) == 1 else f'{ASK}(표만으로는 {" · ".join(x for x in (OK, HOLD, REDO) if x in c)} 중 정해지지 않음)'
def conclude(cells):
    """중단이 아닐 때의 결론. 위에서부터 처음 맞는 것: 모두 통과 → 재조정 칸 없음(보류) → 재조정.
    칸이 정해지지 않은 지표가 있으면 가능한 경우를 모두 넣어 본다. 어느 경우든 결론이 같으면 그 결론, 갈리면 「판단 필요」."""
    one = lambda cs: OK if all(c == OK for c in cs) else HOLD if REDO not in cs else REDO
    r = {one(cs) for cs in itertools.product(*cells)}
    return r.pop() if len(r) == 1 else ASK

# ── 기록용 셈 ──
def race_table(out, title, groups):
    """묶음마다 종족별 승/판. groups = [(이름, 경기 목록)]"""
    out(f'\n### {title}')
    for name, G in groups:
        cell = [(wins_(G, r), sum(r in races(m) for m in G)) for r in RACES]
        out(f'{name} ({len(G)}판, 무승부 {draws_(G)}): ' + ' · '.join(f'{KO[r]} {pct(*c)}' for r, c in zip(RACES, cell)))
def scenario_records(G):
    """[(컨셉 짝, 승, 승, 무승부, 판 수)] 와 {컨셉: (승, 판 수)}. 승률의 분모에는 무승부도 들어간다(종족 승 72/160 = 45% 와 같은 셈)."""
    duel = {}; con = {}
    for m in G:
        k = tuple(sorted((m['blueScenario'], m['redScenario']))); duel.setdefault(k, []).append(m)
        for c in k: con.setdefault(c, []).append(m)
    w = lambda X, c: sum(won(m, 'Scenario') == c for m in X)
    return [(k, w(X, k[0]), w(X, k[1]), draws_(X), len(X)) for k, X in sorted(duel.items())], {c: (w(X, c), len(X)) for c, X in sorted(con.items())}
outside = lambda w, n: not n <= 4 * w <= 3 * n                  # 25 ~ 75% 밖인가(정수로 셈해 소수 오차가 없다)

# ── 보고 ────────────────────────────────────────────────────────────────────
def records(D, arm, out):
    X = rows(D, arm); G = [x[1] for x in X]
    out('\n## 기록용 — 판정에 쓰지 않음')
    race_table(out, '종족별 승률', [('전체', G)] + [(f'상성 {KO[a]}-{KO[b]}', [m for m in G if races(m) == {a, b}]) for a, b in PAIRS])
    duel, con = scenario_records(G)
    out('\n### 컨셉 대 컨셉')
    for (a, b), x, y, d, n in duel: out(f'{a} {x} 대 {y} {b} (무승부 {d}, {n}판)')
    out('\n### 컨셉별 승률(경고선 25 ~ 75% 는 표시만)')
    for c, (w, n) in con.items(): out(f'{c}: {pct(w, n)}' + (' ← 25 ~ 75% 밖' if outside(w, n) else ''))
    race_table(out, '두 묶음별', [(f's2-{h}', [x[1] for x in X if x[0][1].startswith(f's2-{h}')]) for h in 'ab'])
    race_table(out, '맵 종류별', [(k, [x[1] for x in Y]) for k, Y in split_by(X, lambda m: MTYPE[m['mapSeed']])])
    race_table(out, '중립 광산 수별', [(f'{k}개', [x[1] for x in Y]) for k, Y in split_by(X, lambda m: m['neutralMineCount'])])
    out('\n### 재건'); out('전체: ' + rebuilds(X))
    for a, b in PAIRS: out(f'{KO[a]}-{KO[b]}: ' + rebuilds([x for x in X if races(x[1]) == {a, b}]))
    w, s, n = f_action(X)
    nt, ot, _ = f_stalls(X); bad = bool(w or nt or ot)
    out(f'F 동작 자료(decide-stall1.txt 12번 기준): 골드 · 칸이 있는데 60초 넘게 재건 안 됨 {len(w)}건 · 칸이 없어 한 단계에 70초 넘게 선 팀 {len(nt)} · 그 밖의 이유로 건물 없이 60초 넘게 선 팀 {len(ot)}' + (' ← F 동작 어김: 「통과」로 하지 않고 사용자에게 알린다(decide-stall1.txt 8번)' if bad else ''))
    listing(out, w); listing(out, nt); listing(out, ot); out(stall_text(X))
    out(f'참고: 건물이 없는 업그레이드 · 연구 단계에서 끝난 팀 {len(s)} · 파괴 뒤 60초 안에 재건 줄이 없던 라인 {len(n)}'); listing(out, [v[0] for v in s])
    sv = starved(X); out(f'살아 있는 라인인데 끝까지 생산 0: {len(sv)}'); listing(out, [v[0] for v in sv])
    out('\n### 60초 구간마다 나온 유닛 수(0초부터, 진행 중 1판당)')
    for sc in con: out(f'{sc}: {bins(X, sc)}')
def report(D, arm, out=print, regress='ok'):
    conditions(D, {(arm, l): rules(arm) for l in LISTS}); out(f'## 자료 조건: 맞음(팔 {arm}, 규칙 {rules(arm)})')
    w = stops(D) + (['회귀 실패'] if regress != 'ok' else [])
    out('\n## 중단 조건:', ' / '.join(w) if w else '없음')
    if all(r['g'] for r in D.values()):
        v = {l: dt(D[arm, l]['g']) for l in LISTS}
        out('갱신 간격(기록만, 비교할 팔 없음): ' + ' · '.join(f'{l} {x:.5f}' for l, x in v.items()) + f' | 범위 {min(v.values()):.5f} ~ {max(v.values()):.5f}초, 가장 큰 값이 가장 작은 값보다 {100 * (max(v.values()) / min(v.values()) - 1):.1f}% 큼')
    if w: out('\n## 결론: 중단 — 경기 결과는 출력하지 않는다'); return STOP
    G = games(D); M = metrics(G); out('\n## 3-3 지표(240판)')
    for name, text, c in M: out(f'{name}: {text} — {show(c)}')
    out(f'무승부 합계 {draws_(G)}판(어느 쪽 승으로도 세지 않음)')
    r = conclude([c for _, _, c in M]); pick = lambda k: ', '.join(n for n, _, c in M if c == {k}) or '없음'
    out(f'\n## 결론: {r}\n재조정 칸: {pick(REDO)}\n보류 칸: {pick(HOLD)}\n정해지지 않은 칸: {", ".join(n for n, _, c in M if len(c) > 1) or "없음"}')
    records(D, arm, out); return r
def main(argv):
    try: report({(argv[2], l): load_run(argv[1], f'{argv[2]}-{l}') for l in LISTS}, argv[2], regress=argv[3]); return 0
    except Refuse as e: print('판정 거부:', e)
    except (KeyError, ValueError, TypeError) as e: print('판정 거부: 결과 파일의 형식이 다름 —', type(e).__name__, e)
    return 3

# ── 시험(가짜 자료) ─────────────────────────────────────────────────────────
def fake(first=(40, 40, 40), blue=None, short=30, long=60, force=30, med=480.0, arm='FA'):
    """모든 지표가 통과하는 가짜 자료. first = 상성 3쌍에서 앞 종족의 승 수, blue = Blue 승 수, short · long · force = 300초 미만 · 600초 이상 · 강제 종료 판 수, med = 나머지 판의 길이"""
    D = {(arm, l): fake_run(arm, l, H, 0) for l in LISTS}; G = games(D)
    for m in G: m['durationGameSec'] = med
    # 앞 종족이 k승일 때 그중 xb승을 Blue 자리에서 거두면, 그 쌍의 Blue 승 = xb + (40 - (k - xb)) 이다.
    xb = [(k + 1) // 2 for k in first]; total = lambda: sum(40 - k + 2 * x for k, x in zip(first, xb))
    while blue is not None and total() != blue:                  # Blue 승을 원하는 수에 맞춘다(한 번에 2씩 바뀐다)
        step = 1 if total() < blue else -1
        i = next(i for i in range(3) if max(0, first[i] - 40) <= xb[i] + step <= min(40, first[i])); xb[i] += step
        assert abs(total() - blue) != 1, '홀짝이 맞지 않는 Blue 승 수'
    for (a, b), k, x in zip(PAIRS, first, xb):
        pair = [m for m in G if races(m) == {a, b}]
        for side, other, n in (('Blue', 'Red', x), ('Red', 'Blue', k - x)):
            for i, m in enumerate(m for m in pair if m[side.lower() + 'Race'] == a): m['winner'] = side if i < n else other
    for i, m in enumerate(G):
        if i < short: m['durationGameSec'] = 200.0
        elif i < short + long: m['durationGameSec'] = 650.0
        if i < force: m['endReason'] = 'ForcedTiles'
    return D
def test():
    n = 0; quiet = lambda *_: None
    def ok(got, want, name):
        nonlocal n; n += 1
        assert got == want, f'시험 실패 [{name}] 기대 {want}, 실제 {got}'
    cell = lambda D, name: show(next(c for k, _, c in metrics(games(D)) if k == name))[:len(ASK)]
    def run(edit=None, out=quiet, regress='ok', arm='FA', **k):
        D = fake(arm=arm, **k); edit and edit(D); return report(finish(D), arm, out, regress)
    def says(*a, **k): L = []; r = run(*a, out=lambda *x: L.append(' '.join(map(str, x))), **k); return r, '\n'.join(L)
    def refused(edit, **k):
        try: run(edit, **k); return False
        except Refuse: return True
    # 1) 지표마다 경계값 양쪽
    for i, r in enumerate(RACES):
        for w, want in ((63, REDO), (64, HOLD), (71, HOLD), (72, OK), (88, OK), (89, HOLD), (96, HOLD), (97, REDO)):
            f = [40, 40, 40]; parts = [w // 2, w - w // 2]       # 그 종족이 낀 두 쌍에 승을 나눠 준다
            for j, (a, b) in enumerate(PAIRS):
                if r in (a, b): k = parts.pop(); f[j] = k if a == r else 80 - k
            D = fake(f); ok(wins_(games(D), r), w, f'{r} 승 수'); ok(cell(D, f'종족 승 {KO[r]}'), want, f'{r} {w}')
    for j, (a, b) in enumerate(PAIRS):
        for w, want in ((23, REDO), (24, HOLD), (27, HOLD), (28, OK), (52, OK), (53, HOLD), (56, HOLD), (57, REDO)):
            f = [40, 40, 40]; f[j] = w; ok(cell(fake(f), f'상성 {KO[a]}-{KO[b]}'), want, f'{a}-{b} {w}')
    for key, name, table in (('short', '300초 미만', ((36, OK), (37, HOLD), (48, HOLD), (49, REDO))), ('long', '600초 이상', ((72, OK), (73, HOLD), (84, HOLD), (85, REDO))),
                             ('force', '강제 종료', ((36, OK), (37, HOLD), (48, HOLD), (49, REDO)))):
        for v, want in table: ok(cell(fake(**{key: v}), name), want, f'{name} {v}')
    for v, want in ((132, OK), (131, HOLD), (120, HOLD), (119, REDO)): ok(cell(fake(short=36, long=204 - v), '300 ~ 600초'), want, f'300 ~ 600초 {v}')
    for v, want in ((389.9, REDO), (390, HOLD), (419, HOLD), (419.5, ASK), (420, OK), (540, OK), (540.5, ASK), (541, HOLD), (570, HOLD), (570.1, REDO)): ok(cell(fake(med=v), '중앙값'), want, f'중앙값 {v}')
    for v, want in ((93, REDO), (94, OK), (146, OK), (147, REDO)): ok(cell(fake((40, 40, 40 + v % 2), blue=v), 'Blue 승'), want, f'Blue {v}')
    # 길이의 끝값: 300초는 「미만」이 아니고, 600초는 「이상」이다
    D = fake(short=0, long=0)
    for m, v in zip(games(D), (299.999, 300.0, 599.999, 600.0)): m['durationGameSec'] = v
    t = {k: v for k, v, _ in metrics(games(D))}
    ok([t[k].split('/')[0] for k in ('300초 미만', '300 ~ 600초', '600초 이상')], ['1', '238', '1'], '길이 끝값')

    # 2) 결론 순서: 중단 > 통과 > 보류 > 재조정
    ok(run(), OK, '모두 통과'); ok(run(short=37), HOLD, '보류 하나'); ok(run(short=37, force=48, med=400), HOLD, '보류 여럿'); ok(run(force=49), REDO, '재조정 하나'); ok(run(short=37, force=49), REDO, '보류 + 재조정')
    bad = dict(first=(10, 70, 40), short=60, long=90, force=80); K = ('FA', 's2-a-1'); one = lambda D, **v: D[K]['g'][0].update(**v)
    ok(run(**bad), REDO, '나쁜 자료'); ok(run(lambda D: D[K].update(exit='1'), **bad), STOP, '중단이 재조정보다 먼저'); ok(run(regress='fail'), STOP, '회귀 실패')
    ok(run(med=419.5), ASK, '빈틈'); ok(run(med=540.5, short=37), ASK, '빈틈 + 보류'); ok(run(med=419.5, force=49), REDO, '빈틈이어도 재조정')
    # 3) 중단 이유와 승패 가림
    for name, f in (('종료 코드', lambda D: D[K].update(exit='2')), ('판 수', lambda D: D[K]['g'].pop()), ('묶음 없음', lambda D: D[K].update(g=[], u={})), ('오류 판', lambda D: one(D, error='x')), ('시간 초과', lambda D: one(D, winner='Timeout', endReason='Timeout')),
                    ('PAY 이상', lambda D: D[K].update(pay=[9, 1])), ('PAY 0건', lambda D: D[K].update(pay=[0, 0])), ('PAY 없음', lambda D: D[K].update(pay=[]))):
        r, s = says(f); ok(r, STOP, name); ok(any(k in s for k in ('3-3 지표', '기록용', '무승부', ' 승 ', '승률')), False, f'{name} 승패 없음')
    r, s = says(lambda D: [m.update(avgDeltaTime=.018) for m in D[K]['g']]); ok((r, '50.0% 큼' in s, 's2-a-1 0.01800' in s), (OK, True, True), '갱신 간격은 기록만')
    # 4) 자료 조건
    for k, v in (('actualMapSeed', 1), ('startingGoldUsed', 500), ('neutralMineCount', 9), ('timeScale', 4), ('specLine', 'z')): ok(refused(lambda D: D[K]['g'][3].update({k: v})), True, f'거부 {k}')
    ok(refused(lambda D: D[K]['u'].popitem()), True, '이동 기록'); ok(refused(lambda D: D.update({K: D['FA', 's2-a-2']})), True, '묶음 뒤바뀜')
    def rule(a, x, y): return lambda D: D[a, 's2-b-3']['log'].update({k: [q.replace(x, y) for q in L] for k, L in list(D[a, 's2-b-3']['log'].items())[:1]})
    ok(refused(rule('FA', 'Rules=F', 'Rules=none')), True, 'RULES 다름'); ok(refused(rule('FAEL', 'Rules=FL', 'Rules=F'), arm='FAEL'), True, 'L 이 빠짐'); ok(run(arm='FAEL'), OK, '조합 팔'); ok(run(arm='FE'), OK, 'FE 팔'); ok(refused(lambda D: D[K]['assets'].__setitem__(0, 'x')), True, '지문 다름')
    def nostall(D): r = D['FA', 's2-b-3']; r['log'].update({k: [q for q in L if not q.startswith('STEPSTALL')] for k, L in list(r['log'].items())[:1]})
    ok(refused(nostall), True, 'STEPSTALL 없음')
    def stall(a, b): return lambda D: D[K]['log'].update({k: [q.replace(a, b) for q in L] for k, L in list(D[K]['log'].items())[:1]})
    for a, b, bad in (('NoTileSec=0.0', 'NoTileSec=70.0', 0), ('NoTileSec=0.0', 'NoTileSec=70.1', 1), ('OtherSec=0.0', 'OtherSec=60.0', 0), ('OtherSec=0.0', 'OtherSec=60.1', 1), ('GoldSec=0.0', 'GoldSec=300', 0)):
        r, s = says(stall(a, b)); ok((r, 'F 동작 어김' in s), (OK, bool(bad)), '2차 기록 ' + b)
    # 5) 무승부
    def draw(D, race, pair, k):
        for m in [m for m in games(D) if races(m) == set(pair) and won(m) == race][:k]: m.update(winner='Draw', endReason='Draw')
    D = fake(force=0); draw(D, T, (H, T), 3); G = games(D); ok([wins_(G, r) for r in RACES] + [draws_(G), sum(map(forced, G))], [80, 80, 77, 3, 3], '무승부 셈')
    X = lambda **k: run(lambda D: draw(D, H, (H, T), 1), first=(46, 28, 44), **k)      # 27 대 52 + 무승부 1 → 보류 · 통과로 갈림
    ok(X(), ASK, '갈린 칸'); ok(X(short=37), HOLD, '갈려도 결론이 같으면 보류'); ok(X(short=49), REDO, '갈린 칸 + 재조정')
    # 6) 기록용
    duel, con = scenario_records(games(fake())); ok([len(duel), sum(x[4] for x in duel), sum(v[0] for v in con.values()), sum(v[1] for v in con.values())], [6, 240, 240, 480], '컨셉 합계'); ok([outside(w, 40) for w in (9, 10, 30, 31)], [True, False, False, True], '경고선')
    r, s = says(); ok(all(f'{k} (48판' in s for k in ('Canyon', 'FullyOpen', 'ObstacleOpen', 'Outer', 'ThreeLane')) and all(f'{k}개 (120판' in s for k in (2, 4)) and all(f's2-{h} (120판' in s for h in 'ab'), True, '표의 판 수')
    def reb(D): r = D[K]; m = r['g'][0]; r['log'][m['matchKey']] += [f'REBUILD Match={m["matchKey"]} T={t} Team=Red Kind=Place Line=0 Type=x Cost=1' for t in range(5)]
    r, s = says(reb); ok((r, '최대 5' in s), (OK, True), '재건 기록')
    # 7) 파일에서 읽는 흐름
    with tempfile.TemporaryDirectory(dir='/dev/shm') as d, contextlib.redirect_stdout(io.StringIO()) as b:
        for (a, l), r in fake().items():
            p = f'{d}/{a}-{l}'; open(p + '.jsonl', 'w').write('\n'.join(map(json.dumps, r['g']))); open(p + '.exit', 'w').write('0\n'); open(p + '.pay', 'w').write('100 0\n'); open(p + '.assets', 'w').write(''.join(f'{x} f{i}\n' for i, x in enumerate(r['assets'])))
            open(p + '-units.jsonl', 'w').write('\n'.join(json.dumps(dict(matchKey=k, **u)) for k, u in r['u'].items()))
            with gzip.open(p + '.key.log.gz', 'wt') as f:
                for i, m in enumerate(r['g']): f.write(f'[Balancing] Match {i + 1}/40 A(x) vs B(y) seed={m["mapSeed"]} timeScale=8\n' + ''.join('[Balancing] ' + x + '\n' for x in r['log'][m['matchKey']]))
        go = lambda: main(['real', d, 'FA', 'ok']); r1 = go(); o1 = b.getvalue(); f = f'{d}/FA-s2-a-1.jsonl'; t = open(f).read(); open(f, 'w').write(t[:-30]); r2 = go(); os.remove(f); b.truncate(0); r3 = go(); o3 = b.getvalue()
    ok((r1, f'결론: {OK}' in o1), (0, True), '파일 통과'); ok(r2, 3, '잘린 파일'); ok((r3, '결론: 중단' in o3), (0, True), '파일 없음')
    print(f'시험 {n}개 모두 통과')

if __name__ == '__main__':
    a = sys.argv[1:]
    if a == ['test']: test()
    elif a == ['test', 'show']: report(finish(fake((44, 50, 38))), 'FA')
    elif len(a) == 4 and a[0] == 'real' and a[2] in ('F', 'FA', 'FE', 'FL', 'FAE', 'FAL', 'FEL', 'FAEL') and a[3] in ('ok', 'fail'): sys.exit(main(a))
    else: sys.exit('사용: test | test show | real <폴더> <팔> <회귀 ok|fail>')

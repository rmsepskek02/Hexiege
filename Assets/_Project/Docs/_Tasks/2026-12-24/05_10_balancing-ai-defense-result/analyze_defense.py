#!/usr/bin/env python3
# ============================================================================
# analyze_defense.py — AI 수비 규칙 시험 분석 (Plan.md 3-1 ~ 3-5절을 그대로 옮긴 것)
# 본 측정을 보기 전에 작성했다(game-programmer, 2026-12-24).
#
# 쓰는 법 (모두 python3 -I):
#   analyze_defense.py test                      가짜 자료로 결론 7가지 · 판정 거부 · 경계값 시험
#   analyze_defense.py r13                       r13 원본에서 알려진 값(60/240 등)이 그대로 나오는지 확인
#   analyze_defense.py real <결과 폴더> [켠 쪽 폴더]   본 판정. 폴더에 있어야 하는 파일(a · b, on · off):
#       def-a-off.jsonl  def-a-off-units.jsonl  def-a-off.exit(Unity 종료 코드)  ... 모두 4벌
#       (재시험은 끈 쪽을 다시 쓰므로 두 번째 폴더에서 켠 쪽만 읽는다)
# 끝나는 코드: 0 = 결론을 냈다, 3 = 판정 거부(조건이 틀린 자료라 결론을 내지 않음)
#
# 「판정 거부」와 결론 1「구현 수정 후 재실행」의 차이:
#   판이 모자라거나 오류가 난 것은 W-1 실패(결론 1)다.
#   판은 있는데 조건(목록 · 골드 · 스위치 · 갱신 간격 등)이 계획과 다르면 무엇을 잰 것인지 알 수 없어 거부한다.
# ============================================================================
import copy, csv, json, math, os, re, statistics as st, sys, tempfile
from collections import Counter, defaultdict
import numpy as np

SP = '/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad'
LISTS = {q: [x for x in open(f'{SP}/defense/def-spec-{q}.txt').read().strip().strip(';').split(';')] for q in 'ab'}
FEAT = {int(r['seed']): r for r in csv.DictReader(open(SP + '/r13run/r13-map-features.csv'))}
KO = {'Outer': '외곽형', 'ThreeLane': '3갈래형', 'FullyOpen': '완전개방형', 'Canyon': '협곡형', 'ObstacleOpen': '장애물형'}
RACES = ('Human', 'Spirit', 'Transcendence')
RKO = dict(zip(RACES, ('인간', '정령', '초월')))
GOLD, SCALE, SEED = 400, 8, 20261224
KEYS = [f'aiDefense{k}{t}' for t in ('Blue', 'Red') for k in ('Starts', 'Sec', 'Towers', 'FirstTowerSec', 'Units', 'NoTile')]
C = ('구현 수정 후 재실행', '판정 보류 — 기준선 과지연', '필요성 판단 요청', '버림', '통과', '조건부 통과', '숫자 조정 후 재시험')

class Refuse(Exception): pass

# ── 읽기 ────────────────────────────────────────────────────────────────────
def read_jsonl(path):
    if not os.path.exists(path): return []
    return [json.loads(l) for l in open(path, encoding='utf-8-sig') if l.strip()]
def read_units(path):
    """이동 기록은 크므로 줄마다 앞뒤만 본다: matchKey, rngChanged, error."""
    out = {}
    if not os.path.exists(path): return out
    for l in open(path, encoding='utf-8-sig'):
        if not l.strip(): continue
        k = re.match(r'\{"rev":1,"matchKey":"([^"]*)"', l)
        e = re.search(r'"rngChanged":(\d+),"error":(null|".*")\}\s*$', l[-2000:])
        if not k or not e: raise Refuse(f'이동 기록 형식이 다름: {path}')
        out[k.group(1)] = (int(e.group(1)), None if e.group(2) == 'null' else e.group(2))
    return out
def load(off_dir, on_dir):
    D = {}
    for c, d in (('off', off_dir), ('on', on_dir)):
        for q in 'ab':
            b = f'{d}/def-{q}-{c}'
            ex = open(b + '.exit').read().strip() if os.path.exists(b + '.exit') else '없음'
            D[q, c] = dict(games=read_jsonl(b + '.jsonl'), units=read_units(b + '-units.jsonl'), exit=ex)
    return D

# ── 조건 확인(3-1). 틀리면 거부 ─────────────────────────────────────────────
def check_conditions(D):
    bad = []
    for (q, c), r in D.items():
        n = f'{q}-{c}'; g = r['games']; specs = [m['specLine'] for m in g]
        if set(specs) - set(LISTS[q]): bad.append(f'{n}: 목록에 없는 판 {len(set(specs) - set(LISTS[q]))}')
        if len(specs) != len(set(specs)): bad.append(f'{n}: 같은 판이 두 번 있음')
        if specs != LISTS[q][:len(specs)]: bad.append(f'{n}: 판 순서가 목록과 다름')
        if any(m['mapSeed'] != m['actualMapSeed'] for m in g): bad.append(f'{n}: 지정한 맵과 실제 맵이 다름')
        if any(m['startingGoldUsed'] != GOLD for m in g): bad.append(f'{n}: 시작 골드가 {GOLD}이 아님')
        # 첫 기록은 경기 시작 몇 프레임 뒤라 그 사이 수입이 1 ~ 3 섞인다(r13 실제 값 400 ~ 403). 그래서 폭을 조금 준다.
        if any(not GOLD <= m['samples'][0][k] <= GOLD + 5 for m in g if m['samples'] for k in ('goldBlue', 'goldRed')): bad.append(f'{n}: 0초 골드가 {GOLD} ~ {GOLD + 5}이 아님')
        if any(m['timeScale'] != SCALE for m in g): bad.append(f'{n}: 배속이 {SCALE}이 아님')
        if any(m['neutralMineCount'] != int(FEAT[m['mapSeed']]['neutralMineCount']) for m in g if m['mapSeed'] in FEAT): bad.append(f'{n}: 광산 수가 맵 목록과 다름')
        if c == 'on' and any(m.get('aiDefense') is not True or any(k not in m for k in KEYS) for m in g): bad.append(f'{n}: 켠 쪽인데 수비 기록 키가 없음')
        if c == 'off' and any(k.startswith('aiDefense') for m in g for k in m): bad.append(f'{n}: 끈 쪽인데 수비 기록 키가 있음')
        if any(m['matchKey'] not in r['units'] for m in g): bad.append(f'{n}: 이동 기록이 없는 판이 있음')
        if any(v[0] for v in r['units'].values()): bad.append(f'{n}: 기록 도구가 난수를 바꾼 판이 있음')
        if any(v[1] for v in r['units'].values()): bad.append(f'{n}: 이동 기록 오류가 있음')
    if bad: raise Refuse('; '.join(bad))

def complete(D):
    """W-1: 480판 완주 · 오류 0."""
    why = []
    for (q, c), r in D.items():
        g = r['games']; n = f'{q}-{c}'
        if len(g) != len(LISTS[q]): why.append(f'{n} {len(g)}/{len(LISTS[q])}판')
        if r['exit'] != '0': why.append(f'{n} 종료 코드 {r["exit"]}')
        e = [m for m in g if m['error'] or m['winner'] not in ('Blue', 'Red', 'Draw')]
        if e: why.append(f'{n} 오류 · 시간 초과 {len(e)}판')
    return why

# ── 셈 ──────────────────────────────────────────────────────────────────────
mtype = lambda m: FEAT[m['mapSeed']]['mapType']
dur = lambda m: m['durationGameSec']
short = lambda m: dur(m) < 300
forced = lambda m: m['endReason'].startswith('Forced') or m['endReason'] == 'Draw'   # 모두 동률인 무승부도 720초 강제 판정이다
def summary(G):
    return dict(S=sum(map(short, G)), O=sum(short(m) for m in G if mtype(m) == 'Outer'), long=sum(dur(m) >= 600 for m in G),
                forced=sum(map(forced, G)), med=st.median(map(dur, G)), blue=sum(m['winner'] == 'Blue' for m in G),
                race={r: sum(m[m['winner'].lower() + 'Race'] == r for m in G if m['winner'] in ('Blue', 'Red')) for r in RACES})
def map_diff(B, T):
    b = {m['specLine']: m for m in B}; d = defaultdict(list)
    for m in T: d[m['mapSeed']].append(int(short(m)) - int(short(b[m['specLine']])))
    return np.array([np.mean(d[s]) for s in sorted(d)])
def sign_flip(d, N=100000, seed=SEED):
    """맵별 차이의 부호를 무작위로 뒤집어, 지금만큼 큰 평균 차이가 우연히 나오는 비율(양쪽)."""
    rng = np.random.default_rng(seed); obs = abs(d.sum()); hit = 0
    for _ in range(10): hit += int((abs((rng.integers(0, 2, (N // 10, len(d))) * 2 - 1) @ d) >= obs - 1e-9).sum())
    return (hit + 1) / (N + 1)
def boot(d, N=20000, seed=SEED):
    rng = np.random.default_rng(seed); return np.percentile(d[rng.integers(0, len(d), (N, len(d)))].mean(1), [2.5, 97.5])

# ── 3-3 ─────────────────────────────────────────────────────────────────────
def g1(B, T, p): return T['S'] < B['S'] and p < .05 and (B['S'] - T['S'] >= 12 or T['S'] <= 36)
def g2(B, T):
    return (B['O'] - T['O'] >= math.ceil(.3 * B['O'] - 1e-9) or T['O'] <= 7) if B['O'] > 7 else T['O'] <= B['O'] + 4
def guard(b, t, lo, hi, slack, race=False):
    d = lambda x: max(lo - x, 0, x - hi); side = lambda x: -1 if x < lo else 1 if x > hi else 0
    if d(t) == 0: return '충족'
    if race and 67 <= t <= 93: return '보류'
    if d(b) > 0 and side(t) == side(b) and d(t) - d(b) <= slack: return '기준선 탓'
    return '위반'
def guards(B, T):
    o = [('G3 600초 이상', B['long'], T['long'], 0, 72, 12), ('G4 강제 종료', B['forced'], T['forced'], 0, 36, 12), ('G5 중앙값', B['med'], T['med'], 420, 540, 30)]
    o += [('G6 ' + RKO[r] + ' 승', B['race'][r], T['race'][r], 72, 88, 8) for r in RACES] + [('G7 Blue 승', B['blue'], T['blue'], 94, 146, 12)]
    return [(n, b, t, lo, hi, guard(b, t, lo, hi, s, n.startswith('G6'))) for n, b, t, lo, hi, s in o]

# ── 3-4: 위에서부터 처음 맞는 것 하나 ───────────────────────────────────────
def conclude(w12, w3, B, T, ok1, ok2, verdicts):
    if not w12: return 1
    if B['long'] >= 97 or B['forced'] >= 61: return 2
    if B['S'] <= 36: return 3
    if (B['S'] - T['S'] <= 4 and B['O'] - T['O'] <= 2) or (T['long'] >= 97 and T['long'] - B['long'] > 12) \
       or (T['forced'] >= 61 and T['forced'] - B['forced'] > 12): return 4
    if w3 and ok1 and ok2 and '위반' not in verdicts: return 6 if '기준선 탓' in verdicts else 5
    return 7

# ── 보고 ────────────────────────────────────────────────────────────────────
pct = lambda a, n: f'{a}/{n} ({100 * a / n:.1f}%)' if n else '0/0'
def report(D, out=print):
    check_conditions(D)
    why = complete(D)
    out('## 작동 확인(3-2)'); out('W-1 480판 완주 · 오류 0:', '실패 — ' + ', '.join(why) if why else '통과')
    if why: return finish(1, out)
    B = D['a', 'off']['games'] + D['b', 'off']['games']; T = D['a', 'on']['games'] + D['b', 'on']['games']
    dt = [np.mean([m['avgDeltaTime'] for m in G]) for G in (B, T)]
    out(f'갱신 간격 평균: 끔 {dt[0]:.5f}초 · 켬 {dt[1]:.5f}초 ({100 * (dt[1] / dt[0] - 1):+.1f}%)')
    if abs(dt[1] / dt[0] - 1) > .15: raise Refuse(f'켠 쪽과 끈 쪽의 갱신 간격이 15%를 넘게 다름({100 * (dt[1] / dt[0] - 1):+.1f}%)')
    team = [dict(sec=m['aiDefenseSec' + t], tow=m['aiDefenseTowers' + t], unit=m['aiDefenseUnits' + t], no=m['aiDefenseNoTile' + t], first=m['aiDefenseFirstTowerSec' + t],
                 dur=dur(m), tiles=m['finalTiles' + t], prod=m['produced' + t], race=m[t.lower() + 'Race']) for m in T for t in ('Blue', 'Red')]
    started = sum(m['aiDefenseStartsBlue'] + m['aiDefenseStartsRed'] > 0 for m in T); w2 = started >= .9 * len(T)
    long_def = [x for x in team if x['sec'] >= 30]; tow = sum(x['tow'] > 0 for x in long_def); w3 = bool(long_def) and tow >= .4 * len(long_def)
    units = sum(x['unit'] for x in team); withdef = [x for x in team if x['sec'] > 0]
    out(f'W-2 수비가 시작된 경기: {pct(started, len(T))} — {"통과" if w2 else "실패"}')
    out(f'W-3 수비 30초 이상 팀-경기 중 타워 1개 이상: {pct(tow, len(long_def))} — {"통과" if w3 else "실패"}')
    none = [x for x in long_def if x['tow'] == 0]
    out(f'    타워가 없던 {len(none)}팀-경기: 자리가 없던 검사가 있었던 것 {sum(x["no"] > 0 for x in none)}, 자리는 늘 있었던 것(돈이 모자람) {sum(x["no"] == 0 for x in none)}')
    out(f'W-4 수비 중 생산 유닛 합 {units} — {"통과" if units > 0 else "실패(Plan 에 결론 규칙이 없어 보고만 함)"}; 수비했는데 생산 0: {pct(sum(x["unit"] == 0 for x in withdef), len(withdef))}')
    if not w2: return finish(1, out)
    b, t = summary(B), summary(T); d = map_diff(B, T); p = sign_flip(d); ci = 100 * boot(d); ok1, ok2 = g1(b, t, p), g2(b, t); gs = guards(b, t)
    out('\n## 판정 지표(3-3) — B 끔, T 켬')
    out(f'G1 300초 미만: B {pct(b["S"], 240)} → T {pct(t["S"], 240)}, 맵별 차이 {100 * d.mean():+.1f}%p (95% {ci[0]:+.1f} ~ {ci[1]:+.1f}), p={p:.5f} — {"통과" if ok1 else "미달"}')
    out(f'G2 외곽형 300초 미만: B {b["O"]}/48 → T {t["O"]}/48 — {"통과" if ok2 else "미달"}')
    for n, x, y, lo, hi, v in gs: out(f'{n}: B {x:g} → T {y:g} (목표 {lo} ~ {hi}) — {v}')
    out(f'최종 목표(300초 미만 36판 이하): B {"달성" if b["S"] <= 36 else "미달"} · T {"달성" if t["S"] <= 36 else "미달"}')
    n = conclude(w2, w3, b, t, ok1, ok2, [g[-1] for g in gs])
    out('\n## 참고: 켠 쪽과 끈 쪽 비교')
    comp(out, ('끔', B), ('켬', T))
    out(f'수비 시간 비율(팀-경기 평균) {100 * np.mean([x["sec"] / x["dur"] for x in team]):.1f}% · 첫 타워 시각 중앙값 ' + (f'{st.median([x["first"] for x in team if x["first"] >= 0]):.0f}초' if any(x['first'] >= 0 for x in team) else '없음')
        + ' · 종족별 타워/팀-경기 ' + ', '.join(f'{RKO[r]} {np.mean([x["tow"] for x in team if x["race"] == r]):.2f}' for r in RACES))
    out('\n## 건물 값 지불의 효과(3-5, 판정 아님 — 날짜 · 환경이 달라 지불만의 효과로 단정하지 않는다)')
    comp(out, ('r13', r13()), ('끔', B))
    return finish(n, out)
def comp(out, *gs):
    s = [(n, G, summary(G)) for n, G in gs]
    row = lambda k, f: out(f'  {k}: ' + ' → '.join(f'{n} {f(G, x)}' for n, G, x in s))
    row('300초 미만', lambda G, x: pct(x['S'], len(G))); row('600초 이상', lambda G, x: pct(x['long'], len(G))); row('강제 종료', lambda G, x: pct(x['forced'], len(G)))
    row('중앙값', lambda G, x: f'{x["med"]:.1f}초'); row('종족 승', lambda G, x: '·'.join(str(x['race'][r]) for r in RACES)); row('Blue 승', lambda G, x: x['blue'])
    avg = lambda G, f: np.mean([f(m, t) for m in G for t in ('Blue', 'Red')])
    row('팀당 새 채굴소', lambda G, x: f'{avg(G, lambda m, t: m["buildingsPlacedByType" + t].get("MiningPost", 0)):.2f}')
    for r in RACES: row(f'  {RKO[r]} 새 채굴소', lambda G, x: f'{np.mean([m["buildingsPlacedByType" + t].get("MiningPost", 0) for m in G for t in ("Blue", "Red") if m[t.lower() + "Race"] == r]):.2f}')
    row('팀당 새 건물(채굴소 제외)', lambda G, x: f'{avg(G, lambda m, t: m["buildingsPlaced" + t] - m["buildingsPlacedByType" + t].get("MiningPost", 0)):.2f}')
    row('팀당 생산 유닛', lambda G, x: f'{avg(G, lambda m, t: m["produced" + t]):.1f}'); row('팀당 분당 생산', lambda G, x: f'{avg(G, lambda m, t: 60 * m["produced" + t] / dur(m)):.2f}')
    row('팀당 최종 타일', lambda G, x: f'{avg(G, lambda m, t: m["finalTiles" + t]):.1f}'); row('팀당 최종 골드', lambda G, x: f'{avg(G, lambda m, t: m["finalGold" + t]):.0f}')
    for k in KO: row(f'{KO[k]} 300초 미만 / 중앙값', lambda G, x: '%d / %.0f초' % (sum(short(m) for m in G if mtype(m) == k), st.median(dur(m) for m in G if mtype(m) == k)))
def finish(n, out):
    out(f'\n## 결론(3-4): {n}. {C[n - 1]}'); return n
def r13(): return [m for q in 'ab' for m in read_jsonl(f'{SP}/r13run/final/r13-{q}.jsonl')]

# ── 시험 ────────────────────────────────────────────────────────────────────
def fake(edit_b=None, edit_t=None):
    """r13 을 끈 쪽으로 삼고, 켠 쪽은 같은 판에 수비 기록을 붙여 만든다. edit_* 가 판 목록을 고친다."""
    D = {}
    for c, e in (('off', edit_b), ('on', edit_t)):
        G = r13()
        for m in G:
            if c == 'on':
                m['aiDefense'] = True
                for t in ('Blue', 'Red'): m.update({f'aiDefenseStarts{t}': 1, f'aiDefenseSec{t}': 100, f'aiDefenseTowers{t}': 1, f'aiDefenseFirstTowerSec{t}': 90, f'aiDefenseUnits{t}': 5, f'aiDefenseNoTile{t}': 0})
        if e: e(G)
        for i, q in enumerate('ab'):
            g = G[120 * i:120 * i + 120]; D[q, c] = dict(games=g, units={m['matchKey']: (0, None) for m in g}, exit='0')
    return D
def cut(n, outer, to=450.0, mid=None):
    """짧은 판을 n판(그중 외곽형 outer판)만 남기고 나머지는 to 초로. mid 를 주면 300 ~ 420초 판도 그 길이로."""
    def f(G):
        o = other = 0
        for m in G:
            if short(m):
                if mtype(m) == 'Outer': o += 1; keep = o <= outer
                else: other += 1; keep = other <= n - outer
                if not keep: m['durationGameSec'] = to
            elif mid and dur(m) < 420: m['durationGameSec'] = mid
    return f
def lengthen(k, forced_too=False):
    def f(G):
        for m in [m for m in G if 300 <= dur(m) < 600][:k]:
            m['durationGameSec'] = 720.0 if forced_too else 650.0
            if forced_too: m['endReason'] = 'ForcedTiles'
    return f
def put(key, val, k=1):
    def f(G):
        for m in G[:k]: m[key] = val(m) if callable(val) else val
    return f
def many(*fs): return lambda G: [f(G) for f in fs]
def test():
    bad = 0; quiet = lambda *a: None
    def ck(name, got, want):
        nonlocal bad; ok = got == want; bad += not ok; print('PASS' if ok else 'FAIL', name, '' if ok else f'(기대 {want}, 실제 {got})')
    def run(D):
        try: return report(D, quiet)
        except Refuse as e: return '거부: ' + str(e)[:60]
    good = cut(30, 10, mid=450.0)
    # 결론 7가지
    nostart = many(good, *[put(f'aiDefenseStarts{t}', 0, 30) for t in ('Blue', 'Red')])
    D = fake(None, good); D['b', 'on']['games'].pop(); ck('1 판이 모자람', run(D), 1)
    D = fake(None, good); D['a', 'off']['exit'] = '2'; ck('1 종료 코드', run(D), 1)
    ck('1 수비가 시작된 경기 87.5%', run(fake(None, nostart)), 1)
    ck('2 기준선 600초 이상 과다', run(fake(lengthen(60), good)), 2)
    ck('3 기준선 짧은 판 36판', run(fake(cut(36, 10), good)), 3)
    ck('4 효과 없음', run(fake()), 4)
    ck('4 켠 쪽 600초 이상 97판', run(fake(None, many(good, lengthen(55)))), 4)
    ck('4 켠 쪽 강제 종료 61판', run(fake(None, many(good, lengthen(35, True)))), 4)
    ck('5 통과', run(fake(None, good)), 5)
    ck('6 조건부 통과(중앙값만 기준선과 함께 낮음)', run(fake(None, cut(30, 10, to=400.0))), 6)
    ck('7 효과 부족(짧은 판 52판)', run(fake(None, cut(52, 15, mid=450.0))), 7)
    ck('7 타워가 안 지어짐(W-3)', run(fake(None, many(good, put('aiDefenseTowersBlue', 0, 240), put('aiDefenseTowersRed', 0, 240)))), 7)
    ck('7 새 위반(600초 이상 73판 넘음)', run(fake(None, many(good, lengthen(40)))), 7)
    # 거부
    refused = lambda D: run(D).__class__ is str
    for name, b, t in (('갱신 간격 +16%', None, many(good, put('avgDeltaTime', lambda m: m['avgDeltaTime'] * 1.16, 240))), ('시작 골드', None, many(good, put('startingGoldUsed', 500))),
                       ('켠 쪽에 수비 키 없음', None, many(good, lambda G: G[0].pop('aiDefense'))), ('끈 쪽에 수비 키 있음', put('aiDefense', True), good),
                       ('목록에 없는 판', None, many(good, put('specLine', 'Human,Human,1,0,0'))), ('맵 시드', None, many(good, put('actualMapSeed', 1))), ('배속', put('timeScale', 4), good)):
        ck('거부 ' + name, refused(fake(b, t)), True)
    ck('거부 아님: 갱신 간격 +14%', run(fake(None, many(good, put('avgDeltaTime', lambda m: m['avgDeltaTime'] * 1.14, 240)))), 5)
    D = fake(None, good); k = next(iter(D['a', 'on']['units'])); D['a', 'on']['units'][k] = (1, None); ck('거부 난수 변경', refused(D), True)
    D = fake(None, good); D['a', 'on'], D['b', 'on'] = D['b', 'on'], D['a', 'on']; ck('거부 목록이 뒤바뀜', refused(D), True)
    # 경계값
    for a, w in (((0, 72, 0, 72, 12), '충족'), ((70, 73, 0, 72, 12), '위반'), ((80, 92, 0, 72, 12), '기준선 탓'), ((80, 93, 0, 72, 12), '위반'), ((398.9, 368.9, 420, 540, 30), '기준선 탓'),
                 ((398.9, 368.8, 420, 540, 30), '위반'), ((398.9, 541, 420, 540, 30), '위반'), ((80, 67, 72, 88, 8, True), '보류'), ((80, 66, 72, 88, 8, True), '위반'), ((60, 66, 72, 88, 8, True), '기준선 탓')):
        ck(f'지킬 값 {a}', guard(*a), w)
    e = lambda o1, o2: g2(dict(O=o1), dict(O=o2))
    ck('G2 경계', [e(23, 16), e(23, 17), e(8, 7), e(10, 7), e(20, 14), e(20, 15), e(7, 11), e(7, 12)], [True, False, True, True, True, False, True, False])
    s = lambda o1, o2, p: g1(dict(S=o1), dict(S=o2), p)
    ck('G1 경계', [s(60, 48, .049), s(60, 49, .01), s(60, 48, .05), s(40, 36, .01), s(40, 41, .01)], [True, False, False, True, False])
    ck('부호 뒤집기 검정: 차이 없음 → 1', sign_flip(np.zeros(60)), 1.0)
    exact = 2 / 2 ** 10; ck('부호 뒤집기 검정: 10맵 모두 같은 방향 → 0.00195', abs(sign_flip(np.ones(10)) - exact) < 5e-4, True)
    # 파일에서 읽는 전체 흐름
    with tempfile.TemporaryDirectory() as d:
        for (q, c), r in fake(None, good).items():
            open(f'{d}/def-{q}-{c}.jsonl', 'w').write('\n'.join(json.dumps(m) for m in r['games'])); open(f'{d}/def-{q}-{c}.exit', 'w').write('0\n')
            open(f'{d}/def-{q}-{c}-units.jsonl', 'w').write('\n'.join('{"rev":1,"matchKey":"%s","samples":[],"rngChanged":0,"error":null}' % k for k in r['units']))
        ck('파일로 읽기', run(load(d, d)), 5)
        os.remove(f'{d}/def-b-on.jsonl'); ck('파일로 읽기: 결과 파일이 없음', run(load(d, d)), 1)
    print('모두 통과' if not bad else f'{bad}건 실패'); return bad
def show_r13():
    G = r13(); s = summary(G); want = dict(S=60, O=23, long=42, forced=26, blue=134, race=dict(Human=84, Spirit=75, Transcendence=81))
    print(len(G), s); ok = all(s[k] == v for k, v in want.items()) and round(s['med'], 1) == 398.9 and len(G) == 240 and sorted(m['specLine'] for m in G) == sorted(LISTS['a'] + LISTS['b'])
    print('r13 기준선 재현:', '맞음' if ok else '틀림'); return not ok
if __name__ == '__main__':
    a = sys.argv[1:]
    if a[:1] == ['test']: sys.exit(1 if test() else 0)
    if a[:1] == ['r13']: sys.exit(1 if show_r13() else 0)
    if a[:1] != ['real'] or len(a) not in (2, 3): sys.exit(__doc__ or '사용: analyze_defense.py test | r13 | real <결과 폴더> [켠 쪽 폴더]')
    try: report(load(a[1], a[-1]))
    except Refuse as e: print('\n판정 거부:', e); sys.exit(3)

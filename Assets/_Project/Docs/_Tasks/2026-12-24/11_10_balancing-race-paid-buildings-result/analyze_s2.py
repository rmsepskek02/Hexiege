#!/usr/bin/env python3
# ============================================================================
# 2차 판정기 — 06_30_balancing-race-paid-buildings/Plan.md 3-1(중단) · 3-3(2차)을 그대로 옮긴 것.
# 2차 결과를 열어 보기 전에 작성했다(2026-12-24). 구조는 analyze_s1.py 를 따른다.
#
# 쓰는 법
#   python3 -I analyze_s2.py test          가짜 자료로 경계값 · 결론 순서 등을 시험(실제 결과는 열지 않는다)
#   python3 -I analyze_s2.py real <폴더>   실제 판정(폴더 = racerun/final). 측정이 모두 끝난 뒤에만 돌린다.
#
# 끝나는 코드
#   0 = 결론을 냈다(통과 · 보류 · 재조정 · 중단 · 판단 필요)
#   3 = 판정 거부. 자료가 계획한 조건으로 잰 것이 아니거나 읽을 수 없다
#
# 보는 순서
#   자료 조건 검사(틀리면 거부) → 3-1 중단 → 3-3 지표와 결론 → 기록용(판정에 쓰지 않음)
#
# 계획의 표가 답을 주지 않는 값은 고르지 않고 「판단 필요」로 내보낸다. 그런 곳은 두 군데다.
#   ① 중앙값이 419 ~ 420초 또는 540 ~ 541초 사이의 소수일 때(표의 칸 사이 빈틈)
#   ② 상성에 무승부가 있어 어느 종족의 승으로 보느냐에 따라 칸이 달라질 때
# ============================================================================
import contextlib, csv, io, itertools, json, os, statistics as st, sys, tempfile

SP = '/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad'

# ── 무엇을 읽는가 ───────────────────────────────────────────────────────────
# 실행 이름 = 결과 파일 앞머리. 앞의 'a-' · 'base-' 를 떼면 판 목록 파일 이름이 된다.
A_ARMS = [f'a-s2-{h}-{i}' for h in 'ab' for i in (1, 2, 3)]     # A안 240판(40판씩 6번)
B_ARMS = [f'base-s2-base-ht-{h}' for h in 'ab']                 # 기준(원본) 인간-초월 80판(40판씩 2번)
ARMS = A_ARMS + B_ARMS
def read_list(name):
    return open(f'{SP}/race/{name}.txt').read().strip().strip(';').split(';')
SPEC = {a: read_list(a.split('-', 1)[1]) for a in ARMS}
WHOLE = {h: read_list(f's2-{h}') for h in 'ab'}                 # 나누기 전의 120판 목록(대조용)

# 씨앗 추출표의 열: 시드, 해시, 맵 종류, 중립 광산 수
_seeds = [r for r in csv.reader(open(SP + '/r13/gen/seeds10000.csv')) if r[0].isdigit() and r[3].isdigit()]
MTYPE = {int(r[0]): r[2] for r in _seeds}
MINES = {int(r[0]): int(r[3]) for r in _seeds}

H, S, T = 'Human', 'Spirit', 'Transcendence'
RACES = (H, S, T)
KO = {H: '인간', S: '정령', T: '초월'}
PAIRS = ((H, S), (H, T), (S, T))                                # 상성 3쌍
GAPS = {'Trans-ForestExpansion': .05, 'Trans-RegenHold': .82}   # Plan 3-2 가 적은 지난 측정의 60 ~ 180초 생산
OK, HOLD, REDO, ASK = '통과', '보류', '재조정', '판단 필요'
STOP = '중단'

class Refuse(Exception):
    """판정 거부. 조건이 틀린 자료로는 어떤 결론도 내지 않는다."""

# ── 읽기 ────────────────────────────────────────────────────────────────────
def load(d):
    """실행마다 경기(g), 이동 기록(u, matchKey 로 찾음), 종료 코드, [정상 지불 수, 지불 이상 수]를 읽는다.
    파일이 없으면 빈 값으로 두고, 3-1 에서 「판 수 모자람 · 종료 코드 없음」으로 걸리게 한다."""
    def rows(p):
        return [json.loads(l) for l in open(p, encoding='utf-8-sig') if l.strip()] if os.path.exists(p) else []
    def words(p):
        return open(p).read().split() if os.path.exists(p) else []
    D = {}
    for a in ARMS:
        D[a] = dict(g=rows(f'{d}/{a}.jsonl'), u={x['matchKey']: x for x in rows(f'{d}/{a}-units.jsonl')},
                    exit=(words(f'{d}/{a}.exit') or ['없음'])[0], pay=[int(x) for x in words(f'{d}/{a}.pay')])
    return D

# ── 자주 쓰는 셈 ────────────────────────────────────────────────────────────
races = lambda m: {m['blueRace'], m['redRace']}
is_ht = lambda m: races(m) == {H, T}
def winner_side(m, what):
    """이긴 쪽의 종족(what='Race') 또는 컨셉(what='Scenario'). 무승부는 None 이라 어느 쪽 승으로도 세지 않는다."""
    return m[m['winner'].lower() + what] if m['winner'] in ('Blue', 'Red') else None
wins = lambda G, race: sum(winner_side(m, 'Race') == race for m in G)
draws = lambda G: sum(m['winner'] == 'Draw' for m in G)
dur = lambda m: m['durationGameSec']
# 강제 종료 = 720초 강제 판정. 모든 기준이 같으면 하네스가 endReason 에 'Draw' 를 적으므로 그것도 강제 종료다(1차와 같은 셈).
forced = lambda m: m['endReason'].startswith('Forced') or m['endReason'] == 'Draw'
dt = lambda G: st.mean(m['avgDeltaTime'] for m in G)            # 평균 화면 갱신 간격(경기마다 같은 무게)
pct = lambda a, n: f'{a}/{n} ({100 * a / n:.1f}%)' if n else '0/0'
join = lambda D, arms: [m for a in arms for m in D[a]['g']]

# ── 자료 조건 검사(1차와 같음) ─────────────────────────────────────────────
def conditions(D, spec=None):
    spec = spec or SPEC; bad = []
    # 목록 파일끼리 맞는지: 나눈 셋을 이으면 원래 120판, 기준 팔은 그중 인간-초월만
    for h in 'ab':
        if sum((spec[f'a-s2-{h}-{i}'] for i in (1, 2, 3)), []) != WHOLE[h]:
            bad.append(f's2-{h}: 나눈 목록을 이어도 원래 목록과 다름')
        if spec[f'base-s2-base-ht-{h}'] != [l for l in WHOLE[h] if set(l.split(',')[:2]) == {H, T}]:
            bad.append(f's2-base-ht-{h}: 원래 목록의 인간-초월 판과 다름')
    for a in ARMS:
        g = D[a]['g']
        # 판이 모자란 것은 여기서 거부하지 않고 3-1(중단)이 잡는다. 있는 판의 내용 · 순서만 본다.
        if [m['specLine'] for m in g] != spec[a][:len(g)]: bad.append(f'{a}: 판 목록 · 순서가 다름')
        for m in g:
            if m['mapSeed'] != m['actualMapSeed']: bad.append(f'{a}: 대체 맵 {m["mapSeed"]}→{m["actualMapSeed"]}')
            if m['neutralMineCount'] != MINES.get(m['mapSeed']): bad.append(f'{a}: 광산 수가 추출표와 다름 {m["mapSeed"]}')
            if m['startingGoldUsed'] != 400: bad.append(f'{a}: 시작 골드가 400이 아님')
            if m['timeScale'] != 8: bad.append(f'{a}: 8배속이 아님')
            if m['matchKey'] not in D[a]['u']: bad.append(f'{a}: 이동 기록 없음 {m["matchKey"]}')
    if bad: raise Refuse('; '.join(sorted(set(bad))[:10]))

# ── 3-1 중단 ────────────────────────────────────────────────────────────────
def gap(X, Y):
    """갱신 간격 차이. 0.15 = X 가 Y 보다 15% 길다."""
    return dt(X) / dt(Y) - 1
def stops(D):
    """중단 이유 목록. 비어 있으면 중단이 아니다."""
    w = []
    for a in ARMS:
        r = D[a]; n = len(r['g'])
        if r['exit'] != '0': w.append(f'{a} 종료 코드 {r["exit"]}')
        if n != len(SPEC[a]): w.append(f'{a} {n}/{len(SPEC[a])}판')
        e = sum(bool(m['error']) or m['winner'] not in ('Blue', 'Red', 'Draw') for m in r['g'])
        if e: w.append(f'{a} 오류 {e}판')
        if len(r['pay']) != 2 or r['pay'][0] <= 0 or r['pay'][1] != 0: w.append(f'{a} 값 지불 기록 이상 {r["pay"]}')
    # 비교하는 두 팔 = A 팔 중 인간-초월 80판 대 기준 팔 80판. 위에서 이미 걸렸으면 온전한 비교가 아니므로 재지 않는다(1차와 같음).
    if not w:
        x = gap([m for m in join(D, A_ARMS) if is_ht(m)], join(D, B_ARMS))
        if abs(x) > .15 + 1e-9: w.append(f'갱신 간격 차이 {100 * x:+.2f}%(인간-초월 80판끼리)')   # 1e-9 = 소수 계산 오차
    return w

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
        X = [m for m in G if r in races(m)]; w = wins(X, r)
        o.append((f'종족 승 {KO[r]}', f'{pct(w, len(X))}, 무승부 {draws(X)}', c_race(w)))
    for a, b in PAIRS:
        X = [m for m in G if races(m) == {a, b}]; x, y = wins(X, a), wins(X, b)
        # 무승부가 없으면 x + y = 80 이고 구간이 대칭이라 두 종족의 칸이 늘 같다. 무승부가 있으면 달라질 수 있어 둘 다 본다.
        o.append((f'상성 {KO[a]}-{KO[b]}', f'{x} 대 {y}, 무승부 {draws(X)}', c_pair(x) | c_pair(y)))
    d = [dur(m) for m in G]; n = len(G)
    s, mid, l, f = sum(x < 300 for x in d), sum(300 <= x < 600 for x in d), sum(x >= 600 for x in d), sum(map(forced, G))
    o += [('300초 미만', pct(s, n), c_low(s, 36, 48)), ('300 ~ 600초', pct(mid, n), c_mid(mid)),
          ('600초 이상', pct(l, n), c_low(l, 72, 84)), ('강제 종료', pct(f, n), c_low(f, 36, 48)),
          ('중앙값', f'{st.median(d):.3f}초', c_median(st.median(d)))]
    b = sum(m['winner'] == 'Blue' for m in G)
    o.append(('Blue 승', f'{pct(b, n)}, 무승부 {draws(G)}', c_blue(b)))
    return o
show = lambda c: next(iter(c)) if len(c) == 1 else f'{ASK}(표만으로는 {" · ".join(x for x in (OK, HOLD, REDO) if x in c)} 중 정해지지 않음)'
def conclude(cells):
    """중단이 아닐 때의 결론. 위에서부터 처음 맞는 것: 모두 통과 → 재조정 칸 없음(보류) → 재조정.
    칸이 정해지지 않은 지표가 있으면 가능한 경우를 모두 넣어 본다. 어느 경우든 결론이 같으면 그 결론, 갈리면 「판단 필요」."""
    one = lambda cs: OK if all(c == OK for c in cs) else HOLD if REDO not in cs else REDO
    r = {one(cs) for cs in itertools.product(*cells)}
    return r.pop() if len(r) == 1 else ASK

# ── 기록용(판정에 쓰지 않음) ────────────────────────────────────────────────
def prod(D, arms, sc):
    """60 ~ 120초, 120 ~ 180초에 새로 나온 유닛 수. 그 구간에 진행 중이던 경기 1판당(1차 · Research 4절과 같은 셈)."""
    o = []
    for lo, hi in ((60, 120), (120, 180)):
        n = c = 0
        for a in arms:
            for m in D[a]['g']:
                for s, t in (('B', 'blue'), ('R', 'red')):
                    if m[t + 'Scenario'] == sc and dur(m) > lo:
                        # 유닛 한 줄 = [번호, 진영, 종류, ?, 나온 시각(초), 타일, ?]
                        n += 1; c += sum(u[1] == s and lo <= u[4] < hi for u in D[a]['u'][m['matchKey']]['units'])
        o.append(c / n if n else 0)
    return o
def paired(A, B):
    """같은 목록 줄(종족 · 맵 · 컨셉 · 진영이 같은 판)끼리 짝지어 초월이 이겼는지 센다.
    돌려주는 값: [둘 다 승, A만 승, 기준만 승, 둘 다 못 이김, 넷째 칸 중 무승부가 낀 짝]"""
    base = {m['specLine']: m for m in B}; o = [0] * 5
    for m in A:
        b = base[m['specLine']]; x, y = (winner_side(k, 'Race') == T for k in (m, b))
        o[0 if x and y else 1 if x else 2 if y else 3] += 1
        o[4] += not x and not y and 'Draw' in (m['winner'], b['winner'])
    return o
def race_table(out, title, groups):
    """묶음마다 종족별 승/판. groups = [(이름, 경기 목록)]"""
    out(f'\n### {title}')
    for name, G in groups:
        cell = [(wins(G, r), sum(r in races(m) for m in G)) for r in RACES]
        out(f'{name} ({len(G)}판, 무승부 {draws(G)}): ' + ' · '.join(f'{KO[r]} {pct(*c)}' for r, c in zip(RACES, cell)))
def scenario_records(G):
    """[(컨셉 짝, 승, 승, 무승부, 판 수)] 와 {컨셉: (승, 판 수)}. 승률의 분모에는 무승부도 들어간다(종족 승 72/160 = 45% 와 같은 셈)."""
    duel = {}; con = {}
    for m in G:
        k = tuple(sorted((m['blueScenario'], m['redScenario']))); duel.setdefault(k, []).append(m)
        for c in k: con.setdefault(c, []).append(m)
    w = lambda X, c: sum(winner_side(m, 'Scenario') == c for m in X)
    return [(k, w(X, k[0]), w(X, k[1]), draws(X), len(X)) for k, X in sorted(duel.items())], {c: (w(X, c), len(X)) for c, X in sorted(con.items())}
outside = lambda w, n: not n <= 4 * w <= 3 * n                  # 25 ~ 75% 밖인가(정수로 셈해 소수 오차가 없다)
def records(D, out):
    G, B = join(D, A_ARMS), join(D, B_ARMS); A = [m for m in G if is_ht(m)]
    out('\n## 기록용 — 판정에 쓰지 않음')
    race_table(out, '종족별 승률(A 팔)', [('전체', G)] + [(f'상성 {KO[a]}-{KO[b]}', [m for m in G if races(m) == {a, b}]) for a, b in PAIRS])
    duel, con = scenario_records(G)
    out('\n### 컨셉 대 컨셉(A 팔)')
    for (a, b), x, y, d, n in duel: out(f'{a} {x} 대 {y} {b} (무승부 {d}, {n}판)')
    out('\n### 컨셉별 승률(A 팔, 경고선 25 ~ 75% 는 표시만)')
    for c, (w, n) in con.items(): out(f'{c}: {pct(w, n)}' + (' ← 25 ~ 75% 밖' if outside(w, n) else ''))

    x, y = wins(A, T), wins(B, T); p = paired(A, B)
    out('\n### 인간-초월: A 와 기준의 초월 승')
    out(f'A {pct(x, len(A))}(무승부 {draws(A)}) · 기준 {pct(y, len(B))}(무승부 {draws(B)}) · 차이 {x - y:+d}승')
    out(f'같은 목록 줄끼리: 둘 다 승 {p[0]} · A만 승 {p[1]} · 기준만 승 {p[2]} · 둘 다 패 {p[3] - p[4]} · 둘 다 못 이겼고 무승부가 낀 짝 {p[4]}')
    out('  (짝은 종족 · 맵 · 컨셉 · 진영이 같을 뿐이다. 난수에는 실행 안의 판 번호가 섞이므로 난수까지 같은 판은 아니다)')
    for sc in sorted({m[t + 'Scenario'] for m in A for t in ('blue', 'red') if m[t + 'Race'] == T}):
        q = [[m for m in X if sc in (m['blueScenario'], m['redScenario'])] for X in (A, B)]
        out(f'  {sc}: A {pct(wins(q[0], T), len(q[0]))} · 기준 {pct(wins(q[1], T), len(q[1]))}')

    race_table(out, '두 묶음별(A 팔)', [(f's2-{h}', join(D, [a for a in A_ARMS if a.startswith(f'a-s2-{h}')])) for h in 'ab'])
    # 결과 jsonl 에는 맵 종류 필드가 없어 씨앗 추출표의 값을 쓴다. 광산 수는 jsonl 필드이고 조건 검사에서 추출표와 맞춰 봤다.
    race_table(out, '맵 종류별(A 팔, 출처: r13/gen/seeds10000.csv 셋째 열)', [(k, [m for m in G if MTYPE[m['mapSeed']] == k]) for k in sorted({MTYPE[m['mapSeed']] for m in G})])
    race_table(out, '중립 광산 수별(A 팔, 출처: 결과 jsonl 의 neutralMineCount)', [(f'{k}개', [m for m in G if m['neutralMineCount'] == k]) for k in sorted({m['neutralMineCount'] for m in G})])

    out('\n### 60 ~ 180초 초월 생산(60-120 + 120-180, 진행 중 1판당)')
    for name, arms in (('A', A_ARMS), ('기준', B_ARMS)):
        for sc in sorted({m[t + 'Scenario'] for m in join(D, arms) for t in ('blue', 'red') if m[t + 'Race'] == T}):
            v = prod(D, arms, sc); out(f'{name} {sc}: {v[0]:.2f} + {v[1]:.2f} = {sum(v):.2f}' + (f' (지난 측정 {GAPS[sc]:.2f})' if sc in GAPS else ''))
    e = sum(bool(u.get('error')) for a in ARMS for u in D[a]['u'].values())
    if e: out(f'주의: 이동 기록에 오류가 적힌 판 {e} — 생산 수가 모자라게 세졌을 수 있다')

# ── 보고 ────────────────────────────────────────────────────────────────────
def report(D, out=print):
    conditions(D); out('## 자료 조건: 맞음(목록 · 순서, 대체 맵 없음, 광산 수, 시작 골드 400, 8배속, 이동 기록)')
    w = stops(D)
    out('\n## 3-1 중단 조건:', ' / '.join(w) if w else '없음')
    # 갱신 간격에는 승패가 드러나지 않으므로 중단이어도 보여 준다. 자료가 비었으면 건너뛴다.
    G, B = join(D, A_ARMS), join(D, B_ARMS); A = [m for m in G if is_ht(m)]
    if A and B:
        out(f'갱신 간격(판정용) 인간-초월: A {dt(A):.5f}초({len(A)}판) · 기준 {dt(B):.5f}초({len(B)}판), 차이 {100 * gap(A, B):+.2f}% (15% 초과면 중단)')
        out(f'갱신 간격(참고) A 전체: {dt(G):.5f}초({len(G)}판), 기준과 차이 {100 * gap(G, B):+.2f}%')
    if w:
        out('\n## 결론: 중단(3-1) — 경기 결과는 출력하지 않는다'); return STOP
    M = metrics(G); out('\n## 3-3 지표(A 팔 240판)')
    for name, text, c in M: out(f'{name}: {text} — {show(c)}')
    out(f'무승부 합계 {draws(G)}판(어느 쪽 승으로도 세지 않음)')
    for name, text, c in M:
        if name in ('상성 인간-정령', '상성 정령-초월') and c != {OK}:
            out(f'표시: {name}이 상성 통과 구간 밖 — Plan 3-3: A 탓이 아니라 새 맵의 영향으로 보고 사용자에게 보고한다')
    r = conclude([c for _, _, c in M])
    pick = lambda k: ', '.join(n for n, _, c in M if c == {k}) or '없음'
    out(f'\n## 결론: {r}\n재조정 칸: {pick(REDO)}\n보류 칸: {pick(HOLD)}\n정해지지 않은 칸: {", ".join(n for n, _, c in M if len(c) > 1) or "없음"}')
    if r == REDO: out('재조정은 1차와 2차를 합해 2회까지다. 다음 확인은 아직 안 쓴 시드(각 칸 14번째 이후)로 한다.')
    records(D, out); return r

def main(argv):
    """real 모드. 끝나는 코드를 돌려준다."""
    try: report(load(argv[1])); return 0
    except Refuse as e: print('판정 거부:', e)
    except (KeyError, ValueError, TypeError) as e: print('판정 거부: 결과 파일의 형식이 다름 —', type(e).__name__, e)   # 쓰다 만 줄, 빠진 필드 등
    return 3

# ── 시험(가짜 자료) ─────────────────────────────────────────────────────────
CON = {H: ['Human-MassRush', 'Human-RangedFire', 'Human-SiegeTech'], S: ['Spirit-ElementalRush', '', 'Spirit-AreaAttrition', 'Spirit-Expansion'],
       T: ['Trans-MobilityAssassin', 'Trans-RegenHold', 'Trans-RangedHarass', 'Trans-ForestExpansion']}
def fake(first=(40, 40, 40), blue=None, short=30, long=60, force=30, med=480.0, base=8):
    """모든 지표가 통과하는 가짜 자료. 값을 바꿔 경계를 만든다.
    first = 상성 3쌍(PAIRS 순서)에서 앞 종족의 승 수, blue = Blue 승 수, short · long · force = 300초 미만 · 600초 이상 · 강제 종료 판 수,
    med = 나머지 판의 길이(= 중앙값), base = 기준 팔의 초월 승 수"""
    D = {}
    for a in ARMS:
        g = []
        for l in SPEC[a]:
            x, y, s, p, q = l.split(',')
            g.append(dict(specLine=l, matchKey=l, blueRace=x, redRace=y, blueScenario=CON[x][int(p)], redScenario=CON[y][int(q)], mapSeed=int(s), actualMapSeed=int(s),
                          neutralMineCount=MINES[int(s)], startingGoldUsed=400, timeScale=8, winner='', endReason='CastleDestroyed', durationGameSec=med, avgDeltaTime=.012, error=None))
        # 이동 기록: 양쪽 모두 70초에 1기, 150초에 1기
        D[a] = dict(g=g, u={m['matchKey']: dict(units=[[i, s, 'x', 0, t, 0, 1] for i, (s, t) in enumerate((s, t) for s in 'BR' for t in (70, 150))], error=None) for m in g}, exit='0', pay=[100, 0])
    G = join(D, A_ARMS)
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
    for i, m in enumerate(join(D, B_ARMS)):
        t = 'Blue' if m['blueRace'] == T else 'Red'; m['winner'] = t if i < base else 'Red' if t == 'Blue' else 'Blue'
    return D
def test():
    n = 0; quiet = lambda *_: None
    def ok(got, want, name):
        nonlocal n; n += 1
        assert got == want, f'시험 실패 [{name}] 기대 {want}, 실제 {got}'
    def cell(D, name):
        conditions(D); return show(next(c for k, _, c in metrics(join(D, A_ARMS)) if k == name))[:len(ASK)]
    says = lambda D: (lambda L: (report(D, lambda *x: L.append(' '.join(map(str, x)))), '\n'.join(L))[1])([])
    run = lambda D: report(D, quiet)
    def refused(D):
        try: run(D); return False
        except Refuse: return True
    def edit(f, **k):
        D = fake(**k); f(D); return D
    def set_first(D, k, **v):                                    # A 팔 앞에서 k판을 고친다
        for m in join(D, A_ARMS)[:k]: m.update(v)

    # 1) 지표마다 경계값 양쪽
    for i, r in enumerate(RACES):
        for w, want in ((63, REDO), (64, HOLD), (71, HOLD), (72, OK), (88, OK), (89, HOLD), (96, HOLD), (97, REDO)):
            f = [40, 40, 40]; parts = [w // 2, w - w // 2]       # 그 종족이 낀 두 쌍에 승을 나눠 준다
            for j, (a, b) in enumerate(PAIRS):
                if r in (a, b): k = parts.pop(); f[j] = k if a == r else 80 - k
            D = fake(f); ok(wins(join(D, A_ARMS), r), w, f'{r} 승 수'); ok(cell(D, f'종족 승 {KO[r]}'), want, f'{r} {w}')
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
    for m, v in zip(join(D, A_ARMS), (299.999, 300.0, 599.999, 600.0)): m['durationGameSec'] = v
    t = {k: v for k, v, _ in metrics(join(D, A_ARMS))}
    ok([t[k].split('/')[0] for k in ('300초 미만', '300 ~ 600초', '600초 이상')], ['1', '238', '1'], '길이 끝값')

    # 2) 결론 순서: 중단 > 통과 > 보류(재조정 칸 없음) > 재조정
    ok(run(fake()), OK, '모두 통과')
    ok(run(fake(short=37)), HOLD, '보류 하나'); ok(run(fake(short=37, force=48, med=400)), HOLD, '보류 여럿')
    ok(run(fake(force=49)), REDO, '재조정 하나'); ok(run(fake(short=37, force=49)), REDO, '보류 + 재조정')
    bad = dict(first=(10, 70, 40), short=60, long=90, force=80)
    ok(run(fake(**bad)), REDO, '나쁜 자료'); ok(run(edit(lambda D: D[A_ARMS[0]].update(exit='1'), **bad)), STOP, '중단이 재조정보다 먼저')
    ok(run(edit(lambda D: D[A_ARMS[0]].update(exit='1'))), STOP, '중단이 통과보다 먼저')
    ok(run(fake(med=419.5)), ASK, '빈틈 + 나머지 통과'); ok(run(fake(med=540.5, short=37)), ASK, '빈틈 + 보류'); ok(run(fake(med=419.5, force=49)), REDO, '빈틈이어도 재조정 칸이 있으면 재조정')

    # 3) 3-1 중단의 이유들
    for name, f in (('종료 코드', lambda D: D[B_ARMS[1]].update(exit='2')), ('종료 코드 없음', lambda D: D[A_ARMS[5]].update(exit='없음')), ('판 수', lambda D: D[A_ARMS[2]]['g'].pop()),
                    ('기준 팔 전체 없음', lambda D: D[B_ARMS[0]].update(g=[], u={})), ('오류 판', lambda D: set_first(D, 1, error='x')), ('시간 초과', lambda D: set_first(D, 1, winner='Timeout', endReason='Timeout')),
                    ('PAY 이상', lambda D: D[A_ARMS[4]].update(pay=[9, 1])), ('PAY 0건', lambda D: D[A_ARMS[4]].update(pay=[0, 0])), ('PAY 파일 없음', lambda D: D[B_ARMS[0]].update(pay=[]))):
        ok(run(edit(f)), STOP, name)
    def slow(rate, pick): return lambda D: [m.update(avgDeltaTime=.012 * rate) for m in join(D, A_ARMS) if pick(m)]
    for rate, want in ((1.149, OK), (1.15, OK), (1.151, STOP), (.851, OK), (.849, STOP)): ok(run(edit(slow(rate, is_ht))), want, f'갱신 간격 {rate}')
    ok(run(edit(slow(2, lambda m: not is_ht(m)))), OK, '인간-초월이 아닌 판의 갱신 간격은 판정에 안 씀')
    s = says(edit(slow(1.151, is_ht))); ok('+15.10%' in s and '(참고) A 전체' in s, True, '갱신 간격 출력')
    ok(any(k in s for k in ('3-3 지표', '기록용', '무승부', ' 승 ', '승률')), False, '중단이면 승패를 내지 않음')

    # 4) 자료 조건이 어긋나면 거부
    for a in (A_ARMS[1], B_ARMS[1]):
        for k, v in (('actualMapSeed', 1), ('startingGoldUsed', 500), ('neutralMineCount', 9), ('timeScale', 4), ('specLine', 'z'), ('matchKey', '없는 판')):
            ok(refused(edit(lambda D: D[a]['g'][3].update({k: v}))), True, f'거부 {a} {k}')
    ok(refused(edit(lambda D: D[A_ARMS[0]]['g'].reverse())), True, '거부 순서'); ok(refused(edit(lambda D: D.update({A_ARMS[0]: D[A_ARMS[1]], A_ARMS[1]: D[A_ARMS[0]]}))), True, '거부 실행이 뒤바뀜')
    for a in (A_ARMS[0], B_ARMS[0]):
        try: conditions(fake(), {**SPEC, a: SPEC[a][1:]}); r = False
        except Refuse: r = True
        ok(r, True, f'거부 목록 파일이 서로 다름 {a}')
    ok(refused(edit(lambda D: (D[A_ARMS[0]].update(exit='1'), set_first(D, 1, startingGoldUsed=500)))), True, '거부가 중단보다 먼저(1차와 같음)')

    # 5) 무승부: 어느 쪽 승도 아니다
    def draw(D, race, pair, k):                                  # 그 쌍에서 race 가 이긴 k판을 강제 무승부로 바꾼다
        for m in [m for m in join(D, A_ARMS) if races(m) == set(pair) and winner_side(m, 'Race') == race][:k]: m.update(winner='Draw', endReason='Draw')
    D = edit(lambda D: draw(D, T, (H, T), 3), force=0); G = join(D, A_ARMS)
    ok([wins(G, r) for r in RACES] + [draws(G)], [80, 80, 77, 3], '무승부는 승에서 빠짐'); ok(sum(map(forced, G)), 3, '무승부로 끝난 720초 판은 강제 종료')
    ok('무승부 합계 3판' in says(D), True, '무승부 개수 표시')
    X = lambda **k: edit(lambda D: draw(D, H, (H, T), 1), first=(46, 28, 44), **k)      # 27 대 52, 무승부 1 → 보류 · 통과로 갈림
    ok(cell(X(), '상성 인간-초월'), ASK, '무승부로 칸이 갈림'); ok(run(X()), ASK, '갈린 칸 + 나머지 통과'); ok(run(X(short=37)), HOLD, '갈린 칸이어도 결론이 같으면 보류'); ok(run(X(short=49)), REDO, '갈린 칸 + 재조정')
    ok(cell(edit(lambda D: draw(D, H, (H, T), 2)), '상성 인간-초월'), OK, '무승부가 있어도 칸이 같으면 그대로')

    # 6) 기록용 셈
    D = fake(first=(40, 60, 40)); A = [m for m in join(D, A_ARMS) if is_ht(m)]; B = join(D, B_ARMS)
    for m in A + B: m['winner'] = 'Blue' if m['blueRace'] == H else 'Red'                # 먼저 모두 인간 승
    flip = lambda m: m.update(winner='Red' if m['winner'] == 'Blue' else 'Blue')
    b = {m['specLine']: m for m in B}
    for i, m in enumerate(A):
        if i < 12: flip(m)                                       # 0 ~ 11 A 초월 승
        if 7 <= i < 16: flip(b[m['specLine']])                   # 7 ~ 15 기준 초월 승
        if i == 20: m['winner'] = 'Draw'
    ok(paired(A, B), [5, 7, 4, 64, 1], '짝지은 표'); ok('둘 다 승 5 · A만 승 7 · 기준만 승 4 · 둘 다 패 63 · 둘 다 못 이겼고 무승부가 낀 짝 1' in says(D), True, '짝지은 표 출력')
    duel, con = scenario_records(join(fake(), A_ARMS))
    ok([len(duel), sum(x[4] for x in duel), sum(v[0] for v in con.values()), sum(v[1] for v in con.values())], [6, 240, 240, 480], '컨셉 합계')
    ok([outside(w, 40) for w in (9, 10, 30, 31)], [True, False, False, True], '컨셉 경고선')
    ok(prod(fake(), A_ARMS, 'Trans-RegenHold'), [1.0, 1.0], '생산 셈')
    D = fake()
    for m in join(D, A_ARMS): m['durationGameSec'] = 100.0
    ok(prod(D, A_ARMS, 'Trans-RegenHold'), [1.0, 0], '끝난 경기는 분모에서 빠짐')
    s = says(fake()); ok(all(f'{k} (48판' in s for k in ('Canyon', 'FullyOpen', 'ObstacleOpen', 'Outer', 'ThreeLane')) and all(f'{k}개 (120판' in s for k in (2, 4)) and all(f's2-{h} (120판' in s for h in 'ab'), True, '맵 · 광산 · 묶음 표의 판 수')
    ok('새 맵의 영향' in says(fake((57, 40, 40))), True, '정령전 표시'); ok('새 맵의 영향' in s, False, '정령전 표시 없음')

    # 7) 파일에서 읽는 전체 흐름과 끝나는 코드(메모리 폴더에 잠깐 쓰고 지운다)
    with tempfile.TemporaryDirectory(dir='/dev/shm') as d, contextlib.redirect_stdout(io.StringIO()) as buf:
        for a, r in fake().items():
            open(f'{d}/{a}.jsonl', 'w').write('\n'.join(map(json.dumps, r['g']))); open(f'{d}/{a}.exit', 'w').write('0\n'); open(f'{d}/{a}.pay', 'w').write('100 0\n')
            open(f'{d}/{a}-units.jsonl', 'w').write('\n'.join(json.dumps(dict(matchKey=k, **u)) for k, u in r['u'].items()))
        go = lambda: main(['real', d]); f = f'{d}/{A_ARMS[0]}.jsonl'; text = open(f).read()
        r1 = go(); o1 = buf.getvalue()
        open(f, 'w').write(text[:-30]); r2 = go(); open(f, 'w').write(text.replace('"startingGoldUsed": 400', '"startingGoldUsed": 600')); r3 = go()
        os.remove(f); buf.truncate(0); r4 = go(); o4 = buf.getvalue()
    ok((r1, f'결론: {OK}' in o1), (0, True), '코드 0 통과'); ok(r2, 3, '코드 3 잘린 파일'); ok(r3, 3, '코드 3 시작 골드'); ok((r4, '결론: 중단' in o4), (0, True), '코드 0 결과 파일 없음 = 중단')
    print(f'시험 {n}개 모두 통과')

if __name__ == '__main__':
    if sys.argv[1:] == ['test']: test()
    elif sys.argv[1:] == ['test', 'show']: report(fake((44, 50, 38)))    # 출력 모양을 보는 가짜 보고
    elif len(sys.argv) == 3 and sys.argv[1] == 'real': sys.exit(main(sys.argv[1:]))
    else: sys.exit('사용: test | real <폴더>')

#!/usr/bin/env python3
# ============================================================================
# analyze_outer.py — 외곽형 원인 확인 2단계 분석 (Plan.md 1 · 3-3 · 5 · 6 · 8절을 그대로 옮긴 것)
#
# 2단계 측정 결과를 보기 전에 작성했다(game-programmer, 2026-12-23).
# 쓰는 법 (모두 python3 -I):
#   analyze_outer.py test                      가짜 자료 시험 F-1 ~ F-6 + 파일 전체 흐름 시험
#   analyze_outer.py check <x.jsonl> <x-units.jsonl>   작은 실행의 V-10 · V-11 만 확인(지표는 출력하지 않음)
#   analyze_outer.py real <결과 폴더>          본 판정. 폴더에 아래 파일이 있어야 한다
#       outer-a.jsonl  outer-a-units.jsonl  outer-a.exit(Unity 종료 코드 한 글자)   (b도 같음)
# 어느 확인이든 틀리면 「판정」을 출력하지 않고 종료 코드 1로 끝난다.
# ============================================================================
import csv, gzip, itertools, json, os, sys, tempfile, copy
from collections import Counter, defaultdict, deque
import numpy as np

SP = '/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/outer'
R13 = '/home/user/Hexiege/Assets/_Project/Docs/_Tasks/2026-12-23/19_00_balancing-r13-result'
W, H = 11, 21                                  # 맵 너비 · 높이
BC, RC = 19 * W + 5, 1 * W + 5                 # Blue 성 (열 5, 행 19) · Red 성 (열 5, 행 1)
TYPES = ['Outer', 'ThreeLane', 'FullyOpen']
KO = {'Outer': '외곽형', 'ThreeLane': '3갈래형', 'FullyOpen': '완전개방형'}
WIN, SHORT = (60, 240), (60, 180)              # 표본 창(양 끝 포함)
DEEP = 4                                       # 「상대 진영 깊숙이」

# ── 1절: 칸 계산 ─────────────────────────────────────────────────────────────
def level(i):                                  # 높이 단계
    r, c = divmod(i, W); return 2 * r + (c & 1)
def hexdist(a, b):                             # 막힌 칸을 무시한 칸 거리
    dq = abs(a % W - b % W); dl = abs(level(a) - level(b))
    return dq + max(0, (dl - dq) // 2)
NB = [[j for j in range(W * H) if j != i and hexdist(i, j) == 1] for i in range(W * H)]
HD = [[hexdist(i, j) for j in range(W * H)] for i in range(W * H)]
def in_mid(i): return 16 <= level(i) <= 26     # 가운데 구간
def lane(i, outer):                            # 0 왼쪽 · 1 가운데 · 2 오른쪽
    c = i % W
    if outer: return 0 if c <= 4 else 2 if c >= 6 else 1
    return 0 if c <= 3 else 2 if c >= 7 else 1

class Map:
    """한 맵의 지형. steps[팀][칸] = 그 팀 성에서의 이동 칸 수(막힌 칸 · 광산은 못 지남, 건물은 무시)."""
    def __init__(self, typ, tiles, mines, mine_n=0, castle_steps=None):
        self.type, self.mine_n, self.castle_steps = typ, mine_n, castle_steps
        self.wall = [tiles[i] == '2' or i in mines for i in range(W * H)]
        self.steps = {'B': self.bfs(BC), 'R': self.bfs(RC)}
        self.patched = 0                       # 이동 칸 수를 구할 수 없어 이웃으로 메운 건수
    def bfs(self, s):
        d = [None] * (W * H); d[s] = 0; q = deque([s])
        while q:
            u = q.popleft()
            for v in NB[u]:
                if d[v] is None and not self.wall[v]: d[v] = d[u] + 1; q.append(v)
        return d
    def st(self, team, i):
        d = self.steps[team]
        if d[i] is not None: return d[i]
        near = [d[j] for j in NB[i] if d[j] is not None]   # 8절: 이웃의 가장 작은 값 + 1
        if not near: raise ValueError(f'이동 칸 수를 구할 수 없고 이웃도 없는 칸 {i} — 멈추고 보고')
        self.patched += 1; return min(near) + 1
    def depth(self, team, i):                  # 전진 깊이 = 자기 성까지 − 상대 성까지
        return self.st(team, i) - self.st('R' if team == 'B' else 'B', i)

def load_maps():
    M = {}
    for r in csv.DictReader(open(R13 + '/r13-map-features.csv')):
        mines = {int(x) for x in r['neutralMineIndices'].split(';') if x} | {int(x.split(':')[1]) for x in r['startingMineIndices'].split(';')}
        M[int(r['seed'])] = Map(r['mapType'], r['tiles'], mines, int(r['neutralMineCount']), int(r['castlePathSteps']))
    return M

# ── 5절: 한 판의 지표 ───────────────────────────────────────────────────────
NAN = float('nan')
def metrics(rec, m):
    """이동 기록 한 줄(rec)과 맵(m)에서 5절의 값을 모두 구한다. 구할 수 없는 값은 NaN."""
    U = {u[0]: dict(team=u[1], healer=u[3], born=u[4]) for u in rec['units']}
    outer = m.type == 'Outer'
    foe = {'B': 'R', 'R': 'B'}; castle = {'B': BC, 'R': RC}
    # 시각마다 전투 유닛(힐러 제외)만 남긴다: [(시각, [(번호, 팀, 칸)])]
    S = [(t, [(i, U[i]['team'], c) for i, c in a if not U[i]['healer']]) for t, a in rec['samples']]
    o = {}
    def both(win, thr):
        s = [a for t, a in S if win[0] <= t <= win[1]]
        if not s: return NAN, NAN
        two = one = 0
        for a in s:
            d = {k: any(k == x and m.depth(x, c) >= thr for _, x, c in a) for k in 'BR'}
            two += d['B'] and d['R']; one += d['B'] != d['R']
        return two / len(s), one / len(s)
    o['cross'], o['oneside'] = both(WIN, DEEP)
    o['cross_short'] = both(SHORT, DEEP)[0]
    o['cross_d0'], o['cross_d6'] = both(WIN, 0)[0], both(WIN, 6)[0]
    for key, sp in (('difflane', outer), ('difflane_samecol', False)):
        n = {'B': [0] * 3, 'R': [0] * 3}
        for t, a in S:
            if WIN[0] <= t <= WIN[1]:
                for _, k, c in a:
                    if in_mid(c): n[k][lane(c, sp)] += 1
        sb, sr = sum(n['B']), sum(n['R'])
        o[key] = 1 - sum(x / sb * y / sr for x, y in zip(n['B'], n['R'])) if sb and sr else NAN
    # 죽은 자리: 전체 경기, 이동 칸 수 5 이하면 성 근처
    dead = [(U[i]['team'], c) for _, i, c in rec['deaths'] if not U[i]['healer']]
    own = sum(m.st(k, c) <= 5 for k, c in dead)
    enemy = sum(m.st(k, c) > 5 and m.st(foe[k], c) <= 5 for k, c in dead)
    n = len(dead); o['dead_own'], o['dead_enemy'], o['dead_mid'] = ((own / n, enemy / n, (n - own - enemy) / n) if n else (NAN,) * 3)
    # 마주치지 않고 닿음 · 닿기까지 걸린 시간: 전체 경기의 표본을 시간 순서로 따라간다
    met, reach = set(), {}
    for t, a in S:
        for i, k, c in a:
            if i in reach: continue
            dc = HD[c][castle[foe[k]]]
            if dc > 6 and any(x != k and HD[c][y] <= 4 for _, x, y in a): met.add(i)  # 자신이 성 앞 6칸 밖일 때만 센다
            if dc <= 3: reach[i] = t
    o['reached'] = len(reach)
    o['unmet'] = sum(i not in met for i in reach) / len(reach) if reach else NAN
    o['reach_sec'] = float(np.median([t - U[i]['born'] for i, t in reach.items()])) if reach else NAN
    return o

# ── 6절: 판정 ───────────────────────────────────────────────────────────────
BK = {('Human','Spirit',1,2):0,('Human','Transcendence',0,1):0,('Human','Transcendence',2,3):1,('Spirit','Transcendence',0,0):1,('Human','Spirit',2,3):2,('Spirit','Transcendence',2,2):2}
def matchup(spec):                             # 진영을 뺀 대진(종족·컨셉 두 쌍)
    b, r, _, i, j = spec.split(','); i, j = int(i), int(j)
    return (b, r, i, j) if (b, r, i, j) in BK else (r, b, j, i)
def block(spec): return BK[matchup(spec)]      # 대진 묶음 0 ~ 2
CMB = [list(c) for c in itertools.combinations(range(4), 2)]   # 층 안 4개 맵에서 앞 종류가 될 2개를 고르는 6가지
SEL = np.array([[1 if i in c else -1 for i in range(4)] for c in CMB]) / 2.0   # 층 안 평균 차이의 계수

def perm_p(strata):
    """strata = 6층 × 4값(앞 2개 = 외곽형, 뒤 2개 = 견줄 종류). 6^6 = 46,656가지를 모두 세어 (차이, 양쪽 p)."""
    d = np.asarray(strata) @ SEL.T              # 6층 × 6가지의 층별 차이
    s = np.zeros(1)
    for k in range(6): s = (s[:, None] + d[k][None, :]).ravel()
    assert len(s) == 46656
    obs = d[:, CMB.index([0, 1])].sum()
    return obs / 6, float(np.mean(np.abs(s) >= abs(obs) - 1e-9))

def judge(val, info):
    """val[맵] = 맵 평균, info[맵] = (종류, 묶음, 광산 수). 2단계 검정 결과를 돌려준다."""
    cell = defaultdict(list)
    for s in sorted(val): cell[info[s]].append(val[s])
    res = []
    for other in TYPES[1:]:
        st = [cell['Outer', b, k] + cell[other, b, k] for b in range(3) for k in (2, 4)]
        assert all(len(x) == 4 for x in st), '층마다 두 종류의 맵이 2개씩이어야 한다'
        res.append(perm_p(st))
    lo, hi = sorted(range(2), key=lambda i: res[i][1])   # Holm 보정
    adj = [0, 0]; adj[lo] = min(1, 2 * res[lo][1]); adj[hi] = min(1, max(adj[lo], res[hi][1]))
    ok = all(res[i][0] > 0 and adj[i] < .05 for i in (0, 1))
    return dict(diff=[r[0] for r in res], p=[r[1] for r in res], holm=adj, ok=ok)

def reg_ci(val, info):
    """맵 단위 회귀(종류 + 묶음 + 광산 수)로 외곽형 − 다른 종류의 95% 구간. 맵 36개 − 계수 6개 = 자유도 30."""
    k = sorted(val); y = np.array([val[s] for s in k])
    X = np.array([[1, info[s][0] == 'ThreeLane', info[s][0] == 'FullyOpen', info[s][1] == 1, info[s][1] == 2, info[s][2] == 4] for s in k], float)
    b = np.linalg.lstsq(X, y, rcond=None)[0]; r = y - X @ b
    V = r @ r / (len(k) - 6) * np.linalg.inv(X.T @ X); T = 2.0423
    return [(-b[j], -b[j] - T * V[j, j] ** .5, -b[j] + T * V[j, j] ** .5) for j in (1, 2)]

def ranks(x):                                  # 같은 값은 평균 순위
    x = np.asarray(x, float); return np.array([((x < v).sum() + (x <= v).sum() + 1) / 2 for v in x])
def spearman(x, y):
    a, b = ranks(np.round(x, 9)), ranks(np.round(y, 9))
    return float(np.corrcoef(a, b)[0, 1]) if a.std() and b.std() else NAN
def center(v, g):
    v = np.array(v, float)
    for u in set(g): i = [j for j, x in enumerate(g) if x == u]; v[i] -= v[i].mean()
    return v
def nanmean(v): v = [x for x in v if x == x]; return float(np.mean(v)) if v else NAN

# ── 8절: 확인 V-9 ~ V-12 ────────────────────────────────────────────────────
def read(p):
    op = gzip.open if p.endswith('.gz') else open
    return [json.loads(l) for l in op(p, 'rt', encoding='utf-8-sig') if l.strip()]
def check_units(G, UL, sample_sec=2):
    """V-10 · V-11. 틀린 점의 목록을 돌려준다(비었으면 통과)."""
    bad = []
    if len(G) != len(UL): bad.append(f'V-10 줄 수 {len(G)} vs {len(UL)}')
    if [g['matchKey'] for g in G] != [u['matchKey'] for u in UL]: bad.append('V-10 matchKey 다름')
    if bad: return bad                          # 줄이 어긋났으면 판끼리 견주는 것은 뜻이 없다
    for g, u in zip(G, UL):
        k = g['matchKey']; T = {x[0]: x[1] for x in u['units']}
        def need(ok, msg):
            if not ok: bad.append(f'{msg} [{k}]')
        need(u['rev'] == 1 and u['sampleSec'] == sample_sec and u['castles'] == [BC, RC] and u['specLine'] == g['specLine'] and u['mapSeed'] == g['mapSeed'], 'V-10 머리 값')
        need(u['error'] is None, f"V-10 error {u['error']}"); need(u['rngChanged'] == 0, f"V-10 rngChanged {u['rngChanged']}")
        need(len(T) == len(u['units']), 'V-11 유닛 번호 겹침')
        prod = Counter(x[1] for x in u['units'] if x[6]); died = Counter(T.get(i) for _, i, _ in u['deaths'])
        need((prod['B'], prod['R']) == (g['producedBlue'], g['producedRed']), f"V-11 생산 {dict(prod)} vs {g['producedBlue']},{g['producedRed']}")
        need((died['B'], died['R']) == (g['diedBlue'], g['diedRed']) and None not in died, f"V-11 죽음 {dict(died)} vs {g['diedBlue']},{g['diedRed']}")
        need(len({d[1] for d in u['deaths']}) == len(u['deaths']), 'V-11 한 유닛이 두 번 죽음')
        ts = [t for t, _ in u['samples']]
        need(ts == [i * sample_sec for i in range(len(ts))] and g['durationGameSec'] - sample_sec - .5 <= ts[-1] <= g['durationGameSec'] + .001, f'V-11 표본 시각이 빠짐(끝 {ts[-1] if ts else None}, 경기 {g["durationGameSec"]})')
        at = dict((t, a) for t, a in u['samples'])
        for s in g['samples']:
            n = Counter(T.get(i) for i, _ in at.get(s['t'], []))
            need(s['t'] in at and (n['B'], n['R']) == (s['unitsBlue'], s['unitsRed']), f"V-11 {s['t']}초 유닛 수 {dict(n)} vs {s['unitsBlue']},{s['unitsRed']}")
    return bad

def check_run(G, UL, exits, specs, old):
    """V-9 ~ V-12. (출력할 줄, 틀린 점)을 돌려준다. old = r13 결과의 specLine → 기록."""
    out, bad = [], []
    if any(e != '0' for e in exits): bad.append(f'V-9 종료 코드 {exits}')
    if len(G) != 144: bad.append(f'V-9 줄 수 {len(G)}')
    e = [g['matchKey'] for g in G if g['endReason'] in ('Error', 'Timeout') or g['winner'] in ('Error', 'Timeout') or g['error']]
    if e: bad.append(f'V-9 Error/Timeout {e}')
    if sorted(g['specLine'] for g in G) != sorted(specs) or len(set(specs)) != 144: bad.append('V-9 specLine 목록이 다름')
    if any(g['startingGoldUsed'] != 400 or g['actualMapSeed'] != g['mapSeed'] for g in G): bad.append('V-9 시작 골드나 맵 시드가 다름')
    bad += check_units(G, UL)
    if all(g['specLine'] in old for g in G) and G:
        a, b = np.mean([g['avgDeltaTime'] for g in G]), np.mean([old[g['specLine']]['avgDeltaTime'] for g in G])
        out.append(f'V-12 빠르기: 평균 화면 갱신 간격 {a:.5f}초, r13 {b:.5f}초, 차이 {100*(a/b-1):+.1f}% (기준 10% 이내)')
        if abs(a / b - 1) > .1: out.append('V-12 빠르기: 기준 10%를 넘었으나 사용자가 예외로 승인함(2026-12-23)')
        if abs(a / b - 1) > .102: bad.append('V-12 빠르기가 승인된 예외 범위도 넘음')
        d = defaultdict(list)
        for g in G: d[g['mapSeed']].append(g['durationGameSec'] - old[g['specLine']]['durationGameSec'])
        v = np.array([np.mean(x) for x in d.values()]); h = 2.0301 * v.std(ddof=1) / len(v) ** .5     # t(35), 맵 36개
        out.append(f'V-12 결과: 경기 시간 차이(이번 − r13) 맵 평균 {v.mean():+.1f}초, 95% 구간 {v.mean()-h:+.1f} ~ {v.mean()+h:+.1f} (0을 포함해야 함)')
        if not v.mean() - h <= 0 <= v.mean() + h: bad.append('V-12 경기 시간 차이의 구간이 0을 벗어남 (영향이 없어도 20번에 한 번쯤 일어난다 — Plan 3-3)')
    else: bad.append('V-12 r13에 없는 specLine')
    return out, bad

# ── 본 분석 ─────────────────────────────────────────────────────────────────
LABEL = dict(cross='★엇갈림(주 지표, 60~240초)', cross_short='엇갈림 60~180초', cross_d0='엇갈림(깊이 0)', cross_d6='엇갈림(깊이 6)', oneside='한쪽만 깊숙이',
             difflane='다른 통로 확률', difflane_samecol='다른 통로(외곽도 같은 열)', dead_own='죽은 자리: 자기 성 근처', dead_enemy='죽은 자리: 상대 성 근처', dead_mid='죽은 자리: 가운데',
             unmet='마주치지 않고 닿음', reached='닿은 전투 유닛 수', reach_sec='닿기까지(초)')

LAST_BAD = []                                  # 마지막 real() 에서 틀린 점(시험이 까닭까지 확인하려고 쓴다)
def real(folder, specdir=SP, stage1=SP + '/stage1/stage1-paths.csv', maps=None, quiet=False):
    maps = maps or load_maps(); G, UL, exits = [], [], []
    for r in 'ab':
        G += read(f'{folder}/outer-{r}.jsonl')
        p = f'{folder}/outer-{r}-units.jsonl'; UL += read(p if os.path.exists(p) else p + '.gz')
        q = f'{folder}/outer-{r}.exit'; exits.append(open(q).read().strip() if os.path.exists(q) else '없음')
    specs = [x for r in 'ab' for x in open(f'{specdir}/outer-spec-{r}.txt').read().strip().split(';')]
    old = {g['specLine']: g for r in 'ab' for g in read(f'{R13}/r13-{r}.jsonl')}
    out, bad = check_run(G, UL, exits, specs, old)
    P = (lambda *a: None) if quiet else print
    LAST_BAD[:] = bad
    for l in out: P(l)
    if bad:
        P(f'확인에서 {len(bad)}건이 틀렸다. 판정하지 않는다.')
        for b in bad[:40]: P('  -', b)
        return None
    P('V-9 ~ V-12 모두 통과')
    assert all(m.st('B', RC) == m.castle_steps + 2 for m in maps.values()), '이동 칸 수가 CSV + 2와 다르다'
    row = [dict(metrics(u, maps[g['mapSeed']]), seed=g['mapSeed'], spec=g['specLine'], dur=g['durationGameSec']) for g, u in zip(G, UL)]
    P('이동 칸 수를 이웃으로 메운 건수(광산 · 막힌 칸 위 유닛):', sum(m.patched for m in maps.values()))
    by = defaultdict(list)
    for r in row: by[r['seed']].append(r)
    info = {s: (maps[s].type, block(v[0]['spec']), maps[s].mine_n) for s, v in by.items()}
    avg = {k: {s: nanmean([r[k] for r in v]) for s, v in by.items()} for k in list(LABEL) + ['dur']}
    P('\n[종류별 맵 평균의 평균]  ' + ' | '.join(KO[t] for t in TYPES))
    for k, name in LABEL.items():
        f = 1 if k in ('reached', 'reach_sec') else 100
        P(f'  {name:24}', ' | '.join(f"{f*nanmean([avg[k][s] for s in by if info[s][0] == t]):7.1f}" + ('%' if f == 100 else ' ') + f" (판 {sum(r[k] == r[k] for s in by if info[s][0] == t for r in by[s])})" for t in TYPES))
    J = {k: judge(avg[k], info) for k in ('cross', 'cross_short')}
    P('\n[2단계 검정 — 모든 경우 46,656가지]')
    for k in J:
        ci = reg_ci(avg[k], info)
        for i, t in enumerate(TYPES[1:]):
            P(f"  {LABEL[k]}: 외곽형 − {KO[t]} {100*J[k]['diff'][i]:+.1f}%p (95% 구간 {100*ci[i][1]:+.1f} ~ {100*ci[i][2]:+.1f}), p={J[k]['p'][i]:.5f}, Holm={J[k]['holm'][i]:.5f}")
    s2 = J['cross']['ok']; edge = J['cross_short']['ok'] != s2
    P('\n[엇갈림(60~180초)과 경기 시간의 순위 상관 — 음수면 엇갈릴수록 짧다. 판정에 쓰지 않음]')
    rho = {}
    for t in TYPES:
        q = [s for s in sorted(by) if info[s][0] == t]; b = [info[s][1] for s in q]
        a = spearman(center([avg['cross_short'][s] for s in q], b), center([avg['dur'][s] for s in q], b))
        g = [r for s in q for r in by[s]]; mu = [matchup(r['spec']) for r in g]
        rho[t] = (a, spearman(center([r['cross_short'] for r in g], mu), center([r['dur'] for r in g], mu)))
        P(f'  {KO[t]}: 맵 {len(q)}개 {rho[t][0]:+.2f}, 판 {len(g)}개 {rho[t][1]:+.2f}')
    # 1단계 값(이미 계산해 둔 CSV)
    S1 = defaultdict(list); starts = {}
    for r in csv.DictReader(open(stage1)):
        S1[r['mapType']].append(float(r['diffShare'])); starts[int(r['seed'])] = {'B': set(map(int, r['startBlue'].split(';'))), 'R': set(map(int, r['startRed'].split(';')))}
    m1 = {t: float(np.mean(S1[t])) for t in TYPES}
    s1 = m1['Outer'] >= .7 and all(m1['Outer'] - m1[t] >= .3 for t in TYPES[1:])
    hit = [x[5] in starts[u['mapSeed']][x[1]] for u in UL for x in u['units'] if x[6]]
    P(f'\n[2-4절] 실제로 유닛이 나온 칸이 1단계 출발 칸 3개 가운데 하나였던 비율 {100*np.mean(hit):.1f}% ({sum(hit)}/{len(hit)})')
    P(f"[판정] 1단계 {'충족' if s1 else '미충족'} ({', '.join(f'{KO[t]} {100*m1[t]:.1f}%' for t in TYPES)}) · 2단계 {'충족' if s2 else '미충족'}{' (경계: 60~180초로는 판정이 달라짐)' if edge else ''}")
    P('       H1 엇갈림:', '지지' if s1 and s2 else f"일부 지지({'1' if s1 else '2'}단계만)" if s1 or s2 else '기각')
    if s1 and s2 and rho['Outer'][0] > 0: P('       ⚠️ 외곽형에서 엇갈림이 큰 맵일수록 오히려 길었다(5-3 방향 반대) — 판정 옆에 함께 적을 것')
    return dict(ok=s2, s1=s1, edge=edge, avg=avg, info=info)

# ── 7절: 가짜 자료 시험 ─────────────────────────────────────────────────────
def T(c, r): return r * W + c
def rot(i): r, c = divmod(i, W); return (21 - r - (c & 1)) * W + 10 - c      # 180도 회전(Blue 성 ↔ Red 성)
def flip(rec):                                 # F-6: 팀을 바꾸고 칸을 180도 회전
    x = copy.deepcopy(rec); sw = {'B': 'R', 'R': 'B'}
    for u in x['units']: u[1] = sw[u[1]]; u[5] = rot(u[5])
    for d in x['deaths']: d[2] = rot(d[2])
    for s in x['samples']:
        for a in s[1]: a[1] = rot(a[1])
    return x

def test_hand():
    m = Map('Outer', '0' * (W * H), set())     # 빈 맵 — 이동 칸 수가 칸 거리와 같아 손으로 셀 수 있다
    assert m.st('B', RC) == 18 and (m.depth('B', T(4, 9)), m.depth('B', T(5, 8)), m.depth('R', T(5, 12)), m.depth('R', T(6, 12))) == (3, 4, 4, 3)
    # 경기 1: 200초에 끝나 표본이 끊긴다. 2번은 힐러, 5번은 생산 알림이 없는 유닛.
    g1 = dict(units=[[1,'B','A',0,45,T(4,12),1],[2,'B','BloomFairy',1,50,T(5,17),1],[3,'R','A',0,41,T(5,3),1],[4,'R','A',0,130,T(5,3),1],[5,'B','A',0,180,T(7,10),0]],
        deaths=[[150.2,3,T(5,13)],[190,2,T(5,17)],[195,1,T(5,4)],[199,4,T(6,3)]],
        samples=[[0,[]],[60,[[1,T(4,9)],[2,T(5,5)],[3,T(5,12)]]],[120,[[1,T(5,8)],[2,T(5,5)],[3,T(5,13)]]],[180,[[1,T(5,4)],[2,T(5,5)],[4,T(6,12)],[5,T(7,10)]]]])
    # 60초: 1번 깊이 3(아님) · 3번 깊이 4 → 한쪽 / 120초: 깊이 4 · 6 → 엇갈림 / 180초: 1번만 → 한쪽
    # 통로: Blue 왼1 가운데1 오른1, Red 가운데1 오른1 → 1 − (1/3·1/2 + 1/3·1/2) = 2/3. 같은 열이면 Blue 가운데2 오른1, Red 가운데2 → 1/3
    # 죽음(힐러 뺌): 3번은 Blue 성에서 6칸 → 가운데, 1번은 상대 성 3칸, 4번은 자기 성 2칸. 1번은 60초에 3번과 4칸 → 마주침. 180 − 45 = 135초
    w1 = dict(cross=1/3, oneside=2/3, cross_short=1/3, cross_d0=1, cross_d6=0, difflane=2/3, difflane_samecol=1/3, dead_own=1/3, dead_enemy=1/3, dead_mid=1/3, reached=1, unmet=0, reach_sec=135)
    # 경기 2: 300초까지. 300초의 엇갈림은 창 밖이라 세지 않는다.
    g2 = dict(units=[[1,'B','A',0,50,T(5,18),1],[2,'R','A',0,40,T(5,2),1],[7,'R','A',0,30,T(5,2),1],[9,'B','A',0,55,T(5,18),1],[10,'R','A',0,50,T(5,3),1]],
        deaths=[[100,10,T(5,11)]],
        samples=[[0,[]],[60,[[1,T(0,15)],[2,T(10,5)],[7,T(5,2)],[9,T(5,10)],[10,T(5,11)]]],[120,[[1,T(0,8)],[2,T(10,12)],[7,T(5,2)],[9,T(5,9)]]],[180,[[1,T(1,3)],[2,T(9,16)],[7,T(5,2)],[9,T(5,9)]]],
                 [240,[[1,T(4,3)],[2,T(5,17)],[7,T(5,2)],[9,T(5,4)]]],[300,[[1,T(4,3)],[2,T(5,17)]]]])
    # 120초는 Blue만(1번 깊이 5, 2번 깊이 3), 180 · 240초는 둘 다 → 2/4, 한쪽 1/4. 통로: Blue 왼1 가운데3, Red 가운데1 오른1 → 1 − 3/4·1/2 = 5/8
    # 1번 · 2번은 성 앞 6칸 밖에서 적을 만난 적이 없고 9번은 60초에 10번 옆 → 2/3. 걸린 시간 190 · 200 · 185의 가운데 190
    w2 = dict(cross=2/4, oneside=1/4, cross_short=1/3, cross_d0=1, cross_d6=2/4, difflane=5/8, difflane_samecol=5/8, dead_own=0, dead_enemy=0, dead_mid=1, reached=3, unmet=2/3, reach_sec=190)
    for n, g, w in (('경기1', g1, w1), ('경기2', g2, w2)):
        for tag, x in (('F-1', g), ('F-6', flip(g))):
            v = metrics(x, m); bad = {k: (v[k], w[k]) for k in w if not abs(v[k] - w[k]) < 1e-9}
            assert not bad and set(w) == set(v), (tag, n, bad); print(f'{tag} {n}: 지표 {len(w)}개 모두 손계산과 같음')
    mm = Map('Outer', '0' * (W * H), {T(5, 8)}); assert mm.st('R', T(5, 8)) == 7 and mm.patched == 1   # 광산 위 = 이웃 최소 6 + 1
    # 유닛이 없는 시각도 분모에 넣는다 / 셀 유닛이 없으면 NaN
    e = metrics(dict(units=[], deaths=[], samples=[[t, []] for t in range(0, 300, 60)]), m); assert e['cross'] == 0 and e['difflane'] != e['difflane'] and e['unmet'] != e['unmet']

def fake_info(maps):
    specs = [x for r in 'ab' for x in open(f'{SP}/outer-spec-{r}.txt').read().strip().split(';')]
    return {int(x.split(',')[2]): (maps[int(x.split(',')[2])].type, block(x), maps[int(x.split(',')[2])].mine_n) for x in specs}, specs

def test_judge(maps):
    info, specs = fake_info(maps); seeds = [int(x.split(',')[2]) for x in specs]; rng = np.random.default_rng(20261223)
    c = Counter(info.values()); assert len(info) == 36 and len(c) == 18 and set(c.values()) == {2}
    def sim(mean):                              # 판마다 맵 효과 + 판 효과를 준 144판 → 맵 평균
        eff = {s: rng.normal(0, .08) for s in info}; v = defaultdict(list)
        for s in seeds: v[s].append(min(1, max(0, mean[info[s][0]] + eff[s] + [.03, 0, -.03][info[s][1]] + rng.normal(0, .15))))
        return judge({s: float(np.mean(x)) for s, x in v.items()}, info)
    n = 1000; R = [sim(dict.fromkeys(TYPES, .3)) for _ in range(n)]; k = sum(r['ok'] for r in R); one = [sum(r['p'][i] < .05 for r in R) / n for i in (0, 1)]
    print(f'F-2 차이 없음: 충족 {k}/{n} = {100*k/n:.1f}% (비교 하나씩의 p<0.05 비율 {100*one[0]:.1f}% · {100*one[1]:.1f}% — 5% 근처여야 검정이 맞다)'); assert k <= .05 * n and all(.025 < x < .075 for x in one)
    for tag, mean, want in (('F-3 외곽형만 높음', dict(Outer=.7, ThreeLane=.3, FullyOpen=.3), True), ('F-4 3갈래형도 높음', dict(Outer=.7, ThreeLane=.7, FullyOpen=.3), False), ('F-5 외곽형이 낮음', dict(Outer=.2, ThreeLane=.6, FullyOpen=.6), False)):
        k = sum(sim(mean)['ok'] for _ in range(100)); print(f'{tag}: 충족 {k}/100 (맞는 답 {"충족" if want else "미충족"})'); assert k == 100 if want else k <= 5
    p = perm_p([[1, 1, 0, 0]] * 6); assert p[0] == 1 and abs(p[1] - 2 / 46656) < 1e-12        # 가장 치우친 경우 = 46,656가지 중 2가지

def test_files(maps):
    """가짜 결과 파일로 real() 전체를 돌려 본다. 확인(V-9 ~ V-12)이 틀린 자료를 정말 거르는지도 본다."""
    old = {g['specLine']: g for r in 'ab' for g in read(f'{R13}/r13-{r}.jsonl')}; rng = np.random.default_rng(7)
    def make(deep):                             # deep[종류] = 두 팀이 동시에 깊숙이 있을 확률
        F = {}
        for r in 'ab':
            G, UL = [], []
            for x in open(f'{SP}/outer-spec-{r}.txt').read().strip().split(';'):
                g = copy.deepcopy(old[x]); seed = g['mapSeed']; m = maps[seed]; g['durationGameSec'] = max(200.5, g['durationGameSec'] + rng.normal(0, 5))
                n = int(g['durationGameSec'] // 2) + 1; S = []
                a, b = [min((i for i in range(W * H) if m.steps['B'][i] is not None and m.steps['R'][i] is not None), key=lambda i: abs(m.depth(k, i) - 8)) for k in 'BR']
                for j in range(n): S.append([j * 2, [[1, a], [2, b if rng.random() < deep[m.type] else a]]])
                U = [[1, 'B', 'A', 0, 0.5, a, 1], [2, 'R', 'A', 0, 0.5, b, 1], [3, 'R', 'A', 0, 1, b, 1]]
                g.update(producedBlue=1, producedRed=2, diedBlue=0, diedRed=1, samples=[dict(s, unitsBlue=1, unitsRed=1) for s in g['samples'] if s['t'] <= (n - 1) * 2])
                G.append(g); UL.append(dict(rev=1, matchKey=g['matchKey'], specLine=x, mapSeed=seed, sampleSec=2, castles=[BC, RC], units=U, deaths=[[1.5, 3, b]], samples=S, rngChanged=0, error=None))
            F[r] = (G, UL)
        return F
    def run(F, exit='0', quiet=True):
        with tempfile.TemporaryDirectory() as d:
            for r in 'ab':
                for suf, L in zip(('.jsonl', '-units.jsonl'), F[r]): open(f'{d}/outer-{r}{suf}', 'w').write(''.join(json.dumps(x) + '\n' for x in L))
                open(f'{d}/outer-{r}.exit', 'w').write(exit)
            return real(d, maps=load_maps(), quiet=quiet)
    hi = make(dict(Outer=.8, ThreeLane=.3, FullyOpen=.3)); r = run(hi, quiet=False); assert r and r['ok'] and not r['edge']
    r = run(make(dict(Outer=.3, ThreeLane=.8, FullyOpen=.3))); assert r and not r['ok']
    def broken(name, f, tag='', **k):          # tag = 이 까닭으로 거부돼야 한다(다른 까닭이 섞이면 시험 실패)
        F = copy.deepcopy(hi); f(F); assert run(F, **k) is None and LAST_BAD and all(b.startswith(tag) for b in LAST_BAD), (name, LAST_BAD[:5])
    broken('종료 코드', lambda F: None, tag='V-9 종료', exit='1')
    broken('줄 빠짐', lambda F: F['a'][1].pop(), tag='V-10'); broken('판 빠짐', lambda F: [x.pop() for x in F['a']], tag='V-9')
    broken('난수', lambda F: F['b'][1][5].update(rngChanged=1), tag='V-10 rng'); broken('기록 오류', lambda F: F['b'][1][5].update(error='x'), tag='V-10 error')
    broken('Timeout', lambda F: F['a'][0][3].update(endReason='Timeout'), tag='V-9 Error'); broken('골드', lambda F: F['a'][0][3].update(startingGoldUsed=600), tag='V-9 시작')
    broken('생산 수', lambda F: F['a'][0][3].update(producedBlue=9), tag='V-11 생산'); broken('죽음 수', lambda F: F['a'][0][3].update(diedRed=0), tag='V-11 죽음')
    broken('60초 유닛 수', lambda F: F['a'][0][3]['samples'][1].update(unitsRed=5), tag='V-11 '); broken('표본 빠짐', lambda F: F['a'][1][3]['samples'].pop(20), tag='V-11 표본')
    broken('빠르기', lambda F: [g.update(avgDeltaTime=g['avgDeltaTime'] * 1.2) for k in 'ab' for g in F[k][0]], tag='V-12 빠르기')
    def longer(F):
        for k in 'ab':
            for g, u in zip(*F[k]): g['durationGameSec'] += 60; u['samples'] = [[j * 2, u['samples'][0][1]] for j in range(int(g['durationGameSec'] // 2) + 1)]
    broken('경기 시간', longer, tag='V-12 경기'); print('파일 흐름: 정상 자료는 판정, 틀린 자료 13가지는 모두 판정 거부')

if __name__ == '__main__':
    a = sys.argv[1:]
    if a[:1] == ['test']:
        M = load_maps(); test_hand(); test_judge(M); test_files(M); print('ALL TESTS PASS')
    elif a[:1] == ['check'] and len(a) == 3:
        G, UL = read(a[1]), read(a[2]); b = check_units(G, UL); print(f'{len(G)}판, 틀린 점 {len(b)}건', *b, sep='\n  ')
        for g, u in zip(G, UL): print(g['matchKey'], '생산', g['producedBlue'], g['producedRed'], '죽음', g['diedBlue'], g['diedRed'], '표본', len(u['samples']), 'rngChanged', u['rngChanged'], 'error', u['error'], '알림 없는 유닛', sum(not x[6] for x in u['units']))
        sys.exit(1 if b else 0)
    elif a[:1] == ['real'] and len(a) == 2: sys.exit(0 if real(a[1]) else 1)
    else: sys.exit('사용: test | check <jsonl> <units.jsonl> | real <폴더>')

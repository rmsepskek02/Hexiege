#!/usr/bin/env python3
# ============================================================================
# 1차 판정기 — 2026-12-24/18_20_balancing-ai-stall-cause/Plan.md 5절 표를 그대로 옮긴 것. 결과를 보기 전에 작성(2026-12-24).
#   python3 -I analyze_stall1.py test                               가짜 자료로 경계값 · 결론 갈래 시험
#   python3 -I analyze_stall1.py format                             지난 실제 파일로 읽기 형식 확인(이미 공개된 수와 대조)
#   python3 -I analyze_stall1.py real <폴더> <회귀 ok|fail> [noL]    실제 판정(폴더 = stallrun/final). noL = F+L 을 재지 않음
# 끝나는 코드: 0 = 결론을 냈다(중단 · 판단 필요 포함), 3 = 자료 조건이 계획과 달라 판정 거부
#
# 순서: 자료 조건 → 중단 → F 동작 → F 효과 → A 유지 → E 자격 · 원인 확인 → L 동작 → 기록용
#   중단이면 승패를 출력하지 않는다. F 동작이 통과가 아니면 「고치고 다시 잰다」 대상이므로 그때도 승패를 출력하지 않는다.
#   표가 답을 주지 않으면 임의로 고르지 않고 「판단 필요」. 아래 DEC 의 값을 메인 세션이 결과를 보기 전에 정해
#   stallrun/decide-stall1.json 에 적으면 그 풀이로 판정한다. 비워 둔(None) 것은 풀이마다 답이 갈릴 때만 「판단 필요」가 된다.
# ============================================================================
import json, os, sys
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))     # -I 로 돌려도 옆의 공용 파일을 찾게
from stallcommon import *
DEC=dict(
    F_STALL_GRACE_SEC=None,  # (첫 측정의 풀이. 이제 판정에 쓰지 않고 참고 줄에만 쓴다) 멈춤은 decide-stall1.txt 12번대로 STEPSTALL 의 경기 중 최댓값으로 본다: 칸 없음 70초, 그 밖 60초
    STREAM_MIN_GAMES=None,   # 「StreamSpirit 생산 있음」 = 40판 중 몇 판 이상. None = 1 · 32 · 40판 풀이를 모두 본다
    CART_WHICH=None,         # 180초 전에 죽은 카트: 'first' = 첫 카트, 'any' = 아무 카트. None = 둘 다 본다
    CART_BASE=None,          # 「증가」의 비교 상대: 'F' = 함께 잰 F 팔, 'prev' = 앞 측정 2/40. None = 둘 다 본다
    E_PARTIAL=None,          # 원인 확인 셋 중 일부만 맞을 때: 'wrong' = 원인 설명이 틀린 것, 'ok' = 확인된 것. None = 판단 필요
    L_MIN_ALIVE_SEC=None)    # 지은 지 이 초 이하로 경기가 끝난 라인은 생산 0 이어도 안 센다. None = 하나라도 있으면 판단 필요
OK,NG,ASK,STOP='통과','어김','판단 필요','중단'
HT=[f'ht-{i}' for i in(1,2,3,4)]; HS=[f'hs-{i}' for i in(1,2)]
def plan(L=True):
    """(팔, 목록) → 규칙"""
    return {(a,l):rules(a) for ls,arms in((HT,('old','F','FA','FL')),(HS,('old','F','FE','FL'))) for a in arms if L or a!='FL' for l in ls}
def pairs(L=True): return [p for p in(('ht','F','old'),('ht','FA','F'),('ht','FL','F'),('hs','F','old'),('hs','FE','F'),('hs','FL','F')) if L or p[1]!='FL']
G_=lambda D,a,k:[x[1] for x in rows(D,a,k)]
def gaps(D,L,out):
    """비교 쌍마다 갱신 간격 차. 판정은 쌍 전체 평균으로 하고, 묶음별 차이는 어디서 벌어졌는지 보는 참고값이다."""
    w=[]
    for k,a,b in pairs(L):
        x=dt(G_(D,a,k))/dt(G_(D,b,k))-1; over=abs(x)>.15+1e-9; one=[]
        for l in(HT if k=='ht' else HS):
            p,q=dt(D[a,l]['g']),dt(D[b,l]['g']); one.append(f'{l} {p:.5f}/{q:.5f} {100*(p/q-1):+.1f}%'+('(!)' if abs(p/q-1)>.15+1e-9 else ''))
        out(f'갱신 간격 {k.upper()} {a}/{b}: {100*x:+.1f}%'+(' ← 15% 초과' if over else '')+' | '+' · '.join(one))
        if over: w.append(f'{k.upper()} {a}/{b} 갱신 간격 차이 {100*x:+.2f}% — 이 쌍을 버리고 동시에 다시 잰다')
    return w
def cart_dead(X,which):
    """180초 전에 인간의 CannonCart 가 죽은 판 수(유닛 기록 기준)."""
    n=0
    for _,m,u,_ in X:
        c=[q[0] for q in sorted(made(u,side(m,H)),key=lambda q:q[4]) if q[2]=='CannonCart']; c=set(c[:1] if which=='first' else c)
        n+=any(d[0]<180 and d[1] in c for d in u['deaths'])
    return n
def j_action(D,arms,dec,out):
    """F 동작. 규칙이 켜진 모든 팔의 양 팀을 본다."""
    r={}
    for a in arms:
        X=rows(D,a); w,s,n=f_action(X); g=dec['F_STALL_GRACE_SEC']
        nt,ot,_=f_stalls(X); hard=[v for v in s if g is not None and (v[1] is None or v[1]>g)]
        r[a]=NG if w or nt or ot else OK
        out(f'{a}({len(X)}판): 골드 · 칸이 있는데 60초 넘게 재건 안 됨 {len(w)}건 · 칸이 없어 한 단계에 70초 넘게 선 팀 {len(nt)} · 그 밖의 이유로 건물 없이 60초 넘게 선 팀 {len(ot)} — {r[a]}')
        listing(out,w); listing(out,nt); listing(out,ot)
        out(f'    {stall_text(X)}')
        out(f'    참고: 건물이 없는 업그레이드 · 연구 단계에서 끝난 팀 {len(s)}'+('' if g is None else f'(그중 파괴 뒤 {g}초 초과 {len(hard)})')+f' · 파괴 뒤 60초 안에 재건 줄이 없던 라인 {len(n)}(골드 · 칸 부족 포함)'); listing(out,[v[0] for v in s])
    base=[r[a] for a in arms if a!='FL']; v=NG if NG in base else OK
    if v==OK and r.get('FL',OK)!=OK: v=ASK; out('F 는 통과인데 F+L 만 통과가 아님 — F 결함인지 L 결함인지 표에 없음')
    return v
def j_effect(o,f,fa,out):
    a=OK if fa<=2 else NG; b=OK if f<o else ASK if o==0 and f==0 else NG
    out(f'RegenHold 180초 이후 생산 0 판(40판 중): old {o} · F {f} · F+A {fa}\nF+A 2판 이하: {a} / F 가 old 보다 적음: {b}'+(' (둘 다 0 이라 더 줄 수 없음)' if b==ASK else ''))
    return NG if NG in(a,b) else ASK if ASK in(a,b) else OK
j_a=lambda f,fa:'유지' if fa-f>=8 else '버림'
def j_e(f,fe): return '지나침' if fe>26 else '자격 있음' if fe>=14 and fe-f>=8 else '자격 미달'
def j_cause(tower,stream,cart,dec):
    """원인 확인 셋. cart[(which, base)] = 늘었나"""
    t=OK if tower>=32 else NG
    s={stream>=n for n in([dec['STREAM_MIN_GAMES']] if dec['STREAM_MIN_GAMES'] else(1,32,40))}
    c={v for (w,b),v in cart.items() if dec['CART_WHICH'] in(None,w) and dec['CART_BASE'] in(None,b)}
    one=lambda x:ASK if len(x)>1 else OK if x=={True} else NG
    P=[t,one(s),one(c)]
    if P==[OK]*3: r='확인됨'
    elif P==[NG]*3: r='원인 설명이 틀림'
    else:
        if dec['E_PARTIAL']=='wrong' and NG in P: r='원인 설명이 틀림'
        elif dec['E_PARTIAL']=='ok' and OK in P: r='확인됨'
        else: r=ASK
    return P,r
def j_l(X,dec):
    s=starved(X); m=dec['L_MIN_ALIVE_SEC']; h=s if m is None else [v for v in s if v[1]>m]
    return s,h,OK if not h else ASK if m is None else NG
def table(out,D,k,arms,race):
    for a in arms:
        X=rows(D,a,k); out(f'{a}: {KO[race]} 승 {pct(wins(X,race),len(X))}, 무승부 {draws(X)}')
        for sc,Y in split_by(X,lambda m:m[side(m,race).lower()+'Scenario']): out(f'    {sc}: {pct(wins(Y,race),len(Y))}')
        for nm,f in(('맵 종류',lambda m:MTYPE[m['mapSeed']]),('광산',lambda m:m['neutralMineCount'])): out(f'    {nm}별: '+' · '.join(f'{c} {wins(Y,race)}/{len(Y)}' for c,Y in split_by(X,f)))
def records(D,L,out):
    out('\n## 기록용 — 판정에 쓰지 않음')
    for k,race,arms in(('ht',T,['old','F','FA']+['FL']*L),('hs',S,['old','F','FE']+['FL']*L)):
        out(f'\n### {k.upper()}: {KO[race]} 대 인간'); table(out,D,k,arms,race)
        out('짝지은 승패(같은 맵 · 조합 · 진영. 둘 다 승 / 앞만 승 / 뒤만 승 / 둘 다 못 이김)')
        for q,a,b in pairs(L):
            if q==k: out(f'    {a} 대 {b}: '+' / '.join(map(str,paired(rows(D,a,k),rows(D,b,k),race))))
        for a in arms: out(f'경기 길이 {a}: {lengths(rows(D,a,k))}')
        for a in arms[1:]: out(f'재건 {a}: {rebuilds(rows(D,a,k))}')
        out('60초 구간마다 나온 유닛 수(0초부터, 진행 중 1판당)')
        for a in arms:
            X=rows(D,a,k)
            for sc in sorted({m[t+'Scenario'] for _,m,_,_ in X for t in('blue','red')}): out(f'    {a} {sc}: {bins(X,sc)}')
def report(D,out=print,L=True,regress='ok',dec=None):
    dec={**DEC,**(dec or {})}; conditions(D,plan(L)); out('## 자료 조건: 맞음(목록 · 순서 · 맵 · 광산 · 시작 골드 400 · 8배속 · RULES · STEPEND · STEPSTALL · 순서 파일 지문)')
    out('미리 정한 풀이:',', '.join(f'{k}={v}' for k,v in dec.items() if v is not None) or '없음')
    w=stops(D)+(['회귀 실패'] if regress!='ok' else [])
    if all(r['g'] for r in D.values()): w+=gaps(D,L,out)
    out('\n## 중단 조건:',' / '.join(w) if w else '없음')
    if w: out('\n## 결론: 중단 — 경기 결과는 출력하지 않는다'); return dict(all=STOP)
    R={}; arms=['F','FA','FE']+['FL']*L
    out('\n## F 동작'); R['F 동작']=j_action(D,arms,dec,out)
    if R['F 동작']!=OK:
        out(f'\n## 결론: F 동작 {R["F 동작"]} — '+('구현 결함이므로 고치고 다시 잰다' if R['F 동작']==NG else '표만으로는 정해지지 않는다. 먼저 정한다')+'. 승패는 출력하지 않는다'); return R
    z=lambda a:sum(zero_after(x,T) for x in rows(D,a,'ht') if side(x[1],'Trans-RegenHold','Scenario'))
    short=sum(x[1]['durationGameSec']<=180 for a in('old','F','FA') for x in rows(D,a,'ht') if side(x[1],'Trans-RegenHold','Scenario'))
    out('\n## F 효과'); R['F 효과']=j_effect(z('old'),z('F'),z('FA'),out); out(f'180초 이전에 끝난 판 {short}(생산 0 으로 셈) — {R["F 효과"]}'+(' : 다른 원인을 조사한다' if R['F 효과']==NG else ''))
    f,fa=(wins(rows(D,a,'ht'),T) for a in('F','FA')); R['A']=j_a(f,fa); out(f'\n## A 유지\n초월 승(80판 중) F {f} · F+A {fa} ({fa-f:+d}) — {R["A"]}')
    XF,XE=rows(D,'F','hs'),rows(D,'FE','hs'); f,fe=wins(XF,S),wins(XE,S); R['E']=j_e(f,fe); out(f'\n## E 자격\n정령 승(40판 중) F {f} · F+E {fe} ({fe-f:+d}) — {R["E"]}')
    if R['E']=='자격 미달': out('남은 재조정 1회로 다시 정한다')
    tower=sum(any(p['type']=='AutoTower' and p['t']<=110 and p['team']==side(m,S) for p in e.get('PAY',[])) for _,m,_,e in XE)
    stream=sum(any(q[2]=='StreamSpirit' for q in made(u,side(m,S))) for _,m,u,_ in XE)
    c={(w,a):cart_dead(X,w) for w in('first','any') for a,X in(('F',XF),('E',XE))}
    P,R['E 원인']=j_cause(tower,stream,{(w,b):c[w,'E']>(c[w,'F'] if b=='F' else 2) for w in('first','any') for b in('F','prev')},dec)
    out(f'\n## E 원인 확인\n110초까지 정령 타워 {pct(tower,40)} — {P[0]}\nStreamSpirit 이 나온 판 {pct(stream,40)} — {P[1]}\n카트가 180초 전에 죽은 판: 첫 카트 F {c["first","F"]} → F+E {c["first","E"]}, 아무 카트 F {c["any","F"]} → F+E {c["any","E"]} (앞 측정 첫 카트 2/40) — {P[2]}\n→ {R["E 원인"]}')
    if L:
        s,h,R['L 동작']=j_l(rows(D,'FL'),dec); s0=starved(rows(D,'F')); out(f'\n## L 동작\n살아 있는 라인인데 끝까지 생산 0: F {len(s0)} · F+L {len(s)}'+('' if dec['L_MIN_ALIVE_SEC'] is None else f'(그중 지은 지 {dec["L_MIN_ALIVE_SEC"]}초 초과 {len(h)})')+f' — {R["L 동작"]} (승률은 기록만)'); listing(out,[v[0] for v in s])
    out('\n## 결론 모음'); [out(f'{k}: {v}') for k,v in R.items()]
    q=[k for k,v in R.items() if v==ASK]; out('판단 필요:',', '.join(q) or '없음')
    records(D,L,out); return R

# ── 시험 ──
FULL=dict(F_STALL_GRACE_SEC=60,STREAM_MIN_GAMES=32,CART_WHICH='first',CART_BASE='F',E_PARTIAL='wrong',L_MIN_ALIVE_SEC=60)
def fake(L=True,old=20,F=20,FA=28,FL=20,sold=5,sF=5,sE=14,sL=5,z=(10,5,2),cart=(0,3),tower=32,stream=40):
    """모두 좋은 쪽으로 통과하는 가짜 자료. z = RegenHold 생산 0 판(old, F, F+A), cart = 첫 카트가 170초에 죽은 판(F, F+E)"""
    D={}
    for (a,l) in plan(L):
        k,n,ht=int(l[-1])-1,20,l[:2]=='ht'; tot=dict(old=old,F=F,FA=FA,FL=FL)[a] if ht else dict(old=sold,F=sF,FE=sE,FL=sL)[a]
        D[a,l]=fake_run(a,l,T if ht else S,max(0,min(n,tot-n*k)))
    def each(a,k): return [(r,m) for (b,l),r in D.items() if b==a and l[:2]==k for m in r['g']]
    for a,n in zip(('old','F','FA'),z):
        for r,m in [x for x in each(a,'ht') if side(x[1],'Trans-RegenHold','Scenario')][:n]:
            c=side(m,T)[0]; r['u'][m['matchKey']]['units']=[q for q in r['u'][m['matchKey']]['units'] if q[1]!=c or q[4]<=180]
    for a,n in zip(('F','FE'),cart):
        for r,m in each(a,'hs')[:n]: u=r['u'][m['matchKey']]; u['deaths'].append([170.0,next(q[0] for q in u['units'] if q[2]=='CannonCart'),0])
    for r,m in each('FE','hs')[tower:]: r['log'][m['matchKey']]=[x.replace('T=60.0','T=110.1') for x in r['log'][m['matchKey']]]
    for r,m in each('FE','hs')[stream:]: u=r['u'][m['matchKey']]; u['units']=[q for q in u['units'] if q[2]!='StreamSpirit']
    return D
def test():
    n=0; quiet=lambda *_:None
    def ok(x,y,name):
        nonlocal n; n+=1; assert x==y,f'시험 실패 [{name}] 기대 {y}, 실제 {x}'
    def run(edit=None,L=True,regress='ok',dec=None,out=quiet,**k):
        D=fake(L,**k); edit and edit(D); return report(finish(D),out,L,regress,dec)
    def says(*a,**k): o=[]; r=run(*a,out=lambda *x:o.append(' '.join(map(str,x))),**k); return r,'\n'.join(o)
    def refused(edit,**k):
        try: run(edit,**k); return False
        except Refuse: return True
    first=lambda D,a='F',l='ht-1':(D[a,l],D[a,l]['g'][0])
    def log(D,line,a='F',l='ht-1',i=0): r=D[a,l]; m=r['g'][i]; r['log'][m['matchKey']].append(line.replace('@',m['matchKey']))
    good=run(); ok(good,{'F 동작':OK,'F 효과':OK,'A':'유지','E':'자격 있음','E 원인':'확인됨','L 동작':OK},'모두 통과')
    ok(run(L=False),{k:v for k,v in good.items() if k!='L 동작'},'L 없이')
    # 1) 중단
    for nm,f in(('종료 코드',lambda D:D['FE','hs-2'].update(exit='1')),('종료 코드 없음',lambda D:D['old','ht-3'].update(exit='없음')),('판 수',lambda D:D['FL','ht-4']['g'].pop()),
        ('묶음 없음',lambda D:D['F','hs-1'].update(g=[],u={})),('오류 판',lambda D:first(D)[1].update(error='x')),('시간 초과',lambda D:first(D)[1].update(winner='Timeout')),
        ('PAY 이상',lambda D:D['FA','ht-2'].update(pay=[9,1])),('PAY 0건',lambda D:D['FA','ht-2'].update(pay=[0,0])),('PAY 없음',lambda D:D['FA','ht-2'].update(pay=[]))): ok(run(f),{'all':STOP},nm)
    ok(run(regress='fail'),{'all':STOP},'회귀 실패')
    def slow(a,k,rate,only=None): return lambda D:[m.update(avgDeltaTime=.012*rate) for (b,l),r in D.items() if b==a and l[:2]==k and only in(None,l) for m in r['g']]
    for a,k in(('old','ht'),('FA','ht'),('FL','ht'),('old','hs'),('FE','hs'),('FL','hs')):
        for rate in(1.1499,1.1501,.8501,.8499) if a!='old' else(1/1.1499,1/1.1501,1/.8501,1/.8499):
            v=1/rate if a=='old' else rate; r,s=says(slow(a,k,rate)); bad=abs(v-1)>.15; ok(r,{'all':STOP} if bad else good,f'간격 {a} {k} {v:.4f}')
            if bad: p=f'{k.upper()} F/old' if a=='old' else f'{k.upper()} {a}/F'; ok(s.split('## 중단 조건:')[1].count('다시 잰다'),1,'걸린 쌍 하나'); ok(p in s.split('## 중단 조건:')[1],True,'걸린 쌍 이름')
    ok(run(slow('FA','ht',1.15)),good,'정확히 15% 는 초과가 아님')
    r,s=says(slow('FA','ht',1.5,'ht-2')); ok((r,'ht-2 0.01800/0.01200 +50.0%(!)' in s),(good,True),'한 묶음만 벌어짐: 쌍 평균으로 판정, 표시만')
    _,s=says(slow('F','ht',1.3)); ok([w in s for w in(' 승','승률','기록용','F 효과')],[False]*4,'중단이면 승패 없음'); ok(s.split('## 중단 조건:')[1].count('다시 잰다'),3,'F 가 느리면 HT 세 쌍')
    # 2) 자료 조건
    for k,v in(('actualMapSeed',1),('startingGoldUsed',500),('neutralMineCount',9),('timeScale',4),('specLine','z')): ok(refused(lambda D:D['FA','ht-1']['g'][3].update({k:v})),True,k)
    ok(refused(lambda D:first(D)[0]['u'].popitem()),True,'이동 기록 없음'); ok(refused(lambda D:next(iter(first(D)[0]['u'].values())).update(error='x')),True,'이동 기록 오류')
    ok(refused(lambda D:D.update({('F','ht-1'):D['F','ht-2']})),True,'묶음이 뒤바뀜')
    def swaplog(a,x,y):
        def f(D): r,m=first(D,a); r['log'][m['matchKey']]=[q.replace(x,y) for q in r['log'][m['matchKey']]]
        return f
    ok(refused(swaplog('F','Rules=F','Rules=FL')),True,'F 에 FL'); ok(refused(swaplog('FL','Rules=FL','Rules=F')),True,'FL 에 F'); ok(refused(swaplog('old','Rules=none','Rules=F')),True,'old 에 F')
    ok(refused(lambda D:log(D,'RULES Match=@ Rules=F')),True,'RULES 두 번'); ok(refused(lambda D:first(D)[0]['log'][first(D)[1]['matchKey']].pop(0)),True,'RULES 없음')
    ok(refused(lambda D:first(D)[0]['log'][first(D)[1]['matchKey']].pop()),True,'STEPEND 하나 모자람')
    def nostall(team): return lambda D:[r['log'].__setitem__(k,[x for x in L if not(x.startswith('STEPSTALL') and f'Team={team}' in x)]) for r in(first(D)[0],) for k,L in list(r['log'].items())[:1]]
    ok(refused(nostall('Red')),True,'STEPSTALL 하나 모자람'); ok(refused(lambda D:[f(D) for f in(nostall('Red'),nostall('Blue'))]),True,'STEPSTALL 없음'); ok(refused(lambda D:log(D,'STEPSTALL Match=@ T=1 Team=Red NoTileSec=0 NoTileAt=- GoldSec=0 GoldAt=- OtherSec=0 OtherAt=- ResearchLeft=0')),True,'STEPSTALL 세 줄')
    ok(refused(lambda D:log(D,'STEPSTALL Match=@ T=1 Team=Red NoTileSec=0 NoTileAt=- GoldSec=0 GoldAt=- OtherSec=0 OtherAt=- ResearchLeft=0','old')),True,'old 에 STEPSTALL')
    for x in('STEPDEFER Match=@ T=1 Team=Red Phase=2 Step=1 Action=StartResearch Sec=60.5 Straight=70.0','DEFERDONE Match=@ T=1 Team=Red Group=Human_Melee Stat=Attack Cost=100 Left=0'): ok(refused(lambda D:log(D,x,'old')),True,'old 에 '+x[:9]); ok(run(lambda D:log(D,x)),good,'F 에 '+x[:9])
    ok(refused(lambda D:log(D,'LOST Match=없는판 T=1 Team=Red Kind=Lab Line=-1 Type=Research')),True,'모르는 경기 이름')
    ok(refused(lambda D:log(D,'REBUILD Match=@ T=1 Team=Red Kind=Lab Line=-1 Type=Research Cost=200','old')),True,'old 에 재건'); ok(refused(lambda D:log(D,'SKIPLAB Match=@ T=1 Team=Red','old')),True,'old 에 건너뛰기')
    ok(run(lambda D:log(D,'LOST Match=@ T=1 Team=Red Kind=Lab Line=-1 Type=Research','old')),good,'old 의 LOST 는 정상')
    for a,i in(('FA',0),('FE',1),('F',2)): ok(refused(lambda D:D[a,'ht-1' if a=='FA' else 'hs-1']['assets'].__setitem__(i,'x')),True,f'지문 {a} {i}')
    ok(refused(lambda D:[r['assets'].__setitem__(0,'t0') for r in D.values()]),True,'A 를 안 넣음'); ok(refused(lambda D:D['F','ht-1'].update(assets=[])),True,'지문 없음')
    # 3) F 동작
    wait='REBUILDWAIT Match=@ T=200 Team=Red Line=0 Sec=%s'
    ok(run(lambda D:log(D,wait%'60.0')),good,'60초는 넘지 않음'); ok(run(lambda D:log(D,wait%'60.1')),{'F 동작':NG},'60.1초'); ok(run(lambda D:log(D,wait%'70','FA')),{'F 동작':NG},'F+A 도 F 규칙'); ok(run(lambda D:log(D,wait%'70','FE','hs-1')),{'F 동작':NG},'F+E'); ok(run(lambda D:log(D,wait%'70','FL')),{'F 동작':ASK},'F+L 만 어김')
    def stuck(b,lost=None,a='F',act=None):
        def f(D):
            swaplog(a,'Action=UpgradeBuilding Blocked=Gold',f'Action={act or ("StartResearch" if b=="NoLab" else "UpgradeBuilding")} Blocked={b}')(D)
            if lost is not None:
                for t in('Blue','Red'): log(D,f'LOST Match=@ T={lost} Team={t} Kind={"Lab" if b=="NoLab" else "Barracks"} Line=0 Type=x',a)
        return f
    for b in('NoBuilding','NoLab'):
        for t,h in((100,20),(390,0),(389,20)):      # STEPEND 는 이제 참고 줄이다: 판정은 그대로이고 60초 초과 수만 적힌다(ht-1 의 20판 중 바꾼 1판 = 양 팀 2)
            v,s=says(stuck(b,t),dec=FULL); ok((v,f'끝난 팀 2(그중 파괴 뒤 60초 초과 {2 if h else 0})' in s),(good,True),f'{b} {t} 참고')
    # STEPSTALL 경계: 칸 없음 70초, 그 밖 60초, 골드는 판정에 안 씀. 한 팀만 넘어도 어김
    def stall(a='F',l='ht-1',team='Red',**k):
        def f(D):
            r,m=first(D,a,l)
            for i,x in enumerate(L:=r['log'][m['matchKey']]):
                if x.startswith('STEPSTALL') and f'Team={team}' in x:
                    for q,v in k.items(): L[i]=x=x.replace(f'{q}Sec=0.0 {q}At=-',f'{q}Sec={v} {q}At=2-1:StartResearch')
        return f
    for q,v,w in(('NoTile','70.0',good),('NoTile','70.1',{'F 동작':NG}),('Other','60.0',good),('Other','60.1',{'F 동작':NG}),('Gold','250.0',good)): ok(run(stall(**{q:v})),w,f'{q} {v}')
    ok(run(stall(NoTile='61.0',Gold='300.0',Other='20.0')),good,'미룸이 제대로 된 판')
    for a,l in(('FA','ht-4'),('FE','hs-2')): ok(run(stall(a,l,'Blue',NoTile='250.0')),{'F 동작':NG},f'{a} 칸 없음 250초'); ok(run(stall(a,l,'Blue',Other='61')),{'F 동작':NG},f'{a} 그 밖 61초')
    ok(run(stall('FL',NoTile='71')),{'F 동작':ASK},'F+L 만 칸 없음'); ok(run(stall('FL',Other='71')),{'F 동작':ASK},'F+L 만 그 밖')
    v,s=says(stall(NoTile='250.4',Gold='99.0'),dec=FULL); ok([x in s for x in('70초 넘게 선 팀 1','P2-1:StartResearch 250.4초','골드 모으는 중 99초(참고, 60초 초과 1팀)')],[True]*3,'어긴 팀을 적음'); ok(any(x in s for x in('초월 승','정령 승','기록용','F 효과')),False,'칸 없음을 어기면 승패 없음')
    ok(run(stuck('NoBuilding',100,act='StartProduction')),good,'생산 시작 단계는 Plan 이 적은 단계가 아님')
    for b in('none','Gold','Delay','Done','NoTile'): ok(run(stuck(b)),good,b)
    ok(run(stuck('NoBuilding',100,'old')),good,'old 의 멈춤은 F 동작이 아님'); _,s=says(lambda D:log(D,wait%'60.1')); ok(any(x in s for x in('초월 승','정령 승','기록용')),False,'F 동작이 통과가 아니면 승패 없음')
    # 4) F 효과
    for z,v in(((10,5,2),OK),((10,5,3),NG),((10,9,0),OK),((10,10,0),NG),((10,11,3),NG),((0,0,0),ASK),((0,0,3),NG),((0,1,0),NG),((1,0,2),OK)): ok(run(z=z)['F 효과'],v,f'효과 {z}')
    def at(t):
        def f(D):
            r,m=next((D['FA',l],m) for l in HT for m in D['FA',l]['g'] if side(m,'Trans-RegenHold','Scenario') and l=='ht-4'); [q.__setitem__(4,t) for q in r['u'][m['matchKey']]['units'] if q[1]==side(m,T)[0]]
        return f
    ok(run(at(180.0))['F 효과'],NG,'180.0초는 이후가 아님(3판째)'); ok(run(at(180.01))['F 효과'],OK,'180.01초')
    # 5) A · E
    for f,fa,v in((20,28,'유지'),(20,27,'버림'),(20,20,'버림'),(30,10,'버림'),(0,8,'유지')): ok(run(F=f,FA=fa)['A'],v,f'A {f} {fa}')
    for f,e,v in((5,14,'자격 있음'),(5,13,'자격 미달'),(6,14,'자격 있음'),(7,14,'자격 미달'),(18,26,'자격 있음'),(19,26,'자격 미달'),(5,27,'지나침'),(25,27,'지나침'),(5,3,'자격 미달')): ok(run(sF=f,sE=e)['E'],v,f'E {f} {e}')
    def drw(D): D['FE','hs-1']['g'][0].update(winner='Draw',endReason='Draw')
    ok(run(drw)['E'],'자격 미달','무승부는 승이 아님')
    # 6) E 원인
    c=lambda **k:run(**k)['E 원인']
    ok(c(tower=31),ASK,'타워 31판(일부만)'); ok(c(tower=31,dec=FULL),'원인 설명이 틀림','타워 31판 풀이 있음'); ok(c(tower=32,dec=FULL),'확인됨','32판')
    def t110(v): return lambda D:[r['log'].__setitem__(k,[x.replace('T=60.0',f'T={v}') for x in L]) for l in HS for r in(D['FE',l],) for k,L in list(r['log'].items())]
    ok(c(edit=t110('110.0'),dec=FULL),'확인됨','110.0초 타워'); ok(c(edit=t110('110.1'),dec=FULL),'원인 설명이 틀림','110.1초 타워')
    ok(c(stream=39),ASK,'Stream 39: 40판 풀이와 갈림'); ok(c(stream=32,dec=FULL),'확인됨','Stream 32'); ok(c(stream=31,dec=FULL),'원인 설명이 틀림','Stream 31'); ok(c(stream=1,dec={'STREAM_MIN_GAMES':1}),'확인됨','Stream 1판 풀이')
    ok(c(cart=(3,3)),ASK,'F 와 같고 앞 측정보다 많음'); ok(c(cart=(3,3),dec=FULL),'원인 설명이 틀림','F 와 같음'); ok(c(cart=(3,3),dec={'CART_BASE':'prev'}),'확인됨','앞 측정 기준'); ok(c(cart=(0,2)),ASK,'2판은 앞 측정보다 많지 않음'); ok(c(cart=(0,2),dec=FULL),'확인됨','F 기준 2판')
    ok(c(tower=0,stream=0,cart=(5,2)),'원인 설명이 틀림','셋 다 아님'); ok(c(tower=0,dec={'E_PARTIAL':'ok'}),'확인됨','일부만이어도 확인 풀이')
    def second(D):   # 둘째 카트만 일찍 죽는 판: 첫 카트 풀이와 아무 카트 풀이가 갈린다
        for m in D['FE','hs-1']['g'][:4]: u=D['FE','hs-1']['u'][m['matchKey']]; u['units'].append([99,side(m,H)[0],'CannonCart',0,60.0,0,1]); u['deaths'].append([100.0,99,0])
    ok(c(edit=second,cart=(0,0)),ASK,'둘째 카트'); ok(c(edit=second,cart=(0,0),dec={**FULL,'CART_WHICH':'any'}),'확인됨','아무 카트 풀이'); ok(c(edit=second,cart=(0,0),dec=FULL),'원인 설명이 틀림','첫 카트 풀이')
    def cart180(D): [d.__setitem__(0,180.0) for l in HS for u in D['FE',l]['u'].values() for d in u['deaths']]
    ok(c(edit=cart180,dec=FULL),'원인 설명이 틀림','180.0초는 전이 아님')
    def human_tower(D): [r['log'].__setitem__(m['matchKey'],[x.replace('PAY OK T=60.0 Team='+side(m,S),'PAY OK T=60.0 Team='+side(m,H)) for x in r['log'][m['matchKey']]]) for l in HS for r in(D['FE',l],) for m in r['g']]
    ok(c(edit=human_tower,dec=FULL),'원인 설명이 틀림','상대 타워는 안 셈')
    # 7) L
    place=lambda t,ty='SporePatch':f'PAY OK T={t} Team=%s Type={ty} Cost=125 Gold=200->75'
    def line(a,t,extra=(),ty='FeralAltar'):
        def f(D):
            r,m=first(D,a); s=side(m,T); r['log'][m['matchKey']]+=[(place(t,ty)%s)]+[x.replace('@',m['matchKey']).replace('%',s) for x in extra]
        return f
    ok(run(line('FL',100))['L 동작'],ASK,'굶은 라인 1, 풀이 없음'); ok(run(line('FL',100),dec=FULL)['L 동작'],NG,'굶은 라인'); ok(run(line('FL',390),dec=FULL)['L 동작'],OK,'끝나기 60초 전'); ok(run(line('FL',389),dec=FULL)['L 동작'],NG,'61초 전')
    ok(run(line('FL',100,ty='PrimalAltar'))['L 동작'],OK,'유닛이 나온 라인'); ok(run(line('F',100))['L 동작'],OK,'F 의 굶은 라인은 L 판정이 아님')
    lost='LOST Match=@ T=200 Team=% Kind=Barracks Line=1 Type=FeralAltar'; ok(run(line('FL',100,(lost,)))['L 동작'],OK,'부서진 라인은 살아 있지 않음'); ok(run(line('FL',100,(lost,'REBUILD Match=@ T=230 Team=% Kind=Place Line=1 Type=FeralAltar Cost=125')),dec=FULL)['L 동작'],NG,'다시 지은 라인')
    same='REBUILD Match=@ T=200 Team=% Kind=Place Line=1 Type=FeralAltar Cost=125'; ok(run(line('FL',100,(lost,same)),dec=FULL)['L 동작'],NG,'부서진 순간 다시 지음(T 같음)'); ok(run(line('FL',100,(same,lost)))['L 동작'],OK,'다시 지은 것이 같은 때 부서짐')
    ok(run(line('FL',100,(lost.replace('Line=1','Line=-1').replace('Type=FeralAltar','Type=FeralDen'),)))['L 동작'],OK,'LOST 의 라인이 -1 이면 종류로 찾음')
    # 8) 셈: 묶음이 달라도 이름이 같은 판이 섞이지 않는다, 기록용
    D=finish(fake()); X=rows(D,'FA','ht'); ok((len(X),len({(x[0],x[1]['matchKey']) for x in X})),(80,80),'묶음 열쇠'); ok(paired(rows(D,'FA','ht'),rows(D,'F','ht'),T),[20,8,0,52],'짝지은 표')
    D2=fake(); r,m=first(D2); r['log'][m['matchKey']]+=[f'REBUILD Match={m["matchKey"]} T={t} Team={c} Kind={k} Line=0 Type=x Cost=1' for t,c,k in((1,'Red','Place'),(2,'Blue','Place'),(3,'Red','Upgrade'),(4,'Red','Lab'))]; finish(D2)
    s=rebuilds([(('F','ht-1'),m,r['u'][m['matchKey']],r['ev'][m['matchKey']])]); ok(all(x in s for x in('합) 중앙값 2','한 팀당 중앙값 1','복구 합 1','재건 합 1')),True,'재건 수'); ok('3회 초과' in s,False,'2회')
    ev={'REBUILD':[dict(kind='Place',team='Red')]*4}; ok('3회 초과' in rebuilds([(0,0,0,ev)]),True,'4회 표시'); ev={'REBUILD':[dict(kind='Place',team='Red')]*3}; ok('3회 초과' in rebuilds([(0,0,0,ev)]),False,'3회는 넘지 않음')
    ok(bins(rows(D,'F','ht'),'Trans-RegenHold').split()[:6],['1.00','0.00','0.00','0.00','0.00','0.88'],'구간 생산'); ok(bins(rows(D,'F','ht'),'Trans-RegenHold').split()[-1],'-','끝난 구간')
    # 9) 파일에서 읽는 전체 흐름
    import contextlib,io,tempfile
    with tempfile.TemporaryDirectory(dir='/dev/shm') as d, contextlib.redirect_stdout(io.StringIO()) as b:
        os.mkdir(d+'/final'); d+='/final'
        for (a,l),r in fake().items():
            p=f'{d}/{a}-{l}'; open(p+'.jsonl','w').write('\n'.join(map(json.dumps,r['g']))); open(p+'.exit','w').write('0\n'); open(p+'.pay','w').write('100 0\n'); open(p+'.assets','w').write(''.join(f'{x} f{i}\n' for i,x in enumerate(r['assets'])))
            open(p+'-units.jsonl','w').write('\n'.join(json.dumps(dict(matchKey=k,**u)) for k,u in r['u'].items()))
            with gzip.open(p+'.key.log.gz','wt') as f:
                for i,m in enumerate(r['g']): f.write(f'[Balancing] Match {i+1}/20 A(x) vs B(y) seed={m["mapSeed"]} timeScale=8\n'+''.join('[Balancing] '+x+'\n' for x in r['log'][m['matchKey']]))
        go=lambda:main(['real',d,'ok']); r1=go(); t1=b.getvalue(); f=f'{d}/F-ht-1.jsonl'; t=open(f).read(); open(f,'w').write(t[:-20]); r2=go(); os.remove(f); b.truncate(0); r3=go(); t3=b.getvalue(); open(f,'w').write(t); os.remove(f'{d}/F-ht-1.key.log.gz'); r4=go()
    ok((r1,'A: 유지' in t1),(0,True),'파일 통과'); ok(r2,3,'잘린 파일'); ok((r3,'결론: 중단' in t3),(0,True),'파일 없음'); ok(r4,3,'key.log 없음')
    print(f'시험 {n}개 모두 통과')
def fmt():
    """지난 실제 파일로 읽기 형식을 확인한다. 기대값은 이미 공개된 수(Research 3-2 · 4절)이고 승패는 쓰지 않는다."""
    d=SP+'/racerun/final'; hold=lambda x:side(x[1],'Trans-RegenHold','Scenario'); ex=lambda x:side(x[1],'Spirit-Expansion','Scenario') and side(x[1],'Human-SiegeTech','Scenario')
    def get(ns):
        D={('x',n):load_run(d,n) for n in ns}; assert not any(r['logbad'] for r in D.values()),[r['logbad'] for r in D.values()]; return rows(D,'x')
    A2=[f'a-s2-{h}-{i}' for h in 'ab' for i in(1,2,3)]; bad=0
    for nm,ns,want in(('1차 A',['a-s1-ht'],8),('1차 기준',['base-s1-ht'],7),('2차 A',A2,21),('2차 기준',['base-s2-base-ht-a','base-s2-base-ht-b'],13)):
        X=[x for x in get(ns) if hold(x)]; v=sum(zero_after(x,T) for x in X); bad+=v!=want; print(f'{nm} RegenHold 180초 이후 생산 0: {v}/{len(X)} (문서 {want})')
    X=[x for x in get(A2) if ex(x)]; v=cart_dead(X,'first'); bad+=v!=2 or len(X)!=40; print(f'2차 A 정령 Expansion 첫 카트 180초 전 사망: {v}/{len(X)} (문서 2/40), 아무 카트 {cart_dead(X,"any")}')
    P=[p for x in get(A2) for p in x[3]['PAY']]; want=sum(int(open(f'{d}/{n}.pay').read().split()[0]) for n in A2); bad+=len(P)!=want; print(f'2차 A PAY OK 줄 {len(P)} (.pay 합 {want}), 건물 종류 {len({p["type"] for p in P})}, AutoTower {sum(p["type"]=="AutoTower" for p in P)}')
    U={q[2] for x in get(A2) for q in x[2]['units']}; bad+=bool(U-set(ULINE)); print('라인을 모르는 유닛:',U-set(ULINE) or '없음')
    dust=sum(q[2]=='DustSpirit' for x in X for q in x[2]['units']); sv=starved(X); bad+=dust!=0; print(f'DustSpirit {dust}기(문서 0). 정령 땅 라인을 짓고 생산 0 인 판 {sum("Spirit-Expansion 라인 2" in v[0] for v in sv)} (지난 로그에는 LOST 가 없어 부서진 라인도 들어감)')
    print('갱신 간격',f'{dt([x[1] for x in get(["a-s1-ht"])]):.5f} (문서 0.01053)'); print('형식 확인','실패' if bad else '통과'); return bool(bad)
def main(argv):
    d,reg=argv[1],argv[2]; L=argv[3:]!=['noL']
    try:
        p=os.path.join(os.path.dirname(os.path.abspath(__file__)),'decide-stall1.json'); dec=json.load(open(p)) if os.path.exists(p) and not d.startswith('/dev/shm') else {}
        if set(dec)-set(DEC): raise Refuse(f'decide-stall1.json 에 모르는 이름: {set(dec)-set(DEC)}')
        report({k:load_run(d,'-'.join(k)) for k in plan(L)},L=L,regress=reg,dec=dec); return 0
    except Refuse as e: print('판정 거부:',e)
    except(KeyError,ValueError,TypeError) as e: print('판정 거부: 결과 파일의 형식이 다름 —',type(e).__name__,e)
    return 3
if __name__=='__main__':
    a=sys.argv[1:]
    if a==['test']: test()
    elif a==['test','show']: report(finish(fake()))
    elif a==['format']: sys.exit(fmt())
    elif len(a) in(3,4) and a[0]=='real' and a[2] in('ok','fail') and a[3:] in([],['noL']): sys.exit(main(a))
    else: sys.exit('사용: test | test show | format | real <폴더> <회귀 ok|fail> [noL]')

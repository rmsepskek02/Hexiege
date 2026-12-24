#!/usr/bin/env python3
# 1차 판정 — 06_30_balancing-race-paid-buildings/Plan.md 3-1 · 3-2 를 그대로 옮긴 것. 결과를 보기 전에 작성(2026-12-24).
#   python3 -I analyze_s1.py test          가짜 자료로 결론 갈래 · 경계값 시험
#   python3 -I analyze_s1.py real <폴더>   실제 판정(폴더 = racerun/final)
# 끝나는 코드: 0 = 결론을 냈다, 3 = 자료 조건이 계획과 달라 판정 거부
# 표에 적히지 않은 조합은 임의로 고르지 않고 「판단 필요」로 내보낸다.
import json, os, statistics as st, sys, csv
SP='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad'
ARMS={'a-s1-ht':'s1-ht','base-s1-ht':'s1-ht','b-s1-ht':'s1-ht','b-s1-st':'s1-st','base-s1-st':'s1-st'}
PAIRS=[('a-s1-ht','base-s1-ht'),('b-s1-ht','base-s1-ht'),('b-s1-st','base-s1-st')]
SPEC={l:open(f'{SP}/race/{l}.txt').read().strip().strip(';').split(';') for l in ('s1-ht','s1-st')}
MINES={int(r[0]):int(r[3]) for r in csv.reader(open(SP+'/r13/gen/seeds10000.csv')) if r[0].isdigit() and r[3].isdigit()}
TR='Transcendence'; GAPS={'Trans-ForestExpansion':.05,'Trans-RegenHold':.82}   # Plan 이 적은 지난 측정의 60 ~ 180초 생산
class Refuse(Exception): pass

def load(d):
    D={}
    for a in ARMS:
        rd=lambda p:[json.loads(l) for l in open(p,encoding='utf-8-sig') if l.strip()] if os.path.exists(p) else []
        tx=lambda p:open(p).read().split() if os.path.exists(p) else []
        D[a]=dict(g=rd(f'{d}/{a}.jsonl'),u={x['matchKey']:x for x in rd(f'{d}/{a}-units.jsonl')},exit=(tx(f'{d}/{a}.exit') or ['없음'])[0],pay=[int(x) for x in tx(f'{d}/{a}.pay')])
    return D
def conditions(D):
    bad=[]
    for a,l in ARMS.items():
        g=D[a]['g']
        if [m['specLine'] for m in g]!=SPEC[l][:len(g)]: bad.append(f'{a}: 판 목록 · 순서가 다름')
        for m in g:
            if m['mapSeed']!=m['actualMapSeed']: bad.append(f'{a}: 대체 맵 {m["mapSeed"]}→{m["actualMapSeed"]}')
            if m['neutralMineCount']!=MINES[m['mapSeed']]: bad.append(f'{a}: 광산 수가 추출표와 다름 {m["mapSeed"]}')
            if m['startingGoldUsed']!=400 or m['timeScale']!=8: bad.append(f'{a}: 시작 골드 · 배속이 다름')
            if m['matchKey'] not in D[a]['u']: bad.append(f'{a}: 이동 기록 없음 {m["matchKey"]}')
    if bad: raise Refuse('; '.join(sorted(set(bad))[:10]))
dt=lambda G:st.mean(m['avgDeltaTime'] for m in G)
def stops(D):
    """3-1 중단"""
    w=[]
    for a,l in ARMS.items():
        r=D[a]; n=len(r['g'])
        if r['exit']!='0': w.append(f'{a} 종료 코드 {r["exit"]}')
        if n!=len(SPEC[l]): w.append(f'{a} {n}/{len(SPEC[l])}판')
        e=sum(bool(m['error']) or m['winner'] not in('Blue','Red','Draw') for m in r['g'])
        if e: w.append(f'{a} 오류 {e}판')
        if len(r['pay'])!=2 or r['pay'][0]<=0 or r['pay'][1]!=0: w.append(f'{a} 값 지불 기록 이상 {r["pay"]}')
    if not w:
        for a,b in PAIRS:
            x=dt(D[a]['g'])/dt(D[b]['g'])-1
            if abs(x)>.15: w.append(f'{a} · {b} 갱신 간격 차이 {100*x:+.1f}%')
    return w
twin=lambda G:sum(m['winner'] in('Blue','Red') and m[m['winner'].lower()+'Race']==TR for m in G)
def judge(a,b,base):
    """3-2. a·b·base = 초월 승(40판 중). (고른 것, 설명)"""
    q=lambda w:14<=w<=26 and w-base>=8
    if q(a) and q(b):
        return ('B','둘 다 자격, B가 20승에 6판 이상 더 가까움') if abs(a-20)-abs(b-20)>=6 else ('A','둘 다 자격, A 우선')
    if q(a): return 'A','A만 자격'
    if q(b): return 'B','B만 자격'
    k=lambda w:'초과' if w>26 else '안늘음' if w<=base else '모자람' if w<14 else '틈'
    ks={k(a),k(b)}
    if ks=={'초과'}: return '더 약한 변경','둘 다 26승 초과(재조정 1회)'
    if ks=={'안늘음'}: return '중단','둘 다 늘지 않음. 원인을 다시 조사'
    if ks=={'모자람'}: return 'C','둘 다 늘었으나 14승 미만. A+B 를 잰다(재조정 1회)'
    return '판단 필요',f'Plan 표에 없는 조합: A={k(a)}, B={k(b)} (틈 = 14 ~ 26승이지만 기준보다 8승 미만으로 늘어남)'
def prod(R,sc):
    """60 ~ 120초, 120 ~ 180초에 새로 나온 유닛 수. 그 구간에 진행 중이던 경기 1판당(Research 4절과 같은 셈)."""
    o=[]
    for lo,hi in((60,120),(120,180)):
        n=c=0
        for m in R['g']:
            for s,t in(('B','blue'),('R','red')):
                if m[t+'Scenario']==sc and m['durationGameSec']>lo:
                    n+=1; c+=sum(u[1]==s and lo<=u[4]<hi for u in R['u'][m['matchKey']]['units'])
        o.append(c/n if n else 0)
    return o
def report(D,out=print):
    conditions(D); w=stops(D)
    out('## 3-1 중단 조건:',' / '.join(w) if w else '없음')
    if w: out('\n## 결론: 중단(3-1)'); return '중단(3-1)'
    for a,b in PAIRS: out(f'갱신 간격 {a} {dt(D[a]["g"]):.5f} · {b} {dt(D[b]["g"]):.5f} ({100*(dt(D[a]["g"])/dt(D[b]["g"])-1):+.1f}%)')
    W={a:twin(D[a]['g']) for a in ARMS}; base=W['base-s1-ht']
    out('\n## 3-2 초월 승')
    for a in ARMS:
        G=D[a]['g']; b='base-'+ARMS[a]; dr=sum(m['winner']=='Draw' for m in G)
        out(f'{a}: {W[a]}/{len(G)} (기준과 차이 {W[a]-W[b]:+d}, 무승부 {dr})')
        for sc in sorted({m[t+'Scenario'] for m in G for t in('blue','red') if m[t+'Race']==TR}):
            H=[m for m in G if sc in(m['blueScenario'],m['redScenario'])]; out(f'    {sc}: {twin(H)}/{len(H)}')
    out('\n## 60 ~ 180초 초월 생산(60-120 + 120-180, 진행 중 1판당)')
    P={(a,s):sum(prod(D[a],s)) for a in('a-s1-ht','b-s1-ht','base-s1-ht') for s in GAPS}
    for (a,s),v in P.items(): x=prod(D[a],s); out(f'{a} {s}: {x[0]:.2f} + {x[1]:.2f} = {v:.2f} (지난 측정 {GAPS[s]:.2f}, 같은 날 기준 {P["base-s1-ht",s]:.2f})')
    up=[s for s in GAPS if P['a-s1-ht',s]>GAPS[s]]; up2=[s for s in GAPS if P['a-s1-ht',s]>P['base-s1-ht',s]]
    out(f'A 생산이 는 빌드오더: 지난 측정 대비 {up or "없음"}, 같은 날 기준 대비 {up2 or "없음"}')
    if W['a-s1-ht']>base and not(up and up2): out('표시: A는 승만 늘고 생산은 늘지 않았다 — 원인 설명이 틀렸을 수 있다')
    if W['b-s1-st']-W['base-s1-st']>=5: out('표시: 정령전 기움 위험(B 정령-초월 +5판 이상)')
    out('\n## 경기 길이(판정 아님)')
    for a in ARMS:
        d=[m['durationGameSec'] for m in D[a]['g']]; f=sum(m['endReason'].startswith('Forced') or m['endReason']=='Draw' for m in D[a]['g'])
        out(f'{a}: 300초 미만 {sum(x<300 for x in d)} · 300 ~ 600초 {sum(300<=x<600 for x in d)} · 600초 이상 {sum(x>=600 for x in d)} · 강제 종료 {f} · 중앙값 {st.median(d):.0f}초 (n={len(d)})')
    c,why=judge(W['a-s1-ht'],W['b-s1-ht'],base); out(f'\n## 결론: {c} — {why}'); return c

# ── 시험 ──
def fake(a=18,b=18,base=4,bst=10,st0=10,early=2):
    CON={'Human':['Human-MassRush','x','Human-SiegeTech'],'Spirit':['Spirit-ElementalRush','x','Spirit-AreaAttrition'],TR:['Trans-MobilityAssassin','Trans-RegenHold','Trans-RangedHarass','Trans-ForestExpansion']}
    D={}
    for arm,w in zip(ARMS,(a,base,b,bst,st0)):
        g=[];u={}
        for i,l in enumerate(SPEC[ARMS[arm]]):
            x,y,s,p,q=l.split(','); t='Blue' if x==TR else 'Red'; o='Red' if t=='Blue' else 'Blue'
            g.append(dict(specLine=l,matchKey=l,blueRace=x,redRace=y,blueScenario=CON[x][int(p)],redScenario=CON[y][int(q)],mapSeed=int(s),actualMapSeed=int(s),neutralMineCount=MINES[int(s)],startingGoldUsed=400,timeScale=8,winner=t if i<w else o,endReason='CastleDestroyed',durationGameSec=400,avgDeltaTime=.012,error=None))
            u[l]=dict(units=[[k,t[0],'x',0,70+k,0,1] for k in range(early if arm[0]=='a' else 0)])
        D[arm]=dict(g=g,u=u,exit='0',pay=[100,0])
    return D
def test():
    q=lambda *_:None; n=0
    def ok(x,y,m):
        nonlocal n; n+=1; assert x==y,(m,x,y)
    for a,b,s,e in((18,18,4,'A'),(14,20,4,'B'),(15,20,4,'A'),(26,20,4,'B'),(25,21,4,'A'),(14,5,4,'A'),(13,14,4,'B'),(27,20,4,'B'),(12,13,4,'C'),(27,30,4,'더 약한 변경'),(4,3,4,'중단'),(14,14,6,'A'),(14,14,7,'판단 필요'),(13,4,4,'판단 필요'),(27,10,4,'판단 필요'),(12,12,12,'중단'),(28,28,30,'더 약한 변경')):
        ok(report(fake(a,b,s),q),e,(a,b,s))
    def st_(f,m):
        D=fake(); f(D); ok(report(D,q),'중단(3-1)',m)
    st_(lambda D:D['b-s1-st'].update(exit='1'),'exit'); st_(lambda D:D['a-s1-ht']['g'].pop(),'판 수'); st_(lambda D:D['a-s1-ht']['g'][0].update(error='x'),'error')
    st_(lambda D:D['base-s1-st'].update(pay=[9,1]),'pay'); st_(lambda D:D['base-s1-st'].update(pay=[]),'pay 없음'); st_(lambda D:D['b-s1-ht']['g'][0].update(winner='Timeout'),'timeout')
    st_(lambda D:[m.update(avgDeltaTime=.0139) for m in D['a-s1-ht']['g']],'dt 15.8%')
    D=fake(); [m.update(avgDeltaTime=.0137) for m in D['a-s1-ht']['g']]; ok(report(D,q),'A','dt 14.2%')
    for k,v in(('actualMapSeed',1),('startingGoldUsed',500),('neutralMineCount',9),('specLine','z')):
        D=fake(); D['a-s1-ht']['g'][3][k]=v
        try: report(D,q); r='통과'
        except Refuse: r='거부'
        ok(r,'거부',k)
    def says(D): L=[]; report(D,lambda *x:L.append(' '.join(map(str,x)))); return '\n'.join(L)
    ok('승만 늘고' in says(fake(early=0)),True,'생산 표시'); ok('승만 늘고' in says(fake()),False,'생산 표시 없음')
    ok('정령전 기움' in says(fake(bst=15)),True,'+5'); ok('정령전 기움' in says(fake(bst=14)),False,'+4')
    ok(sum(prod(fake()['a-s1-ht'],'Trans-RegenHold')),2.0,'생산 셈')
    print(f'시험 {n}개 통과'); print(says(fake(14,20,4,15)))
if __name__=='__main__':
    if sys.argv[1:]==['test']: test()
    elif len(sys.argv)==3 and sys.argv[1]=='real':
        try: report(load(sys.argv[2]))
        except Refuse as e: print('판정 거부:',e); sys.exit(3)
    else: sys.exit('사용: test | real <폴더>')

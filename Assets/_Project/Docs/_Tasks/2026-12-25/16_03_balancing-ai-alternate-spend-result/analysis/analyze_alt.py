#!/usr/bin/env python3
# ============================================================================
# 번갈아 쓰기(팔 U) 판정기 — decide-alt.txt 의 판정 기준 1 ~ 6 을 그대로 옮긴 것. 결과를 보기 전에 작성(2026-12-25).
#   python3 -I analyze_alt.py test                              가짜 자료로 경계값 · 통과/어김 갈래 시험
#   python3 -I analyze_alt.py test show                         가짜 자료의 판정 글 보기
#   python3 -I analyze_alt.py verify <이름...>                   확인 경기(verify-alt/)의 진단 줄만 정리. 승패는 읽지 않는다
#   python3 -I analyze_alt.py real <폴더> <회귀 ok|fail>          실제 판정(폴더 = stallrun/final)
# 끝나는 코드: 0 = 결론을 냈다(중단 포함), 3 = 자료 조건이 계획과 달라 판정 거부
#
# 순서: 자료 조건 → 중단(완주 · 갱신 간격) → 기준 1 ~ 6 → 결론 → 기록용
#   중단이면 승패를 출력하지 않는다. 기준은 하나라도 어기면 전체가 「어김」이다.
#   「판단 필요」 = 기준의 글만으로 답이 정해지지 않는 경우. 임의로 고르지 않고 두 풀이의 값을 모두 적는다.
#
# 기준을 옮길 때의 셈(문서에 적힌 말 → 여기서 보는 값)
#   1 칸이 없어 서 있던 시간      = STEPSTALL NoTileSec > 70   (단계마다 합. 유닛 차례 동안은 하네스가 재지 않는다)
#     그 밖의 이유로 서 있던 시간  = STEPSTALL OtherSec > 60    (골드를 모으던 시간은 기준에 없으므로 적기만 한다)
#     재건이 안 된 라인           = REBUILDWAIT Sec > 60
#   2 유닛이 안 나온 판           = 초월의 유닛 가운데 나온 시각이 180초보다 늦은 것이 없는 판(앞 측정과 같은 셈)
#   3 할 일이 남아 있던 판         = 초월 쪽 TODO180 의 Steps + Rebuild + Restore + Deferred > 0
#     끝낸 일                    = 로그에서 TODO180 줄보다 뒤에 있는 초월의 STEPDONE. 채광소(Kind=Mine)는 규칙 R5 에 따라 안 센다
#   4 유닛 차례의 길이            = UNITTURN NetSec(수입이 0이던 시간을 뺀 길이의 최댓값) > 180
#   5 초월 승 80판, 정령 승 40판에서 old − U 가 8 이상이면 어김. 무승부는 승이 아니다
#   6 오류 판 · 값 지불 이상 · 로그의 예외
# ============================================================================
import json, os, sys
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))     # -I 로 돌려도 옆의 공용 파일을 찾게
from stallcommon import *
OK,NG,ASK,STOP='통과','어김','판단 필요','중단'
HT=[f'alt-ht-{i}' for i in(1,2,3,4)]; HS=[f'alt-hs-{i}' for i in(1,2)]; ARMS=('old','U')
PLAN={(a,l):rules(a) for l in HT+HS for a in ARMS}
RH='Trans-RegenHold'; KINDS={'Place','Upgrade','Research','Rebuild','Restore','Lab','DeferredResearch','Mine'}
name=lambda key,m:f'{key[0]}-{key[1]} {m["matchKey"]}'
of=lambda e,k,t:[x for x in e.get(k,[]) if x['team']==t]
def conditions_alt(D):
    """공용 자료 조건 + 이번에 더한 진단 줄의 수."""
    conditions(D,PLAN); bad=[]
    for (a,l),r in D.items():
        for m in r['g']:
            k=m['matchKey']; e=r['ev'].get(k,{}); n=f'{a}-{l}'; T2=['Blue','Red']; teams=lambda q:sorted(x['team'] for x in e.get(q,[]))
            if teams('UNITTURN')!=(T2 if a=='U' else []): bad.append(f'{n}: UNITTURN 줄 수가 팔과 맞지 않음 {k}')
            if teams('TODO180')!=(T2 if m['durationGameSec']>=180 else []): bad.append(f'{n}: TODO180 줄 수가 경기 길이와 맞지 않음 {k}')
            if a=='old' and any(x['kind'] not in('Place','Upgrade','Research','Mine') for x in e.get('STEPDONE',[])): bad.append(f'{n}: 규칙이 꺼졌는데 재건류 STEPDONE 이 있음 {k}')
            if any(x['kind'] not in KINDS for x in e.get('STEPDONE',[])): bad.append(f'{n}: 모르는 STEPDONE 종류 {k}')
            if set(teams('STEPDONE'))!=set(T2): bad.append(f'{n}: STEPDONE 이 양 팀에 없음 {k}')
            if any(x['skip']=='None' for x in e.get('STEPDONE',[])): bad.append(f'{n}: 유닛 차례가 도는 중에 값을 낸 일이 있음(구현 결함) {k}')
        if len(r['assets'])==3 and r['assets'][:2]!=D['old',l]['assets'][:2]: bad.append(f'{a}-{l}: 순서 파일이 old 와 다름(둘 다 base 여야 함)')
    if bad: raise Refuse('; '.join(sorted(set(bad))[:10]))
def gaps(D,out):
    """쌍 = 대진(인간-초월, 인간-정령)마다 U 와 old. 판정은 합친 쌍의 평균으로 하고 묶음별 값은 참고다."""
    w=[]; mean=lambda a,ls:dt([m for l in ls for m in D[a,l]['g']])
    for k,ls in(('HT',HT),('HS',HS)):
        x=mean('U',ls)/mean('old',ls)-1; over=abs(x)>.15+1e-9; one=[]
        for l in ls: p,q=dt(D['U',l]['g']),dt(D['old',l]['g']); one.append(f'{l} {p:.5f}/{q:.5f} {100*(p/q-1):+.1f}%'+('(!)' if abs(p/q-1)>.15+1e-9 else ''))
        out(f'갱신 간격 {k} U/old: {100*x:+.1f}%'+(' ← 15% 초과' if over else '')+' | '+' · '.join(one))
        if over: w.append(f'{k} U/old 갱신 간격 차이 {100*x:+.2f}% — 이 쌍만 한 번 동시에 다시 잰다')
    return w
def left_at_180(e,t):
    q=of(e,'TODO180',t); return sum(q[0][k] for k in('Steps','Rebuild','Restore','Deferred')) if q else 0
def done_after_180(e,t):
    q=of(e,'TODO180',t); return [x for x in of(e,'STEPDONE',t) if q and x['n']>q[0]['n'] and x['kind']!='Mine']
hold=lambda X:[x for x in X if side(x[1],RH,'Scenario')]
def c1(X,out):
    w,s,n=f_action(X); nt,ot,_=f_stalls(X); v=NG if w or nt or ot else OK
    out(f'칸이 없어 한 단계에 70초 넘게 선 팀 {len(nt)} · 그 밖의 이유로 60초 넘게 선 팀 {len(ot)} · 골드와 칸이 있는데 60초 넘게 재건이 안 된 라인 {len(w)} — {v}')
    for q in(nt,ot,w): listing(out,q)
    out('    '+stall_text(X)); return v
def c2(D,out):
    z={a:[name(x[0],x[1]) for x in hold(rows(D,a,'alt-ht')) if zero_after(x,T)] for a in ARMS}; o,u=len(z['old']),len(z['U'])
    a=OK if u<=2 else NG; b=OK if u<o else NG
    out(f'RegenHold 180초 뒤 유닛이 한 기도 안 나온 판(40판 중): old {o} · U {u} — 2판 이하 {a} · old 보다 적음 {b}'); listing(out,z['U'])
    short=sum(x[1]['durationGameSec']<=180 for a in ARMS for x in hold(rows(D,a,'alt-ht')))
    if short: out(f'    180초 전에 끝난 판 {short}(생산 0 으로 셈)')
    return NG if NG in(a,b) else OK
def c3(D,out):
    X=[x for x in hold(rows(D,'U','alt-ht')) if x[1]['durationGameSec']>300]; Y=[x for x in X if left_at_180(x[3],side(x[1],T))>0]
    B=[f'{name(x[0],x[1])} 180초에 남은 일 {left_at_180(x[3],side(x[1],T)):g}, 경기 {x[1]["durationGameSec"]:.0f}초' for x in Y if not done_after_180(x[3],side(x[1],T))]; v=OK if len(B)<=2 else NG
    out(f'RegenHold U: 300초를 넘긴 판 {len(X)}, 그중 180초에 할 일이 남은 판 {len(Y)}, 그중 180초 뒤로 하나도 못 끝낸 판 {len(B)} — {v}'); listing(out,B); return v
def c4(X,out):
    Q=[(name(k,m),q) for k,m,u,e in X for q in e.get('UNITTURN',[])]
    show=lambda n,q:f'{n} {q["team"]} 뺀 길이 {q["NetSec"]:g}초(시작 {q["NetAt"]:g}초) · 가장 긴 차례 {q["LongestSec"]:g}초(시작 {q["LongestAt"]:g}초, 그중 수입 0 {q["LongestNoIncomeSec"]:g}초) · 끊기지 않은 부분만 {q["NetStraightSec"]:g}초'
    over=[(n,q) for n,q in Q if q['NetSec']>180]; hard=[x for x in over if x[1]['NetStraightSec']>180]; cut=[(n,q) for n,q in Q if q['LongestSec']>180>=q['NetSec']]
    v=NG if hard else ASK if over else OK
    out(f'수입이 0이던 시간을 뺀 유닛 차례가 180초를 넘은 팀 {len(over)} — {v}'+('(건너뛰기로 끊긴 앞뒤를 합칠 때만 넘는다. 「이어서」의 풀이가 필요하다)' if v==ASK else '')); listing(out,[show(*x) for x in over])
    out(f'수입 0 시간을 빼서 180초 아래가 된 팀 {len(cut)}'); listing(out,[show(*x) for x in cut])
    out(f'뺀 길이의 최댓값 {max(q["NetSec"] for _,q in Q):g}초, 빼지 않은 최댓값 {max(q["LongestSec"] for _,q in Q):g}초'); return v
def c5(D,out):
    r=[]
    for nm,k,race,n in(('초월','alt-ht',T,80),('정령','alt-hs',S,40)):
        o,u=(wins(rows(D,a,k),race) for a in ARMS); r.append(NG if o-u>=8 else OK); out(f'{nm} 승({n}판 중) old {o} · U {u} ({u-o:+d}) — {r[-1]}')
    return NG if NG in r else OK
def errors(D):
    """기준 6: (오류 판 · 값 지불 이상, 예외 줄이 늘 있는 1건보다 많은 묶음)"""
    w=[x for x in stops(D) if '오류' in x or '값 지불' in x]
    return w,[f'{a}-{l} 예외 줄 {r["exc"]}' for (a,l),r in D.items() if r['exc']!=1]
def turns(D,out):
    out('\n유닛 차례(U, 한 팀 한 경기): 조합마다 횟수 중앙값 · 길이 합 중앙값 · 가장 긴 차례의 중앙값과 최댓값 · 건너뛴 수 합(라인 없음 / 대기 줄 / 인구)')
    d=defaultdict(list)
    for k,m,u,e in rows(D,'U'):
        for q in e['UNITTURN']: d[m[q['team'].lower()+'Scenario'],k[1][:6]].append(q)
    for (sc,k),Q in sorted(d.items()):
        md=lambda f:st.median(q[f] for q in Q); sm=lambda f:sum(q[f] for q in Q)
        out(f'    {k} {sc} ({len(Q)}): {md("Turns"):g}회 · {md("TotalSec"):.0f}초 · {md("LongestSec"):.0f}초 / 최대 {max(q["LongestSec"] for q in Q):.0f}초 · 건너뜀 {sm("Skipped"):g}({sm("SkipNoLine"):g} / {sm("SkipQueue"):g} / {sm("SkipPopulation"):g})')
def work(D,out):
    out('\n조합마다 180초 뒤 생산 0 판 · 한 판에 끝낸 일(채광소 제외)의 중앙값 · 180초 뒤 중앙값')
    for a in ARMS:
        d=defaultdict(list)
        for x in rows(D,a):
            for t in('Blue','Red'): d[x[1][t.lower()+'Scenario'],x[0][1][:6]].append((x,t))
        for (sc,k),L in sorted(d.items()):
            J=[[j for j in of(x[3],'STEPDONE',t) if j['kind']!='Mine'] for x,t in L]; z=sum(not any(q[4]>180 for q in made(x[2],t)) for x,t in L)
            out(f'    {a} {k} {sc}: {z}/{len(L)} · {st.median(map(len,J)):g}건 · {st.median(len(done_after_180(x[3],t)) for x,t in L):g}건 · 낸 골드 중앙값 {st.median(sum(j["cost"] for j in q) for q in J):g}')
def records(D,out):
    out('\n## 기록용 — 판정에 쓰지 않음')
    for k,race in(('alt-ht',T),('alt-hs',S)):
        out(f'\n### {k[4:].upper()}: {KO[race]} 대 인간')
        for a in ARMS:
            X=rows(D,a,k); out(f'{a}: {KO[race]} 승 {pct(wins(X,race),len(X))}, 무승부 {draws(X)}')
            for sc,Y in split_by(X,lambda m:m[side(m,race).lower()+'Scenario']): out(f'    {sc}: {pct(wins(Y,race),len(Y))}')
            for nm,f in(('맵 종류',lambda m:MTYPE[m['mapSeed']]),('광산',lambda m:m['neutralMineCount'])): out(f'    {nm}별: '+' · '.join(f'{c} {wins(Y,race)}/{len(Y)}' for c,Y in split_by(X,f)))
        out('짝지은 승패 U 대 old(둘 다 승 / U 만 승 / old 만 승 / 둘 다 못 이김): '+' / '.join(map(str,paired(rows(D,'U',k),rows(D,'old',k),race))))
        for a in ARMS: out(f'경기 길이 {a}: {lengths(rows(D,a,k))}')
        out(f'재건 U: {rebuilds(rows(D,"U",k))}')
        out('60초 구간마다 나온 유닛 수(0초부터, 진행 중 1판당)')
        for a in ARMS:
            X=rows(D,a,k)
            for sc in sorted({m[t+'Scenario'] for _,m,_,_ in X for t in('blue','red')}): out(f'    {a} {sc}: {bins(X,sc)}')
    work(D,out); turns(D,out)
def report(D,out=print,regress='ok'):
    conditions_alt(D); out('## 자료 조건: 맞음(목록 · 순서 · 맵 · 광산 · 시작 골드 400 · 8배속 · RULES · STEPEND · STEPSTALL · UNITTURN · TODO180 · STEPDONE · 순서 파일 지문)')
    e6,ex=errors(D); w=[x for x in stops(D) if x not in e6]+(['회귀 실패'] if regress!='ok' else [])
    if all(r['g'] for r in D.values()): w+=gaps(D,out)
    out('\n## 중단 조건:',' / '.join(w) if w else '없음')
    if w: out('\n## 결론: 중단 — 경기 결과는 출력하지 않는다'); return {'결론':STOP}
    R={}; XU=rows(D,'U')
    out('\n## 기준 1 멈춤 없음'); R['1']=c1(XU,out)
    out('\n## 기준 2 유닛이 나온다'); R['2']=c2(D,out)
    out('\n## 기준 3 건설이 멈추지 않는다'); R['3']=c3(D,out)
    out('\n## 기준 4 유닛 차례에 갇히지 않는다'); R['4']=c4(XU,out)
    out('\n## 기준 5 해치지 않는다'); R['5']=c5(D,out)
    R['6']=NG if e6 else ASK if ex else OK; out(f'\n## 기준 6 게임 오류 · 지불 이상 0 — {R["6"]}'+(' : '+' / '.join(e6+ex) if e6+ex else ''))
    R['결론']=NG if NG in R.values() else ASK if ASK in R.values() else OK
    out('\n## 결론:',R['결론'],'('+' · '.join(f'{k} {v}' for k,v in R.items() if k!='결론')+')')
    out({NG:'다음으로 가지 않고 원인을 조사해 사용자에게 알린다.',ASK:'기준의 글만으로 정해지지 않는 것이 있다. 먼저 정한다.',OK:'240판은 후보를 고르는 시험이다. 확인 측정과 게임 반영은 사용자에게 묻는다.'}[R['결론']])
    records(D,out); return R
def load(d,n):
    r=load_run(d,n); p=f'{d}/{n}.exc'; r['exc']=int(open(p).read().strip() or -1) if os.path.exists(p) else -1; return r

# ── 확인 경기 정리 ── 승패(winner)는 쓰지 않는다
def verify(names):
    d=os.path.dirname(os.path.abspath(__file__))+'/verify-alt'
    for n in names:
        g=[json.loads(l) for l in open(f'{d}/{n}.jsonl',encoding='utf-8-sig') if l.strip()]; E,bad=parse_log(open(f'{d}/{n}.key.log',errors='replace'),g)
        U={x['matchKey']:x for x in(json.loads(l) for l in open(f'{d}/{n}-units.jsonl',encoding='utf-8-sig') if l.strip())}
        X=[((n,''),m,U[m['matchKey']],E[m['matchKey']]) for m in g]; fu=any(x[3].get('UNITTURN') for x in X)
        print(f'\n## {n}: {len(X)}판, 읽기 이상 {bad or "없음"}')
        # 값 지불 기록과 견줌: 새 건물(Place · Rebuild · Lab · Mine)과 복구 업그레이드(Restore)는 PAY OK 와 하나씩 짝이 맞아야 한다
        pay=sum(len(x[3].get('PAY',[])) for x in X); jobs=sum(j['kind'] in('Place','Rebuild','Lab','Mine','Restore') for x in X for j in x[3].get('STEPDONE',[])); print(f'PAY OK {pay} = 짝이 되는 STEPDONE {jobs}',pay==jobs)
        kinds=defaultdict(int); why=defaultdict(int); odd=[]; pairs_=0
        for k,m,u,e in X:
            for t in('Blue','Red'):
                L=sorted([x for x in of(e,'STEPDONE',t) if x['kind']!='Mine']+of(e,'UNITENQ',t),key=lambda x:x['n']); prev=None
                for x in of(e,'STEPDONE',t): kinds[x['kind']]+=1
                for x in L:
                    job=x['kind'] is not None
                    if job and prev is not None:
                        pairs_+=1
                        if prev:   # 바로 앞도 값을 낸 일 = 사이에 유닛 등록이 없음
                            why[x['skip']]+=1
                            if x['skip'] in('-','None'): odd.append(f'{m["matchKey"]} {t} T={x["t"]} {x["kind"]}')
                        elif x['skip']!='-': odd.append(f'{m["matchKey"]} {t} T={x["t"]} {x["kind"]} 유닛이 있었는데 건너뜀 {x["skip"]}')
                    prev=job
        print('끝낸 일',dict(kinds)); print(f'이어진 두 일의 쌍 {pairs_}, 그 사이에 유닛 등록이 없는 쌍 {sum(why.values())}: 까닭 {dict(why)}'+(f', 설명 안 됨 {len(odd)}' if fu else ' (번갈아 하기가 꺼져 있음)'))
        if fu: listing(print,odd)
        if fu:
            c1(X,print); c4(X,print)
            for f in('LongestSec','NetSec'): print(f'  {f} 큰 순서',[(q[f],q['team'],m['matchKey'],q['LongestAt'],q['LongestNoIncomeSec']) for q,m in sorted(((q,m) for _,m,_,e in X for q in e['UNITTURN']),key=lambda z:-z[0][f])[:5]])
        by=defaultdict(list)
        for x in X:
            for t in('Blue','Red'): by[x[1][t.lower()+'Scenario']].append((x,t))
        for sc,L in sorted(by.items()):
            J=[len([j for j in of(x[3],'STEPDONE',t) if j['kind']!='Mine']) for x,t in L]; A=[len(done_after_180(x[3],t)) for x,t in L]; z=sum(not any(q[4]>180 for q in made(x[2],t)) for x,t in L)
            stuck=sum(x[1]['durationGameSec']>300 and left_at_180(x[3],t)>0 and not done_after_180(x[3],t) for x,t in L); q=[y for x,t in L for y in of(x[3],'UNITTURN',t)]
            print(f'  {sc} ({len(L)}): 180초 뒤 생산 0 {z} · 끝낸 일 중앙값 {st.median(J):g}(최소 {min(J)}) · 180초 뒤 {st.median(A):g}(최소 {min(A)}) · 300초를 넘기고 할 일이 남았는데 하나도 못 끝낸 판 {stuck}'+(f' · 차례 {st.median(y["Turns"] for y in q):g}회, 가장 긴 차례 중앙값 {st.median(y["LongestSec"] for y in q):.0f} · 최대 {max(y["LongestSec"] for y in q):.0f}초, 건너뜀 {sum(y["Skipped"] for y in q):g}' if q else ''))
        print('  끝난 단계',dict(__import__('collections').Counter(s['blocked'] for x in X for s in x[3].get('STEPEND',[])))); print('  경기 길이(초)',sorted(round(x[1]['durationGameSec']) for x in X),'갱신 간격',f'{dt([x[1] for x in X]):.5f}')

# ── 시험 ──
def fake(old=20,U=20,sold=10,sU=10,z=(10,2)):
    """모두 통과하는 가짜 자료. z = RegenHold 에서 180초 뒤 생산이 없는 판 수(old, U)"""
    D={}
    for a,l in PLAN:
        k=int(l[-1])-1; ht='-ht-' in l; tot=(dict(old=old,U=U) if ht else dict(old=sold,U=sU))[a]
        r=D[a,l]=fake_run(a,l,T if ht else S,max(0,min(20,tot-20*k))); r['exc']=1
        for m in r['g']:
            mk=m['matchKey']; L=r['log'][mk]; end=L[-2:]; del L[-2:]
            for t in('Blue','Red'): L+=[f'STEPDONE Match={mk} T=60.0 Team={t} Kind=Place What=Research Cost=200 Skip=-',f'UNITENQ Match={mk} T=70.0 Team={t} Type=LittleKnight EndsTurn={int(a=="U")}']
            L+=[f'TODO180 Match={mk} T=180.0 Team={t} Steps=5 Rebuild=0 Restore=0 Deferred=0' for t in('Blue','Red')]
            L+=[f'STEPDONE Match={mk} T=250.0 Team={t} Kind=Upgrade What=x Cost=150 Skip=-' for t in('Blue','Red')]+end
            if a=='U': L+=[f'UNITTURN Match={mk} T=450.0 Team={t} Turns=2 TotalSec=60.0 LongestSec=50.0 LongestAt=250.0 LongestNoIncomeSec=0.0 NetSec=50.0 NetAt=250.0 NetStraightSec=50.0 Skipped=0 SkipNoLine=0 SkipQueue=0 SkipPopulation=0 SkipOther=0 WaitSec=0.0 Open=0' for t in('Blue','Red')]
    for a,n in zip(ARMS,z):
        for r,m in [(D[a,l],m) for l in HT for m in D[a,l]['g'] if side(m,RH,'Scenario')][:n]:
            c=side(m,T)[0]; r['u'][m['matchKey']]['units']=[q for q in r['u'][m['matchKey']]['units'] if q[1]!=c or q[4]<=180]
    return D
def test():
    n=0; quiet=lambda *_:None
    def ok(x,y,nm):
        nonlocal n; n+=1; assert x==y,f'시험 실패 [{nm}] 기대 {y}, 실제 {x}'
    def run(edit=None,regress='ok',out=quiet,**k):
        D=fake(**k); edit and edit(D); return report(finish(D),out,regress)
    def says(*a,**k): o=[]; r=run(*a,out=lambda *x:o.append(' '.join(map(str,x))),**k); return r,'\n'.join(o)
    def refused(edit,**k):
        try: run(edit,**k); return False
        except Refuse: return True
    good={**{str(i):OK for i in range(1,7)},'결론':OK}; want=lambda **k:{**good,**{q[1:]:v for q,v in k.items()},'결론':NG if NG in k.values() else ASK}
    def sub(a,l,i,team,head,x,y):
        """(팔, 목록)의 i번째 판, 그 팀의 head 줄에서 x → y"""
        def f(D):
            r=D[a,l]; mk=r['g'][i]['matchKey']; c=0
            for j,q in enumerate(L:=r['log'][mk]):
                if q.startswith(head) and(team is None or f'Team={team} ' in q) and x in q: L[j]=q.replace(x,y); c+=1
            assert c,('바꿀 줄 없음',head,x)
        return f
    def log(D,line,a='U',l='alt-ht-1',i=0): r=D[a,l]; mk=r['g'][i]['matchKey']; r['log'][mk].append(line.replace('@',mk))
    ok(run(),good,'모두 통과')
    # 중단
    for nm,f in(('종료 코드',lambda D:D['U','alt-hs-2'].update(exit='1')),('판 수',lambda D:D['old','alt-ht-4']['g'].pop()),('묶음 없음',lambda D:D['U','alt-hs-1'].update(g=[],u={}))): ok(run(f),{'결론':STOP},nm)
    ok(run(regress='fail'),{'결론':STOP},'회귀 실패')
    def slow(k,rate,only=None): return lambda D:[m.update(avgDeltaTime=.012*rate) for (a,l),r in D.items() if a=='U' and k in l and only in(None,l) for m in r['g']]
    for k in('-ht-','-hs-'):
        for rate,v in((1.1499,good),(1.15,good),(1.1501,{'결론':STOP}),(.8501,good),(.8499,{'결론':STOP})): ok(run(slow(k,rate)),v,f'간격 {k} {rate}')
    r,s=says(slow('-ht-',1.5,'alt-ht-2')); ok((r,'+50.0%(!)' in s),(good,True),'한 묶음만 벌어짐: 합친 쌍으로 판정')
    r,s=says(slow('-hs-',1.3)); ok([w in s for w in(' 승','승률','기록용','기준 2')],[False]*4,'중단이면 승패 없음'); ok('HS U/old' in s and 'HT U/old 갱신 간격 차이' not in s,True,'걸린 쌍만 적음')
    # 자료 조건
    for k,v in(('actualMapSeed',1),('startingGoldUsed',500),('neutralMineCount',9),('timeScale',4),('specLine','z')): ok(refused(lambda D:D['U','alt-ht-1']['g'][3].update({k:v})),True,k)
    ok(refused(sub('U','alt-ht-1',0,None,'RULES','Rules=FU','Rules=F')),True,'U 에 F'); ok(refused(sub('old','alt-ht-1',0,None,'RULES','Rules=none','Rules=FU')),True,'old 에 FU')
    def drop(a,head,team): return lambda D:[L.remove(q) for L in(D[a,'alt-ht-1']['log'][D[a,'alt-ht-1']['g'][0]['matchKey']],) for q in list(L) if q.startswith(head) and f'Team={team} ' in q]
    for a,h in(('U','UNITTURN'),('U','TODO180'),('old','TODO180'),('U','STEPSTALL'),('U','STEPEND'),('U','STEPDONE'),('old','STEPDONE')): ok(refused(drop(a,h,'Red')),True,f'{a} {h} 모자람')
    ok(refused(lambda D:log(D,'UNITTURN Match=@ T=1 Team=Red Turns=0','old')),True,'old 에 UNITTURN'); ok(refused(lambda D:log(D,'STEPDONE Match=@ T=1 Team=Red Kind=Rebuild What=x Cost=1 Skip=-','old')),True,'old 에 재건')
    ok(refused(lambda D:log(D,'STEPDONE Match=@ T=1 Team=Red Kind=Place What=x Cost=1 Skip=None')),True,'유닛 차례 중에 값을 낸 일'); ok(run(lambda D:log(D,'STEPDONE Match=@ T=1 Team=Red Kind=Place What=x Cost=1 Skip=NoLine')),good,'건너뛴 차례는 정상')
    ok(refused(lambda D:[D['U',l].update(assets=['tA','s0','b0']) for l in HT+HS]),True,'U 의 순서 파일이 base 가 아님'); ok(refused(lambda D:D.update({('U','alt-ht-1'):D['U','alt-ht-2']})),True,'묶음이 뒤바뀜')
    def short(a,t,l='alt-ht-1',i=0):
        def f(D):
            r=D[a,l]; m=r['g'][i]; m['durationGameSec']=t
            if t<180: r['log'][m['matchKey']]=[q for q in r['log'][m['matchKey']] if not q.startswith('TODO180')]
        return f
    ok(run(short('old',179.0)),good,'180초 전에 끝난 판은 TODO180 이 없어도 됨'); ok(refused(lambda D:D['U','alt-ht-1']['g'][0].update(durationGameSec=179.0)),True,'짧은 판에 TODO180')
    # 기준 1
    for q,v,w in(('NoTile','70.0',good),('NoTile','70.1',want(_1=NG)),('Other','60.0',good),('Other','60.1',want(_1=NG)),('Gold','300.0',good)):
        for l,t in(('alt-ht-1','Red'),('alt-hs-2','Blue')): ok(run(sub('U',l,3,t,'STEPSTALL',f'{q}Sec=0.0',f'{q}Sec={v}')),w,f'{q} {v} {l}')
    for v,w in(('60.0',good),('60.1',want(_1=NG))): ok(run(lambda D:log(D,f'REBUILDWAIT Match=@ T=450 Team=Red Line=0 Sec={v}')),w,f'재건 대기 {v}')
    # 기준 2
    for z,w in(((10,2),good),((10,3),want(_2=NG)),((2,2),want(_2=NG)),((3,2),good),((1,0),good),((0,0),want(_2=NG)),((1,2),want(_2=NG)),((40,3),want(_2=NG))): ok(run(z=z),w,f'생산 0 {z}')
    def late(t):
        def f(D):
            r,m=[(D['U',l],m) for l in HT for m in D['U',l]['g'] if side(m,RH,'Scenario')][-1]; [q.__setitem__(4,t) for q in r['u'][m['matchKey']]['units'] if q[1]==side(m,T)[0]]
        return f
    ok(run(late(180.0)),want(_2=NG),'180.0초는 뒤가 아님(3판째)'); ok(run(late(180.01)),good,'180.01초')
    def human0(D):
        for m in D['U','alt-ht-1']['g'][:5]: u=D['U','alt-ht-1']['u'][m['matchKey']]; u['units']=[q for q in u['units'] if q[1]==side(m,T)[0] or q[4]<=180]
    ok(run(human0),good,'인간의 생산 0 은 기준 2 가 아님')
    # 기준 3: RegenHold 인 판 k개에서 초월이 180초 뒤 끝낸 일을 없앤다
    def halt(k,who=T,sc=RH,dur=None,todo=None,mine=False,arm='U'):
        def f(D):
            for r,m in [(D[arm,l],m) for l in HT for m in D[arm,l]['g'] if side(m,sc,'Scenario')][:k]:
                mk=m['matchKey']; t=side(m,who); L=r['log'][mk]
                for j,q in enumerate(L):
                    if q.startswith('STEPDONE') and 'T=250.0' in q and f'Team={t} ' in q: L[j]=q.replace('Kind=Upgrade','Kind=Mine') if mine else ''
                    if todo and q.startswith('TODO180') and f'Team={t} ' in q: L[j]=q.replace('Steps=5 Rebuild=0 Restore=0 Deferred=0',todo)
                if dur: m['durationGameSec']=dur
        return f
    ok(run(halt(2)),good,'멈춘 판 2'); ok(run(halt(3)),want(_3=NG),'멈춘 판 3'); ok(run(halt(3,mine=True)),want(_3=NG),'채광소만 지음'); ok(run(halt(3,who=H)),good,'인간 쪽은 안 봄'); ok(run(halt(5,sc='Trans-ForestExpansion')),good,'다른 조합은 안 봄'); ok(run(halt(5,arm='old')),good,'old 는 안 봄')
    ok(run(halt(3,dur=300.0)),good,'300초를 넘지 않음'); ok(run(halt(3,dur=300.1)),want(_3=NG),'300.1초')
    ok(run(halt(3,todo='Steps=0 Rebuild=0 Restore=0 Deferred=0')),good,'할 일이 없던 판'); 
    for q in('Steps=1 Rebuild=0 Restore=0 Deferred=0','Steps=0 Rebuild=1 Restore=0 Deferred=0','Steps=0 Rebuild=0 Restore=1 Deferred=0','Steps=0 Rebuild=0 Restore=0 Deferred=1'): ok(run(halt(3,todo=q)),want(_3=NG),q)
    # 기준 4
    turn=lambda l='alt-ht-2',t='Blue',**k:(lambda D:[sub('U',l,7,t,'UNITTURN',f'{q}=50.0',f'{q}={v}')(D) for q,v in k.items()])
    ok(run(turn(LongestSec='180.0',NetSec='180.0',NetStraightSec='180.0')),good,'180.0초'); ok(run(turn(LongestSec='180.1',NetSec='180.1',NetStraightSec='180.1')),want(_4=NG),'180.1초'); ok(run(turn('alt-hs-1','Red',LongestSec='200.0',NetSec='200.0',NetStraightSec='200.0')),want(_4=NG),'정령 대진의 인간도 봄')
    r,s=says(turn(LongestSec='300.0',NetSec='120.0',NetStraightSec='120.0')); ok((r,'수입 0 시간을 빼서 180초 아래가 된 팀 1' in s and '가장 긴 차례 300초' in s),(good,True),'수입 0 을 뺌')
    ok(run(turn(LongestSec='200.0',NetSec='200.0',NetStraightSec='150.0')),want(_4=ASK),'끊긴 차례를 합칠 때만 넘음')
    # 기준 5
    for o,u,w in((20,13,good),(20,12,want(_5=NG)),(20,40,good),(8,0,want(_5=NG)),(7,0,good)): ok(run(old=o,U=u),w,f'초월 {o}→{u}'); ok(run(sold=o,sU=u),w,f'정령 {o}→{u}')
    def draw(D): D['U','alt-hs-1']['g'][0].update(winner='Draw',endReason='Draw')
    ok(run(draw,sold=17,sU=10),want(_5=NG),'무승부는 승이 아님')
    # 기준 6
    for nm,f in(('오류 판',lambda D:D['U','alt-ht-1']['g'][0].update(error='x')),('시간 초과',lambda D:D['old','alt-hs-1']['g'][0].update(winner='Timeout')),('PAY 이상',lambda D:D['U','alt-ht-2'].update(pay=[9,1])),('PAY 없음',lambda D:D['U','alt-ht-2'].update(pay=[]))): ok(run(f)['6'],NG,nm)
    ok(run(lambda D:D['U','alt-ht-2'].update(exc=2)),want(_6=ASK),'예외 2줄'); ok(run(lambda D:D['old','alt-ht-2'].update(exc=-1)),want(_6=ASK),'예외 기록 없음')
    ok(run(lambda D:[f(D) for f in(halt(3),turn(LongestSec='200.0',NetSec='200.0',NetStraightSec='150.0'))]),want(_3=NG,_4=ASK),'어김이 판단 필요보다 먼저')
    # 읽기
    D=finish(fake()); e=D['U','alt-ht-1']['ev'][D['U','alt-ht-1']['g'][0]['matchKey']]; ok(([x['kind'] for x in of(e,'STEPDONE','Red')],of(e,'STEPDONE','Red')[1]['cost'],of(e,'UNITENQ','Red')[0]['ends'],of(e,'TODO180','Red')[0]['Steps']),(['Place','Upgrade'],150,True,5.0),'새 줄 읽기')
    # 파일에서 읽는 전체 흐름
    import contextlib,io,tempfile
    with tempfile.TemporaryDirectory(dir='/dev/shm') as d, contextlib.redirect_stdout(io.StringIO()) as b:
        os.mkdir(d+'/final'); d+='/final'
        for (a,l),r in fake().items():
            p=f'{d}/{a}-{l}'; open(p+'.jsonl','w').write('\n'.join(map(json.dumps,r['g']))); open(p+'.exit','w').write('0\n'); open(p+'.pay','w').write('100 0\n'); open(p+'.exc','w').write('1\n'); open(p+'.assets','w').write(''.join(f'{x} f{i}\n' for i,x in enumerate(r['assets'])))
            open(p+'-units.jsonl','w').write('\n'.join(json.dumps(dict(matchKey=k,**u)) for k,u in r['u'].items()))
            with gzip.open(p+'.key.log.gz','wt') as f:
                for i,m in enumerate(r['g']): f.write(f'[Balancing] Match {i+1}/20 A(x) vs B(y) seed={m["mapSeed"]} timeScale=8\n'+''.join('[Balancing] '+x+'\n' for x in r['log'][m['matchKey']]))
        go=lambda:main([d,'ok']); r1=go(); t1=b.getvalue(); f=f'{d}/U-alt-ht-1.jsonl'; t=open(f).read(); open(f,'w').write(t[:-20]); r2=go(); os.remove(f); b.truncate(0); r3=go(); t3=b.getvalue(); open(f,'w').write(t); os.remove(f'{d}/U-alt-ht-1.key.log.gz'); r4=go()
    ok((r1,'## 결론: 통과' in t1),(0,True),'파일 통과'); ok(r2,3,'잘린 파일'); ok((r3,'결론: 중단' in t3),(0,True),'파일 없음'); ok(r4,3,'key.log 없음')
    print(f'시험 {n}개 모두 통과')
def main(a):
    try: report({k:load(a[0],'-'.join(k)) for k in PLAN},regress=a[1]); return 0
    except Refuse as e: print('판정 거부:',e)
    except(KeyError,ValueError,TypeError,IndexError) as e: print('판정 거부: 결과 파일의 형식이 다름 —',type(e).__name__,e)
    return 3
if __name__=='__main__':
    a=sys.argv[1:]
    if a==['test']: test()
    elif a==['test','show']: report(finish(fake()))
    elif len(a)>1 and a[0]=='verify': verify(a[1:])
    elif len(a)==3 and a[0]=='real' and a[2] in('ok','fail'): sys.exit(main(a[1:]))
    else: sys.exit('사용: test | test show | verify <이름...> | real <폴더> <회귀 ok|fail>')

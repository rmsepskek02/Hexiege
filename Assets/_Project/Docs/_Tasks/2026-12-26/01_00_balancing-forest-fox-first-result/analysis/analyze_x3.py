#!/usr/bin/env python3
# ============================================================================
# 여우 먼저(팔 UX) 판정기 — decide-x3.txt 의 기준 1 ~ 5 를 그대로 옮긴 것. 결과를 보기 전에 작성(2026-12-25).
#   python3 -I analyze_x3.py test                        가짜 자료로 경계값 · 통과/어김 갈래 시험
#   python3 -I analyze_x3.py test show                   가짜 자료의 판정 글 보기
#   python3 -I analyze_x3.py verify <폴더> <이름...>       확인 경기의 순서 · 여우 · 채굴소만 정리. 승패는 읽지 않는다
#   python3 -I analyze_x3.py real <폴더> <회귀 ok|fail>    실제 판정(폴더 = stallrun/final)
# 끝나는 코드: 0 = 결론을 냈다(중단 포함), 3 = 자료 조건이 계획과 달라 판정 거부
#
# 순서: 자료 조건 → 중단(완주 · 갱신 간격) → 기준 1 ~ 5 → 결론 → 기록만. 중단이면 승패를 출력하지 않는다.
#
# 기준을 옮길 때의 셈(문서에 적힌 말 → 여기서 보는 값)
#   1 초월의 승            = winner 가 초월 진영. 무승부는 승이 아니다. UX − U >= 12 (80판씩)
#   2 300초 미만           = durationGameSec < 300 (300.0 은 안 센다). UX 에서 12판 이하
#   3 60초까지 여우        = 초월의 FoxMagician 가운데 나온 시각 <= 60 (60.0 은 센다). 2기 이상인 판이 UX 에서 60판 이상
#   4 첫 수레가 240초 안에 죽음 = 상대가 가장 먼저 뽑은 CannonCart 의 죽은 시각 <= 240 (240.0 은 센다). UX 가 U 보다 많아야 한다(같으면 어김).
#     안 죽었거나, 수레가 한 대도 안 나왔거나, 죽기 전에 경기가 끝난 판은 안 센다. 첫 수레가 살고 다른 수레가 죽은 판도 안 센다.
#   5 오류 판 · 값 지불 이상 · 새 예외는 두 팔의 모든 묶음에서 본다(글이 「묶음마다」이므로). 멈춤 없음과 유닛 차례는 UX 의 양 팀.
#     유닛 차례의 길이 = UNITTURN NetSec > 180 이면 어김(decide-alt.txt 덧붙임 나: 끊긴 앞뒤를 합친 값).
# ============================================================================
import json, os, sys
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))     # -I 로 돌려도 옆의 공용 파일을 찾게
from stallcommon import *
from analyze_alt import OK,NG,ASK,STOP,KINDS,name,of,c1,load as load_alt
LS=[f'x3-ht-{i}' for i in(1,2,3,4)]; ARMS=('U','UX'); PLAN={(a,l):rules(a) for l in LS for a in ARMS}
FE,SG,FOX,CART='Trans-ForestExpansion','Human-SiegeTech','FoxMagician','CannonCart'
# 설정 파일 지문(초월 순서, 정령 순서, 건물 수치). U 는 셋 다 저장소 원본, UX 는 초월만 X 변형
ASSET={'U':['6964e347812e4d3a98b395e696441570','0b73a36eec6122d5d594da269d417fc0','ba4214cdb5b9e9793b0ca08235b1ce1f']}
ASSET['UX']=['3322b539b84e3866dad8dea549db12c5']+ASSET['U'][1:]
FIRST={'U':'PrimalAltar','UX':'FeralAltar'}      # 초월이 맨 먼저 짓는 건물. 순서 파일이 실제로 읽혔는지 경기 안에서도 본다
def conditions_x3(D):
    conditions(D,PLAN); bad=[]
    for (a,l),r in D.items():
        n=f'{a}-{l}'
        if r['g'] and r['assets']!=ASSET[a]: bad.append(f'{n}: 순서 파일 · 건물 수치의 지문이 팔과 다름')
        for m in r['g']:
            k=m['matchKey']; e=r['ev'].get(k,{}); T2=['Blue','Red']; teams=lambda q:sorted(x['team'] for x in e.get(q,[])); t=side(m,T)
            if not t or m[t.lower()+'Scenario']!=FE or side(m,SG,'Scenario') in(None,t): bad.append(f'{n}: 대진이 다름 {k}'); continue
            if teams('UNITTURN')!=T2: bad.append(f'{n}: UNITTURN 이 양 팀 하나씩이 아님 {k}')
            if teams('TODO180')!=(T2 if m['durationGameSec']>=180 else []): bad.append(f'{n}: TODO180 줄 수가 경기 길이와 맞지 않음 {k}')
            if any(x['kind'] not in KINDS for x in e.get('STEPDONE',[])): bad.append(f'{n}: 모르는 STEPDONE 종류 {k}')
            if set(teams('STEPDONE'))!=set(T2): bad.append(f'{n}: STEPDONE 이 양 팀에 없음 {k}')
            if any(x['skip']=='None' for x in e.get('STEPDONE',[])): bad.append(f'{n}: 유닛 차례가 도는 중에 값을 낸 일이 있음 {k}')
            if ([x['what'] for x in of(e,'STEPDONE',t) if x['kind']=='Place'] or ['없음'])[0]!=FIRST[a]: bad.append(f'{n}: 초월의 첫 건물이 {FIRST[a]} 가 아님 {k}')
    if bad: raise Refuse('; '.join(sorted(set(bad))[:10]))
def gaps(D,out):
    """두 팔의 80판을 합친 평균으로 판정한다. 묶음별 값은 참고다."""
    one=[]; x=dt([m for l in LS for m in D['UX',l]['g']])/dt([m for l in LS for m in D['U',l]['g']])-1; over=abs(x)>.15+1e-9
    for l in LS: p,q=dt(D['UX',l]['g']),dt(D['U',l]['g']); one.append(f'{l} {p:.5f}/{q:.5f} {100*(p/q-1):+.1f}%'+('(!)' if abs(p/q-1)>.15+1e-9 else ''))
    out(f'갱신 간격 UX/U: {100*x:+.1f}%'+(' ← 15% 초과' if over else '')+' | '+' · '.join(one))
    return [f'UX/U 갱신 간격 차이 {100*x:+.2f}% — 한 번 동시에 다시 잰다'] if over else []
# ── 유닛 셈 ── 유닛 = [번호, 진영, 종류, ?, 나온 시각, 타일, ?], 사망 = [시각, 번호, 칸], 표본 = [시각, [[번호, 칸], ...]]
foxes=lambda x:sorted((q for q in made(x[2],side(x[1],T)) if q[2]==FOX),key=lambda q:q[4])
def first_cart(x):
    """(상대의 첫 수레, 죽은 시각 또는 None)"""
    c=sorted((q for q in made(x[2],side(x[1],H)) if q[2]==CART),key=lambda q:q[4])
    return (c[0],next((d[0] for d in x[2]['deaths'] if d[1]==c[0][0]),None)) if c else (None,None)
early=lambda x:sum(q[4]<=60 for q in foxes(x))
def cart_dead(x): d=first_cart(x)[1]; return d is not None and d<=240
def dist(a,b):
    """칸 번호(너비 11, 홀짝 열 어긋남) 사이의 육각 거리"""
    (q,r),(s,t)=((v%11,v//11-(v%11-(v%11&1))//2) for v in(a,b)); return (abs(q-s)+abs(r-t)+abs(q+r-s-t))//2
def c_wins(D,out):
    u,x=(wins(rows(D,a),T) for a in ARMS); v=OK if x-u>=12 else NG; out(f'초월 승(80판 중) U {u} · UX {x} ({x-u:+d}, 12 이상이어야 함) — {v}'); return v
def c_short(D,out):
    n={a:sum(x[1]['durationGameSec']<300 for x in rows(D,a)) for a in ARMS}; v=OK if n['UX']<=12 else NG; out(f'300초 미만으로 끝난 판 UX {n["UX"]} (12 이하여야 함) — {v}. 참고: U {n["U"]}'); return v
def c_fox(D,out):
    X=rows(D,'UX'); n=sum(early(x)>=2 for x in X); v=OK if n>=60 else NG; h=defaultdict(int)
    for x in X: h[early(x)]+=1
    out(f'60초까지 여우가 2기 이상 나온 판 UX {n} (60 이상이어야 함) — {v}. 여우 수별 판 수 {dict(sorted(h.items()))}'); listing(out,[f'{name(x[0],x[1])} 여우 {early(x)}기' for x in X if early(x)<2]); return v
def c_cart(D,out):
    n={a:sum(map(cart_dead,rows(D,a))) for a in ARMS}; v=OK if n['UX']>n['U'] else NG
    out(f'상대의 첫 수레가 240초 안에 죽은 판 U {n["U"]} · UX {n["UX"]} (UX 가 더 많아야 함) — {v}')
    z={a:sum(first_cart(x)[0] is None for x in rows(D,a)) for a in ARMS}; out(f'    수레가 한 대도 안 나온 판 U {z["U"]} · UX {z["UX"]}(안 죽은 것으로 셈)'); return v
def c_turn(X,out):
    Q=[(name(k,m),q) for k,m,u,e in X for q in e.get('UNITTURN',[])]; show=lambda n,q:f'{n} {q["team"]} 뺀 길이 {q["NetSec"]:g}초(시작 {q["NetAt"]:g}초) · 빼지 않은 가장 긴 차례 {q["LongestSec"]:g}초'
    over=[show(n,q) for n,q in Q if q['NetSec']>180]; cut=[show(n,q) for n,q in Q if q['LongestSec']>180>=q['NetSec']]; v=NG if over else OK
    out(f'수입이 0이던 시간을 뺀 유닛 차례가 180초를 넘은 팀 {len(over)} — {v}(최댓값 {max(q["NetSec"] for _,q in Q):g}초). 빼서 180초 아래가 된 팀 {len(cut)}'); listing(out,over); listing(out,cut); return v
def c_errors(D,out):
    w=[x for x in stops(D) if '오류' in x or '값 지불' in x]; ask=[]
    for (a,l),r in D.items():
        n=f'{a}-{l}'
        if len(r['excnew'])!=2 or r['exc']<0: ask.append(f'{n} 예외 기록이 없음')
        elif r['excnew'][0]: w.append(f'{n} 새 예외 {r["excnew"][0]}건')
        elif r['exc']>1 or r['excnew'][1]>1: ask.append(f'{n} 예외 줄 {r["exc"]} · [ERROR] 줄 {r["excnew"][1]} (늘 있는 것은 1줄씩)')
    v=NG if w else ASK if ask else OK; out(f'오류 판 · 값 지불 이상 · 새 예외 — {v}'+(' : '+' / '.join(w+ask) if w+ask else '')); return v
def c5(D,out): v=[c_errors(D,out)]+[f(rows(D,'UX'),out) for f in(c1,c_turn)]; return NG if NG in v else ASK if ASK in v else OK
# ── 기록만 ──
md=lambda v,f='.0f':(f'{st.median(v):{f}}(최소 {min(v):{f}} · 최대 {max(v):{f}}, n={len(v)})' if v else '없음')
def meet(x):
    """여우가 첫 수레와 처음 4칸 안에 든 표본(2초 간격): 시각, 그때 산 여우, 수레 4칸 안의 여우, 수레가 산 채로 먼저 본 것인지는 가리지 않는다"""
    c,_=first_cart(x); F={q[0] for q in foxes(x)}
    if not c: return None
    for t,L in x[2].get('samples',[]):
        p=dict(L)
        if c[0] in p:
            a=[v for k,v in p.items() if k in F]; n=sum(dist(v,p[c[0]])<=4 for v in a)
            if n: return dict(t=t,alive=len(a),near=n)
def fox_text(X,out):
    f3=[f[2][4] for x in X if len(f:=foxes(x))>2]; out(f'    셋째 여우가 나온 시각 {md(f3,".1f")}초, 셋째가 안 나온 판 {len(X)-len(f3)}. 60초까지 여우 수 {dict(sorted((k,sum(early(x)==k for x in X)) for k in {early(x) for x in X}))}')
    alive=[];near=[];M=[]
    for x in X:
        f=foxes(x); dead={d[1]:d for d in x[2]['deaths']}
        if len(f)>2:
            t=f[2][4]; alive.append(sum(q[0] not in dead or dead[q[0]][0]>t for q in f[:2]))
            s=next((dict(L) for u,L in x[2].get('samples',[]) if u>=t and any(k==f[2][0] for k,_ in L)),None)
            if s: near.append(sum(q[0] in s and dist(s[q[0]],s[f[2][0]])<=3 for q in f[:2]))
        if(q:=meet(x)): M.append(q)
    h=lambda v:dict(sorted((k,v.count(k)) for k in set(v)))
    out(f'    셋째가 나올 때 살아 있던 앞의 여우 수 → 판 수 {h(alive)}, 그중 셋째와 3칸 안 {h(near)}')
    out(f'    첫 수레와 처음 4칸 안에 든 시각 {md([q["t"] for q in M])}초, 만난 판 {len(M)}. 그때 산 여우 수 {h([q["alive"] for q in M])} · 수레 4칸 안의 여우 수 {h([q["near"] for q in M])}')
    for i in(0,1,2):
        L=[]; no=0
        for x in X:
            f=foxes(x)
            if len(f)<=i: continue
            d=next((d for d in x[2]['deaths'] if d[1]==f[i][0]),None)
            if d:
                c=x[2]['castles']; my,op=c if side(x[1],T)=='Blue' else c[::-1]; s=next((dict(l) for t,l in reversed(x[2].get('samples',[])) if t<=d[0]),{})
                L.append((d[0],dist(d[2],my),dist(d[2],op),sum(q[0]!=f[i][0] and q[0] in s and dist(s[q[0]],d[2])<=3 for q in f)))
            else: no+=1
        out(f'    {i+1}번째 여우: 죽은 시각 {md([q[0] for q in L])}초 · 내 성까지 {md([q[1] for q in L])}칸 · 상대 성까지 {md([q[2] for q in L])}칸 · 3칸 안에 있던 다른 여우 {h([q[3] for q in L])} / 끝까지 산 판 {no}')
def common_text(X,out):
    mine=[]; no=0
    for x in X:
        q=[j['t'] for j in of(x[3],'STEPDONE',side(x[1],T)) if j['kind']=='Mine']; mine+=q[:1]; no+=not q
    out(f'    초월의 첫 채굴소 {md(mine,".1f")}초, 못 지은 판 {no}'); c=[first_cart(x) for x in X]
    out(f'    상대의 첫 수레: 나온 시각 {md([q[0][4] for q in c if q[0]],".1f")}초 · 죽은 시각 {md([q[1] for q in c if q[1] is not None])}초 · 끝까지 산 판 {sum(q[0] is not None and q[1] is None for q in c)}')
    for r in(T,H):
        n=defaultdict(int); e=defaultdict(int)
        for x in X:
            for q in made(x[2],side(x[1],r)): n[q[2]]+=1; e[q[2]]+=q[4]<=180
        out(f'    {KO[r]} 유닛 종류별 수(판당, 괄호는 180초까지): '+' · '.join(f'{k} {v/len(X):.2f}({e[k]/len(X):.2f})' for k,v in sorted(n.items(),key=lambda z:-z[1])))
def records(D,out):
    out('\n## 기록만 — 판정에 쓰지 않음')
    for a in ARMS:
        X=rows(D,a); out(f'\n### {a}: 초월 승 {pct(wins(X,T),len(X))}, 무승부 {draws(X)}'); out(f'    경기 길이 {lengths(X)}')
        for nm,f in(('초월 진영',lambda m:side(m,T)),('맵 종류',lambda m:MTYPE[m['mapSeed']]),('광산',lambda m:m['neutralMineCount'])): out(f'    {nm}별 승: '+' · '.join(f'{c} {wins(Y,T)}/{len(Y)}' for c,Y in split_by(X,f)))
        common_text(X,out)
        if a=='UX': fox_text(X,out)
        out(f'    재건: {rebuilds(X)}')
        for sc in(FE,SG): out(f'    60초 구간마다 나온 유닛 수(진행 중 1판당) {sc}: {bins(X,sc)}')
    p=paired(rows(D,'UX'),rows(D,'U'),T); out(f'\n짝 비교(같은 맵 · 같은 진영) 둘 다 승 / UX 만 승 / U 만 승 / 둘 다 못 이김: {" / ".join(map(str,p))}')
    w=lambda a:{(m['mapSeed']):sum(won(q[1])==T for q in rows(D,a) if q[1]['mapSeed']==m['mapSeed']) for _,m,_,_ in rows(D,a)}; u,v=w('U'),w('UX')
    out(f'맵 40개에서 UX 의 승이 U 보다 많은 맵 {sum(v[k]>u[k] for k in u)} · 적은 맵 {sum(v[k]<u[k] for k in u)} · 같은 맵 {sum(v[k]==u[k] for k in u)}')
def report(D,out=print,regress='ok'):
    conditions_x3(D); out('## 자료 조건: 맞음(목록 · 순서 · 맵 · 광산 · 대진 · 시작 골드 400 · 8배속 · RULES=FU · 진단 줄 수 · 순서 파일 지문 U=원본 UX=X · 초월의 첫 건물)')
    w=[x for x in stops(D) if not('오류' in x or '값 지불' in x)]+(['회귀 실패'] if regress!='ok' else [])
    if all(r['g'] for r in D.values()): w+=gaps(D,out)
    out('\n## 중단 조건:',' / '.join(w) if w else '없음')
    if w: out('\n## 결론: 중단 — 경기 결과는 출력하지 않는다'); return {'결론':STOP}
    R={}
    for k,t,f in(('1','초월 승',c_wins),('2','짧은 경기',c_short),('3','여우가 먼저 나왔나(확인)',c_fox),('4','첫 수레를 잡았나',c_cart),('5','오류 · 멈춤 · 유닛 차례',c5)): out(f'\n## 기준 {k} {t}'); R[k]=f(D,out)
    R['결론']=NG if NG in R.values() else ASK if ASK in R.values() else OK
    out('\n## 결론:',R['결론'],'('+' · '.join(f'{k} {v}' for k,v in R.items() if k!='결론')+')')
    out({NG:'다음으로 가지 않고 원인을 조사해 알린다.',ASK:'예외의 내용을 보고 새 것인지 먼저 정한다.',OK:'통과해도 후보일 뿐이다. 확인 측정과 게임 반영은 사용자에게 묻는다.'}[R['결론']])
    records(D,out); return R
def load(d,n):
    r=load_alt(d,n); p=f'{d}/{n}.excnew'; r['excnew']=[int(q) for q in open(p).read().split()] if os.path.exists(p) else []; return r
def main(a):
    try: report({k:load(a[0],'-'.join(k)) for k in PLAN},regress=a[1]); return 0
    except Refuse as e: print('판정 거부:',e)
    except(KeyError,ValueError,TypeError,IndexError) as e: print('판정 거부: 결과 파일의 형식이 다름 —',type(e).__name__,e)
    return 3
# ── 확인 경기 정리 ── 승패(winner)는 쓰지 않는다
def verify(d,names):
    for n in names:
        r=load(d,n); X=[((n,''),m,r['u'][m['matchKey']],r['ev'][m['matchKey']]) for m in r['g']]
        print(f'\n## {n}: {len(X)}판, 읽기 이상 {r["logbad"] or "없음"}, 종료 {r["exit"]}, 지불 {r["pay"]}, 예외 {r["exc"]} · 새 예외/[ERROR] {r["excnew"]}, 지문 X {r["assets"]==ASSET["UX"]}, 갱신 간격 {dt(r["g"]):.5f}')
        c1(X,print); c_turn(X,print); pay=sum(len(x[3].get('PAY',[])) for x in X); jobs=sum(j['kind'] in('Place','Rebuild','Lab','Mine','Restore') for x in X for j in x[3].get('STEPDONE',[])); print(f'PAY OK {pay} = 짝이 되는 STEPDONE {jobs}',pay==jobs)
        for x in X:
            t=side(x[1],T)
            if not t: continue
            e=x[3]; print(f'- {x[1]["matchKey"]} {t} {x[1][t.lower()+"Scenario"]} ({x[1]["durationGameSec"]:.0f}초)')
            print('    단계:',' → '.join(f'{j["what"]}({j["kind"][0]}){j["t"]:.0f}' for j in of(e,'STEPDONE',t))); print('    등록:',' '.join(f'{j["what"]}{j["t"]:.0f}' for j in of(e,'UNITENQ',t)[:12]))
        F=[x for x in X if FE in(x[1]['blueScenario'],x[1]['redScenario']) and side(x[1],H)]      # 상대가 인간인 판만(수레는 인간 유닛)
        for x in F:
            c,cd=first_cart(x); q=meet(x); dead={k[1]:k[0] for k in x[2]['deaths']}
            print(f'  {x[1]["matchKey"]}: 60초 여우 {early(x)}, 여우 나옴→죽음 {[(round(f[4],1),round(dead[f[0]]) if f[0] in dead else "삶") for f in foxes(x)[:5]]}, 첫 수레 {round(c[4],1) if c else "-"}→{round(cd) if cd else "삶" if c else "-"}, 만남 {q}')
        if F: common_text(F,print); fox_text(F,print)

# ── 시험 ──
def fake(u=20,x=40,short=0,fox=80,cart=(5,20)):
    """모두 통과하는 가짜 자료. u · x = 두 팔의 초월 승, short = UX 의 짧은 판, fox = 60초까지 여우 2기인 판, cart = 첫 수레가 죽은 판(U, UX)"""
    D={}
    for a,l in PLAN:
        k=int(l[-1])-1; part=lambda n:max(0,min(20,n-20*k)); r=D[a,l]=fake_run(a,l,T,part(u if a=='U' else x)); r.update(exc=1,excnew=[0,1],assets=list(ASSET[a]))
        for i,m in enumerate(r['g']):
            mk=m['matchKey']; L=r['log'][mk]; end=L[-2:]; del L[-2:]; t=side(m,T); w=r['u'][mk]; w['castles']=[214,16]; w['samples']=[]
            if a=='UX' and i<part(short): m['durationGameSec']=299.9
            L+=[f'STEPDONE Match={mk} T=5.0 Team={q} Kind=Place What={FIRST[a] if q==t else "TrainingCamp"} Cost=125 Skip=-' for q in('Blue','Red')]+[f'STEPDONE Match={mk} T=49.8 Team={t} Kind=Mine What=MiningPost Cost=100 Skip=-']
            L+=[f'TODO180 Match={mk} T=180.0 Team={q} Steps=5 Rebuild=0 Restore=0 Deferred=0' for q in('Blue','Red')]+end
            L+=[f'UNITTURN Match={mk} T=450.0 Team={q} Turns=2 TotalSec=60.0 LongestSec=50.0 LongestAt=250.0 LongestNoIncomeSec=0.0 NetSec=50.0 NetAt=250.0 NetStraightSec=50.0 Skipped=0 SkipNoLine=0 SkipQueue=0 SkipPopulation=0 SkipOther=0 WaitSec=0.0 Open=0' for q in('Blue','Red')]
            if a=='UX': w['units']=[q for q in w['units'] if q[1]!=t[0] or q[4]>60]+[[90+j,t[0],FOX,0,tm,0,1] for j,tm in enumerate((17.5,25.0,55.5) if i<part(fox) else (17.5,61.0,90.0))]
            if i<part(cart[ARMS.index(a)]): w['deaths'].append([200.0,first_cart((0,m,w,0))[0][0],100])
    return D
def test():
    n=0; quiet=lambda *_:None
    def ok(x,y,nm):
        nonlocal n; n+=1; assert x==y,f'시험 실패 [{nm}] 기대 {y}, 실제 {x}'
    def run(edit=None,regress='ok',out=quiet,**k): D=fake(**k); edit and edit(D); return report(finish(D),out,regress)
    def says(*a,**k): o=[]; r=run(*a,out=lambda *x:o.append(' '.join(map(str,x))),**k); return r,'\n'.join(o)
    def refused(edit,**k):
        try: run(edit,**k); return False
        except Refuse: return True
    good={**{str(i):OK for i in range(1,6)},'결론':OK}; want=lambda **k:{**good,**{q[1:]:v for q,v in k.items()},'결론':NG if NG in k.values() else ASK}
    at=lambda D,a='UX',l=LS[0],i=0:(D[a,l],D[a,l]['g'][i],D[a,l]['g'][i]['matchKey'])
    def sub(a,l,i,team,head,x,y):
        def f(D):
            r,m,mk=at(D,a,l,i); c=0
            for j,q in enumerate(L:=r['log'][mk]):
                if q.startswith(head) and(team is None or f'Team={team} ' in q) and x in q: L[j]=q.replace(x,y); c+=1
            assert c,('바꿀 줄 없음',head,x)
        return f
    def log(D,line,a='UX',l=LS[0],i=0): r,m,mk=at(D,a,l,i); r['log'][mk].append(line.replace('@',mk))
    ok(run(),good,'모두 통과')
    # 중단 · 갱신 간격
    for nm,f in(('종료 코드',lambda D:D['UX',LS[1]].update(exit='1')),('판 수',lambda D:D['U',LS[3]]['g'].pop()),('묶음 없음',lambda D:D['UX',LS[2]].update(g=[],u={}))): ok(run(f),{'결론':STOP},nm)
    ok(run(regress='fail'),{'결론':STOP},'회귀 실패')
    slow=lambda rate,only=None:(lambda D:[m.update(avgDeltaTime=.012*rate) for (a,l),r in D.items() if a=='UX' and only in(None,l) for m in r['g']])
    for rate,v in((1.15,good),(1.1501,{'결론':STOP}),(.8501,good),(.8499,{'결론':STOP})): ok(run(slow(rate)),v,f'간격 {rate}')
    r,s=says(slow(1.5,LS[1])); ok((r,'+50.0%(!)' in s),(good,True),'한 묶음만 벌어지면 합친 쌍으로 판정'); r,s=says(slow(1.3)); ok([w in s for w in(' 승','기준 1','기록만')],[False]*3,'중단이면 승패 없음')
    # 자료 조건
    for k,v in(('actualMapSeed',1),('startingGoldUsed',500),('neutralMineCount',9),('timeScale',4),('specLine','z'),('blueScenario','Human-MassRush')): ok(refused(lambda D:D['UX',LS[0]]['g'][0].update({k:v})),True,k)
    ok(refused(lambda D:D['UX',LS[0]]['g'].reverse()),True,'판 순서'); ok(refused(lambda D:D.update({('UX',LS[0]):D['UX',LS[1]]})),True,'묶음이 뒤바뀜')
    for a in ARMS: ok(refused(sub(a,LS[0],0,None,'RULES','Rules=FU','Rules=F')),True,f'{a} 규칙')
    ok(refused(lambda D:[D['UX',l].update(assets=list(ASSET['U'])) for l in LS]),True,'UX 가 원본 순서'); ok(refused(lambda D:[D['U',l].update(assets=list(ASSET['UX'])) for l in LS]),True,'U 가 X 순서')
    ok(refused(lambda D:[D['UX',l].update(assets=['tA']+ASSET['U'][1:]) for l in LS]),True,'UX 가 모르는 순서'); ok(refused(lambda D:[r.update(assets=r['assets'][:2]+['b1']) for r in D.values()]),True,'건물 수치'); ok(refused(lambda D:D['UX',LS[3]].update(assets=list(ASSET['U']))),True,'한 묶음만 다름'); ok(refused(lambda D:D['U',LS[3]].update(assets=[])),True,'지문 없음')
    ok(refused(sub('UX',LS[1],4,None,'STEPDONE','FeralAltar','PrimalAltar')),True,'UX 의 첫 건물'); ok(refused(sub('U',LS[1],4,None,'STEPDONE','PrimalAltar','FeralAltar')),True,'U 의 첫 건물')
    def drop(a,head): return lambda D:[L.remove(q) for L in(at(D,a)[0]['log'][at(D,a)[2]],) for q in list(L) if q.startswith(head) and 'Team=Red ' in q]
    for h in('UNITTURN','TODO180','STEPSTALL','STEPEND','STEPDONE'): ok(refused(drop('UX',h)),True,f'{h} 모자람')
    ok(refused(lambda D:log(D,'STEPDONE Match=@ T=1 Team=Red Kind=Upgrade What=x Cost=1 Skip=None')),True,'유닛 차례 중에 값을 낸 일')
    # 기준 1: 12판 차이 / 11판
    for u,x,w in((20,32,good),(20,31,want(_1=NG)),(20,33,good),(0,12,good),(0,11,want(_1=NG)),(68,80,good),(20,20,want(_1=NG)),(40,20,want(_1=NG))): ok(run(u=u,x=x),w,f'승 {u}→{x}')
    def draw(D):
        for m in D['UX',LS[0]]['g'][:1]: m.update(winner='Draw',endReason='Draw')
    ok(run(draw,u=20,x=32),want(_1=NG),'무승부는 승이 아님'); ok(run(lambda D:at(D,'U')[1].update(winner='Draw',endReason='Draw'),u=20,x=31),good,'U 의 무승부도 승이 아님')
    # 기준 2: 12판 / 13판, 300초 정확히
    for s,w in((12,good),(13,want(_2=NG))): ok(run(short=s),w,f'짧은 판 {s}')
    dur=lambda t,a='UX':(lambda D:D[a,LS[3]]['g'][19].update(durationGameSec=t))
    ok(run(dur(300.0),short=12),good,'300초 정확히는 미만이 아님'); ok(run(dur(299.999),short=12),want(_2=NG),'299.999초'); ok(run(lambda D:[m.update(durationGameSec=200.0) for m in D['U',LS[0]]['g']]),good,'U 의 짧은 판은 안 봄')
    # 기준 3: 60판 / 59판, 여우 1기 / 2기, 60초 정확히
    for f,w in((60,good),(59,want(_3=NG))): ok(run(fox=f),w,f'여우 2기인 판 {f}')
    def fx(ts,ty=FOX,own=True):
        def f(D):
            r,m,mk=at(D); t=side(m,T)[0] if own else side(m,H)[0]; u=r['u'][mk]; u['units']=[q for q in u['units'] if q[2]!=FOX]+[[90+j,t,ty,0,tm,0,1] for j,tm in enumerate(ts)]
        return f
    for ts,w,nm in(((17.5,60.0),good,'60.0초는 셈'),((17.5,60.01),want(_3=NG),'60.01초'),((17.5,),want(_3=NG),'여우 1기'),((17.5,25.0),good,'여우 2기'),((),want(_3=NG),'여우 0기')): ok(run(fx(ts),fox=60),w,nm)
    ok(run(fx((10,20,30),'RabbitTrickster'),fox=60),want(_3=NG),'토끼는 여우가 아님'); ok(run(fx((10,20,30),own=False),fox=60),want(_3=NG),'상대의 여우는 안 셈')
    # 기준 4: 많아야 함, 240초 정확히, 안 죽은 판
    for c,w in(((5,6),good),((5,5),want(_4=NG)),((6,5),want(_4=NG)),((0,1),good),((0,0),want(_4=NG))): ok(run(cart=c),w,f'첫 수레 {c}')
    def kill(t,a='UX',l=LS[1],i=7,second=False):
        def f(D):
            r,m,mk=at(D,a,l,i); u=r['u'][mk]; c=first_cart((0,m,u,0))[0]
            if second: u['units'].append([77,c[1],CART,0,c[4]+30,0,1]); u['deaths'].append([t,77,100])
            else: u['deaths'].append([t,c[0],100])
        return f
    for t,w in((240.0,good),(240.01,want(_4=NG)),(239.9,good)): ok(run(kill(t),cart=(5,5)),w,f'첫 수레 {t}초')
    ok(run(kill(100.0,second=True),cart=(5,5)),want(_4=NG),'둘째 수레만 죽음'); ok(run(kill(240.0,'U'),cart=(5,6)),want(_4=NG),'U 도 같은 셈')
    for i in range(4):      # 네 판 = 두 진영 · 두 차례. 어느 진영이든 같은 답
        ok(run(kill(100.0,i=i),cart=(5,5)),good,f'진영 {i}'); ok(run(lambda D:fx2(D,i),fox=60) if (fx2:=lambda D,i:[at(D,i=i)[0]['u'][at(D,i=i)[2]]['units'].remove(q) for q in foxes((0,at(D,i=i)[1],at(D,i=i)[0]['u'][at(D,i=i)[2]],0))[:2]]) else 0,want(_3=NG),f'여우 진영 {i}')
    ok({side(m,T) for m in fake()['UX',LS[0]]['g'][:4]},{'Blue','Red'},'네 판에 두 진영이 다 있음')
    def nocart(D): r,m,mk=at(D,l=LS[2],i=3); r['u'][mk]['units']=[q for q in r['u'][mk]['units'] if q[2]!=CART]
    r,s=says(nocart,cart=(5,6)); ok((r,'안 나온 판 U 0 · UX 1' in s),(good,True),'수레가 안 나온 판')
    # 기준 5
    for q,v,w in(('NoTile','70.0',good),('NoTile','70.1',want(_5=NG)),('Other','60.0',good),('Other','60.1',want(_5=NG)),('Gold','300.0',good)):
        for t in('Red','Blue'): ok(run(sub('UX',LS[2],3,t,'STEPSTALL',f'{q}Sec=0.0',f'{q}Sec={v}')),w,f'{q} {v} {t}')
    ok(run(sub('U',LS[2],3,'Red','STEPSTALL','OtherSec=0.0','OtherSec=99.0')),good,'U 의 멈춤은 안 봄')
    for v,w in(('60.0',good),('60.1',want(_5=NG))): ok(run(lambda D:log(D,f'REBUILDWAIT Match=@ T=450 Team=Red Line=0 Sec={v}')),w,f'재건 대기 {v}')
    turn=lambda a='UX',t='Blue',**k:(lambda D:[sub(a,LS[1],7,t,'UNITTURN',f'{q}=50.0',f'{q}={v}')(D) for q,v in k.items()])
    for t in('Blue','Red'): ok(run(turn(t=t,LongestSec='180.0',NetSec='180.0')),good,f'차례 180.0 {t}'); ok(run(turn(t=t,LongestSec='180.1',NetSec='180.1')),want(_5=NG),f'차례 180.1 {t}(끊긴 앞뒤를 합친 값)')
    ok(run(turn(LongestSec='300.0',NetSec='120.0')),good,'수입 0 을 뺌'); ok(run(turn('U',NetSec='200.0')),good,'U 의 차례는 안 봄')
    for nm,f in(('오류 판',lambda D:at(D)[1].update(error='x')),('시간 초과',lambda D:at(D,'U')[1].update(winner='Timeout')),('PAY 이상',lambda D:D['UX',LS[1]].update(pay=[9,1])),('PAY 없음',lambda D:D['UX',LS[1]].update(pay=[])),('새 예외',lambda D:D['UX',LS[1]].update(exc=2,excnew=[1,2])),('새 예외 1건뿐',lambda D:D['UX',LS[1]].update(exc=1,excnew=[1,1]))): ok(run(f)['5'],NG,nm)
    for nm,f in(('늘 있는 예외가 2번',lambda D:D['UX',LS[1]].update(exc=2)),('예외 기록 없음',lambda D:D['U',LS[1]].update(excnew=[])),('[ERROR] 2줄',lambda D:D['UX',LS[1]].update(excnew=[0,2]))): ok(run(f),want(_5=ASK),nm)
    ok(run(lambda D:D['UX',LS[1]].update(exc=2),short=13),want(_2=NG,_5=ASK),'어김이 판단 필요보다 먼저'); ok(run(lambda D:D['UX',LS[1]].update(exc=0,excnew=[0,0])),good,'예외가 아예 없음')
    # 기록용 셈
    ok([dist(36,70),dist(0,1),dist(1,2),dist(1,12),dist(0,12),dist(0,220)],[3,1,1,1,2,20],'칸 거리')
    x=(('a','b'),dict(blueRace=T,redRace=H,blueScenario=FE,redScenario=SG),dict(castles=[214,16],units=[[0,'B',FOX,0,17.,214,1],[1,'R',CART,0,20.,16,1],[2,'B',FOX,0,25.,214,1]],deaths=[],samples=[[18,[[0,214]]],[26,[[0,100],[1,16],[2,214]]],[30,[[0,60],[1,16],[2,214]]]]),{}); ok(meet(x),dict(t=30,alive=2,near=1),'수레와 만남')
    # 파일에서 읽는 전체 흐름
    import contextlib,io,tempfile
    with tempfile.TemporaryDirectory(dir='/dev/shm') as d, contextlib.redirect_stdout(io.StringIO()) as b:
        for (a,l),r in fake().items():
            p=f'{d}/{a}-{l}'; w=lambda e,t:open(p+e,'w').write(t); w('.jsonl','\n'.join(map(json.dumps,r['g']))); w('.exit','0\n'); w('.pay','100 0\n'); w('.exc','1\n'); w('.excnew','0 1\n'); w('.assets',''.join(f'{x} f{i}\n' for i,x in enumerate(r['assets']))); w('-units.jsonl','\n'.join(json.dumps(dict(matchKey=k,**u)) for k,u in r['u'].items()))
            with gzip.open(p+'.key.log.gz','wt') as f:
                for i,m in enumerate(r['g']): f.write(f'[Balancing] Match {i+1}/20 A(x) vs B(y) seed={m["mapSeed"]} timeScale=8\n'+''.join('[Balancing] '+x+'\n' for x in r['log'][m['matchKey']]))
        go=lambda:main([d,'ok']); r1=go(); t1=b.getvalue(); f=f'{d}/UX-{LS[0]}.jsonl'; t=open(f).read(); open(f,'w').write(t[:-20]); r2=go(); os.remove(f); b.truncate(0); r3=go(); t3=b.getvalue(); open(f,'w').write(t); os.remove(f'{d}/UX-{LS[0]}.key.log.gz'); r4=go()
    ok((r1,'## 결론: 통과' in t1),(0,True),'파일 통과'); ok(r2,3,'잘린 파일'); ok((r3,'결론: 중단' in t3),(0,True),'파일 없음'); ok(r4,3,'key.log 없음')
    print(f'시험 {n}개 모두 통과')
if __name__=='__main__':
    a=sys.argv[1:]
    if a==['test']: test()
    elif a==['test','show']: report(finish(fake()))
    elif len(a)>2 and a[0]=='verify': verify(a[1],a[2:])
    elif len(a)==3 and a[0]=='real' and a[2] in('ok','fail'): sys.exit(main(a[1:]))
    else: sys.exit('사용: test | test show | verify <폴더> <이름...> | real <폴더> <회귀 ok|fail>')

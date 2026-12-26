#!/usr/bin/env python3
# ============================================================================
# 수레 공격 124 시험(U 대 UC) 판정기 — decide-cart.txt 의 B1 ~ B3 · E1 · E2 · G1 ~ G4 와 최종 판정 0 ~ 3단계를 그대로 옮긴 것.
# 본시험을 돌리기 전에 작성(2026-12-26). 새 승패로 시험하지 않았고 가짜 자료로만 시험했다.
#   python3 -I analyze_cart.py test                     가짜 자료로 경계값 · 판정 차례 · 거부 조건 시험
#   python3 -I analyze_cart.py real [--extra]           실제 판정(stallrun/final). 24묶음이 모두 끝나기 전에는 거부한다
#        --extra: 첫 판정이 「애매」일 때만, 애매한 항목의 추가 묶음(cart-xcore-1..6 · cart-xguard-1..4)을 합쳐 4-4절의 합산 기준으로 다시 판정
#   python3 -I analyze_cart.py beh <폴더> <U 묶음,..> [UC 묶음,..]   동작 숫자만(처치 시간 · 오류 · 지불). 승패와 길이는 읽지도 적지도 않는다
# 끝나는 코드: 0 = 결론을 냈다, 3 = 자료가 계획과 달라 판정 거부, 4 = 측정 무효(B1 · B3). 3 · 4 에서는 승패 · 길이를 적지 않는다
#
# 문서에 적힌 말 → 여기서 보는 값
#   300초 미만 · 600초 이상 = durationGameSec < 300 · >= 600     12분 강제 판정 = endReason 이 Forced 로 시작(무승부 Draw 는 따로 적는다)
#   승 = winner 진영이 그 종족. 무승부는 승이 아니다
#   B1 지문 = .assets 네 파일의 md5. 여기에 더해 경기 로그에 찍힌 수레 기본 공격력(.cartbase)이 모두 팔의 값과 같아야 한다
#   B2 = 핵심 120판. 수레에게 죽은 토끼 · 잔물결 정령마다 「수레에 처음 맞은 기록(RETHIT) → 죽음(RETDEATH)」. 처음 때린 수레와 죽인 수레가 같은 것만.
#        RETHIT 는 그 유닛이 건물을 노리고 있을 때 맞은 것만 남는다(앞 계산 beh.py 와 같은 세는 법)
#   전체 목표 = 교차 96칸(참고 80판 + SiegeTech 대 상대 8전략 × 진영 2 = 16칸). 16칸은 칸마다 여러 판이므로 칸 하나의 무게가 1이 되게 나눠 센다
# ============================================================================
import os,sys,csv,hashlib,tempfile,statistics as st
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from retcommon import *
SP='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; ROOT=SP+'stallrun'; STALL=SP+'stall'
CORE=[f'cart-core-{i}' for i in range(1,7)]; GUARD=[f'cart-guard-{i}' for i in range(1,5)]; REF=[f'cart-ref-{i}' for i in range(1,5)]
XCORE=[f'cart-xcore-{i}' for i in range(1,7)]; XGUARD=[f'cart-xguard-{i}' for i in range(1,5)]; ARMS=('U','UC')
FE,SE,SG='Trans-ForestExpansion','Spirit-Expansion','Human-SiegeTech'; H,Z,T='Human','Spirit','Transcendence'
ORIG='b6f6a2ae55b928bf4a2967b9b4d523d6'; CARTMD='49873d67859c73041e5b66c866760289'
ASSETS=[('6964e347812e4d3a98b395e696441570','AIScenarioConfig_Transcendence.asset'),('0b73a36eec6122d5d594da269d417fc0','AIScenarioConfig_Spirit.asset'),('ba4214cdb5b9e9793b0ca08235b1ce1f','BuildingStatsConfig.asset')]
UNITS={'U':ORIG,'UC':CARTMD}; ATK={'U':186,'UC':124}; WEAK={'RabbitTrickster':'토끼','TideSpirit':'잔물결 정령'}
INV='측정 무효'; EPS=1e-9
class Invalid(Exception): """측정 무효: 결과(승패 · 길이)를 읽지 않는다."""
won=lambda m,race:m['winner'] in('Blue','Red') and m[m['winner'].lower()+'Race']==race
dur=lambda m:m['durationGameSec']; short=lambda m:dur(m)<300; long_=lambda m:dur(m)>=600; forced=lambda m:m['endReason'].startswith('Forced')
name=lambda m:(m['blueScenario'],m['redScenario'])
# ── 기준(숫자만 받는 함수). x2 = 합산(판 수가 두 배) ──
def e1(net,x2=False): a,b=(24,11) if x2 else (12,5); return OK if net>=a else NG if net<=b else ASK
def e2(meds): return NG if min(meds)<10 else OK if min(meds)>=20 else ASK
def g1(w,x2=False): a,b=(96,76) if x2 else (48,38); return OK if w>=a else NG if w<=b else ASK
def gp(a,b,n,lim): return OK if 100*(b-a)/n<=lim+EPS else NG
def b2(med): return OK if all(u is not None and c is not None and c-u>=3-EPS for u,c in med.values()) else NG
def final(V):
    """0단계(측정 무효)는 앞에서 이미 걸러진다. 1 어김이 하나라도 → 어김, 2 모두 통과 → 통과, 3 그 밖 → 애매"""
    if V.get('B1',OK)!=OK or V.get('B3',OK)!=OK: return INV
    return NG if NG in V.values() else OK if all(v==OK for v in V.values()) else ASK
# ── 동작(B) ── 승패 · 길이를 읽지 않는다. 묶음은 retcommon.load 가 읽은 것
def cart_times(runs):
    """유닛 종류 → [첫 직격부터 죽음까지 초]. 처음 때린 수레가 죽인 것만. 묶음 · 경기마다 따로 센다. 둘째 값 = 수레에게 죽은 전체 수(종류마다)"""
    o=defaultdict(list); allk=Counter()
    for r in runs:
        for e in r['ev'].values():
            first={}
            for d in e.get('RETHIT',[]):
                if d['FoeType']=='CannonCart' and d['Kind']=='Direct': first.setdefault(d['Unit'],(d['T'],d['Foe']))
            for d in e.get('RETDEATH',[]):
                if d.get('KillerType')!='CannonCart': continue
                allk[d['Type']]+=1; f=first.get(d['Unit'])
                if f and f[1]==d['Killer']: o[d['Type']].append(d['T']-f[0])
    return o,allk
def shots(a):
    """초 → 발수(4초에 한 발, 첫 발이 0초). 쉬었다 쏜 것은 더 큰 수로 나온다"""
    return dict(sorted(Counter(round(x/4)+1 for x in a).items()))
def judge_b2(runs,out):
    med={}
    for t,ko in WEAK.items():
        v=[]
        for a in ARMS:
            o,k=cart_times(runs[a]); x=o.get(t,[]); v.append(st.median(x) if x else None)
            out(f"   {ko} {a}: 첫 타격→죽음 {len(x)}기(수레에게 죽은 {k[t]}기 중), 중앙값 {'없음' if not x else f'{v[-1]:.2f}초'}, 발수 {shots(x)}")
        med[t]=tuple(v)
    V=b2(med); out('B2 중앙값이 늘어난 초(둘 다 3 이상): '+' · '.join(f"{WEAK[t]} {'셀 수 없음' if None in v else f'{v[1]-v[0]:+.2f}'}" for t,v in med.items())+f' — {V}'); return V
def oneline():
    """수레 변형이 원본과 attackPower 한 줄만 다른가. 원본은 고정본(src-ret)의 파일"""
    a=open(ROOT+'/src-ret/Assets/_Project/Resources/Config/UnitStatsConfig.asset','rb').read(); b=open(ROOT+'/variants/cart/UnitStatsConfig.asset','rb').read(); md=lambda x:hashlib.md5(x).hexdigest()
    A,B=a.decode().split('\n'),b.decode().split('\n'); d=[i for i,(x,y) in enumerate(zip(A,B)) if x!=y]
    u=next((A[j].strip() for j in range(d[0],-1,-1) if A[j].startswith('  - unitType:')),'') if d else ''
    return md(a)==ORIG and md(b)==CARTMD and len(A)==len(B) and len(d)==1 and u=='- unitType: 7' and (A[d[0]].strip(),B[d[0]].strip())==('attackPower: 186','attackPower: 124')
def judge_b1(root,packs,siege,out,line=oneline):
    """packs = [(팔, 목록)], siege(목록) = 공성형이 나오는 묶음인가"""
    bad=[] if line() else ['수레 변형이 원본과 한 줄 차이가 아님']; seen={a:Counter() for a in ARMS}; none=[]
    for a,l in packs:
        F=f'{root}/final/{a}-{l}'; got=[tuple(x.split()) for x in open(F+'.assets') if x.strip()]
        if got!=ASSETS+[(UNITS[a],'UnitStatsConfig.asset')]: bad.append(f'{a}-{l}: 설정 지문이 팔과 다름')
        c=Counter({int(v):int(n) for n,v in(x.split() for x in open(F+'.cartbase') if x.strip())}); seen[a]+=c
        if set(c)-{ATK[a]}: bad.append(f'{a}-{l}: 경기에 쓰인 수레 공격력 {dict(c)}')
        if not c and siege(l): none.append(f'{a}-{l}')
    for a in ARMS:
        if any(x==a and siege(l) for x,l in packs) and not seen[a]: bad.append(f'{a}: 경기에 쓰인 수레 공격력 기록이 하나도 없음')
    V=NG if bad else OK; out(f"B1 설정: 묶음 {len(packs)}개, 경기에 쓰인 수레 공격력(값: 기록 수) U {dict(seen['U'])} · UC {dict(seen['UC'])}"+(f" · 기록이 없는 묶음(적기만) {none}" if none else '')+f' — {V}')
    for x in bad[:12]: out('      '+x)
    return V
def judge_b3(runs,out,want=None):
    er=[(q['name'],q['err']) for q in runs if q['err']!=(0,0)]; pay=[(q['name'],q['pay']) for q in runs if len(q['pay'])!=2 or q['pay'][0]<=0 or q['pay'][1]]; no=[(q['name'],g['matchKey']) for q in runs for g in q['g'] if g['error']]
    rs=[q['name'] for q in runs for e in q['ev'].values() if e.get('RETSTART')]; n=sum(len(q['g']) for q in runs); w=want if want is not None else n
    V=OK if not(er or pay or no or rs) and n==w else NG; out(f"B3 완주 {n}/{w}판 · 오류 판 {len(no)} · 새 게임 오류 {er or 0} · 지불 이상 {pay or 0} · 반격 시작 {len(rs)} — {V}"); return V
# ── E · G ──
def pairs(core,sc,n):
    a,b=({m['mapSeed']:m for m in core[x] if sc in name(m)} for x in ARMS)
    if set(a)!=set(b) or len(a)!=n: raise Refuse(f'{sc} 의 짝이 {n}맵이 아님')
    if any(name(a[k])!=name(b[k]) or SG not in name(a[k]) for k in a): raise Refuse(f'{sc} 의 진영 · 상대가 짝마다 같지 않음')
    return [(a[k],b[k]) for k in sorted(a)]
def judge_e(core,out,x2=False):
    n=120 if x2 else 60; P={s:pairs(core,s,n) for s in(FE,SE)}; med={}
    for s,Q in P.items():
        med[s]=st.median(dur(b)-dur(a) for a,b in Q); q=st.quantiles([dur(b)-dur(a) for a,b in Q],n=4)
        out(f"   {s}: 길이 중앙값 U {st.median(dur(a) for a,_ in Q):.1f} · UC {st.median(dur(b) for _,b in Q):.1f}초, 같은 맵 차이의 중앙값 {med[s]:+.2f}초(사분위 {q[0]:+.1f} ~ {q[2]:+.1f}), 300초 미만 U {sum(short(a) for a,_ in Q)} · UC {sum(short(b) for _,b in Q)}")
    u=sum(short(a) and not short(b) for a,b in P[FE]); c=sum(short(b) and not short(a) for a,b in P[FE]); V={'E1':e1(u-c,x2),'E2':e2(list(med.values()))}
    out(f"E1 ForestExpansion 300초 미만: U 만 {u}맵 − UC 만 {c}맵 = {u-c:+d} /{n}짝 — {V['E1']}"); out(f"E2 길이 차의 중앙값 {' · '.join(f'{x:+.2f}초' for x in med.values())} — {V['E2']}"); return V
def judge_g(guard,out,x2=False):
    n=192 if x2 else 96; U,C=guard['U'],guard['UC']
    if len(U)!=n or len(C)!=n or any(SG not in name(m) for m in U+C): raise Refuse('지킴 묶음의 판 수 · 대진이 다름')
    w=[sum(won(m,H) for m in X) for X in(U,C)]; V={'G1':g1(w[1],x2)}; out(f"G1 SiegeTech 승 U {w[0]} · UC {w[1]} /{n} (무승부 U {sum(m['winner']=='Draw' for m in U)} · UC {sum(m['winner']=='Draw' for m in C)}) — {V['G1']}")
    for k,t,f,lim in(('G2','12분 강제 판정',forced,8),('G3','600초 이상',long_,15),('G4','300초 미만',short,8)):
        a,b=(sum(map(f,X)) for X in(U,C)); V[k]=gp(a,b,n,lim); out(f'{k} {t} U {a} · UC {b} /{n} ({100*(b-a)/n:+.2f}%p, +{lim}%p 이하) — {V[k]}')
    return V
# ── 적어 두기만 ──
def wmedian(X):
    """무게가 있는 중앙값. 무게가 모두 같으면 보통 중앙값과 같다"""
    X=sorted(X); half=sum(w for _,w in X)/2; s=0
    for i,(v,w) in enumerate(X):
        s+=w
        if abs(s-half)<EPS: return (v+X[i+1][0])/2
        if s>half: return v
def cells(ref,siege):
    """교차 96칸을 [(경기, 무게)] 로. 참고 80판은 무게 1, SiegeTech 대진은 (상대 전략 × 진영) 16칸마다 무게 합이 1"""
    by=defaultdict(list)
    for m in siege: by[name(m)].append(m)
    if len(ref)!=80 or len(by)!=16: raise Refuse(f'교차 96칸을 못 채움(참고 {len(ref)}판 · SiegeTech {len(by)}칸)')
    return [(m,1.0) for m in ref]+[(m,1/len(v)) for v in by.values() for m in v]
def goals(X):
    tot=sum(w for _,w in X); p=lambda f:100*sum(w for m,w in X if f(m))/tot; o={'300초 미만(15% 이하)':p(short),'300 ~ 600초(55% 이상)':p(lambda m:not short(m) and not long_(m)),'600초 이상(30% 이하)':p(long_),'12분 강제 판정(15% 이하)':p(forced),'길이 중앙값(420 ~ 540초)':wmedian([(dur(m),w) for m,w in X])}
    for r in(H,Z,T): q=[(m,w) for m,w in X if r in(m['blueRace'],m['redRace'])]; o[f'종족 승률 {r}(45 ~ 55%)']=100*sum(w for m,w in q if won(m,r))/sum(w for _,w in q)
    return o
def notes(core,guard,ref,runs,out):
    G={a:goals(cells(ref,core[a]+guard[a])) for a in ARMS}
    out('전체 목표 6개(교차 96칸 무게. 참고 80판은 두 팔이 같은 U 의 값):')
    for k in G['U']: out(f"   {k}: U {G['U'][k]:.1f} · UC {G['UC'][k]:.1f}")
    o3=[m for m in ref if H in(m['blueRace'],m['redRace'])]; p3=100*sum(won(m,H) for m in o3)/len(o3); by=lambda X:st.mean(100*sum(won(m,H) for m in v)/len(v) for v in X.values())
    for a in ARMS:
        d=defaultdict(list)
        for m in core[a]+guard[a]: d[name(m)].append(m)
        s16=by(d); s96=100*sum(won(m,H) for m in guard[a])/len(guard[a])
        out(f"인간 승률 추정 {a}: 0.75 × 다른 3전략 {p3:.1f}% + 0.25 × SiegeTech {s16:.1f}%(상대 8전략 고르게) = {.75*p3+.25*s16:.1f}% · SiegeTech 를 지킴 96판 {s96:.1f}% 로 넣으면 {.75*p3+.25*s96:.1f}%")
    for lab,X,f in(('핵심 초월(ForestExpansion)',core,FE),('핵심 정령(Expansion)',core,SE),('지킴 96',guard,None)):
        for a in ARMS:
            M=[m for m in X[a] if f is None or f in name(m)]; race=T if f==FE else Z if f==SE else None
            hp=[m['castleHpBlue' if m['blueRace']==H else 'castleHpRed'] for m in M]; q=st.quantiles(hp,n=4)
            ks={(r['name'],k):e for r in runs[a] for k,e in r['ev'].items()}; E=[ks[m['_run'],m['matchKey']] for m in M]
            caught=sum(any(d['Type']=='CannonCart' for d in e.get('RETDEATH',[])) for e in E); kills=sum(d.get('KillerType')=='CannonCart' for e in E for d in e.get('RETDEATH',[])); carts=sum((m.get('producedByTypeBlue' if m['blueRace']==H else 'producedByTypeRed') or {}).get('CannonCart',0) for m in M)
            w=sum(won(m,race) for m in M) if race else sum(not won(m,H) and m['winner']!='Draw' for m in M)
            out(f"{lab} {a}: 인간의 상대 승 {w}/{len(M)}(무승부 {sum(m['winner']=='Draw' for m in M)}) · 수레가 잡힌 판 {caught} · 수레 처치 {kills}기(수레 {carts}대, 한 대에 {kills/max(1,carts):.2f}기) · 인간 성 남은 체력 중앙값 {q[1]:.0f}(사분위 {q[0]:.0f} ~ {q[2]:.0f})")
# ── 읽기와 자료 조건 ──
def spec(l): return open(f'{STALL}/{l}.txt').read().strip().split(';')
def mines():
    o={}
    for p in('r13/gen/seeds10000.csv','ret/gen/seeds11000.csv'): o|={int(r[0]):int(r[3]) for r in csv.reader(open(SP+p)) if len(r)==4 and r[0].isdigit()}
    return o
def cond(root,a,l,run,MN):
    """자료 조건(목록 · 차례 · 맵 · 골드 · 배속 · 규칙). 다르면 거부. 거부 글에 승패 · 길이는 넣지 않는다"""
    F=f'{root}/final/{a}-{l}'
    if open(F+'.exit').read().strip()!='0': raise Refuse(f'{a}-{l}: 종료 코드')
    G=[json.loads(x) for x in open(F+'.jsonl',encoding='utf-8-sig') if x.strip()]
    if [m['specLine'] for m in G]!=spec(l): raise Refuse(f'{a}-{l}: 판 목록 · 차례가 다름')
    for m in G:
        if m['mapSeed']!=m['actualMapSeed'] or m['neutralMineCount']!=MN.get(m['mapSeed']) or m['specLine'].split(',')[2]!=str(m['mapSeed']) or m['startingGoldUsed']!=400 or m['timeScale']!=8: raise Refuse(f"{a}-{l}: 맵 · 골드 · 배속이 다름 {m['matchKey']}")
        e=run['ev'][m['matchKey']]
        if len(e.get('RETRULE',[]))!=1 or e['RETRULE'][0].get('Retaliation')!='off': raise Refuse(f"{a}-{l}: 반격이 off 가 아님 {m['matchKey']}")
    rules=[dict(KV.findall(x)).get('Rules') for x in gzip.open(F+'.key.log.gz','rt',errors='replace') if x.startswith('[Balancing] RULES ')]
    if rules!=['FU']*len(G): raise Refuse(f'{a}-{l}: 규칙이 FU 가 아님')
def results(root,a,l):
    """승패 · 길이가 든 경기 줄. B1 · B3 을 지난 뒤에만 부른다"""
    G=[json.loads(x) for x in open(f'{root}/final/{a}-{l}.jsonl',encoding='utf-8-sig') if x.strip()]
    for m in G:
        if m['winner'] not in('Blue','Red','Draw') or m['endReason'] in('Timeout','Error','None'): raise Invalid(f"{a}-{l}: 끝나지 않은 판 {m['matchKey']}")
        m['_run']=f'{a}-{l}'
    return G
def stage(root,packs,out,want,line,MN):
    """B1 · B3 · 자료 조건. 통과해야 결과를 읽는다"""
    miss=[f'{a}-{l}' for a,l in packs if not os.path.exists(f'{root}/final/{a}-{l}.done')]
    if miss: raise Refuse(f'아직 안 끝난 묶음 {len(miss)}개: '+' '.join(miss))
    R={(a,l):load(root,f'{a}-{l}') for a,l in packs}
    for (a,l),r in R.items(): cond(root,a,l,r,MN)
    out(f'자료 조건: 맞음({want}판, 묶음 {len(packs)}개. 목록 · 차례 · 맵 · 광산 · 골드 · 배속 · 규칙 FU · 반격 off)')
    V={'B1':judge_b1(root,packs,lambda l:'-ref-' not in l,out,line),'B3':judge_b3(list(R.values()),out,want)}
    if final(V)==INV: raise Invalid(' · '.join(f'{k} {v}' for k,v in V.items() if v!=OK))
    return R,V
def real(root=None,extra=False,out=print,line=oneline):
    root=root or ROOT; MN=mines()
    if os.path.exists(root+'/STOP-cart'): raise Refuse('STOP-cart 가 있음')
    packs=[(a,l) for a in ARMS for l in CORE+GUARD]+[('U',l) for l in REF]; assert len(packs)==24
    out('## 자료 조건과 동작(B)'); R,V=stage(root,packs,out,512,line,MN); V['B2']=judge_b2({a:[R[a,l] for l in CORE] for a in ARMS},out)
    gap_=sum(m['avgDeltaTime'] for l in CORE+GUARD for m in R['UC',l]['g'])/sum(m['avgDeltaTime'] for l in CORE+GUARD for m in R['U',l]['g'])-1; out(f'   (적기만) 화면 갱신 간격 차 UC/U {100*gap_:+.1f}%')
    X={(a,l):results(root,a,l) for a,l in packs}; core,guard=({a:[m for l in L for m in X[a,l]] for a in ARMS} for L in(CORE,GUARD)); ref=[m for l in REF for m in X['U',l]]
    out('\n## 효과(E)'); V|=judge_e(core,out); out('\n## 지킴(G)'); V|=judge_g(guard,out)
    out('\n## 적어 두기만'); notes(core,guard,ref,{a:[R[a,l] for l in CORE+GUARD] for a in ARMS},out)
    f=final(V); show=lambda V:' · '.join(f'{k} {v}' for k,v in sorted(V.items())); out(f'\n## 최종: {f} ({show(V)})')
    need=[k for k,q in(('핵심',('E1','E2')),('지킴 S',('G1',))) if any(V[i]==ASK for i in q)]
    if not extra:
        if f==ASK: out('애매한 묶음('+', '.join(need)+')만 새 시드로 두 팔을 한 번 더 잰 뒤 real --extra 로 합쳐 판정한다')
        return f
    if f!=ASK: raise Refuse(f'첫 판정이 애매가 아니라({f}) 추가 측정을 합치지 않는다')
    L=(XCORE if '핵심' in need else [])+(XGUARD if '지킴 S' in need else []); other=[l for l in XCORE+XGUARD if l not in L and os.path.exists(f'{root}/final/U-{l}.done')]
    if other: raise Refuse('애매하지 않은 묶음의 추가 측정이 있음: '+' '.join(other))
    want=(240 if '핵심' in need else 0)+(192 if '지킴 S' in need else 0); xs=[s.split(',')[2] for l in L if os.path.exists(f'{STALL}/{l}.txt') for s in spec(l)]
    if set(xs)&{s.split(',')[2] for _,l in packs for s in spec(l)}: raise Refuse('추가 목록에 이미 쓴 맵이 있음')
    out(f"\n# 추가 측정을 합친 판정({', '.join(need)})"); ep=[(a,l) for a in ARMS for l in L]; R2,V2=stage(root,ep,out,want,line,MN); W=dict(V)
    Y={(a,l):results(root,a,l) for a,l in ep}
    if '핵심' in need:
        W['B2']=judge_b2({a:[R[a,l] for l in CORE]+[R2[a,l] for l in XCORE] for a in ARMS},out); W|=judge_e({a:core[a]+[m for l in XCORE for m in Y[a,l]] for a in ARMS},out,True)
    if '지킴 S' in need: W|=judge_g({a:guard[a]+[m for l in XGUARD for m in Y[a,l]] for a in ARMS},out,True)
    f=final(W); out(f'\n## 합산 최종: {f} ({show(W)})'+(' → 숫자를 보여 주고 사용자가 정한다' if f==ASK else '')); return f
def beh(root,u,c,out=print):
    """확인용: 동작 숫자만. 승패 · 길이가 든 칸은 읽지 않는다"""
    R={'U':[load(root,n) for n in u],'UC':[load(root,n) for n in c]}
    if c: judge_b1(root,[(n.split('-',1)[0],n.split('-',1)[1]) for n in u+c],lambda l:'-ref-' not in l,out)
    judge_b3(R['U']+R['UC'],out)
    if c: judge_b2(R,out)
    else:
        o,k=cart_times(R['U'])
        for t,ko in WEAK.items(): x=o[t]; out(f'   {ko} U: 첫 타격→죽음 {len(x)}기(수레에게 죽은 {k[t]}기 중), 중앙값 {st.median(x):.2f}초, 발수 {shots(x)}, 반올림한 초 {Counter(round(v) for v in x).most_common(5)}')
# ── 가짜 자료 시험 ──
def fake(root,packs,MN,over):
    """가짜 묶음을 진짜와 같은 모양으로 쓴다. over(팔, 목록, 차례, 줄) → 경기 줄에서 바꿀 값 dict. '_' 로 시작하는 것은 파일 쪽을 바꾼다"""
    SC={H:['Human-MassRush','Human-RangedFire',SG,'Human-TowerEconomy'],Z:['Spirit-ElementalRush','Spirit-TowerElite','Spirit-AreaAttrition',SE],T:['Trans-MobilityAssassin','Trans-RegenHold','Trans-RangedHarass',FE]}
    os.makedirs(root+'/final',exist_ok=True); os.makedirs(root+'/arm',exist_ok=True)
    for a,l in packs:
        F=f'{root}/final/{a}-{l}'; J=[]; K=[]
        for i,s in enumerate(spec(l)):
            b,r,seed,x,y=s.split(','); k=f'{b}-{r}-s{seed}-b{x}-r{y}#1'; hb=b==H; opp=(r if hb else b)
            m=dict(specLine=s,matchKey=k,blueRace=b,redRace=r,blueScenario=SC[b][int(x)],redScenario=SC[r][int(y)],mapSeed=int(seed),actualMapSeed=int(seed),neutralMineCount=MN[int(seed)],startingGoldUsed=400,timeScale=8,error=None,avgDeltaTime=.01,frames=9,
                producedByTypeBlue={'CannonCart':1} if hb else {},producedByTypeRed={'CannonCart':1} if r==H else {},winner='Blue' if i%2 else 'Red',endReason='CastleDestroyed',durationGameSec=400.0,castleHpBlue=20000,castleHpRed=20000)
            o=over(a,l,i,m); m|={q:v for q,v in o.items() if q[0]!='_'}; J.append(json.dumps(m))
            t={'RabbitTrickster':4.0 if a=='U' else 8.0,'TideSpirit':8.0 if a=='U' else 12.0}|o.get('_t',{}); u='RabbitTrickster' if opp==T else 'TideSpirit'; mk=f'Match={k}'
            K+=[f'[Balancing] RULES {mk} Rules=FU',f'[Balancing] RETRULE {mk} Retaliation=off',f'[Balancing] RETHIT {mk} T=50.000 Team=Red Unit=1 Type={u} Foe=3 FoeType=CannonCart Kind=Direct Writer=Projectile',
                f'[Balancing] RETDEATH {mk} T={50+t[u]:.3f} Team=Red Unit=1 Type={u} Killer=3 KillerType=CannonCart Writer=Projectile Ep=-']
        w=lambda x,s: open(F+x,'w').write(s)
        w('.jsonl','\n'.join(J)+'\n'); w('.exit','0\n'); w('.pay','9 0\n'); w('.done',''); w('.assets',''.join(f'{x}  {y}\n' for x,y in ASSETS+[(UNITS[a],'UnitStatsConfig.asset')])); w('.cartbase','' if '-ref-' in l else f'  5 {ATK[a]}\n')
        for p in(F+'.key.log.gz',f'{root}/arm/{a}-{l}.log.gz'):
            with gzip.open(p,'wt') as f: f.write('\n'.join(K)+'\n')
def test():
    global STALL
    n=0
    last=['']
    def eq(a,b,t):
        nonlocal n; n+=1; assert a==b,(t,a,b,last[0][-600:])
    for x,v,w in((12,OK,ASK),(11,ASK,NG),(6,ASK,NG),(5,NG,NG),(-3,NG,NG),(24,OK,OK),(23,OK,ASK)): eq((e1(x),e1(x,True)),(v,w),('E1',x))
    for x,v in(((20,20),OK),((19.99,40),ASK),((40,10),ASK),((10,10),ASK),((9.99,60),NG),((60,-5),NG)): eq(e2(x),v,('E2',x))
    for x,v in((48,OK),(47,ASK),(39,ASK),(38,NG)): eq(g1(x),v,('G1',x))
    for x,v in((96,OK),(95,ASK),(77,ASK),(76,NG)): eq(g1(x,True),v,('G1 합산',x))
    for a,b,N,lim,v in((0,7,96,8,OK),(0,8,96,8,NG),(10,3,96,8,OK),(0,15,192,8,OK),(0,16,192,8,NG),(0,14,96,15,OK),(0,15,96,15,NG),(0,28,192,15,OK),(0,29,192,15,NG),(0,8,100,8,OK),(0,15,100,15,OK)): eq(gp(a,b,N,lim),v,('G2-4',a,b,N,lim))
    for x,v in((((4,7),(8,11)),OK),(((4,6.999),(8,12)),NG),(((4,8),(8,10.99)),NG),(((4,8),(None,12)),NG),(((3.997,6.997),(8,12)),OK)): eq(b2(dict(a=x[0],b=x[1])),v,('B2',x))
    A=dict(B1=OK,B2=OK,B3=OK,E1=OK,E2=OK,G1=OK,G2=OK,G3=OK,G4=OK); eq(final(A),OK,'모두 통과')
    for k in A: eq(final(A|{k:NG}),INV if k in('B1','B3') else NG,('하나만 어김',k))
    for k in('E1','E2','G1'): eq(final(A|{k:ASK}),ASK,('애매',k)); eq(final(A|{k:ASK,'B2':NG}),NG,('애매 + 어김',k)); eq(final(A|{k:ASK,'B1':NG}),INV,('무효가 먼저',k))
    for x in(3,4): eq(wmedian([(i+1,.5) for i in range(x)]),st.median(range(1,x+1)),'무게 중앙값')
    eq(wmedian([(1,1),(2,1/8),(3,1)]),2,'무게 중앙값 2')
    ev=lambda *q:[dict(name='x',ev={'m':dict(RETHIT=[d for k,d in q if k=='H'],RETDEATH=[d for k,d in q if k=='D'])})]; h=lambda u,t,foe=3,ft='CannonCart':('H',dict(Unit=u,T=t,Foe=foe,FoeType=ft,Kind='Direct')); d=lambda u,t,k=3,kt='CannonCart':('D',dict(Unit=u,T=t,Killer=k,KillerType=kt,Type='RabbitTrickster'))
    g=lambda *q:cart_times(ev(*q))[0].get('RabbitTrickster',[]); eq(g(h(1,10),d(1,14)),[4],'한 기'); eq(g(h(1,10),h(1,20),d(1,24)),[14],'첫 타격부터'); eq(g(h(1,10,9),d(1,14)),[],'다른 수레가 죽임'); eq(g(h(1,8,5,'LittleKnight'),h(1,10),d(1,14)),[4],'앞선 인간 유닛 타격은 안 셈'); eq(g(d(1,14)),[],'첫 타격 기록 없음'); eq(g(h(1,10),d(1,14,7,'LittleKnight')),[],'수레가 안 죽임'); eq(shots([3.99,4,8.01,12]),{2:2,3:1,4:1},'발수')
    # 처음부터 끝까지: 가짜 24묶음을 임시 폴더에 쓰고 real 을 돌린다
    MN=mines(); base=[(a,l) for a in ARMS for l in CORE+GUARD]+[('U',l) for l in REF]
    def over(sh=(30,18),dd=30.0,win=60,f=(5,5),lng=(5,5),gs=(5,5)):
        """핵심: ForestExpansion 300초 미만 수(U, UC), 길이 차. 지킴: UC 의 SiegeTech 승, 강제 · 600초 이상 · 300초 미만 수(U, UC)"""
        cnt=Counter()
        def go(a,l,i,m):
            if 'core' in l:
                k=(a,'FE' if FE in name(m) else 'SE',l.split('-')[1]); cnt[k]+=1; j=cnt[k]-1; x=a=='UC'; s=dict(durationGameSec=310+(j%7)+(dd if x else 0))
                if k[1]=='FE' and j<sh[x]: s['durationGameSec']=299.99-(0 if x else dd)
                return s
            if 'guard' in l:
                k=(a,l.split('-')[1]); j=cnt[k]; cnt[k]+=1; x=a=='UC'; hb=m['blueRace']==H; o=dict(winner=('Blue' if hb else 'Red') if j<win else 'Draw' if j==95 else ('Red' if hb else 'Blue'),durationGameSec=400)
                if j<gs[x]: o['durationGameSec']=299.9
                elif j<gs[x]+f[x]: o|=dict(endReason='ForcedTiles',durationGameSec=590)
                elif j<gs[x]+f[x]+lng[x]: o['durationGameSec']=600.0
                return o
            return {}
        go.cnt=cnt; return go
    def run(o,mut=None,packs=base,extra=False,xo=None,line=lambda:True):
        with tempfile.TemporaryDirectory(dir=ROOT) as t:
            [q.cnt.clear() for q in(o,xo) if hasattr(q,'cnt')]; fake(t,packs,MN,o)
            if extra and not xo: o.cnt.clear()
            if extra: fake(t,[(a,l) for a in ARMS for l in extra],MN,xo or o)
            if mut: mut(t)
            b=[]
            try: v=real(t,bool(extra),b.append,line)
            except Refuse as e: v='거부'; b.append(str(e))
            except Invalid as e: v=INV; b.append(str(e))
            last[0]='\n'.join(map(str,b)); return v,last[0]
    v,b=run(over()); eq(v,OK,'전체 통과'); eq(all(x in b for x in('E1 ForestExpansion 300초 미만: U 만 12맵 − UC 만 0맵 = +12','인간 승률 추정','길이 중앙값(420')),True,'적기 항목')
    for kw,w in((dict(sh=(30,19)),ASK),(dict(sh=(30,25)),NG),(dict(dd=19.9),ASK),(dict(dd=9.9),NG),(dict(win=48),OK),(dict(win=47),ASK),(dict(win=38),NG),(dict(f=(5,12)),OK),(dict(f=(5,13)),NG),(dict(lng=(5,19)),OK),(dict(lng=(5,20)),NG),(dict(gs=(5,12)),OK),(dict(gs=(5,13)),NG)): eq(run(over(**kw))[0],w,('전체',kw))
    wr=lambda p,s:(lambda t:open(f'{t}/{p}','w').write(s)); hid=lambda b:not any(x in b for x in('E1','G1','승 U','길이 중앙값'))
    for lab,mut,w in(('안 끝남',lambda t:os.remove(f'{t}/final/U-cart-ref-4.done'),'거부'),('STOP',wr('STOP-cart','x'),'거부'),('종료 코드',wr('final/U-cart-core-1.exit','1'),'거부'),('UC 에 원본 수치',lambda t:open(f'{t}/final/UC-cart-core-2.assets','w').write(open(f'{t}/final/U-cart-core-2.assets').read()),INV),
        ('경기에 186 이 쓰임',wr('final/UC-cart-guard-1.cartbase','3 124\n1 186\n'),INV),('지문이 세 줄',wr('final/U-cart-core-1.assets',''.join(f'{x}  {y}\n' for x,y in ASSETS)),INV),('지불 이상',wr('final/U-cart-ref-1.pay','9 1'),INV),('새 예외',lambda t:gzip.open(f'{t}/arm/UC-cart-core-3.log.gz','wt').write('[Balancing] RULES x\nNullReferenceException: x\n'),INV)):
        v,b=run(over(),mut); eq((v,hid(b)),(w,True),lab)
    eq(run(over(),line=lambda:False)[0],INV,'한 줄 차이가 아님')
    def swap(t): p=f'{t}/final/U-cart-core-1.jsonl'; L=open(p).read().split('\n'); L[0],L[1]=L[1],L[0]; open(p,'w').write('\n'.join(L))
    eq(run(over(),swap)[0],'거부','차례가 다름'); ch=lambda **q:(lambda a,l,i,m:over()(a,l,i,m)|(q if (a,l,i)==('U','cart-guard-2',3) else {}))
    eq(run(ch(startingGoldUsed=500))[0],'거부','골드'); eq(run(ch(timeScale=4))[0],'거부','배속'); eq(run(ch(actualMapSeed=1))[0],'거부','대체 맵'); eq(run(ch(neutralMineCount=9))[0],'거부','광산'); eq(run(ch(error='x'))[0],INV,'오류 판'); v,b=run(ch(endReason='Timeout')); eq((v,hid(b)),(INV,True),'끝나지 않은 판')
    o=over(); eq(run(lambda a,l,i,m:o(a,l,i,m)|{'_t':{'TideSpirit':10.9} if a=='UC' else {}})[0],NG,'B2 정령 2.9초')
    # 합산: 가짜 추가 목록을 만들어 STALL 을 잠시 바꾼다
    keep=STALL
    with tempfile.TemporaryDirectory(dir=ROOT) as t:
        used={s.split(',')[2] for _,l in base for s in spec(l)}; new=[str(s) for s in sorted(MN) if s>=11000 and str(s) not in used]
        for _,l in base: open(f'{t}/{l}.txt','w').write(open(f'{keep}/{l}.txt').read())
        mp={}; sw=lambda s:(lambda q:','.join([q[0],q[1],mp.setdefault(q[2],new[len(mp)]),q[3],q[4]]))(s.split(','))
        for k,x in zip(CORE+GUARD,XCORE+XGUARD): open(f'{t}/{x}.txt','w').write(';'.join(map(sw,spec(k))))
        STALL=t
        a=over(sh=(30,19)); eq(run(a,extra=XCORE,xo=over(sh=(30,17)))[0],OK,'합산 24'); eq(run(a,extra=XCORE,xo=over(sh=(30,18)))[0],ASK,'합산 23'); eq(run(a,extra=XCORE,xo=over(sh=(30,30)))[0],NG,'합산 11'); eq(run(over(),extra=XCORE)[0],'거부','첫 판정이 통과면 합치지 않음')
        a=over(win=47); eq(run(a,extra=XGUARD,xo=over(win=49))[0],OK,'합산 96승'); eq(run(a,extra=XGUARD,xo=over(win=48))[0],ASK,'합산 95승'); eq(run(a,extra=XGUARD,xo=over(win=29))[0],NG,'합산 76승'); eq(run(a,extra=XGUARD,xo=over(win=60,f=(5,14)))[0],OK,'합산 강제 +9/192'); eq(run(a,extra=XCORE)[0],'거부','엉뚱한 묶음')
        eq(run(over(win=47,sh=(30,19)),extra=XCORE+XGUARD,xo=over(sh=(30,17)))[0],OK,'둘 다 추가')
        STALL=keep
    print(f'가짜 자료 시험 {n}가지 모두 맞음')
if __name__=='__main__':
    q=sys.argv[1:]
    try:
        if q==['test']: test()
        elif q in(['real'],['real','--extra']): real(extra='--extra' in q)
        elif len(q) in(3,4) and q[0]=='beh': beh(os.path.join(ROOT,q[1]),q[2].split(','),q[3].split(',') if len(q)==4 else [])
        else: sys.exit('사용: test | real [--extra] | beh <폴더> <U 묶음,..> [UC 묶음,..]')
    except Refuse as e: print('판정 거부:',e); sys.exit(3)
    except Invalid as e: print(f'\n## 최종: {INV} — {e}. 승패와 길이는 읽지 않는다. 고친 뒤 다시 잰다'); sys.exit(4)

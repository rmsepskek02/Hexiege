#!/usr/bin/env python3
# ============================================================================
# 정령 방어 타워 주기 5 → 6초 시험(UC · UT · UN) 판정기 — decide-tower.txt 를 그대로 옮긴 것. 본시험 전에 작성, 가짜 자료로만 시험.
#   python3 -I analyze_tower.py test          가짜 자료로 경계값 · 판정 차례 · 거부 조건 시험
#   python3 -I analyze_tower.py real s1       1단계(384판): B · E1 · E2 · G1 · G2 · 진단 D
#   python3 -I analyze_tower.py real x        1단계가 애매일 때만: 추가 256판을 합친 판정
#   python3 -I analyze_tower.py real s2       1단계(또는 합산)가 통과일 때만: 2단계 320판의 B 와 G3, 96칸 목표
#   python3 -I analyze_tower.py gate x|s2     그 단계를 돌려도 되나(되면 0, 아니면 5). 글은 한 줄
#   python3 -I analyze_tower.py beh <폴더> <팔-목록>...   동작 숫자만(확인 경기용). 승패 · 길이는 적지 않는다
# 끝나는 코드: 0 = 판정이 났다(통과 · 애매 · 어김 · 효과 불명), 3 = 자료 조건이 안 맞거나 단계 차례가 틀려 거부, 4 = 측정 무효(B). 3 · 4 에서는 승패 · 길이를 적지 않는다
#   300초 미만 = durationGameSec < 300, 600초 이상 = >= 600, 강제 판정 = endReason 이 Forced 로 시작. TowerElite 승 = winner 진영이 정령. 무승부는 승이 아니다
# ============================================================================
import csv,gzip,hashlib,json,os,random,re,statistics as st,sys,tempfile
from collections import Counter,defaultdict
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from retcommon import load,Refuse,KV,OK,NG,ASK
import check_run_tower as crt
SP='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; ROOT=SP+'stallrun'; STALL=SP+'stall'; CFG='/Assets/_Project/Resources/Config/'
S1=[f'tower-s1-{i}' for i in range(1,9)]; XL=[f'tower-x-{i}' for i in range(1,9)]; S2=[f'tower-s2-{i}' for i in range(1,17)]; ARMS=('UC','UT','UN')
H,Z,T='Human','Spirit','Transcendence'; TE='Spirit-TowerElite'
BLD={'UC':'ba4214cdb5b9e9793b0ca08235b1ce1f','UT':'139e09824ac14dad3a870d9b3cd414f0','UN':'7c9662d2fb2c8e6d6db7159c66e10d59'}; CDTXT={'UC':'5','UT':'6','UN':'3600'}
FIX=[('6964e347812e4d3a98b395e696441570','AIScenarioConfig_Transcendence.asset'),('0b73a36eec6122d5d594da269d417fc0','AIScenarioConfig_Spirit.asset')]; CART=('49873d67859c73041e5b66c866760289','UnitStatsConfig.asset')
assets=lambda a:FIX+[(BLD[a],'BuildingStatsConfig.asset'),CART]
INV,UNK,FIN='측정 무효','효과 불명','최종 통과'; EPS=1e-9
class Invalid(Exception): """측정 무효: 결과(승패 · 길이)를 읽지 않는다."""
won=lambda m,race:m['winner'] in('Blue','Red') and m[m['winner'].lower()+'Race']==race
dur=lambda m:m['durationGameSec']; short=lambda m:dur(m)<300; long_=lambda m:dur(m)>=600; forced=lambda m:m['endReason'].startswith('Forced'); tewin=lambda m:won(m,Z)
cell=lambda m:(m['blueScenario'],m['redScenario'])
# ── 기준(숫자만 받는 함수). x2 = 합친 256짝 ──
def e1(n,x2=False): a,b=(24,13) if x2 else (13,4); return OK if n>=a else NG if n<=b else ASK
def e2(n,x2=False): a,b=(22,12) if x2 else (12,4); return OK if n>=a else NG if n<=b else ASK
def g1(w,x2=False): return OK if w>=(90 if x2 else 45) else NG
def g2(n,x2=False): return OK if n<=(20 if x2 else 10) else NG
def g3(uc,ut): return OK if ut>=45-EPS or ut>=uc-EPS else NG
def diag(win,lng): return 'D1' if win>=13 or lng>=12 else 'D2' if win<=4 and lng<=4 else 'D3'
def final(V,x2=False):
    """1 어김이 하나라도 → 어김, 2 모두 통과 → 통과, 3 그 밖 → 애매(합산이면 효과 불명). 0단계(무효)는 앞에서 걸러진다"""
    return NG if NG in V.values() else OK if all(v==OK for v in V.values()) else UNK if x2 else ASK
DTXT={'D1':'타워 화력이 원인에 들어간다','D2':'타워 화력은 원인이 아니다','D3':'불명'}
# ── 읽기 · 자료 조건 · B ──
def spec(l): return open(f'{STALL}/{l}.txt').read().strip().split(';')
def mines(): return {int(r[0]):int(r[3]) for r in csv.reader(open(SP+'towergen/gen/seeds12000.csv')) if len(r)==4 and r[0].isdigit()}
def oneline():
    """세 팔의 건물 설정이 정령 타워 주기 한 줄만 다르고(buildingType 2 묶음), 유닛 설정이 수레 124 인가"""
    rd=lambda p:open(p,'rb').read(); md=lambda b:hashlib.md5(b).hexdigest(); a=rd(ROOT+'/src-tower'+CFG+'BuildingStatsConfig.asset'); A=a.decode().split('\n')
    if md(a)!=BLD['UC'] or md(rd(ROOT+'/variants/cart/UnitStatsConfig.asset'))!=CART[0]: return False
    for q in('UT','UN'):
        b=rd(f'{ROOT}/variants/tower/BuildingStatsConfig.{q}.asset'); B=b.decode().split('\n'); d=[i for i,(x,y) in enumerate(zip(A,B)) if x!=y]
        if md(b)!=BLD[q] or len(A)!=len(B) or len(d)!=1 or (A[d[0]].strip(),B[d[0]].strip())!=('spiritAttackCooldown: 5','spiritAttackCooldown: '+CDTXT[q]): return False
        if next(A[j].strip() for j in range(d[0],-1,-1) if A[j].startswith('  - buildingType:'))!='- buildingType: 2': return False
    return True
def cond(root,a,l,run,MN):
    """자료 조건. 다르면 거부(3). 거부 글에 승패 · 길이는 넣지 않는다"""
    F=f'{root}/final/{a}-{l}'
    if open(F+'.exit').read().strip()!='0': raise Refuse(f'{a}-{l}: 종료 코드')
    G=[json.loads(x) for x in open(F+'.jsonl',encoding='utf-8-sig') if x.strip()]
    if [m['specLine'] for m in G]!=spec(l): raise Refuse(f'{a}-{l}: 판 목록 · 차례가 다름')
    for m in G:
        if m['mapSeed']!=m['actualMapSeed'] or m['neutralMineCount']!=MN.get(m['mapSeed']) or m['specLine'].split(',')[2]!=str(m['mapSeed']) or m['startingGoldUsed']!=400 or m['timeScale']!=8: raise Refuse(f"{a}-{l}: 맵 · 골드 · 배속이 다름 {m['matchKey']}")
        e=run['ev'][m['matchKey']]
        if len(e.get('RETRULE',[]))!=1 or e['RETRULE'][0].get('Retaliation')!='off': raise Refuse(f"{a}-{l}: 반격이 off 가 아님 {m['matchKey']}")
        if (TE in cell(m))!=('-s2-' not in l): raise Refuse(f'{a}-{l}: 대진이 단계와 다름')
    if [dict(KV.findall(x)).get('Rules') for x in gzip.open(F+'.key.log.gz','rt',errors='replace') if x.startswith('[Balancing] RULES ')]!=['FU']*len(G): raise Refuse(f'{a}-{l}: 규칙이 FU 가 아님')
def stage(root,packs,want,out,line,MN):
    """자료 조건 → B1 · B2 · B3 (2단계면 정령 타워 0). 모두 맞아야 경기 줄(승패 · 길이)을 돌려준다"""
    miss=[f'{a}-{l}' for a,l in packs if not os.path.exists(f'{root}/final/{a}-{l}.done')]
    if miss: raise Refuse(f'아직 안 끝난 묶음 {len(miss)}개: '+' '.join(miss))
    R={p:load(root,f'{p[0]}-{p[1]}') for p in packs}
    for (a,l),r in R.items(): cond(root,a,l,r,MN)
    out(f'자료 조건: 맞음(묶음 {len(packs)}개. 목록 · 차례 · 맵 · 광산 · 골드 · 배속 · 규칙 FU · 반격 off)')
    b1=[] if line() else ['세 팔의 설정이 정해 둔 한 줄 차이가 아님']; b2=[]; b3=[]; tw=[]; seen=defaultdict(Counter); n=0; keep={}
    for a,l in packs:
        q=f'{a}-{l}'; F=f'{root}/final/{q}'; r=R[a,l]
        if [tuple(x.split()) for x in open(F+'.assets') if x.strip()]!=assets(a): b1.append(f'{q}: 설정 지문이 팔과 다름')
        G=[json.loads(x) for x in open(F+'.jsonl',encoding='utf-8-sig') if x.strip()]; n+=len(G); keep[a,l]=G; t=crt.tower(F+'.key.log.gz',G)
        if t is None: b2.append(f'{q}: 타워 기록이 경기와 짝이 안 맞음')
        else:
            seen[a].update(x[1] for x in t)
            if any(x[1]!=crt.CD[a] or x[2:4]!=[5.0,5.0] for x in t): b2.append(f'{q}: 경기에서 읽힌 타워 주기가 팔과 다름')
            if a=='UN' and any(x[4]>crt.placed(m,Z) for x,m in zip(t,G)): b2.append(f'{q}: 타워 수보다 많이 쏨')
            if '-s2-' in l and any(x[4] or crt.placed(m,Z) for x,m in zip(t,G)): tw.append(q)
        if r['err']!=(0,0): b3.append(f"{q}: 새 게임 오류 {r['err']}")
        if len(r['pay'])!=2 or r['pay'][0]<=0 or r['pay'][1]: b3.append(f'{q}: 지불 이상')
        if any(e.get('RETSTART') for e in r['ev'].values()): b3.append(f'{q}: 반격이 시작됨')
        if any(m['error'] or m['winner'] not in('Blue','Red','Draw') or m['endReason'] in('Timeout','Error','None') for m in G): b3.append(f'{q}: 끝나지 않은 판')
    if n!=want: b3.append(f'판 수 {n}/{want}')
    v=lambda b:NG if b else OK
    out(f'B1 설정 차이 한 줄 · 묶음 지문 {len(packs)}개 — {v(b1)}'); out('B2 경기에서 읽힌 정령 타워 주기(초: 판 수) '+' · '.join(f'{a} '+str({f'{k:g}':c for k,c in sorted(seen[a].items())}) for a in ARMS if seen[a])+f' — {v(b2)}'); out(f'B3 완주 {n}/{want}판, 새 오류 · 지불 이상 · 끝나지 않은 판 — {v(b3)}')
    if any('-s2-' in l for _,l in packs): out(f'2단계 80칸의 정령 타워 0 — {v(tw)}')
    for x in(b1+b2+b3+[f'{q}: 정령 타워가 있음' for q in tw])[:12]: out('      '+x)
    if b1 or b2 or b3 or tw: raise Invalid(' · '.join(k for k,b in(('B1',b1),('B2',b2),('B3',b3),('2단계의 정령 타워',tw)) if b))
    return R,keep
# ── 짝 비교 ──
def pairs(X,a,b,L):
    p=[{(m['mapSeed'],cell(m)):m for l in L for m in X[q,l]} for q in(a,b)]
    if set(p[0])!=set(p[1]) or len(p[0])!=16*len(L) or len({k[0] for k in p[0]})!=16*len(L) or set(Counter(k[1] for k in p[0]).values())!={len(L)}: raise Refuse(f'{a} · {b} 의 짝이 맵마다 하나씩이 아님')
    return [(p[0][k],p[1][k]) for k in sorted(p[0])]
def net(P,f,out,txt,names):
    """순감소 = 앞 팔에서만 해당 − 뒤 팔에서만 해당"""
    u=sum(f(a) and not f(b) for a,b in P); c=sum(f(b) and not f(a) for a,b in P); out(f'   {txt}: {names[0]} {sum(f(a) for a,_ in P)} · {names[1]} {sum(f(b) for _,b in P)} /{len(P)}, {names[0]} 만 {u} · {names[1]} 만 {c} → 순감소 {u-c:+d}'); return u-c
def judge_eg(X,L,out,x2=False):
    P=pairs(X,'UC','UT',L); q=('UC','UT'); a=net(P,tewin,out,'TowerElite 승',q); b=net(P,long_,out,'600초 이상',q); s=-net(P,short,out,'300초 미만',q); w=sum(tewin(m) for _,m in P)
    V={'E1':e1(a,x2),'E2':e2(b,x2),'G1':g1(w,x2),'G2':g2(s,x2)}
    out(f"E1 TowerElite 승의 순감소 {a:+d} — {V['E1']}"); out(f"E2 600초 이상의 순감소 {b:+d} — {V['E2']}"); out(f"G1 UT 의 TowerElite 승 {w}/{len(P)} — {V['G1']}"); out(f"G2 300초 미만의 순증가 {s:+d} — {V['G2']}"); return V
def notes(X,R,L,arms,out):
    out('(적기만)'); by=defaultdict(dict)
    for a in arms:
        G=[(m,R[a,l]['ev'][m['matchKey']]) for l in L for m in X[a,l]]; cost=costs(); f=sum(forced(m) for m,_ in G); kills=val=0; cheap=Counter(); fires=0
        for l in L: fires+=sum(x[4] for x in crt.tower(f'{X["root"]}/final/{a}-{l}.key.log.gz',X[a,l]))
        for m,e in G:
            side='Blue' if m['blueRace']!=Z else 'Red'; opp=m['blueScenario'] if side=='Blue' else m['redScenario']; o=by[opp].setdefault(a,[0,0]); o[0]+=tewin(m); o[1]+=1
            for d in e.get('RETDEATH',[]):
                if d.get('Writer')=='Other' and d['Team']==side: kills+=1; val+=cost.get(d['Type'],0)
            z=m['producedByType'+('Red' if side=='Blue' else 'Blue')] or {}
            for k in('EmberSpirit','DustSpirit'): cheap[k]+=z.get(k,0)
        n=len(G); out(f"   {a}: 강제 판정 {f}/{n} · 무승부 {sum(m['winner']=='Draw' for m,_ in G)} · 길이 중앙값 {st.median(dur(m) for m,_ in G):.0f}초 · 정령 타워 {sum(crt.placed(m,Z) for m,_ in G)}개, 발사 {fires}번 · 타워가 잡은 것으로 보는 유닛 {kills}기({val}골드) · EmberSpirit {cheap['EmberSpirit']} · DustSpirit {cheap['DustSpirit']}기 생산")
    for a in arms[1:]: net(pairs(X,arms[0],a,L),forced,out,'12분 강제 판정',(arms[0],a))
    out('   상대 전략마다 TowerElite 승: '+' · '.join(f"{k.split('-')[1]} "+'/'.join(str(v[a][0]) for a in arms)+f' (각 {v[arms[0]][1]})' for k,v in sorted(by.items()))+f"  [{'/'.join(arms)}]")
def costs():
    """유닛 종류 이름 → 골드 값(고정본의 유닛 설정). 못 읽으면 빈 표(값은 0 으로 적힌다)"""
    try:
        e=open(ROOT+'/src-tower/Assets/_Project/Scripts/Domain/Unit/UnitType.cs',encoding='utf-8-sig').read(); num={int(v):k for k,v in re.findall(r'^\s*(\w+)\s*=\s*(\d+)\s*,?',e,re.M)}; o={}; u=None
        for l in open(ROOT+'/src-tower'+CFG+'UnitStatsConfig.asset'):
            m=re.match(r'  - unitType: (\d+)',l); u=int(m[1]) if m else u; g=re.match(r'    (?:goldCost|productionGoldCost|productionCost|goldcost): (\d+)',l)
            if g and u in num: o[num[u]]=int(g[1])
        return o
    except OSError: return {}
# ── 단계 ──
P1=[(a,l) for l in S1 for a in ARMS]; PX=[(a,l) for l in XL for a in('UC','UT')]; P2=[('UC',l) for l in S2]
def guard(root):
    if os.path.exists(root+'/STOP-tower'): raise Refuse('STOP-tower 가 있음')
def show(V): return ' · '.join(f'{k} {v}' for k,v in V.items())
def run_s1(root,out,line,MN):
    guard(root); out('## 1단계: 자료 조건과 동작(B)'); R,X=stage(root,P1,384,out,line,MN); X['root']=root
    out('\n## 1단계: 효과(E)와 지킴(G) — UT 대 UC'); V=judge_eg(X,S1,out); f=final(V)
    out('\n## 원인 진단(판정에 쓰지 않음) — UN 대 UC'); Q=pairs(X,'UC','UN',S1); a=net(Q,tewin,out,'TowerElite 승',('UC','UN')); b=net(Q,long_,out,'600초 이상',('UC','UN')); d=diag(a,b); out(f'진단 {d}: {DTXT[d]}'); notes(X,R,S1,ARMS,out)
    out(f'\n## 1단계 최종: {f} ({show(V)}) · 진단 {d}'); out({OK:'→ 2단계로 간다',NG:'→ 2단계를 하지 않는다',ASK:'→ UC · UT 를 새 맵으로 한 번 더 잰다(추가 측정)'}[f]); return f,d,R,X
def run_x(root,out,line,MN):
    q=[]; f,d,R,X=run_s1(root,q.append,line,MN)
    if f!=ASK: raise Refuse('1단계가 애매가 아니라 추가 측정을 합치지 않는다')
    out('\n'.join(q)+'\n\n## 추가 측정: 자료 조건과 동작(B)'); R2,X2=stage(root,PX,256,out,line,MN)
    if {m['mapSeed'] for v in X2.values() for m in v}&{m['mapSeed'] for k,v in X.items() if k!='root' for m in v}: raise Refuse('추가 목록에 1단계의 맵이 있음')
    R|=R2; X|=X2; out('\n## 합친 256짝: 효과(E)와 지킴(G)'); V=judge_eg(X,S1+XL,out,True); f=final(V,True); notes(X,R,S1+XL,('UC','UT'),out); out(f'\n## 합산 최종: {f} ({show(V)}) · 진단 {d}'); out({OK:'→ 2단계로 간다',NG:'→ 2단계를 하지 않는다',UNK:'→ 두 진단을 함께 보여 주고 사용자가 정한다'}[f]); return f,d,R,X,S1+XL
def upto(root,line,MN):
    """2단계에 들어가도 되나. 되면 (자료, 쓴 목록), 아니면 거부"""
    f,d,R,X=run_s1(root,lambda *_:None,line,MN); L=S1
    if f==ASK: f,d,R,X,L=run_x(root,lambda *_:None,line,MN)
    if f!=OK: raise Refuse(f'앞 단계가 통과가 아니라({f}) 2단계를 판정하지 않는다')
    return R,X,L,d
def wmedian(X):
    X=sorted(X); half=sum(w for _,w in X)/2; s=0
    for i,(v,w) in enumerate(X):
        s+=w
        if abs(s-half)<EPS: return (v+X[i+1][0])/2
        if s>half: return v
def share(C,f,only=None):
    """칸마다 같은 무게의 비율(%)과 95% 구간 반폭(칸 안의 흩어짐만으로 셈: Σ p(1−p)/(n−1) ÷ 칸 수²)"""
    c=[v for k,v in C.items() if only is None or any(x.startswith(only) for x in k)]; p=[sum(map(f,v))/len(v) for v in c]; se=sum(q*(1-q)/(len(v)-1) for q,v in zip(p,c))**.5/len(c); return 100*sum(p)/len(p),196*se
def run_s2(root,out,line,MN):
    guard(root); R,X,L,d=upto(root,line,MN); out(f"## 앞 단계 통과를 확인함({'1단계' if L==S1 else '1단계 + 추가'})\n\n## 2단계: 자료 조건과 동작(B)"); R2,X2=stage(root,P2,320,out,line,MN)
    common=defaultdict(list); [common[cell(m)].append(m) for v in X2.values() for m in v]
    if len(common)!=80 or set(map(len,common.values()))!={4}: raise Refuse('2단계가 80칸 × 4판이 아님')
    C={}
    for a in('UC','UT'):
        t=defaultdict(list); [t[cell(m)].append(m) for l in L for m in X[a,l]]
        if len(t)!=16 or set(t)&set(common) or set(map(len,t.values()))!={len(L)}: raise Refuse('TowerElite 16칸이 고르지 않음')
        C[a]={**common,**t}
    HP=('Human-',); h={a:share(C[a],lambda m:won(m,H),HP) for a in C}; v=g3(h['UC'][0],h['UT'][0]); out(f"\n## 지킴 G3\nG3 96칸 인간 승률 UC {h['UC'][0]:.2f}% · UT {h['UT'][0]:.2f}% (45% 이상이거나 UC 보다 낮지 않음) — {v}")
    out('\n## 적어 두기만: 96칸 목표(칸마다 같은 무게. ± 는 95% 구간)')
    for t,f in(('300초 미만(15% 이하)',short),('300 ~ 600초(55% 이상)',lambda m:not short(m) and not long_(m)),('600초 이상(30% 이하)',long_),('12분 강제 판정(15% 이하)',forced)): out(f'   {t}: '+' · '.join('{} {:.1f} ±{:.1f}%'.format(a,*share(C[a],f)) for a in C))
    med={a:wmedian([(dur(m),1/len(z)) for z in C[a].values() for m in z]) for a in C}; ci={}
    for a in C:
        rng=random.Random(1); b=sorted(wmedian([(dur(m),1/len(z)) for z in C[a].values() for m in rng.choices(z,k=len(z))]) for _ in range(400)); ci[a]=(b[10],b[389])
    out('   길이 중앙값(420 ~ 540초): '+' · '.join(f'{a} {med[a]:.0f}초({ci[a][0]:.0f} ~ {ci[a][1]:.0f})' for a in C))
    for r,k in((H,'Human-'),(Z,'Spirit-'),(T,'Trans-')): out(f'   종족 승률 {r}(45 ~ 55%): '+' · '.join('{} {:.1f} ±{:.1f}%'.format(a,*share(C[a],lambda m:won(m,r),(k,))) for a in C))
    for s in sorted({x for k in common for x in k}|{TE}): out(f'   전략 승률 {s}: '+' · '.join('{} {:.0f}%'.format(a,share(C[a],lambda m:won(m,{'Human':H,'Spirit':Z,'Trans':T}[s.split('-')[0]]),(s,))[0]) for a in C))
    f=FIN if v==OK else NG; out(f'\n## 최종: {f} (G3 {v}) · 진단 {d}'); return f
def gate(root,q,line,MN):
    try:
        if q=='x': f=run_s1(root,lambda *_:None,line,MN)[0]; return f==ASK
        upto(root,line,MN); return True
    except(Refuse,Invalid): return False
def beh(root,names,out=print):
    """확인 경기용: 주기 · 발사 수 · 타워 수 · 오류만"""
    for q in names:
        a,l=q.split('-',1); b,G,t=crt.check(root,a,l); r=load(root,q)
        out(f"{q}: {len(G)}판 · 검사 {' · '.join(b) or '맞음'} · 지불(정상, 이상) {r['pay']} · 새 오류 {r['err']}"); [out(f'     정령 주기 {x[1]:g}초 · 정령 타워 {crt.placed(m,Z)}개 · 발사 {x[4]}번') for x,m in zip(t or [],G)]
# ── 가짜 자료 시험 ──
SC={H:['Human-MassRush','Human-RangedFire','Human-SiegeTech','Human-TowerEconomy'],Z:['Spirit-ElementalRush',TE,'Spirit-AreaAttrition','Spirit-Expansion'],T:['Trans-MobilityAssassin','Trans-RegenHold','Trans-RangedHarass','Trans-ForestExpansion']}
def fake(root,packs,MN,over):
    """가짜 묶음을 진짜와 같은 모양으로 쓴다. over(팔, 목록, 단계 안의 차례, 경기 줄) → 바꿀 값. '_cd' '_fires' 는 로그 쪽 값"""
    for x in('final','arm'): os.makedirs(f'{root}/{x}',exist_ok=True)
    seq=Counter()
    for a,l in packs:
        F=f'{root}/final/{a}-{l}'; J=[]; K=[]
        for s in spec(l):
            b,r,seed,x,y=s.split(','); k=f'{b}-{r}-s{seed}-b{x}-r{y}#1'; sp=SC[b][int(x)],SC[r][int(y)]; te=[int(q==TE) for q in sp]; g=(a,l.rsplit('-',1)[0]); i=seq[g]; seq[g]+=1
            m=dict(specLine=s,matchKey=k,blueRace=b,redRace=r,blueScenario=sp[0],redScenario=sp[1],mapSeed=int(seed),actualMapSeed=int(seed),neutralMineCount=MN[int(seed)],startingGoldUsed=400,timeScale=8,error=None,avgDeltaTime=.01,frames=9,
                producedByTypeBlue={},producedByTypeRed={},buildingsPlacedByTypeBlue={'AutoTower':te[0]},buildingsPlacedByTypeRed={'AutoTower':te[1]},winner='Blue',endReason='CastleDestroyed',durationGameSec=400.0)
            o=over(a,l,i,m); m|={q:v for q,v in o.items() if q[0]!='_'}; J.append(json.dumps(m)); mk=f'Match={k}'
            K+=[f'[Balancing] RULES {mk} Rules=FU',f'[Balancing] RETRULE {mk} Retaliation=off',f"[Balancing] TOWERCD {mk} Spirit={o.get('_cd',CDTXT[a])} Human=5 Trans=5",f"[00:00:00.000] [INFO] [Combat/TowerCombatUseCase] [TOWER-ARC] End | Event=End, Human=fires:9|x:1, Spirit=fires:{o.get('_fires',sum(te)*(1 if a=='UN' else 7))}|x:1, Transcendence=fires:3"]
        w=lambda x,s:open(F+x,'w').write(s); w('.jsonl','\n'.join(J)+'\n'); w('.exit','0\n'); w('.pay','9 0\n'); w('.done',''); w('.assets',''.join(f'{x}  {y}\n' for x,y in assets(a)))
        for p in(F+'.key.log.gz',f'{root}/arm/{a}-{l}.log.gz'):
            with gzip.open(p,'wt') as f: f.write('\n'.join(K)+'\n')
def setw(m,race,yes): return 'Blue' if (m['blueRace']==race)==yes else 'Red'
def test():
    n=0; last=['']; MN=mines()
    def eq(a,b,t):
        nonlocal n; n+=1; assert a==b,(t,a,b,last[0][-900:])
    for x,v,w in((13,OK,NG),(12,ASK,NG),(5,ASK,NG),(4,NG,NG),(-9,NG,NG),(14,OK,ASK),(23,OK,ASK),(24,OK,OK)): eq((e1(x),e1(x,True)),(v,w),('E1',x))
    for x,v,w in((12,OK,NG),(11,ASK,NG),(5,ASK,NG),(4,NG,NG),(13,OK,ASK),(21,OK,ASK),(22,OK,OK)): eq((e2(x),e2(x,True)),(v,w),('E2',x))
    for x,v,w in((45,OK,NG),(44,NG,NG),(89,OK,NG),(90,OK,OK)): eq((g1(x),g1(x,True)),(v,w),('G1',x))
    for x,v,w in((10,OK,OK),(11,NG,OK),(20,NG,OK),(21,NG,NG),(-5,OK,OK)): eq((g2(x),g2(x,True)),(v,w),('G2',x))
    for a,b,v in((50,45,OK),(50,44.99,NG),(44,44,OK),(44,43.99,NG),(40,41,OK),(46,45.0-1e-12,OK)): eq(g3(a,b),v,('G3',a,b))
    for a,b,v in((13,0,'D1'),(0,12,'D1'),(12,11,'D3'),(4,4,'D2'),(5,4,'D3'),(4,5,'D3'),(-3,-3,'D2'),(4,12,'D1'),(13,-9,'D1')): eq(diag(a,b),v,('D',a,b))
    A=dict(E1=OK,E2=OK,G1=OK,G2=OK); eq((final(A),final(A,True)),(OK,OK),'모두 통과')
    for k in A: eq(final(A|{k:NG}),NG,k); eq(final(A|{k:NG,'E1' if k!='E1' else 'E2':ASK}),NG,('어김이 먼저',k))
    for k in('E1','E2'): eq((final(A|{k:ASK}),final(A|{k:ASK},True)),(ASK,UNK),('애매',k))
    for q in((1,2,3),(1,2,3,4)): eq(wmedian([(x,.5) for x in q]),st.median(q),'무게 중앙값')
    # 1단계: 128짝에서 앞에서부터 몇 판이 해당하는가. (UC, UT, UN)
    def one(win=(80,67,60),lng=(40,28,20),sh=(5,5,5),x=None):
        """x = 추가 측정의 같은 값. 승은 앞쪽부터, 긴 판은 앞쪽부터, 짧은 판은 뒤쪽부터"""
        def go(a,l,i,m):
            if '-s2-' in l: return {}
            w,g,s=(x or (win,lng,sh)) if '-x-' in l else (win,lng,sh); j=ARMS.index(a); return dict(winner=setw(m,Z,i<w[j]),durationGameSec=600.0 if i<g[j] else 299.99 if i>=128-s[j] else 599.99 if i%2 else 300.0)
        return go
    def go(which,o,packs,mut=None,line=lambda:True):
        with tempfile.TemporaryDirectory(dir=ROOT,prefix='tmp-tower-') as t:
            fake(t,packs,MN,o); mut and mut(t); b=[]
            try:
                f={'s1':lambda:run_s1(t,b.append,line,MN)[0],'x':lambda:run_x(t,b.append,line,MN)[0],'s2':lambda:run_s2(t,b.append,line,MN),'gx':lambda:gate(t,'x',line,MN),'gs':lambda:gate(t,'s2',line,MN)}[which](); 
            except Refuse as e: f=3; b.append(str(e))
            except Invalid as e: f=4; b.append(str(e))
            last[0]='\n'.join(map(str,b)); return f
    hid=lambda:not any(q in last[0] for q in('순감소','순증가','G1','승률','중앙값','진단 D'))
    eq(go('s1',one(),P1),OK,'1단계 통과'); eq('진단 D1' in last[0] and 'E1 TowerElite 승의 순감소 +13' in last[0] and 'E2 600초 이상의 순감소 +12' in last[0],True,'글')
    for kw,w in((dict(win=(80,68,80)),ASK),(dict(win=(80,75,80)),ASK),(dict(win=(80,76,80)),NG),(dict(win=(80,90,80)),NG),(dict(lng=(40,29,40)),ASK),(dict(lng=(40,35,40)),ASK),(dict(lng=(40,36,40)),NG),(dict(win=(58,45,45)),OK),(dict(win=(58,44,44)),NG),(dict(sh=(5,15,5)),OK),(dict(sh=(5,16,5)),NG),(dict(win=(80,68,80),sh=(5,16,5)),NG),(dict(win=(80,68,80),lng=(40,29,40)),ASK)): eq(go('s1',one(**kw),P1),w,kw)
    for w3,l3,d in((67,40,'D1'),(68,28,'D1'),(68,29,'D3'),(76,36,'D2'),(75,36,'D3'),(76,35,'D3'),(90,60,'D2')): go('s1',one(win=(80,67,w3),lng=(40,28,l3)),P1); eq(f'진단 {d}:' in last[0],True,('진단',w3,l3))
    # 순감소는 총수의 차가 아니라 짝의 차: 양쪽으로 바뀐 판
    def cross(a,l,i,m): o=one()(a,l,i,m); return o|dict(winner=setw(m,Z,(i>=5 and i<72) if a=='UT' else i<80)) 
    eq((go('s1',cross,P1),'UC 만 13 · UT 만 0' in last[0]),(OK,True),'짝 비교 1')
    def cross2(a,l,i,m): o=one()(a,l,i,m); return o|dict(winner=setw(m,Z,(20<=i<88) if a=='UT' else i<80))
    eq((go('s1',cross2,P1),'UC 만 20 · UT 만 8 → 순감소 +12' in last[0]),(ASK,True),'짝 비교 2')
    eq(go('s1',lambda a,l,i,m:one()(a,l,i,m)|(dict(winner='Draw') if a=='UT' and i in(0,1) else {}),P1),OK,'무승부는 승이 아니다'); eq('순감소 +15' in last[0],True,'무승부는 승이 아니다 2')
    # 무효(4) · 거부(3): 승패 · 길이가 글에 없어야 한다
    wr=lambda p,s:(lambda t:open(f'{t}/{p}','w').write(s)); at=lambda key,**q:(lambda a,l,i,m:one()(a,l,i,m)|(q if (a,l)==key[:2] and i==key[2] else {})); K1=('UC','tower-s1-1',3); K2=('UN','tower-s1-1',3); K3=('UT','tower-s1-1',3)
    for lab,o,mut,w in(('UT 에 UC 설정',one(),lambda t:open(f'{t}/final/UT-tower-s1-3.assets','w').write(open(f'{t}/final/UC-tower-s1-3.assets').read()),4),('지문이 세 줄',one(),wr('final/UN-tower-s1-1.assets',''.join(f'{x}  {y}\n' for x,y in assets('UN')[:3])),4),
        ('지불 이상',one(),wr('final/UC-tower-s1-8.pay','9 1'),4),('지불 기록 0',one(),wr('final/UC-tower-s1-8.pay','0 0'),4),('새 예외',one(),lambda t:gzip.open(f'{t}/arm/UT-tower-s1-3.log.gz','wt').write('[Balancing] RULES x\nNullReferenceException: x\n'),4),('포트 충돌 줄',one(),lambda t:gzip.open(f'{t}/arm/UT-tower-s1-3.log.gz','wt').write('[Balancing] RULES x\n[ERROR] [relay] log Uncaught Exception: {"code":"EADDRINUSE"}\n'),4),
        ('첫 경기 전의 오류는 세지 않음',one(),lambda t:gzip.open(f'{t}/arm/UT-tower-s1-3.log.gz','wt').write('[ERROR] x\n[Balancing] RULES x\n'),OK),('주기 5 가 섞임',at(K3,_cd='5'),None,4),('UN 이 두 번 쏨',at(K2,_fires=2),None,4),('UN 한 번',at(K2,_fires=1),None,OK),('UN 이 5 로 읽힘',at(K2,_cd='5'),None,4),('Timeout',at(K1,endReason='Timeout',winner='Timeout'),None,4),('오류 판',at(K1,error='x'),None,4),
        ('안 끝남',one(),lambda t:os.remove(f'{t}/final/UC-tower-s1-8.done'),3),('STOP',one(),wr('STOP-tower','x'),3),('종료 코드',one(),wr('final/UC-tower-s1-1.exit','1'),3),('골드',at(K1,startingGoldUsed=500),None,3),('배속',at(K1,timeScale=4),None,3),('대체 맵',at(K1,actualMapSeed=1),None,3),('광산',at(K1,neutralMineCount=9),None,3)): eq(go('s1',o,P1,mut),w,lab); w==OK or eq(hid(),True,('숨김',lab))
    eq(go('s1',one(),P1,line=lambda:False),4,'한 줄 차이가 아님'); eq(hid(),True,'숨김')
    def swap(t): p=f'{t}/final/UC-tower-s1-1.jsonl'; L=open(p).read().split('\n'); L[0],L[1]=L[1],L[0]; open(p,'w').write('\n'.join(L))
    eq((go('s1',one(),P1,swap),hid()),(3,True),'차례가 다름')
    def relog(t,a,b,p='final/UC-tower-s1-1.key.log.gz'): s=gzip.open(f'{t}/{p}','rt').read(); assert a in s; gzip.open(f'{t}/{p}','wt').write(s.replace(a,b,1))
    eq(go('s1',one(),P1,lambda t:relog(t,'Rules=FU','Rules=F')),3,'규칙'); eq(go('s1',one(),P1,lambda t:relog(t,'Retaliation=off','Retaliation=on')),3,'반격'); eq(go('s1',one(),P1,lambda t:relog(t,'Event=End','Event=x')),4,'타워 기록 빠짐'); eq(go('s1',one(),P1,lambda t:relog(t,'Human=5','Human=6')),4,'인간 주기'); eq(hid(),True,'숨김')
    # 추가 측정
    amb=dict(win=(80,68,80),lng=(40,28,40)); z=lambda w,g=(40,28,0),s=(5,5,5):one(**amb,x=(w,g,s)); Q=P1+PX
    for x,w in((z((80,68,0)),OK),(z((80,69,0)),UNK),(z((80,78,0)),UNK),(z((80,79,0)),NG),(z((80,60,0),(40,30,0)),OK),(z((80,60,0),(40,31,0)),UNK),(z((80,60,0),(40,39,0)),UNK),(z((80,60,0),(40,40,0)),NG),(z((40,22,0)),OK),(z((40,21,0)),NG),(z((80,68,0),s=(5,25,0)),OK),(z((80,68,0),s=(5,26,0)),NG)): eq(go('x',x,Q),w,'합산'); eq('합산 최종' in last[0],True,'합산 글')
    eq(go('x',one(),Q),3,'1단계가 통과면 합치지 않음'); eq(hid(),True,'숨김'); eq(go('x',one(win=(80,76,80)),Q),3,'1단계가 어김이면 합치지 않음'); eq(go('x',z((80,68,0)),P1),3,'추가가 아직 없음'); eq(go('x',z((80,68,0)),Q,wr('final/UT-tower-x-2.pay','9 1')),4,'추가가 무효')
    eq('합친' in last[0],False,'추가가 무효면 합산을 적지 않음')
    # 2단계: 인간이 낀 64칸 중 56칸은 공통
    def two(common):
        """공통 칸에서 인간이 앞에서부터 common 판을 이긴다"""
        cnt=Counter()
        def f(a,l,i,m):
            o=one()(a,l,i,m)
            if '-s2-' in l and H in(m['blueRace'],m['redRace']): cnt[a]+=1; o['winner']=setw(m,H,cnt[a]<=common)
            return o
        return f
    F=P1+P2; eq(go('s2',two(224),F),FIN,'2단계 통과'); eq('종족 승률 Human' in last[0] and '진단 D1' in last[0],True,'2단계 글'); eq(go('s2',two(0),F),FIN,'인간 승률이 낮아도 UC 보다 낮지 않으면 통과')
    # UT 의 인간 승이 UC 보다 줄고 45% 아래 → 어김: TowerElite 승은 초월 상대에서만 크게 줄게 한다
    cb=Counter()
    def bad(a,l,i,m,lim=24):
        o=one()(a,l,i,m); h=H in(m['blueRace'],m['redRace'])
        if '-s2-' in l: return dict(winner=setw(m,H,i%3==0)) if h else {}
        cb[a,h]+=1; return o|dict(winner=setw(m,Z,cb[a,h]<=((20 if a=='UC' else lim) if h else 64 if a=='UC' else 40)))
    eq(go('s2',bad,F),NG,'G3 어김'); eq('G3 어김' in last[0],True,'G3 글'); cb.clear(); eq(go('s2',lambda *q:bad(*q,lim=20),F),FIN,'G3 같으면 통과')
    eq(go('s2',one(win=(80,76,80)),F),3,'1단계 어김이면 거부'); eq(hid(),True,'숨김'); eq(go('s2',one(**amb),F),3,'1단계 애매 · 추가 없음이면 거부'); eq(go('s2',z((80,69,0)),Q+P2),3,'합산이 효과 불명이면 거부'); eq(go('s2',z((80,68,0)),Q+P2),FIN,'합산 통과 뒤 2단계'); eq('1단계 + 추가' in last[0],True,'합산 자료 사용')
    at2=lambda **q:(lambda a,l,i,m:one()(a,l,i,m)|(q if l=='tower-s2-5' and i==90 else {}))
    for lab,o in(('2단계에 정령 타워',lambda a,l,i,m:one()(a,l,i,m)|({'buildingsPlacedByType'+('Blue' if m['blueRace']==Z else 'Red'):{'AutoTower':1}} if '-s2-' in l and Z in(m['blueRace'],m['redRace']) and i<60 else {})),('2단계에 정령 발사 기록',at2(_fires=1)),('2단계 주기',at2(_cd='6')),('2단계 오류 판',at2(error='x'))): eq((go('s2',o,F),hid()),(4,True),lab)
    eq(go('s2',lambda a,l,i,m:one()(a,l,i,m)|({'buildingsPlacedByTypeBlue':{'AutoTower':2}} if '-s2-' in l and m['blueRace']==H else {}),F),FIN,'인간 타워는 괜찮음'); eq(go('s2',one(),P1),3,'2단계가 아직 없음')
    for w,o,p,r in(('gx',one(**amb),P1,True),('gx',one(),P1,False),('gs',one(),P1,True),('gs',one(**amb),P1,False),('gs',z((80,68,0)),Q,True),('gs',z((80,69,0)),Q,False),('gs',one(win=(80,76,80)),P1,False),('gs',one(),P1[:-1],False)): eq(go(w,o,p),r,('문',w,r))
    eq(oneline(),True,'실제 설정 파일의 한 줄 차이')
    eq((costs().get('EmberSpirit',0)>0,costs().get('LittleKnight',0)>0),(True,True),'유닛 값 표')
    c={('Human-A','x'):[1,0,1,1],('Human-B','x'):[0,0,0,0]}; p,e=share(c,bool,('Human-',)); eq((round(p,3),round(e,3)),(37.5,round(196*(.75*.25/3)**.5/2,3)),'칸 무게 비율')
    print(f'가짜 자료 시험 {n}가지 모두 맞음')
if __name__=='__main__':
    q=sys.argv[1:]
    try:
        if q==['test']: test()
        elif len(q)==2 and q[0]=='real' and q[1] in('s1','x','s2'): {'s1':run_s1,'x':run_x,'s2':run_s2}[q[1]](ROOT,print,oneline,mines())
        elif len(q)==2 and q[0]=='gate' and q[1] in('x','s2'): f=gate(ROOT,q[1],oneline,mines()); print('돌려도 됨' if f else '돌리면 안 됨'); sys.exit(0 if f else 5)
        elif len(q)>2 and q[0]=='beh': beh(os.path.join(ROOT,q[1]),q[2:])
        else: sys.exit('사용: test | real s1|x|s2 | gate x|s2 | beh <폴더> <팔-목록>...')
    except Refuse as e: print('판정 거부:',e); sys.exit(3)
    except Invalid as e: print(f'\n## 최종: {INV} — {e}. 그 단계의 승패와 길이는 읽지 않는다. 고친 뒤 다시 잰다'); sys.exit(4)

#!/usr/bin/env python3
# ============================================================================
# 반격 규칙(U 대 UR) 2단계 판정기 — decide-ret.txt 의 B · G · E 와 최종 판정 차례를 그대로 옮긴 것.
# 2단계를 돌리기 전에 작성(2026-12-26). 실제 승패로 시험하지 않았고 가짜 자료로만 시험했다.
#   python3 -I analyze_ret.py test            가짜 자료로 경계값과 판정 차례 시험
#   python3 -I analyze_ret.py real            실제 판정(stallrun/final). 20묶음이 모두 끝나기 전에는 거부한다
# 끝나는 코드: 0 = 결론을 냈다, 3 = 자료가 계획과 달라 판정 거부
#
# 문서에 적힌 말 → 여기서 보는 값
#   승            = winner 가 그 종족 진영. 무승부는 승이 아니다
#   E1 순증       = 대진마다 (UR 만 이긴 맵 − U 만 이긴 맵). 초월 ForestExpansion · 정령 Expansion 쪽의 승
#   E2 순감       = 300초 미만(durationGameSec < 300) 판 수의 U − UR, ForestExpansion 60판
#   E3            = 같은 맵 짝의 (UR − U) 길이의 중앙값. 「10초 이내」 = −10 이상, 「30초 넘게」 = −30 미만
#   G1 · G2 · G3  = 교차 96판. G2 의 12분 강제 판정 = endReason 이 Forced 로 시작. G3 의 승률 = 승 / 그 종족이 나온 64판
#   B1 · B4 · B5  = 핵심 + 교차 전부. B2 = 핵심만, 힐러 제외. B3 의 60% 는 전부, 70% 는 핵심 UR 판
# ============================================================================
import os,sys,statistics as st
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from retcommon import *
SP='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; ROOT=SP+'stallrun'
CORE=[f'ret-core-{i}' for i in range(1,7)]; CROSS=[f'ret-cross-{i}' for i in range(1,5)]; ARMS=('U','UR')
FE,SE,SG='Trans-ForestExpansion','Spirit-Expansion','Human-SiegeTech'; H,S,T='Human','Spirit','Transcendence'
BASE=['6964e347812e4d3a98b395e696441570','0b73a36eec6122d5d594da269d417fc0','ba4214cdb5b9e9793b0ca08235b1ce1f']
won=lambda m,race:m['winner'] in('Blue','Red') and m[m['winner'].lower()+'Race']==race
# ── E ──
def e1(net):
    """net = {대진: 순증}"""
    s=sum(net.values()); return NG if s<=6 or min(net.values())<=-4 else OK if s>=15 and min(net.values())>=4 else ASK
def e2(drop): return OK if drop>=9 else ASK if drop>=4 else NG
def e3(med): v=list(med.values()); return OK if all(x>=-10 for x in v) else NG if all(x<-30 for x in v) else ASK
def pairs(core,sc):
    """핵심 한 대진: 맵 → (U 경기, UR 경기)"""
    a,b=({m['mapSeed']:m for m in core[x] if sc in(m['blueScenario'],m['redScenario'])} for x in ARMS)
    if set(a)!=set(b) or len(a)!=60: raise Refuse(f'{sc} 의 짝이 60맵이 아님')
    if any(a[k]['blueRace']!=b[k]['blueRace'] for k in a): raise Refuse(f'{sc} 의 진영이 짝마다 같지 않음')
    return [(a[k],b[k]) for k in sorted(a)]
def judge_e(core,out):
    P={FE:(T,pairs(core,FE)),SE:(S,pairs(core,SE))}; net={};med={}
    for sc,(r,Q) in P.items():
        only=sum(won(b,r) and not won(a,r) for a,b in Q); lost=sum(won(a,r) and not won(b,r) for a,b in Q); net[sc]=only-lost
        med[sc]=st.median(b['durationGameSec']-a['durationGameSec'] for a,b in Q)
        out(f"   {sc}: 승 U {sum(won(a,r) for a,_ in Q)} · UR {sum(won(b,r) for _,b in Q)} /60, UR 만 {only} · U 만 {lost} → 순증 {net[sc]:+d}. 중앙 길이 U {st.median(a['durationGameSec'] for a,_ in Q):.0f} · UR {st.median(b['durationGameSec'] for _,b in Q):.0f}초, 짝 차이 중앙값 {med[sc]:+.1f}초")
    n=[sum(x[i]['durationGameSec']<300 for x in P[FE][1]) for i in(0,1)]; V={'E1':e1(net),'E2':e2(n[0]-n[1]),'E3':e3(med)}
    out(f"E1 승 순증 합 {sum(net.values()):+d} — {V['E1']}"); out(f"E2 300초 미만 U {n[0]} · UR {n[1]}, 순감 {n[0]-n[1]} — {V['E2']}"); out(f"E3 중앙 길이 — {V['E3']}"); return V
# ── G ──
def judge_g(cross,out):
    U,R=cross['U'],cross['UR']; V={}
    for k,t,f in(('G1','300초 미만',lambda m:m['durationGameSec']<300),('G2','12분 강제 판정',lambda m:m['endReason'].startswith('Forced'))):
        a,b=(sum(map(f,X)) for X in(U,R)); V[k]=OK if (b-a)/96<=.08+1e-9 else NG; out(f'{k} {t} U {a} · UR {b} /96 ({100*(b-a)/96:+.1f}%p, +8%p 이하) — {V[k]}')
    V['G3']=OK
    for r in(H,S,T):
        w=[]
        for X in(U,R):
            q=[m for m in X if r in(m['blueRace'],m['redRace'])]; w.append(sum(won(m,r) for m in q)/len(q))
        far=abs(w[1]-.5)-abs(w[0]-.5); bad=far>.15+1e-9; V['G3']=NG if bad else V['G3']; out(f'   {r} 승률 U {100*w[0]:.1f} · UR {100*w[1]:.1f}%, 50%에서 {100*far:+.1f}%p 더 멀어짐'+(' ← 어김' if bad else ''))
    out(f"G3 종족 승률(15%p 이하) — {V['G3']}"); return V
# ── B2 ──
def b2(u,ur):
    """u · ur = (힐러 뺀 죽음, 반응 못 한 죽음)"""
    return OK if u[0] and ur[0] and u[1] and ur[1]/ur[0]<=u[1]/u[0]/3+1e-9 else NG
def final(V): return NG if NG in V.values() else OK if all(v==OK for v in V.values()) else ASK
# ── 읽기와 자료 조건 ──
def spec(l): return open(f'{SP}stall/{l}.txt').read().strip().split(';')
def load_games(l,a):
    F=f'{ROOT}/final/{a}-{l}'
    if not os.path.exists(F+'.done'): raise Refuse(f'{a}-{l} 이 아직 끝나지 않음')
    if open(F+'.exit').read().strip()!='0': raise Refuse(f'{a}-{l} 종료 코드')
    G=[json.loads(x) for x in open(F+'.jsonl',encoding='utf-8-sig') if x.strip()]
    if [m['specLine'] for m in G]!=spec(l): raise Refuse(f'{a}-{l}: 판 목록 · 차례가 다름')
    if [x.split()[0] for x in open(F+'.assets') if x.strip()]!=BASE: raise Refuse(f'{a}-{l}: 순서 파일 · 건물 수치가 저장소 원본과 다름')
    for m in G:
        if m['mapSeed']!=m['actualMapSeed'] or m['startingGoldUsed']!=400 or m['timeScale']!=8 or m['error'] or m['winner'] not in('Blue','Red','Draw'): raise Refuse(f"{a}-{l}: 경기 조건이 다름 {m['matchKey']}")
    return G
def real(out=print):
    if os.path.exists(ROOT+'/STOP-ret'): raise Refuse('STOP-ret 가 있음')
    miss=[f'{a}-{l}' for a in ARMS for l in CORE+CROSS if not os.path.exists(f'{ROOT}/final/{a}-{l}.done')]
    if miss: raise Refuse(f'아직 안 끝난 묶음 {len(miss)}개: '+' '.join(miss))
    core={a:[m for l in CORE for m in load_games(l,a)] for a in ARMS}; cross={a:[m for l in CROSS for m in load_games(l,a)] for a in ARMS}
    if any(len(core[a])!=120 or len(cross[a])!=96 for a in ARMS): raise Refuse('판 수가 다름')
    R={a:[load(ROOT,f'{a}-{l}') for l in CORE+CROSS] for a in ARMS}
    out('## 자료 조건: 맞음(432판, 목록 · 차례 · 맵 · 골드 · 배속 · 설정 지문)\n\n## 동작(B)'); V,_=judge_b(R['U'],R['UR'],lambda n,g:'-core-' in n,out)
    k=[b1([r for r in R['UR'] if '-core-' in r['name']])]; out(f"   (참고) B1 핵심만 {k[0]['num']}/{k[0]['den']}")
    s={}
    for a in ARMS:
        q=[silent_file(f'{ROOT}/final/{a}-{l}-units.jsonl') for l in CORE]; s[a]=(sum(x[0] for x in q),sum(x[1] for x in q)); by=defaultdict(lambda:[0,0])
        for x in q:
            for r,(n,m) in x[2].items(): by[r][0]+=n; by[r][1]+=m
        out(f'   B2 {a}: 반응 못 한 죽음 {s[a][1]}/{s[a][0]} = {100*s[a][1]/max(1,s[a][0]):.1f}% · 종족별(기록만) '+', '.join(f'{r} {m}/{n}' for r,(n,m) in sorted(by.items())))
    V['B2']=b2(s['U'],s['UR']); out(f"B2 옛 방식 비율이 U 의 3분의 1 이하 — {V['B2']}")
    out('\n## 지킴(G)'); V|=judge_g(cross,out); out('\n## 효과(E)'); V|=judge_e(core,out); f=final(V)
    out(f'\n## 최종: {f} ('+' · '.join(f'{k} {v}' for k,v in sorted(V.items()))+')'); return f
# ── 가짜 자료 시험 ──
def test():
    n=0
    def eq(a,b,t):
        nonlocal n; n+=1; assert a==b,(t,a,b)
    for x,v in(((11,4),OK),((4,11),OK),((10,4),ASK),((12,3),ASK),((18,-3),ASK),((19,-4),NG),((30,-4),NG),((3,3),NG),((4,3),ASK),((7,0),ASK),((6,0),NG),((0,0),NG)): eq(e1(dict(a=x[0],b=x[1])),v,('E1',x))
    for x,v in((9,OK),(8,ASK),(4,ASK),(3,NG),(-5,NG)): eq(e2(x),v,('E2',x))
    for x,v in(((0,5),OK),((-10,-10),OK),((-10.1,0),ASK),((-31,0),ASK),((-31,-30),ASK),((-30.1,-31),NG),((50,60),OK)): eq(e3(dict(a=x[0],b=x[1])),v,('E3',x))
    for u,r,v in(((100,30),(100,10),OK),((100,30),(100,11),NG),((1910,641),(1000,111),OK),((1910,641),(1000,112),NG),((0,0),(5,0),NG)): eq(b2(u,r),v,('B2',u,r))
    eq(final(dict(a=OK,b=OK)),OK,'끝'); eq(final(dict(a=OK,b=ASK)),ASK,'끝'); eq(final(dict(a=ASK,b=NG,c=OK)),NG,'끝')
    q=lambda *_:None
    def game(seed,b,r,w,d,e='CastleDestroyed',bs=SG,rs=FE): return dict(mapSeed=seed,blueRace=b,redRace=r,blueScenario=bs,redScenario=rs,winner=w,durationGameSec=d,endReason=e)
    def core(wu,wr,su=30,sr=20,du=320,dr=318):
        """대진마다 (U 승, UR 승) 수. 앞에서부터 이긴 맵으로 둔다"""
        C={a:[] for a in ARMS}
        for i,(race,sc) in enumerate(((T,FE),(S,SE))):
            for a,w,s,d in(('U',wu,su,du),('UR',wr,sr,dr)):
                for k in range(60): 
                    f=k%2==0; dd=299.9 if sc==FE and k<s else d
                    C[a].append(game(k,H if f else race,race if f else H,('Red' if f else 'Blue') if k<w[i] else 'Draw' if k==59 else ('Blue' if f else 'Red'),dd,bs=SG if f else sc,rs=sc if f else SG))
        return C
    eq(judge_e(core((3,9),(15,20)),q),dict(E1=OK,E2=OK,E3=OK),'E 모두 통과'); eq(judge_e(core((3,9),(6,12)),q)['E1'],NG,'합 6'); eq(judge_e(core((3,9),(20,5)),q)['E1'],NG,'한쪽 −4'); eq(judge_e(core((3,9),(20,9)),q)['E1'],ASK,'한쪽만')
    eq(judge_e(core((3,9),(15,20),30,21),q)['E2'],OK,'순감 9'); eq(judge_e(core((3,9),(15,20),30,22),q)['E2'],ASK,'순감 8'); eq(judge_e(core((3,9),(15,20),20,20,320,280),q)['E3'],NG,'둘 다 40초')
    def cross(short=(10,10),forced=(5,5),hw=(32,32)):
        C={}
        for i,a in enumerate(ARMS):
            G=[]; n=0
            for x,y in((H,T),(H,S),(T,S)):
                for k in range(32): G.append(game(n,x,y,'Blue' if ((x==H and k<hw[i]//2) or (x!=H and k<16)) else 'Red',299 if n<short[i] else 400,'ForcedTiles' if 95-n<forced[i] else 'Checkpoint70')); n+=1
            C[a]=G
        return C
    for kw,v in((dict(),(OK,OK,OK)),(dict(short=(10,17)),(OK,OK,OK)),(dict(short=(10,18)),(NG,OK,OK)),(dict(forced=(5,12)),(OK,OK,OK)),(dict(forced=(5,13)),(OK,NG,OK)),(dict(hw=(32,40)),(OK,OK,OK)),(dict(hw=(32,42)),(OK,OK,NG)),(dict(hw=(48,60)),(OK,OK,NG)),(dict(hw=(48,30)),(OK,OK,OK))): eq(tuple(judge_g(cross(**kw),q).values()),v,('G',kw))
    # B: 사건을 손으로 만들어 넣는다
    def run(name,ev,n=10,dt=.01,err=(0,0),pay=(5,0)): return dict(name=name,g=[dict(matchKey=f'm{i}',mapSeed=i,avgDeltaTime=dt,frames=100,error=None,blueScenario=SG,redScenario=FE,producedByTypeBlue={},producedByTypeRed={}) for i in range(n)],ev={f'm{i}':ev(i) for i in range(n)},pay=list(pay),err=err)
    def D(u,ep,cy=2.0): return dict(Unit=u,Type='RabbitTrickster',T=50.0,Target='-',Ep=ep,Cycle=cy)
    def SE_(u,foe,t,e,dmg=10,mx=1.0,re='Kill',kind='Direct'): return dict(Unit=u,Foe=foe,Type='RabbitTrickster',FoeType='CannonCart',T=t,Kind=kind,Wait=.1,InRange=0),dict(Unit=u,Foe=foe,Type='RabbitTrickster',T=e,Damage=dmg,MaxTiles=mx,Reason=re)
    def mk(starts=(),deaths=(),after=(),only=None):
        def f(i):
            if only is not None and i>=only: return defaultdict(list)
            s=[SE_(*x) if isinstance(x,tuple) else SE_(**x) for x in starts]; return defaultdict(list,RETSTART=[a for a,_ in s],RETEND=[b for _,b in s],RETDEATH=list(deaths),RETAFTER=list(after),RETHIT=[dict(Writer='Direct')])
        return f
    U=[run('U-ret-core-1',mk(),10)]; c=lambda n,g:True; ok=[(1,2,10.0,12.0)]
    J=lambda r,u=U:judge_b(u,[r],c,q)[0]
    eq(J(run('UR',mk(ok))),dict(B1=OK,B3=OK,B4=OK,B5=OK),'B 통과')
    A,N='2:CannonCart:5.0:1:0:-','2:CannonCart:5.0:0:0:-'
    eq(J(run('UR',mk(ok,[D(i,A) for i in range(19)]+[D(99,N)])))['B1'],OK,'B1 5%'); eq(J(run('UR',mk(ok,[D(i,A) for i in range(18)]+[D(99,N)])))['B1'],NG,'B1 5% 넘음')
    eq(J(run('UR',mk(ok,[D(1,'2:CannonCart:1.9:0:0:-')])))['B1'],OK,'한 주기 안에 죽음은 뺌'); eq(J(run('UR',mk(ok,[D(1,'2:CannonCart:5.0:0:1:-')])))['B1'],OK,'길 없음은 뺌')
    z=b1([run('UR',mk(ok,[D(1,'2:CannonCart:5.0:0:0:1.0')]),1)]); eq((z['num'],z['den'],z['num2'],z['den2']),(1,1,0,0),'적이 먼저 죽음'); z=b1([run('UR',mk(ok,[D(1,A+','+N)]),1)]); eq((z['num'],z['den']),(1,1),'두 번 맞고 한 번 답 없음')
    eq(J(run('UR',mk([(1,2,10.0,12.0),(3,2,10.0,12.0,0)])))['B3'],NG,'피해 50%'); eq(J(run('UR',mk([(k,2,10.0,12.0,10*(k<3)) for k in range(5)])))['B3'],OK,'피해 60%'); eq(J(run('UR',mk(ok,only=7)))['B3'],OK,'판 70%'); eq(J(run('UR',mk(ok,only=6)))['B3'],NG,'판 60%')
    eq(J(run('UR',mk([(1,2,10.0,12.0),(1,2,19.9,21.0)])))['B4'],NG,'왕복'); eq(J(run('UR',mk([(1,2,10.0,12.0),(1,2,20.0,21.0)])))['B4'],OK,'10초 뒤'); eq(J(run('UR',mk([(1,2,10.0,12.0),(1,3,13.0,21.0)])))['B4'],OK,'다른 적')
    eq(J(run('UR',mk([(1,2,10.0,12.0,5,5.5)])))['B4'],OK,'5.5칸'); eq(J(run('UR',mk([(1,2,10.0,12.0,5,5.501)])))['B4'],NG,'5.5칸 넘음'); eq(J(run('UR',mk(ok,after=[dict(Result='Stall',Unit=1,Type='x',T=1.0,Target='-')])))['B4'],NG,'멈춤')
    eq(J(run('UR',mk([(1,2,10.0,12.0,5,1.0,'Kill','DoT')])))['B5'],NG,'틱'); eq(J(run('UR',mk([(1,2,10.0,12.0,5,1.0,'Kill','DotRefresh')])))['B5'],OK,'갱신'); eq(J(run('UR',mk(ok),err=(1,0)))['B5'],NG,'예외'); eq(J(run('UR',mk(ok),pay=(5,1)))['B5'],NG,'지불')
    eq(J(run('UR',mk(ok),dt=.0115))['B5'],OK,'15%'); eq(J(run('UR',mk(ok),dt=.01151))['B5'],NG,'15% 넘음')
    print(f'가짜 자료 시험 {n}가지 모두 맞음')
if __name__=='__main__':
    try:
        if sys.argv[1:]==['test']: test()
        elif sys.argv[1:]==['real']: real()
        else: sys.exit('사용: test | real')
    except Refuse as e: print('판정 거부:',e); sys.exit(3)

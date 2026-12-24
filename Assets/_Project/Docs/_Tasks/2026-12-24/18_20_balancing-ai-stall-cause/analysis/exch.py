# 유닛 종류별 생산/사망/생존시간, 골드 교환, 처치 추정(로그 HpAfter=0 타격 = 확인된 처치), 동시 교전 규모, 투입 간격
from lib import *
CNT=Counter
def run(G,a,b,label):
    print(f'\n===== {label}: {a} vs {b}  n={len(G)}')
    for n in(a,b):
        made=CNT();dead=CNT();life=defaultdict(list)
        for g in G:
            for u in g.by(n).units:
                made[u['type']]+=1
                if u['dead'] is not None: dead[u['type']]+=1;life[u['type']].append(u['dead']-u['t'])
        gm=sum(UC[t]*c for t,c in made.items());gd=sum(UC[t]*c for t,c in dead.items())
        print(f'{n}: 생산 {gm/len(G):.0f}골드/판, 사망 {gd/len(G):.0f}골드/판'); 
        for t,c in made.most_common(): print(f'   {t:16s} 값{UC[t]:4d} 생산 {c/len(G):.2f}/판 ({UC[t]*c/gm:4.0%}) 사망률 {dead[t]/c:4.0%} 사망까지 중앙값 {st.median(life[t]) if life[t] else float("nan"):.0f}s')
    # 시간대별 교환
    for lo,hi in((0,180),(180,300),(300,420),(420,800)):
        r=[]
        for n in(a,b): r.append(sum(UC[u['type']] for g in G for u in g.by(n).units if u['dead'] is not None and lo<=u['dead']<hi))
        print(f'   {lo}-{hi}s 잃은 골드 {a} {r[0]/len(G):.0f} : {b} {r[1]/len(G):.0f}  => {r[0]/max(r[1],1):.2f}배')
    # 확인된 처치
    k=defaultdict(CNT);tot=CNT()
    dmgU=defaultdict(CNT)
    for g in G:
        for h in g.e['hit']:
            tgt='유닛' if h[4] else '건물·성'
            dmgU[h[1]][tgt]+=h[5]
            if h[4] and h[6]==0: k[h[1]]['유닛처치']+=1
            if not h[4] and h[6]==0: k[h[1]]['건물파괴']+=1
    print('   로그에 남은 타격(유닛당 64줄·투사체 96줄 상한이라 표본): 종류 유닛피해 건물피해 유닛처치 건물파괴 (/판)')
    for t in sorted(dmgU,key=lambda t:-sum(dmgU[t].values())): print(f'     {t:16s} {dmgU[t]["유닛"]/len(G):7.0f} {dmgU[t]["건물·성"]/len(G):7.0f} {k[t]["유닛처치"]/len(G):.2f} {k[t]["건물파괴"]/len(G):.2f}')
    sk=CNT()
    for g in G:
        for d in g.e['skill']: sk[d['Team']+g.s[d['Team'][0]].name+'_unitkill']+=int(d['UnitKills']);sk[g.s[d['Team'][0]].name+'_impacts']+=1;
        for d in g.e['act']: sk[g.s[d['Team'][0]].name+'_act_slot'+d['Slot']]+=1
    print('   스킬',{q:round(c/len(G),2) for q,c in sorted(sk.items())})
def alone(G,n):
    """유닛이 죽는 순간 반경 3칸 안에 아군이 몇 기/적이 몇 기 있었나(마지막 2초 표본, 11열 FlatTop 격자 번호)."""
    A=[];E=[]
    for g in G:
        w=11
        def cube(t):
            c=t%w;r=t//w;return c,r-(c-(c&1))//2
        def d(p,q):
            a,b=cube(p),cube(q);dq=a[0]-b[0];dr=a[1]-b[1];return (abs(dq)+abs(dr)+abs(dq+dr))//2
        x=g.by(n);mine={u['id'] for u in x.units};S=g.u['samples']
        for u in x.units:
            if u['dead'] is None: continue
            i=int(u['dead']//2)
            if i>=len(S): i=len(S)-1
            s=dict((q[0],q[1]) for q in S[i][1])
            A.append(sum(1 for k,t in s.items() if k in mine and k!=u['id'] and d(t,u['dtile'])<=3));E.append(sum(1 for k,t in s.items() if k not in mine and d(t,u['dtile'])<=4))
    c=CNT(min(a,3) for a in A)
    print(f'   {n}: 사망 {len(A)}기, 죽을 때 3칸 안 아군 0기 {c[0]/len(A):.0%} 1기 {c[1]/len(A):.0%} 2기 {c[2]/len(A):.0%} 3+ {c[3]/len(A):.0%}; 4칸 안 적 평균 {mean(E):.1f} (적 0기 {sum(e==0 for e in E)/len(E):.0%})')
if __name__=='__main__':
    import dataclasses
    A=('Spirit-Expansion','Human-SiegeTech');B=('Trans-RegenHold','Human-MassRush')
    for s,p in(('s2A',A),('def',A),('s2A',B),('s2base',B),('def',B)):
        G=load(s,frozenset(p));run(G,*p,s)
        for n in p: alone(G,n)

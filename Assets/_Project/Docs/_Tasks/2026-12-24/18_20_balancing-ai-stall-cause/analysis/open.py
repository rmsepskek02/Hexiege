# 정령 첫 유닛들의 운명, 카트와 만난 시점의 동시 인원
from rebuild import *
def cube(t):
    c=t%11;r=t//11;return c,r-(c-(c&1))//2
def D(p,q):
    a,b=cube(p),cube(q);dq=a[0]-b[0];dr=a[1]-b[1];return (abs(dq)+abs(dr)+abs(dq+dr))//2
for s in('s2A','def'):
    G=[g for g in runs(s) if frozenset((g.j['blueScenario'],g.j['redScenario']))==HS]
    f=defaultdict(list);emb=[];gapS=[];big=[];first=[];dk=[]
    for g in G:
        o=g.by('Spirit-Expansion');h=g.by('Human-SiegeTech');hc=g.u['castles'][0 if h.c=='B' else 1];oc=g.u['castles'][0 if o.c=='B' else 1]
        U=o.units
        for i,u in enumerate(U[:3]): f[i].append((u['t'],u['dead'],D(u['dtile'],hc) if u['dtile'] is not None else None))
        e=[u for u in U if u['type']=='EmberSpirit' and u['dead']]
        emb+=[(u['dead']-u['t'],D(u['dtile'],oc)) for u in e]
        ts=sorted(u['t'] for u in U);gapS+=[b-a for a,b in zip(ts,ts[1:])]
        on={u['id'] for u in U}
        m=[sum(1 for q in ss if q[0] in on) for t,ss in g.u['samples'] if 60<=t<300]; big.append(mean(m));dk.append((max(m) if m else 0,o.win))
        d3=sum(1 for u in U if u['dead'] and u['dead']<=120);first.append((d3,sum(u['t']<=120 for u in U),o.win))
    print(f'## {s} n={len(G)}')
    for i in range(3):
        L=f[i];dd=[x for x in L if x[1] and x[1]<150];print(f'  {i+1}번째 유닛 생성 중앙 {st.median(x[0] for x in L):.0f}s, 150초 전 사망 {len(dd)}/{len(L)} 사망 중앙 {st.median(x[1] for x in dd):.0f}s, 죽은 곳-인간 성 거리 중앙 {st.median(x[2] for x in dd)}칸')
    print(f'  EmberSpirit 사망 {len(emb)}기: 생성 후 중앙 {st.median(a for a,b in emb):.0f}s, 자기 성에서 {st.median(b for a,b in emb)}칸. 3칸 이내 {sum(b<=4 for a,b in emb)/len(emb):.0%}(4칸)')
    print(f'  생산 간격 중앙 {st.median(gapS):.0f}s, 60~300초 동시 보유 평균 {mean(big):.2f}')
    print('  60~300초 최대 동시 보유 수별 승',{k:f'{sum(w for m,w in dk if m==k)}/{sum(m==k for m,w in dk)}' for k in sorted({m for m,w in dk})})
    # 첫 카트가 때리기 시작한 건물 시각과 카트가 정령에게 맞은 피해
    r=[]
    for g in G:
        ids=[h[2] for h in g.e['hit'] if h[1]=='CannonCart'];
        r.append(sum(h[5] for h in g.e['hit'] if h[1] and h[1].endswith('Spirit') and h[4]))
    print(f'  정령 유닛이 유닛에게 준 피해(로그 표본) 평균 {mean(r):.0f}/판; 건물·성에 준 피해 {mean(sum(h[5] for h in g.e["hit"] if h[1] and h[1].endswith("Spirit") and not h[4]) for g in G):.0f}/판')
# 단순 계산 결투: 카트(사거리3, 186/4s, HP620)에 다가오는 정령/초월 유닛. 스플래시·타겟변경 없음(근사)
def duel(t,n,gap,start=3.0):
    A=C.US[t];hp0=int(A['maxHp']);hits={'FlameSpirit':6}.get(t,1);dmg=int(A['attackPower'])*hits;cd=float(A['attackCooldown']);sp=float(A['moveSpeed']);rg=float(A['attackRange'])
    chp=620;tt=0;dt=.05;U=[dict(d=start,hp=hp0,at=i*gap,next=None) for i in range(n)];cn=0.;lost=0;first=None
    while tt<400:
        live=[u for u in U if u['hp']>0 and tt>=u['at']]
        if live:
            for u in live:
                if u['d']>rg:u['d']-=sp*dt
                else:
                    if u['next'] is None:u['next']=tt+cd*.4
                    if tt>=u['next']: chp-=dmg;u['next']+=cd
            if tt>=cn:
                live[0]['hp']-=186;cn=tt+4
            if chp<=0: return '카트 죽음',sum(u['hp']<=0 for u in U)
        elif all(u['hp']<=0 for u in U): return f'카트 생존 HP{chp}',n
        tt+=dt
    return '?',0
print('\n## 결투 계산(에셋 수치, 근사)')
for t in('TideSpirit','EmberSpirit','DustSpirit','FlameSpirit','StreamSpirit','RabbitTrickster','FoxMagician'):
    for n in(1,2,3,4):
        print(f'  {t} {n}기({UC[t]*n}G) 동시: {duel(t,n,0)}  | 7.5초 간격: {duel(t,n,7.5)} | 30초 간격: {duel(t,n,30)}')

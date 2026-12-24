# 첫 CannonCart의 생애 + 상대편 첫 유닛들. 정령 Expansion / 초월 ForestExpansion 비교
from rebuild import *
HF=frozenset(('Trans-ForestExpansion','Human-SiegeTech'))
SPAN=11
def cube(t):
    c=t%11;r=t//11;return c,r-(c-(c&1))//2
def D(p,q):
    a,b=cube(p),cube(q);dq=a[0]-b[0];dr=a[1]-b[1];return (abs(dq)+abs(dr)+abs(dq+dr))//2
def run(s,pair,opp):
    G=[g for g in runs(s) if frozenset((g.j['blueScenario'],g.j['redScenario']))==pair]
    life=[];bd=[];ud=[];near=[];reach=[];w=[0,0,0,0];uk=[]
    for g in G:
        h=g.by('Human-SiegeTech');o=g.by(opp);cs=[u for u in h.units if u['type']=='CannonCart']
        u=cs[0];end=u['dead'] or g.T;life.append(end-u['t'])
        early=u['dead'] is not None and u['dead']<180
        w[0 if early else 2]+=1; w[1 if early else 3]+=o.win
        ids={h2[2] for h2 in g.e['hit'] if h2[1]=='CannonCart'};first=min(ids) if ids else None
        bd.append(sum(x[5] for x in g.e['hit'] if x[2]==first and not x[4])/1);ud.append(sum(x[5] for x in g.e['hit'] if x[2]==first and x[1]=='CannonCart' and x[4]))
        uk.append(sum(x[6]==0 for x in g.e['hit'] if x[2]==first and x[1]=='CannonCart' and x[4]))
        oc=g.u['castles'][0 if o.c=='B' else 1]
        for t,ss in g.u['samples']:
            dd=dict((q[0],q[1]) for q in ss)
            if u['id'] in dd and D(dd[u['id']],oc)<=6: reach.append(t);break
        on={q['id'] for q in o.units};n3=[]
        for t,ss in g.u['samples']:
            if t>300: break
            dd=dict((q[0],q[1]) for q in ss)
            if u['id'] in dd:
                k=sum(1 for i,p in dd.items() if i in on and D(p,dd[u['id']])<=3)
                if k:n3.append(k)
        near.append(mean(n3) if n3 else 0)
    print(f'{s} {opp} n={len(G)} 첫 카트 생존 중앙 {st.median(life):.0f}s, 상대 성 6칸 이내 도달 {len(reach)}판 중앙 {st.median(reach) if reach else 0}s, 건물피해 {mean(bd):.0f} 유닛피해 {mean(ud):.0f} 유닛처치 {mean(uk):.2f}, 카트 3칸 안에 적이 있을 때 평균 적 수 {mean(near):.2f}; 카트 180초 전 사망 {w[0]}판(상대 승 {w[1]}) / 그 외 {w[2]}판(상대 승 {w[3]})')
for s,p,o in(('s2A',HS,'Spirit-Expansion'),('def',HS,'Spirit-Expansion'),('s2A',HF,'Trans-ForestExpansion'),('s2base',HF,'Trans-ForestExpansion'),('def',HF,'Trans-ForestExpansion')): run(s,p,o)

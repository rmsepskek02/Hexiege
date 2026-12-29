from lib import *
G=load()
at=lambda g,T:min(g['near'],key=lambda q:abs(q[0]-T))
def info(g,a):
    b=OPP[a]; hp=[(d['T'],int(d[a+'Hp'])) for d in g['S']]+[(g['dur'],0)]
    t9=next((T for T,h in hp if h<43200),g['dur']); tw=[x for x in g['tw'] if x['team']==a]
    w=[z for z in g['near'] if z[0]>=t9]; up=[sum(x['t0']<=z[0]<x['t1'] for x in tw) for z in w]
    dm=sum(x['dmg'] for x in tw); 
    return dict(t9=t9,sec=g['dur']-t9,atk=avg([z[3][a] for z in w]),mine=avg([z[1][a] for z in w]),up=avg(up),dmg=dm,kills=sum(x['kills'] for x in tw),n=len(tw),dist=[x['dist'] for x in tw],gold=int(g['m']['finalGold'+a]),t0=min([x['t0'] for x in tw],default=None),dps=43200/max(1,g['dur']-t9))
A=[];B=[];C=[]
for k,g in G.items():
    if not g['l'] or 'Forced' in g['m']['endReason']: continue
    a=g['l']; tw=[x for x in g['tw'] if x['team']==a]; up=any(x['t1']>=g['dur']-5 for x in tw); r=info(g,a); r['k']=k; r['on']=len([1 for d in g['on'] if d['Team']==a])
    # 성이 맞기 시작한 뒤(90% 아래) 푼 유닛 · 수비
    r['rel']=[d['Reason'] for d in g['rel'] if d['Team']==a and d['T']>=r['t9']]
    (A if up else B).append(r) if g['dur']<300 else C.append(r)
for n,v in(('5분 미만 · 타워 선 채 짐',A),('5분 미만 · 타워 없이 짐',B),('5분 이상 짐(성 파괴)',C)):
    print(n,len(v)); 
    for f,l in(('sec','성 체력 90%에서 0까지(초, 중앙)'),('atk','그동안 성 3칸 안 상대(평균)'),('mine','그동안 내 유닛(전장 전체, 평균)'),('up','그동안 서 있던 타워'),('n','경기 내내 지은 타워'),('kills','타워가 잡은 수'),('dmg','타워가 준 피해'),('gold','끝날 때 골드(중앙)'),('dps','성이 초당 잃은 체력')): print('   ',l,(med if f in('sec','gold','dps') else avg)([r[f] for r in v if r[f] is not None]))
print('타워 선 채 진 48판: 지은 타워 수',Counter(r['n'] for r in A),'끝 무렵 선 타워 1개뿐',sum(r['up'] is not None and r['up']<=1.05 for r in A))
# 공격 대상: 성 vs 타워 — 타워가 서 있는 동안 성은 얼마나 닳고 타워는 얼마나 부서지나
print('타워가 안 부서진 채 성이 90% 아래로 내려간 진 팀(전체)',pc([any(x['t0']<r['t9']<x['t1'] for x in G[r['k']]['tw'] if x['team']==G[r['k']]['l']) for r in A+B+C]))

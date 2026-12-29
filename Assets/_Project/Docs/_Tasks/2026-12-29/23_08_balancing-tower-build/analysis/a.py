from lib import *
G=load(); print('판',len(G),'처음 밀린 팀 있음',sum(g['tilt'] is not None for g in G.values()))
def grp(g):
    t,a=g['tilt']; return '이김' if g['w']==a else ('5분 미만에 짐' if g['dur']<300 else '더 길게 가서 짐')
R=defaultdict(list)
for k,g in G.items():
    if not g['tilt'] or not g['l']: continue
    t,a=g['tilt'];b=OPP[a]; r=dict(k=k,t=t,dur=g['dur'])
    on=[d for d in g['on'] if d['Team']==a]; rel=[d for d in g['rel'] if d['Team']==a]; tw=[x for x in g['tw'] if x['team']==a]
    r['on']=len(on); r['on1']=on[0]['T'] if on else None; r['onb']=bool(on) and on[0]['T']<=t+10
    r['near8']=next((x[0] for x in g['near'] if x[2][a]>=1),None); r['near3']=next((x[0] for x in g['near'] if x[3][a]>=2),None)
    r['tw_pre']=sum(x['t0']<=t<x['t1'] for x in tw); r['tw_all']=len(tw); r['tw_after']=sum(x['t0']>t for x in tw)
    r['tw_act']=sum(x['by']=='Action' for x in tw)
    r['live']=[x['t1']-x['t0'] for x in tw if x['lost']]; r['kg']=[x['kg'] for x in tw]
    s=[x for x in g['near'] if x[0]>=t]; r['cover']=st.mean([sum(x['t0']<=q[0]<x['t1'] for x in tw)>0 for q in s]) if s else None
    r['sieged']=st.mean([q[3][a]>=1 for q in s]) if s else None
    hp=[(d['T'],int(d[a+'Hp'])) for d in g['S']]; r['hp']=next((T for T,h in hp if h<47000),None); r['half']=next((T for T,h in hp if h<24000),None)
    r['gap']=next(((q[1][b],q[1][a],q[2][a]) for q in g['near'] if q[0]>=t),None)
    r['gapon']=(int(on[0]['Enemies']),int(on[0]['Allies']),int(on[0]['Near'])) if on else None
    r['first']=rel[0]['Reason'] if rel else None; r['gold']=int(next((d['Gold'] for d in g['gold'] if d['Team']==a and d['T']>=t),0))
    R[grp(g)].append(r)
for n in('이김','5분 미만에 짐','더 길게 가서 짐'):
    v=R[n]; print(f'\n== 처음 밀린 팀이 {n}: {len(v)}판')
    print(' 밀린 시각',med([r['t'] for r in v]),'· 그때 유닛 상대/나/성 8칸 안 상대',[avg([r['gap'][i] for r in v if r['gap']]) for i in range(3)])
    print(' 상대가 성 8칸에 처음 온 때',med([r['near8'] for r in v if r['near8']]),'· 성 3칸에 2기 이상',med([r['near3'] for r in v if r['near3']]),pc([r['near3'] is not None for r in v]))
    print(' 수비를 켠 적 있음',pc([r['on']>0 for r in v]),'· 처음 켠 때',med([r['on1'] for r in v if r['on1']]),'· 밀린 때까지(+10초) 이미 켬',pc([r['onb'] for r in v]),'· 켠 횟수',avg([r['on'] for r in v]))
    print(' 처음 켤 때 상대/나/8칸 안',[avg([r['gapon'][i] for r in v if r['gapon']]) for i in range(3)],'· 처음 푼 까닭',Counter(r['first'] for r in v).most_common(8))
    print(' 지은 타워 모두',avg([r['tw_all'] for r in v]),'(밀린 순간 서 있던 것',avg([r['tw_pre'] for r in v]),' 뒤에 지은 것',avg([r['tw_after'] for r in v]),') 행동으로',avg([r['tw_act'] for r in v]),'· 하나도 안 지음',pc([r['tw_all']==0 for r in v]))
    L=[x for r in v for x in r['live']]; print(' 부서진 타워의 수명(중앙)',med(L),len(L),'· 타워가 잡은 값(중앙/평균)',med([x for r in v for x in r['kg']]),avg([x for r in v for x in r['kg']]))
    print(' 밀린 뒤 타워가 하나라도 서 있던 시간 몫',avg([r['cover'] for r in v]),'· 상대가 성 3칸 안에 있던 몫',avg([r['sieged'] for r in v]))
    print(' 성이 처음 맞은 때(중앙)',med([r['hp'] for r in v if r['hp']]),'· 반 이하',med([r['half'] for r in v if r['half']]),'· 끝',med([r['dur'] for r in v]))

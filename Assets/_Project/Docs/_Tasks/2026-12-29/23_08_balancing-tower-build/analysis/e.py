from lib import *
G=load(); random.seed(2)
at=lambda g,T:min(g['near'],key=lambda q:abs(q[0]-T))
R=[]
for (arm,k),g in G.items():
    if not g['l']: continue
    for a in TM:
        tw=sorted([x for x in g['tw'] if x['team']==a],key=lambda x:x['t0'])
        if not tw: continue
        x=tw[0]; b=OPP[a]; q=at(g,x['t0']); 
        # 타워가 선 동안 성 3칸 안에 든 상대의 최대
        s=[z for z in g['near'] if x['t0']<=z[0]<=min(x['t1'],x['t0']+60)]
        hp=lambda T:min(((abs(d['T']-T),int(d[a+'Hp'])) for d in g['S']))[1]
        nxt=[y for y in tw[1:] if y['t0']<=x['t1']+60]
        R.append(dict(win=g['w']==a,short=g['w']!=a and g['dur']<300,t0=x['t0'],life=x['t1']-x['t0'],lost=x['lost'],e=q[1][b],m=q[1][a],n8=q[2][a],mx=max([z[3][a] for z in s],default=0),kg=x['kg'],kills=x['kills'],by=x['by'],again=len(nxt),re=min([y['t0']-x['t1'] for y in tw[1:] if y['t0']>x['t1']],default=None),
            gone=sum(not any(y['t0']<=z[0]<y['t1'] for y in tw) for z in g['near'] if z[0]>x['t1'])*2,race=g['m'][a.lower()+'Race'],dur=g['dur'],loss=hp(x['t0'])-hp(x['t1'])))
print('첫 타워',len(R),'이김',pc([r['win'] for r in R]),'5분 미만 패',pc([r['short'] for r in R]))
print('== 첫 타워가 선 동안 성 3칸 안에 몰린 상대의 최대 → 45초 안에 부서짐 · 이김 · 5분 미만 패 · 잡은 수')
for lo,hi in((0,2),(3,4),(5,6),(7,8),(9,11),(12,99)):
    v=[r for r in R if lo<=r['mx']<=hi]
    if v: print(f'  {lo}~{hi}기',len(v),pc([r['lost'] and r['life']<45 for r in v]),pc([r['win'] for r in v]),pc([r['short'] for r in v]),avg([r['kills'] for r in v]))
print('== 45초 안에 부서진 첫 타워인가'); 
for w in(True,False):
    v=[r for r in R if (r['lost'] and r['life']<45)==w]; print(' ',w,len(v),'이김',pc([r['win'] for r in v]),'5분 미만 패',pc([r['short'] for r in v]),'지은 때 상대/나/가까이',avg([r['e'] for r in v]),avg([r['m'] for r in v]),avg([r['n8'] for r in v]),'지은 시각',med([r['t0'] for r in v]))
v=[r for r in R if r['lost']]
print('== 부서진 첫 타워',len(v),': 다시 지을 때까지(중앙)',med([r['re'] for r in v if r['re'] is not None]),'다시 안 지음',pc([r['re'] is None for r in v]))
for n,f in(('5분 미만 패',lambda r:r['short']),('이김',lambda r:r['win'])):
    z=[r for r in v if f(r)]; print('  ',n,len(z),'다시 지음까지',med([r['re'] for r in z if r['re'] is not None]),'다시 안 지음',pc([r['re'] is None for r in z]),'첫 타워 수명',med([r['life'] for r in z]))
v=[r for r in R if r['short']]; print('== 5분 미만에 진 팀의 첫 타워',len(v),'지은 시각',med([r['t0'] for r in v]),'지은 때 상대/나/가까이',avg([r['e'] for r in v]),avg([r['m'] for r in v]),avg([r['n8'] for r in v]),'끝까지 안 부서짐',pc([not r['lost'] for r in v]),'몰린 최대',med([r['mx'] for r in v]))
v=[r for r in R if r['win']]; print('   이긴 팀',len(v),med([r['t0'] for r in v]),avg([r['e'] for r in v]),avg([r['m'] for r in v]),avg([r['n8'] for r in v]),pc([not r['lost'] for r in v]),med([r['mx'] for r in v]))
print('종족별 45초 안 부서짐',{x:pc([r['lost'] and r['life']<45 for r in R if r['race']==x]) for x in('Human','Spirit','Transcendence')})
# 5분 미만 패배를 까닭으로 나눔
C=Counter()
E=[x for x in pickle.load(open('sim.pkl','rb')) if 'kind' in x]; NT=defaultdict(list)
for x in E:
    if x['kind']=='없음': NT[x['arm'],x['k'],x['a']].append(x)
n=0;D=defaultdict(list)
for (arm,k),g in G.items():
    if not g['l'] or g['dur']>=300: continue
    n+=1; a=g['l']; tw=[x for x in g['tw'] if x['team']==a]; on=[d for d in g['on'] if d['Team']==a]; nt=[x for x in NT[arm,k,a] if x['tw']==0]
    first=min((z[0] for z in g['near'] if z[3][a]>=3),default=None)
    if not tw: c='타워 0: 지을 칸이 없음' if nt else ('타워 0: 돈·수입이 없어 수비를 안 켬' if not on else '타워 0: 그 밖')
    else:
        last=g['near'][-1][0]; up=any(x['t1']>=g['dur']-5 for x in tw)
        c='끝까지 타워가 서 있는데 성이 무너짐' if up else ('부서진 뒤 다시 지을 칸이 없음' if any(x['T']>min(y['t1'] for y in tw) for x in nt) else '부서지고 다시 못 세움(그 밖)')
    C[c]+=1
print('\n5분 미만',n,'진 팀(처음 밀렸는지와 상관없이)'); [print('  ',c,v,f'{100*v/n:.0f}%') for c,v in C.most_common()]

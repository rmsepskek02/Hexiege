from lib import *
G=load()
print('== 같은 경기(맵 · 대진)를 두 팔에서: 첫 수비에서 못 지음이 되풀이되나')
for A,B in(('F15','N15'),('B15','H15')):
    c=Counter()
    for (x,k),g in G.items():
        if x!=A: continue
        for a in TM:
            r=[]
            for h in(g,G[B,k]):
                q=[d for d in h['rel'] if d['Team']==a]; r.append(None if not q else any(d['Reason']=='NoTile' for d in q))
            if None not in r: c[tuple(r)]+=1
    print(A,B,'(A못지음,B못지음):',dict(c),'→ A가 못 지었을 때 B도',pc([True]*c[True,True]+[False]*c[True,False]),'· A가 지었을 때 B는 못 지음',pc([True]*c[False,True]+[False]*c[False,False]))
print('\n== 수비를 한 번도 안 켠, 처음 밀린 팀')
ST3=set()
for (arm,k),g in G.items():
    if not g['tilt']: continue
    t,a=g['tilt'];b=OPP[a]
    if any(d['Team']==a for d in g['on']): continue
    e=[(q[0],q[1][b],q[1][a],q[2][a]) for q in g['near'] if q[2][a]>=1 and q[1][b]-q[1][a]>=2]
    f=e[0] if e else None
    ty=Counter(v[1] for i,v in g['U'].items() if v[0]==b[0] and v[2]<=(f[0] if f else 1e9))
    print(arm,k,a,g['m'][a.lower()+'Scenario'],'밀림',t,'끝',round(g['dur']),'| 조건이 처음 맞은 때 (초, 상대, 나, 가까이)',f,'| 그때까지 상대가 뽑은 종류',dict(ty),'| 그때 골드',next((d['Gold'] for d in g['gold'] if d['Team']==a and d['T']>=(f[0] if f else t)),None),'생산건물',next((d['Barracks']+'/광산'+d['Mines'] for d in g['alive'] if d['Team']==a and d['T']>=(f[0] if f else t)),None))

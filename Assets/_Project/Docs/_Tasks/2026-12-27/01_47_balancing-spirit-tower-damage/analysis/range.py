# 4번: 사거리 · 두 번째 타워 · 타워 파괴 · EMP (UC)
import pickle,math,gzip,re,statistics as st
from collections import defaultdict,Counter
D=pickle.load(open('D.pkl','rb'));A=[g for g in D if g['arm']=='UC']
def dist(s): return math.hypot(s['src'][0]-s['imp'][0],s['src'][2]-s['imp'][2])
units=defaultdict(list)
for i,g in enumerate(A):
    for s in g['shots']:
        if s['race']=='Spirit': units[(i,s['tg'])].append(s)
d=[dist(s) for v in units.values() for s in v]
print('발사 거리(월드) 사분위',[round(x,2) for x in st.quantiles(d,n=4)],'최대',round(max(d),2),'n',len(d))
for r in (3,):
    R=r*0.866+0.05
    print(f'사거리 {r}(={R:.2f}): 그 밖에서 쏜 발 {sum(x>R for x in d)/len(d):.1%}; 모든 발이 밖이던 유닛 {sum(all(dist(s)>R for s in v) for v in units.values())/len(units):.1%}; 첫 발이 밖 {sum(dist(v[0])>R for v in units.values())/len(units):.1%}')
mv=[math.hypot(y['imp'][0]-x['imp'][0],y['imp'][2]-x['imp'][2]) for v in units.values() for x,y in zip(v,v[1:])]
print(f'연속 두 발 사이 이동 거리: 중앙 {st.median(mv):.2f}, 0.2 미만(제자리) {sum(x<0.2 for x in mv)/len(mv):.1%}')
# 타워별(지은 순서)
k=Counter();sh=Counter();place=defaultdict(list)
for g in A:
    ids=sorted({s['tw'] for s in g['shots'] if s['race']=='Spirit'})
    for s in g['shots']:
        if s['race']=='Spirit':
            o=min(ids.index(s['tw']),1);sh[o]+=1;k[o]+=s['hp']==0
    for n,t in enumerate(sorted(g['place'])): place[n].append(t)
print('발사/처치: 첫 타워',sh[0],k[0],' 두 번째',sh[1],k[1])
for n in place: print(f' {n+1}번째 타워 지은 시각 {len(place[n])}기 사분위',[round(x) for x in st.quantiles(place[n],n=4)])
# 타워를 표적으로 삼던 유닛(사망 시점 표적 B<타워 id>) — 타워가 맞고 있는지의 흔적
tot=hitT=0
tw={}
for i,g in enumerate(A): tw[g['m']['matchKey']]={s['tw'] for s in g['shots'] if s['race']=='Spirit'}
for n in range(1,9):
    for l in gzip.open(f'../stallrun/final/UC-tower-s1-{n}.key.log.gz','rt',errors='replace'):
        if ' RETDEATH ' in l:
            d=dict(re.findall(r'(\w+)=(\S*)',l))
            if d.get('Target','').startswith('B') and d['Match'] in tw:
                tot+=1;hitT+=int(d['Target'][1:]) in tw[d['Match']]
print(f'죽을 때 건물이 표적이던 유닛 {tot}, 그중 정령 타워 {hitT} ({hitT/tot:.1%})')
print('EMP 로 막힌 시간이 있는 타워 수',sum(len(g['emp']) for g in A),'합',round(sum(sum(g['emp'].values()) for g in A)),'초')

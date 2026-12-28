# 결과 문서용 보조 셈(document-manager, 2026-12-28): 같은 경기끼리 견준 B→C, 규칙이 480초까지 같은 C 와 D, 타워를 지은 팀, 남은 골드
import sys,statistics as st
from collections import Counter
F='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/framerun/'; sys.path.insert(0,F)
from framelib import load
from scorecard import fixed
G={a:{g['m']['specLine']:g for l in(1,2,3,4) for g in load(F+'explore',f'{a}-frame-x-{l}')} for a in 'ABCD'}
dur=lambda g:g['m']['durationGameSec']
assert all(set(G[a])==set(G['A']) and len(G[a])==24 for a in 'ABCD')
def drag(g):
    x=fixed(g); return None if x is None else (x,100*x/dur(g))
print('팔 | 길이 중앙 | 240·300·420·480·600초까지 간 판 | 굳은 채 흐른 몫 중앙')
for a in 'ABCD':
    v=list(G[a].values()); d=[drag(g) for g in v if drag(g)]
    print(a,round(st.median(map(dur,v))),[sum(dur(g)>=t for g in v) for t in(240,300,420,480,600)],round(st.median(x[1] for x in d)),round(st.median(x[0] for x in d)),Counter(g['m']['endReason'] for g in v))
for a,b in(('B','C'),('B','D'),('C','D')):
    k=G[a]; d=[dur(G[b][s])-dur(k[s]) for s in k]; r=[drag(G[b][s])[1]-drag(k[s])[1] for s in k if drag(G[b][s]) and drag(k[s])]
    print(f'{a}→{b} 같은 경기 24쌍: 길어진 판 {sum(x>0 for x in d)} · 차이 중앙 {st.median(d):.0f}초 | 굳은 몫이 는 판 {sum(x>0 for x in r)}/{len(r)} · 차이 중앙 {st.median(r):.0f}%p | 승자가 바뀐 판 {sum(k[s]["m"]["winner"]!=G[b][s]["m"]["winner"] for s in k)}')
v=[g for a in 'CD' for g in G[a].values()]
print('C+D 48판: 300초 미만',sum(dur(g)<300 for g in v),'길이 중앙',round(st.median(map(dur,v))),'굳은 몫 중앙',round(st.median(drag(g)[1] for g in v if drag(g))))
print('타워를 지은 팀 / 48 · 그중 이긴 팀 · 지은 수')
for a in 'ABCD':
    n=w=t=0; who=Counter()
    for g in G[a].values():
        for c in('Blue','Red'):
            b=g['m']['buildingsPlacedByType'+c]; k=b.get('AutoTower',0) if isinstance(b,dict) else sum(x.get('count',0) for x in b if x.get('type')=='AutoTower')
            if k: n+=1; t+=k; w+=g['m']['winner']==c; who[g['m'][c.lower()+'Scenario']]+=1
    print(a,n,w,t,dict(who))
print('광산 5~6개 맵 10분 남은 골드(팀마다)')
for a in 'ABCD':
    o=sorted(s['gold'+c] for g in G[a].values() if g['m']['neutralMineCount']>=5 and dur(g)>=600 for s in g['m']['samples'] if s['t']==600 for c in('Blue','Red')); print(a,o,'중앙',st.median(o))
print('8분까지 간 D 의 끝',[(round(dur(g)),g['m']['endReason']) for g in G['D'].values() if dur(g)>=480])

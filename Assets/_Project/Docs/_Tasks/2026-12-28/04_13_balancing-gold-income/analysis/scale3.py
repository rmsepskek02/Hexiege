# 평균 유닛값, 초당 지출, 생존 수에 따른 교전 모양, 경기당 생산. 읽기만.
import sys; sys.path.insert(0,'.'); sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/sudden')
from base import *
exec(open('scale.py').read().split("BANDS=")[0].split("A,U,EV=load()")[1])
A,U,EV=load()
allc=[COST[x[2]][0] for m in A for x in U[m['matchKey']]['units']]
print('뽑은 유닛 평균값',round(st.mean(allc)),'| 경기당 생산(양 팀) 중앙',st.median(len(U[m['matchKey']]['units']) for m in A),'| 팀당 분당',round(len(allc)/sum(dur(m)/60*2 for m in A),2))
for a,b in((0,180),(180,420),(420,720)):
    v=[COST[x[2]][0] for m in A for x in U[m['matchKey']]['units'] if a<=x[4]<b]; print(f' {a}~{b}초 평균 유닛값 {st.mean(v):.0f}')
R=defaultdict(list)
for m in A:
    u=U[m['matchKey']]; info={x[0]:x for x in u['units']}
    for t,al in u['samples']:
        if t>dur(m) or t%10: continue
        T={'B':[],'R':[]}
        for i,tile in al: T[info[i][1]].append(tile)
        k=min(len(T['B']),len(T['R']))
        if not k: continue
        # 거리 3 연결 덩어리의 적은 쪽 최대
        nodes=[(tm,tl) for tm in T for tl in T[tm]]; seen=set(); best=0
        for s in range(len(nodes)):
            if s in seen: continue
            q_=[s];seen.add(s);c=Counter()
            while q_:
                i=q_.pop();c[nodes[i][0]]+=1
                for j in range(len(nodes)):
                    if j not in seen and dist(nodes[i][1],nodes[j][1])<=3: seen.add(j);q_.append(j)
            if c['B'] and c['R']: best=max(best,min(c['B'],c['R']))
        R[min(k,7)].append(best)
print('양 팀 중 적은 쪽 생존 수별: 교전 중일 확률 · 교전 시 적은 쪽이 3기 이상인 비율')
for k in sorted(R):
    v=R[k]; f=[x for x in v if x]
    print(f' 생존 {k}{"+" if k==7 else ""}: n{len(v)} 교전 {100*len(f)/len(v):.0f}% · 3기+ {100*st.mean(x>=3 for x in f):.0f}% · 2기+ {100*st.mean(x>=2 for x in f):.0f}%')

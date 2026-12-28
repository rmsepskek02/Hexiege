# 새 지표 「양 팀이 모두 6기 이상 살아 있던 시간의 비율」의 지금 값, 유닛 수를 되찾은 때, 48판에서 우연히 벌어지는 폭
# (document-manager, 2026-12-28). 읽기만 한다. 유닛 이동 기록 2초 표본. 실행: python3 both6.py <tilt.py 경로>
import sys,random
exec(open(sys.argv[1] if len(sys.argv)>1 else '/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/defense/tilt.py').read().split('res={}')[0])
G['A']=G.get('A') or [g for l in(1,2,3,4) for g in load(S+'framerun/explore',f'A-frame-x-{l}')]
def cnt(g):
    U={x[0]:x[1] for x in g['u']['units']}
    return [(t,sum(U[i]=='B' for i,_ in s),sum(U[i]=='R' for i,_ in s)) for t,s in g['u']['samples']]
B={}; rnd=random.Random(1)
def runs(v):
    b=c=0
    for x in v: c=c+1 if x else 0; b=max(b,c)
    return b*2
for a in 'ABCD':
    r=[];r4=[];ever=0;late=[0,0];lon=[]
    for g in G[a]:
        c=cnt(g); ok=[min(x,y)>=6 for _,x,y in c]; r.append(100*sum(ok)/len(ok)); ever+=any(ok); lon.append(runs(ok))
        l=[o for (t,_,_),o in zip(c,ok) if t>=120]; late[0]+=sum(l); late[1]+=len(l)
    B[a]=r
    print(a,f'판마다 비율의 평균 {st.mean(r):.1f}% · 중앙 {st.median(r):.1f}% | 한 번이라도 있던 판 {ever}/{len(r)} | 2분 뒤 시간만 모으면 {100*late[0]/late[1]:.1f}% | 가장 길게 이어진 초 중앙 {st.median(lon)}, 최대 {max(lon)}')
s=[abs(st.mean(rnd.choices(B['C']+B['D'],k=48))-st.mean(rnd.choices(B['C']+B['D'],k=48))) for _ in range(20000)]; s.sort()
print('C와 D 48판에서 48판씩 두 번 뽑을 때 비율 평균의 차이 95%가 드는 폭(%p)',round(s[int(.95*len(s))],1))
for a in 'BCD':
    n=0; bt=[]
    for g in G[a]:
        tl=tilt(g)
        if not tl: continue
        n+=1; t,L=tl; W=O[L]; x=state(g); ok=[v['T']>t and v[T[L]+'Units']>=v[T[W]+'Units']>0 for v in x]
        h=next((x[k]['T'] for k in range(len(ok)-2) if all(ok[k:k+3])),None)
        if h is not None: bt.append((h,g['m']['winner'][0]==L))
    print(a,'기운 판',n,'되찾은 때(초, 끝내 이김)',sorted(bt),'480초 전',sum(h<480 for h,_ in bt))
p=14/47; d=sorted(abs(sum(rnd.random()<p for _ in range(46))-sum(rnd.random()<p for _ in range(46)))/46*100 for _ in range(20000)); print('되찾은 비율 30%일 때 46판씩의 우연한 차이 95% 폭(%p)',round(d[19000]))

import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/forest_fix')
from load import *
# 1) 좌표 규칙 검증: 이동 기록에서 2초에 움직인 칸 수가 어느 배치에서 가장 연속적인가
def mk(par):
    def cube(t):
        q,r=t%11,t//11; return q,r-(q+(1 if par else -1)*(q&1))//2
    def d(a,b):
        q1,r1=cube(a);q2,r2=cube(b);return (abs(q1-q2)+abs(r1-r2)+abs(q1+r1-q2-r2))//2
    return d
G=list(load('U'))
for par in(0,1):
    d=mk(par); c=Counter()
    for g in G[:40]:
        typ={x[0]:x[2] for x in g['u']['units']}; prev={}
        for t,l in g['u']['samples']:
            cur=dict((a,b) for a,b in l)
            for k,p in cur.items():
                if typ.get(k) in('Pistoleer','StreamSpirit','EmberSpirit') and k in prev: c[d(prev[k],p)]+=1
            prev=cur
    print('홀수열 보정',par,'느린 유닛(0.5칸/초) 2초 이동 칸수',sorted(c.items())[:6])
import pickle; 

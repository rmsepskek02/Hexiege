import sys,random; sys.path.insert(0,'/tmp/claude-0/s/902346096828/scratchpad/siegerun')
import siegescore as S, inspect
from collections import defaultdict
src=inspect.getsource(S); import re
K=[ (n,getattr(S,n)) for n in dir(S) if isinstance(getattr(S,n),(set,tuple,list,frozenset)) and 'InfernoSpirit' in getattr(S,n)]
print([n for n,_ in K]); kinds=set(S.T3); print(sorted(kinds))
from siegelib import load
import os
R={}
for a in('H15','G15'):
    d=defaultdict(list)
    for i in range(1,17):
        for g in load('main',f'{a}-siege-x-{i}'):
            m=g['m']; H=g['H']
            for me,c,o in(('B','blue','red'),('R','red','blue')):
                g2=dict(g); g2['H']=[(k,x) for k,x in H if k in('Lost','Alive') and x['Team'][0]==me]
                for lost,n in S.late_towers(g2,kinds): d[m[o+'Race']].append((m['matchKey'],lost,n))
    R[a]=d
for r in('Human','Spirit','Transcendence'):
    x,y=[R[a][r] for a in('H15','G15')]
    f=lambda v:100*sum(q[1] for q in v)/max(1,len(v)); print(f'공격한 쪽 {r}: H15 {f(x):.0f}% ({sum(q[1] for q in x)}/{len(x)}) · G15 {f(y):.0f}% ({sum(q[1] for q in y)}/{len(y)})')
print({a:(sum(q[1] for v in R[a].values() for q in v),sum(map(len,R[a].values()))) for a in R})

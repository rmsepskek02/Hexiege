# 첫 교전에서 (죽은 유닛 값으로) 이긴 쪽이 끝내 이긴 비율. 첫 교전 = 양 팀 합쳐 처음 n기가 죽을 때까지
import sys,statistics as st
F='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/framerun/'; sys.path.insert(0,F)
from framelib import load,costs
import random
def run(arms,n=None,t=None):
  r=[];T=[];tie=0
  for a in arms:
    C=costs(a)
    for l in(1,2,3,4):
      for g in load(F+'explore',f'{a}-frame-x-{l}'):
        u=g['u'];U={x[0]:x for x in u['units']};d=sorted(u['deaths']);w=g['m']['winner'][0]
        d=d[:n] if n else [x for x in d if x[0]<=t]
        if not d or (t and g['m']['durationGameSec']<=t): continue
        k={c:sum(C[U[x[1]][2]] for x in d if U[x[1]][1]==c) for c in 'BR'}
        T.append(d[-1][0])
        if k['B']==k['R']: tie+=1; continue
        r.append((k['B']<k['R'])==(w=='B'))
  p=st.mean(r); return f"{100*p:.0f}% ({sum(r)}/{len(r)}, 비김 {tie}, ±{196*(p*(1-p)/len(r))**.5:.0f}, 시각 {st.median(T):.0f}초)"
for nm,a in(('지금 A','A'),('새 값 B','B'),('C','C'),('D','D'),('B+C+D','BCD')):
  print(nm,'| 첫 1기',run(a,1),'| 첫 4기',run(a,4),'| 첫 8기',run(a,8)); print('    60초까지',run(a,t=60),'| 90초까지',run(a,t=90),'| 120초까지',run(a,t=120))

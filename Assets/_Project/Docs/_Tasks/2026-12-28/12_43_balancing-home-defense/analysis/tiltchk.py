# 메인 세션 검산: 기우는 때(상대 2배 이상 · 4기 이상 많음이 10초 이상)와 그때까지의 생산 · 손실
import sys,statistics as st
F='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/framerun/'; sys.path.insert(0,F)
from framelib import load
for a in 'BCD':
  T=[];lost=[];P=[];Dd=[];cost=[];bar=[];n=0;tw=[]
  C={'x':1}
  from framelib import costs
  C=costs(a)
  for l in(1,2,3,4):
    for g in load(F+'explore',f'{a}-frame-x-{l}'):
      n+=1; u=g['u']; U={x[0]:x for x in u['units']}; run=None; hit=None
      for t,s in u['samples']:
        q={c:sum(U[i][1]==c for i,_ in s) for c in 'BR'}
        w=next((c for c,o in(('B','R'),('R','B')) if q[c]>=2*q[o] and q[c]-q[o]>=4),None)
        if w and run and run[0]==w:
          if t-run[1]>10: hit=run; break
        else: run=(w,t) if w else None
      if not hit: continue
      w,t=hit; o='R' if w=='B' else 'B'; T.append(t); lost.append(g['m']['winner'][0]==w)
      f=lambda c:(sum(x[1]==c and x[4]<=t for x in u['units']),sum(U[d[1]][1]==c and d[0]<=t for d in u['deaths']),sum(C[x[2]] for x in u['units'] if x[1]==c and x[4]<=t))
      A,B=f(w),f(o); P.append((A[0],B[0])); Dd.append((A[1],B[1])); cost.append((A[2],B[2]))
  m=lambda v:[round(st.mean(x[i] for x in v),1) for i in(0,1)]
  print(a,'기운 판',len(T),'/',n,'중앙',st.median(T),'기운 쪽이 끝내 짐',f'{100*st.mean(lost):.0f}%','| 그때까지 생산 유리/불리',m(P),'잃은 수',m(Dd),'뽑은 유닛 값',m(cost),'| 생산이 3기 이상 많았던 판',sum(x-y>=3 for x,y in P),'2기 이상 덜 잃은 판',sum(y-x>=2 for x,y in Dd))

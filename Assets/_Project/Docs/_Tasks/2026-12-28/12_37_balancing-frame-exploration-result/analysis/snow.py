# 밀린 쪽 유닛이 왜 쌓이지 않나 (탐색 96판). 이긴 쪽/진 쪽의 분당 생산 · 생존 · 죽는 곳 · 수명 · 주변 수, 격차가 언제 정해지나
import sys,statistics as st
F='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/framerun/'; sys.path.insert(0,F)
from framelib import load
from collections import defaultdict
def cube(i): c,r=i%11,i//11; rr=r-(c-(c&1))//2; return c,rr,-c-rr
C=[cube(i) for i in range(231)]; di=lambda a,b:max(abs(x-y) for x,y in zip(C[a],C[b]))
mean=lambda v: round(st.mean(v),1) if v else '-'
G={a:[g for l in(1,2,3,4) for g in load(F+'explore',f'{a}-frame-x-{l}')] for a in 'ABCD'}
for a in 'ABCD':
  R=defaultdict(list); lead=defaultdict(list); near=defaultdict(list); flip=[]
  for g in G[a]:
    m,u=g['m'],g['u']; D=m['durationGameSec']; w=m['winner'][0]
    if w not in 'BR': continue
    U={x[0]:x for x in u['units']}; dead={x[1]:(x[0],x[2]) for x in u['deaths']}; cs={'B':u['castles'][0],'R':u['castles'][1]}
    S={s[0]:s[1] for s in u['samples']}
    L='R' if w=='B' else 'B'; nm={w:'이김',L:'짐'}
    al=lambda t:{c:sum(U[i][1]==c for i,_ in S.get(t,[])) for c in 'BR'}
    for t in(60,90,120,150,180,240):
      if D>t: q=al(t); lead[t].append((q[w]>q[L])+.5*(q[w]==q[L]))
    for k in range(int(D//60)):
      for c in 'BR':
        R[k,'생산',nm[c]].append(sum(x[1]==c and 60*k<=x[4]<60*k+60 for x in u['units'])); q=al(60*k+60); 
        if 60*k+60 in S: R[k,'생존',nm[c]].append(q[c])
    # 마지막으로 유닛 수가 같거나 진 쪽이 많았던 때
    ts=[t for t in sorted(S) if al(t)[L]>=al(t)[w] and t>20]; flip.append(100*(ts[-1] if ts else 0)/D)
    for i,x in U.items():
      if x[4]<120: continue
      c=x[1]; o=L if c==w else w
      s=S.get(int(x[4]//2*2)+2,[]); near[nm[c],'나올 때 5칸 안 적'].append(sum(U[j][1]!=c and di(p,x[5])<=5 for j,p in s)); near[nm[c],'나올 때 5칸 안 아군'].append(sum(U[j][1]==c and j!=i and di(p,x[5])<=5 for j,p in s))
      if i in dead:
        t,p=dead[i]; near[nm[c],'수명(초)'].append(t-x[4]); near[nm[c],'죽은 곳-자기 성 거리'].append(di(p,cs[c])); near[nm[c],'성 5칸 안에서 죽은 %'].append(100*(di(p,cs[c])<=5)); near[nm[c],'나온 지 15초 안에 죽은 %'].append(100*(t-x[4]<15))
        s=S.get(int(t//2*2),[]); near[nm[c],'죽을 때 3칸 안 적'].append(sum(U[j][1]!=c and di(q,p)<=3 for j,q in s)); near[nm[c],'죽을 때 3칸 안 아군'].append(sum(U[j][1]==c and j!=i and di(q,p)<=3 for j,q in s))
  print('=====',a,len(G[a])); print('유닛이 많은 쪽이 끝내 이긴 비율',{t:f'{100*st.mean(v):.0f}%({len(v)})' for t,v in lead.items()},'| 유닛 수가 마지막으로 뒤집힌 때(경기의 %)',round(st.median(flip)))
  print('분 | 생산 이김/짐 | 생존 이김/짐'); [print('  ',k+1,mean(R[k,'생산','이김']),'/',mean(R[k,'생산','짐']),'|',mean(R[k,'생존','이김']),'/',mean(R[k,'생존','짐']),f"({len(R[k,'생산','짐'])}판)") for k in range(8) if R[k,'생산','짐']]
  for z in dict.fromkeys(k[1] for k in near): print('  2분 뒤에 나온 유닛:',z,{c:mean(near[c,z]) for c in('이김','짐')})

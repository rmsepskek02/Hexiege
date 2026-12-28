# 메인 세션 독립 확인: 생존 유닛 수 · 가까이 있는 양쪽 수 · 생존 시간 · 앞선 티어. 단순 평균(무게 없음)
import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/sudden')
from base import *
A,U,EV=load()
alive=defaultdict(list);tot=defaultdict(list);life=[];pop=[];mx=0
for m in A:
  u=U[m['matchKey']];side={x[0]:x[1] for x in u['units']};born={x[0]:x[4] for x in u['units']}
  for t,i,*_ in u['deaths']: life.append(t-born[i])
  for t,L in u['samples']:
    n={'B':0,'R':0}
    for i,p in L: n[side[i]]+=1
    if t%30==0: alive[t].extend(n.values());tot[t].append(sum(n.values()))
    mx=max(mx,sum(n.values()))
  for c in('Blue','Red'): pop.append(m['popUsed'+c]/m['popMax'+c])
for t in range(60,721,60): v=sorted(alive[t]);print(t,'팀',len(v),'중앙',st.median(v),'평균',round(st.mean(v),2),'90%',v[int(.9*len(v))],'2기이하%',round(100*sum(x<=2 for x in v)/len(v)))
print('한 화면 최대',mx,'생존시간 중앙/평균(죽은 유닛)',round(st.median(life)),round(st.mean(life)),'끝 인구 사용 중앙',round(st.median(pop),2))

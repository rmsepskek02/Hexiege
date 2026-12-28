# [주의] 이 파일의 「생산건물」 수는 틀렸다. 비행시설 · 스킬 건물과 다시 지은 것까지 셌다. 바로 센 값은 data.txt 에 있다(2026-12-28).
# 「처음엔 한 기 → 생산 건물이 늘며 대규모」가 기록에서 일어나는가. 단순 평균, 읽기만.
import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/sudden')
from base import *
A,U,EV=load()
PROD={'Garage','PrimalAltar','TrainingCamp','SporePatch','FeralAltar','FlightFacility','MagicBuilding','Gunsmith','AquaSpring','FireSpire','StoneMound'}
print('지은 건물 종류',Counter(ty for v in EV.values() for _,_,ty,_ in v if not ty.startswith('unit:')).most_common(40))
rows={}
for t in range(120,721,120):
  L=defaultdict(list)
  for m in A:
    if dur(m)<t: continue
    s=sample(m,t);p=sample(m,t-120)
    if not s: continue
    for c in('Blue','Red'):
      ev=[x for x in EV[m['matchKey']] if x[1]==c]
      nb=min(5,sum(x[2] in PROD and x[0]<=t-60 for x in ev))
      E=[x for x in ev if x[2].startswith('unit:') and t-120<x[0]<=t]
      sp=sum(COST[x[2][5:]][0] for x in E); oth=sum(x[3] for x in ev if not x[2].startswith('unit:') and t-120<x[0]<=t)
      L[nb].append((len(E)/2,(s['gold'+c]-p['gold'+c]+sp+oth)/120,s['units'+c]))
  a=[y for v in L.values() for y in v]
  print(f'~{t}초 전체 {len(a)}팀 분당생산 {st.mean(x[0] for x in a):.2f} 수입 {st.mean(x[1] for x in a):.2f} 생존 {st.mean(x[2] for x in a):.2f} 생산건물 {sum(k*len(v) for k,v in L.items())/len(a):.2f} | '+' '.join(f'[{k}채 {len(v)}팀 생산 {st.mean(x[0] for x in v):.2f} 수입 {st.mean(x[1] for x in v):.1f} 생존 {st.mean(x[2] for x in v):.1f}]' for k,v in sorted(L.items()) if len(v)>=10))
r=sorted(COST[u][0]/COST[u][1] for u in COST); print('건물 한 채를 쉬지 않고 돌리는 데 드는 골드/초',round(r[0],1),round(st.median(r),1),round(r[-1],1))

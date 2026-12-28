import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/sudden')
from base import *
A,U,EV=load()
T=[COST[x[2]][1] for m in A for x in U[m['matchKey']]['units']]; C=[COST[x[2]][0] for m in A for x in U[m['matchKey']]['units']]
print('뽑은 유닛 평균 생산 시간',round(st.mean(T),1),'초 · 평균값',round(st.mean(C)),'· 생산 건물 1채를 쉬지 않고 돌리는 골드/초',round(sum(C)/sum(T),1))
u=open('/home/user/Hexiege/Assets/_Project/Resources/Config/BuildingStatsConfig.asset').read()

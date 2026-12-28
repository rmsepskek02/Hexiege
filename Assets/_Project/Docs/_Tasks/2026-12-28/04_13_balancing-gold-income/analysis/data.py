# 기록에서 모형 입력을 뽑고, grow.py 의 '생산 건물 수'를 검산한다. 읽기만.
import sys,pickle; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/sudden')
from base import *
A,U,EV=load()
PROD={'Garage','PrimalAltar','TrainingCamp','SporePatch','FeralAltar','Gunsmith','AquaSpring','FireSpire','StoneMound'}
NOT_PROD={'FlightFacility','MagicBuilding'}  # 생산 건물이 아니다(BuildingType.cs '비생산 건물')
T=list(range(0,721,1))
import re
CAP={}
for r in ('Human','Spirit','Transcendence'):
    t=open(f'/home/user/Hexiege/Assets/_Project/Resources/Config/AIScenarioConfig_{r}.asset').read()
    for sc in re.split(r'\n  - scenarioName: ',t)[1:]:
        ls=set()
        for blk in re.split(r'\n    - actionType: ',sc)[1:]:
            if blk.startswith('2\n'): ls.add(re.search(r'targetBuildingLine: (\d+)',blk)[1])
        CAP[sc.split('\n')[0]]=len(ls)
print('전략별 생산 줄 수',dict(Counter(CAP.values())))
def cap(m,c): return CAP[m[c.lower()+'Scenario']]

# 모형 입력: 경기가 t 까지 간 팀의 평균
lines=[];other=[];othernp=[];price=[];ptime=[]
teams=[(m,c,[x for x in EV[m['matchKey']] if x[1]==c]) for m in A for c in('Blue','Red')]
for t in T:
    zz=[(m,c,ev) for m,c,ev in teams if dur(m)>=t] or teams
    z=[ev for m,c,ev in zz]
    lines.append(st.mean(min(cap(m,c),sum(x[2] in PROD and x[0]<=t-5 for x in ev)) for m,c,ev in zz))
    other.append(st.mean(sum(x[3] for x in ev if not x[2].startswith('unit:') and x[0]<=t) for ev in z))
    othernp.append(st.mean(sum(x[3] for x in ev if not x[2].startswith('unit:') and x[2] not in PROD and x[0]<=t) for ev in z))
    w=[COST[x[2][5:]] for ev in z for x in ev if x[2].startswith('unit:') and t-90<x[0]<=t+90]
    price.append(st.mean(a for a,_ in w)); ptime.append(st.mean(b for _,b in w))
obs={}
print('시각  팀  생산건물(진짜) [앞 grow.py 방식] 분당생산(직전120초) 생존')
for t in range(120,721,120):
    z=[(m,c,ev) for m,c,ev in teams if dur(m)>=t]
    real=[min(cap(m,c),sum(x[2] in PROD and x[0]<=t-60 for x in ev)) for m,c,ev in z]
    old=[min(5,sum(x[2] in PROD|NOT_PROD and x[0]<=t-60 for x in ev)) for m,c,ev in z]
    pr=[sum(x[2].startswith('unit:') and t-120<x[0]<=t for x in ev)/2 for m,c,ev in z]
    al=[sample(m,t)['units'+c] for m,c,ev in z]
    obs[t]=(st.mean(pr),st.mean(al))
    print(t,len(z),round(st.mean(real),2),round(st.mean(old),2),round(st.mean(pr),2),round(st.mean(al),2),
      '| '+' '.join(f'[{k}채 {len(v)}팀 {st.mean(v):.2f}/분]' for k in range(6) for v in[[p for p,r in zip(pr,real) if r==k]] if len(v)>=10))
pickle.dump(dict(lines=lines,other=other,othernp=othernp,price=price,ptime=ptime,obs=obs),open('data.pkl','wb'))
for t in(60,180,300,480,600,720): print(f't={t} 줄 {lines[t]:.2f} 누적 비유닛지출 {other[t]:.0f}(생산건물 제외 {othernp[t]:.0f}) 유닛값 {price[t]:.0f} 생산시간 {ptime[t]:.1f}')

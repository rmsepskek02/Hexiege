from base import *
A,U,EV=load()
PROD={'Garage','PrimalAltar','TrainingCamp','SporePatch','FeralAltar','FlightFacility','MagicBuilding','Gunsmith','AquaSpring','FireSpire','StoneMound','VehicleBay','TidalNexus','TerraForge','BlazeConduit','InfernoCore','PrimalDen','FeralDen','WarAcademy','Armory'}
for a,b in ((300,480),(480,600),(600,720)):
    spend=[];busy=[];inc=[];gap=[]
    for m in A:
        if dur(m)<b: continue
        u=U.get(m['matchKey'])
        for side,c in (('Blue','B'),('Red','R')):
            sp=[x for x in u['units'] if x[1]==c and a<x[4]<=b]
            g=sum(COST[x[2]][0] for x in sp)/(b-a)
            nb=sum(1 for t,tm,ty,_ in EV[m['matchKey']] if tm==side and ty in PROD and t<=(a+b)/2)
            nm=sum(1 for t,tm,ty,_ in EV[m['matchKey']] if tm==side and ty=='MiningPost' and t<=(a+b)/2)
            spend.append(g);inc.append(nm*3.5)
            busy.append(sum(COST[x[2]][1] for x in sp)/(b-a))
    print(f'{a}~{b}초 (끝까지 간 판의 팀 {len(spend)}): 유닛에 쓴 골드/초 사분위 {q(spend)} 평균 {st.mean(spend):.1f} | 채굴소 지은 수×3.5(수입 위쪽 값) 평균 {st.mean(inc):.1f} | 뽑은 유닛의 생산 시간 합 ÷ 구간(=쉬지 않고 돈 건물 몇 채 분량) 사분위 {q(busy)} 평균 {st.mean(busy):.2f}')
print('유닛 가격/생산 시간(건물 하나가 쉬지 않을 때 골드/초):',round(min(c/t for c,t in COST.values()),1),'~',round(max(c/t for c,t in COST.values()),1),'| 채굴소 하나 3.5')

# 지금 전투 규모(AI U + 수레124, 296판). 읽기만. 96칸 무게는 쓰지 않고 팀·표본을 그대로 센다.
import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/sudden')
from base import *
A,U,EV=load()
def cube(i):
    c,r=i%11,i//11; q=c; rr=r-(c-(c&1))//2; return q,rr,-q-rr
def dist(a,b):
    x,y=cube(a),cube(b); return max(abs(x[0]-y[0]),abs(x[1]-y[1]),abs(x[2]-y[2]))
def pct(v,p): v=sorted(v); return v[int(p*(len(v)-1))] if v else '-'
def f(v): return f'중앙 {pct(v,.5)} / 상위25% {pct(v,.75)} / 상위10% {pct(v,.9)} / 최대 {max(v) if v else "-"} (평균 {st.mean(v):.2f}, n{len(v)})'
BANDS=[(0,60),(60,180),(180,300),(300,480),(480,600),(600,720)]
PROD={'Garage','PrimalAltar','TrainingCamp','SporePatch','FeralAltar','FlightFacility','MagicBuilding','Gunsmith','AquaSpring','FireSpire','StoneMound','VehicleBay','TidalNexus','TerraForge','BlazeConduit','InfernoCore','PrimalDen','FeralDen','WarAcademy','Armory'}
rows=defaultdict(lambda:defaultdict(list)) # (band,group)->key
for m in A:
    u=U[m['matchKey']]; info={x[0]:x for x in u['units']}
    grp=['all',f"광산{m['neutralMineCount']}"]
    for t,al in u['samples']:
        if t>dur(m) or t%10: continue
        for a,b in BANDS:
            if a<=t<b: break
        else: continue
        T={'B':[],'R':[]}
        for i,tile in al: T[info[i][1]].append(tile)
        # 연결 덩어리(거리 3 이내로 이어진 것) 가운데 양 팀이 모두 있는 것
        nodes=[(tm,tl) for tm in T for tl in T[tm]]
        seen=[0]*len(nodes); best=(0,0,0); 
        for s in range(len(nodes)):
            if seen[s]: continue
            st_=[s];seen[s]=1;comp=[]
            while st_:
                k=st_.pop();comp.append(nodes[k])
                for j in range(len(nodes)):
                    if not seen[j] and dist(nodes[k][1],nodes[j][1])<=3: seen[j]=1;st_.append(j)
            nb=sum(c[0]=='B' for c in comp); nr=len(comp)-nb
            if nb and nr and len(comp)>best[0]: best=(len(comp),min(nb,nr),max(nb,nr))
        for g in grp:
            d=rows[(a,b),g]
            d['alive'].extend([len(T['B']),len(T['R'])]); d['total'].append(len(nodes))
            d['fight'].append(1 if best[0] else 0)
            if best[0]: d['fsize'].append(best[0]); d['fmin'].append(best[1])
for g in ('all','광산2','광산4'):
    print('=====',g)
    for b in BANDS:
        d=rows[b,g]
        if not d['alive']: continue
        print(f'{b[0]}~{b[1]}초')
        print('  팀당 생존 유닛  ',f(d['alive']))
        print('  화면 전체 유닛  ',f(d['total']))
        print(f"  교전 중인 순간 {100*st.mean(d['fight']):.0f}% | 가장 큰 교전의 총 유닛",f(d['fsize']) if d['fsize'] else '-')
        if d['fmin']: print(f"    그 교전에서 적은 쪽 수: 1기 {100*st.mean(x==1 for x in d['fmin']):.0f}% · 2기 {100*st.mean(x==2 for x in d['fmin']):.0f}% · 3~4기 {100*st.mean(3<=x<=4 for x in d['fmin']):.0f}% · 5기+ {100*st.mean(x>=5 for x in d['fmin']):.0f}%")
# 한 경기의 최대
mx=[];mxt=[];
for m in A:
    u=U[m['matchKey']]; info={x[0]:x for x in u['units']}
    c=[Counter(info[i][1] for i,_ in al) for t,al in u['samples'] if t<=dur(m)]
    mx+= [max([x['B'] for x in c]),max([x['R'] for x in c])]; mxt.append(max(sum(x.values()) for x in c))
print('\n경기당 팀 최대 동시 생존',f(mx)); print('경기당 화면 최대 동시 유닛',f(mxt))

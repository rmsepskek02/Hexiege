# 나가는 간격·인구·가동률·종류·티어·연구·생존 시간. 읽기만.
import sys,math; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/sudden')
from base import *
A,U,EV=load()
T2={'Assault','SpearMan','FlameSpirit','BoulderSpirit','StreamSpirit','LionKnight','RhinoBreaker','EagleArcher','BloomFairy','Tank'}
T3={'Sniper','BattleAxe','InfernoSpirit','QuakeSpirit','TorrentSpirit','BearGuard'}
PROD={'Garage','PrimalAltar','TrainingCamp','SporePatch','FeralAltar','FlightFacility','Gunsmith','AquaSpring','FireSpire','StoneMound'}
def pct(v,p): v=sorted(v); return round(v[int(p*(len(v)-1))],2) if v else '-'
ivl=defaultdict(list); typ=defaultdict(list); first=defaultdict(list); res=[];busy=defaultdict(list);nbld=defaultdict(list)
popu=[];popm=[];pu_t=defaultdict(list); teams=0; life=[];life_band=defaultdict(list); over=Counter()
for m in A:
    u=U[m['matchKey']]; ev=EV[m['matchKey']]; d=dur(m)
    deaths={x[1]:x[0] for x in u['deaths']}
    for x in u['units']:
        t0=x[4]; t1=deaths.get(x[0]); 
        rec=((t1 if t1 is not None else d)-t0, t1 is not None)
        life.append(rec)
        for a,b in((0,180),(180,420),(420,720)):
            if a<=t0<b: life_band[a].append(rec)
    for side,c in(('Blue','B'),('Red','R')):
        teams+=1
        sp=sorted(x[4] for x in u['units'] if x[1]==c)
        for a,b in zip(sp,sp[1:]):
            for lo,hi in((0,180),(180,420),(420,720)):
                if lo<=b<hi: ivl[lo].append(b-a)
        typ['all'].append(len({x[2] for x in u['units'] if x[1]==c}))
        for tier,S_ in((2,T2),(3,T3)):
            ts=[x[4] for x in u['units'] if x[1]==c and x[2] in S_]
            first[tier].append(min(ts) if ts else None)
        r=[t for t,tm,ty,_ in ev if tm==side and ty=='Research']
        rs=[t for t,tm,ty,k in ev if tm==side and ty not in PROD and ty not in('MiningPost','Research','AutoTower','MagicBuilding','HealShrine') and not ty.startswith('unit:')]
        res.append((min(r) if r else None, len([1 for t,tm,ty,k in ev if tm==side and ty=='Research'])))
        pu=m['popUsed'+side]; pm=m['popMax'+side]; popu.append(pu); popm.append(pm); over['pop>=max-1']+= pu>=pm-1
        for t0,t1 in((60,180),(180,300),(300,480),(480,600),(600,720)):
            if d<t1: continue
            mid=(t0+t1)/2
            nb=sum(1 for t,tm,ty,_ in ev if tm==side and ty in PROD and t<=mid)
            sec=sum(COST[x[2]][1] for x in u['units'] if x[1]==c and t0<x[4]<=t1)
            nbld[t0].append(nb)
            if nb: busy[t0].append(sec/(nb*(t1-t0)))
            s=sample(m,t1)
            if s:
                al=s['units'+side]; tiles=s['tiles'+side]
                bl=1+sum(1 for t,tm,ty,_ in ev if tm==side and t<=t1 and (ty in PROD or ty in('MiningPost','Research','AutoTower','MagicBuilding','HealShrine')))
                pu_t[t1].append(((al+bl)/tiles if tiles else 1, al, tiles, al+bl))
print('팀 수',teams)
for lo in(0,180,420): print(f'유닛이 나가는 간격(팀) {lo}초~ : 중앙 {pct(ivl[lo],.5)} 상위25%긴쪽 {pct(ivl[lo],.75)} 평균 {st.mean(ivl[lo]):.1f}')
print('팀당 뽑은 유닛 종류 수:',{k:round(100*v/teams) for k,v in sorted(Counter(typ['all']).items())},'%')
for t in(2,3):
    v=[x for x in first[t] if x is not None]; print(f'티어{t} 유닛이 한 번이라도 나온 팀 {100*len(v)/teams:.0f}% · 첫 시각 사분위',pct(v,.25),pct(v,.5),pct(v,.75))
v=[x for x,_ in res if x is not None]; print(f'연구 건물 지은 팀 {100*len(v)/teams:.0f}% 첫 시각 중앙 {pct(v,.5)}')
for t in(60,180,300,480,600):
    print(f'{t}초~ 구간: 생산 건물 수 평균 {st.mean(nbld[t]):.2f} · 가동률(뽑은 생산시간/건물·시간) 평균 {100*st.mean(busy[t]):.0f}% 중앙 {100*pct(busy[t],.5):.0f}%')
for t in sorted(pu_t):
    z=pu_t[t]; print(f'{t}초 인구: 사용/상한(추정, 부서진 건물 미반영) 중앙 {100*pct([a for a,_,_,_ in z],.5):.0f}% · 상한(타일) 중앙 {pct([c for _,_,c,_ in z],.5)} · 사용 중앙 {pct([d_ for *_,d_ in z],.5)} · 상한 90%+ {100*st.mean(a>=.9 for a,*_ in z):.0f}% (n{len(z)})')
print('경기 끝 popUsed 중앙',pct(popu,.5),'상위10%',pct(popu,.9),'최대',max(popu),'| popMax 중앙',pct(popm,.5),'하위10%',pct(popm,.1),'상위10%',pct(popm,.9),'| 상한에 닿은(1 이내) 팀',f"{100*over['pop>=max-1']/teams:.1f}%")
def km(L,h=600):
    L=sorted(L); n=len(L); S_=1.0; prev=0; area=0; med_=None; at=n
    for t,ev_ in L:
        tt=min(t,h); area+=S_*(tt-prev); prev=tt
        if t>h: break
        if ev_: S_*=1-1/at
        at-=1
        if med_ is None and S_<=.5: med_=t
    return f'중앙 {med_ and round(med_,1)}초 · 평균(600초 한도) {area:.0f}초 · 30초 생존 {100*surv(L,30):.0f}% · 죽은 비율 {100*st.mean(e for _,e in L):.0f}% (n{n})'
def surv(L,x):
    S_=1.0; at=len(L)
    for t,e in sorted(L):
        if t>x: break
        if e: S_*=1-1/at
        at-=1
    return S_
print('유닛 생존 시간(Kaplan-Meier, 경기 끝에 산 것은 중도절단)')
print(' 전체',km(life))
for a in(0,180,420): print(f' {a}초~ 에 태어난 것',km(life_band[a]))

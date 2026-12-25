import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun')
from stallcommon import *
from collections import Counter
D={}
for a in('old','F','FA','FL'):
    for l in('ht-1','ht-2','ht-3','ht-4'): D[a,l]=load_run(S0:='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/final',f'{a}-{l}')
for a in('old','FE','F','FL'):
    for l in('hs-1','hs-2'): D[a,l]=load_run(S0,f'{a}-{l}')
med=lambda v:round(st.median(v),1) if v else None
U=set(ULINE)
types=Counter()
def show(kind,race,scen):
  for a in ('old','F','FA','FE','FL'):
    X=[x for x in rows(D,a,kind) if side(x[1],scen,'Scenario')]
    if not X: continue
    for nm,sel in(('전체',lambda x:True),('생산0',lambda x:zero_after(x,race)),('생산있음',lambda x:not zero_after(x,race))):
        Y=[x for x in X if sel(x)]
        if not Y: continue
        sp=defaultdict(list); steps=Counter(); un=[]; lost=[]; reb=[]; surv=0
        for x in Y:
            t=side(x[1],scen,'Scenario'); d=x[1]['durationGameSec']; m=(d-180)/60
            c=Counter()
            for p in x[3].get('PAY',[]):
                if p['team']==t and p['t']>180: c[p['type']]+=p['cost']; types[p['type']]+=1
            rb=sum(0 for _ in())
            tot=sum(c.values()); n=len([q for q in made(x[2],t) if q[4]>180])
            sp['PAY'].append(tot/m); un.append(n/m)
            lost.append(sum(q['team']==t and q['kind']=='Barracks' for q in x[3].get('LOST',[])))
            reb.append(sum(q['team']==t for q in x[3].get('REBUILD',[])))
            for s in x[3].get('STEPEND',[]):
                if s['team']==t: steps[f"P{s['phase']}-{s['step']} {s['action']} {s['blocked']}"]+=1
            sp['dur'].append(d)
        print(scen,a,nm,len(Y),'승',wins(Y,race),'| 길이',med(sp['dur']),'| 180초 뒤 분당: 건설·업글·연구 지출',med(sp['PAY']),'유닛수',med(un),'| 건물파괴',sum(lost),'재건류',sum(reb),'|',steps.most_common(5))
show('ht',T,'Trans-RegenHold'); show('ht',T,'Trans-ForestExpansion'); show('ht',H,'Human-MassRush'); show('ht',H,'Human-SiegeTech'); show('hs',S,'Spirit-Expansion')
print(types.most_common(60))
print(len(rows(D,'F','ht')[0][1]['samples']), rows(D,'F','ht')[0][1]['samples'][3])

import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/forest_fix')
from load import *
c=defaultdict(set)
for arm in('old','U'):
    for g in load(arm):
        for f in g['ev']:
            if f['k']=='STEPDONE': c[f['Kind'],f['What']].add(int(f['Cost']))
print(dict(c))
# 여우 수와 승패(12-24 A)
exec(open('/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/forest_fix/a7.py').read().split("for name,ps in sets.items():")[0])
rows=[]
lossfirst=[];
for p in sets['12-24 a']:
    for m,u in rd(p):
        if 'Trans-ForestExpansion' not in(m['blueScenario'],m['redScenario']) or 'Human-SiegeTech' not in(m['blueScenario'],m['redScenario']): continue
        me='Blue' if m['blueRace']!='Human' else 'Red'; s=me[0]; dead={x[1]:x[0] for x in u['deaths']}
        fx=sum(x[1]==s and x[2]=='FoxMagician' and x[4]<=240 for x in u['units']); en=[x for x in u['units'] if x[1]!=s and x[2]=='CannonCart'][0]
        # 첫 수레가 죽는 순간 4칸 안의 내 유닛
        cd=dead.get(en[0]); near=Counter()
        if cd:
            tile=next(x[2] for x in u['deaths'] if x[1]==en[0]); snap=dict((a,b) for a,b in dict(((t,l) for t,l in u['samples'])).get(int(cd//2*2),[]))
            T={x[0]:x for x in u['units']}
            near=Counter(T[k][2] for k,v in snap.items() if T[k][1]==s and d(v,tile)<=3)
        rows.append((fx,m['winner']==me,cd,near))
for lo,hi in((0,1),(2,2),(3,9)): q=[r for r in rows if lo<=r[0]<=hi]; print('여우',lo,'~',hi,'판',len(q),'승',sum(r[1] for r in q),'수레 300초 안 죽음',sum(bool(r[2] and r[2]<=300) for r in q))
tot=Counter(); [tot.update(set(r[3])) for r in rows]; print('첫 수레가 죽을 때 3칸 안에 있던 내 유닛 종류(판 수)',dict(tot),'죽은 판',sum(bool(r[2]) for r in rows))

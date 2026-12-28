import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/sudden')
from base import *
A,U,EV=load()
P={'Garage','PrimalAltar','TrainingCamp','SporePatch','FeralAltar','Gunsmith','AquaSpring','FireSpire','StoneMound'}
D=defaultdict(Counter); ex={}
for m in A:
  for c,k in(('Blue','blueScenario'),('Red','redScenario')):
    ev=[x for x in EV[m['matchKey']] if x[1]==c and x[2] in P]
    D[m[k]][len(ev)]+=1
    if len(ev)>=4: ex.setdefault(m[k],[(x[0],x[2],x[3]) for x in ev])
for k in sorted(D): print(k,dict(sorted(D[k].items())),ex.get(k,''))

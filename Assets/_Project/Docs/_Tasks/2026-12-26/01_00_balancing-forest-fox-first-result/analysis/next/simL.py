import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/x3an')
import sim2; from sim2 import *
C1=[P('TrainingCamp',0,100,5),G(0,['Knight']),P('Garage',2,100,15),G(2,['Cart']),P('VehicleBay',2,150,15),G(2,['Tank','Cart','Tank'])]+ST[6:]
for nm,st,w in(('공성형 지금',ST,'ST'),('공성형 C1',C1,'ST'),('확장형 지금',FE,'FE')):
    for L in(0,1):
        o,c,dn=sim(st,w,1,L,300); print(nm,'라인 차례' if L else '번갈아만',{k:[round(x) for x in v] for k,v in c.items()},'건설',len(dn))

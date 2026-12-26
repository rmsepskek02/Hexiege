import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/x3an')
import sim2; from sim2 import *
V=[P('VehicleBay',2,150,15),G(2,['Tank','Cart','Tank'])]; rest=ST[6:]
R={'지금':ST,
 'C1 기사→차고→수레':[P('TrainingCamp',0,100,5),G(0,['Knight']),P('Garage',2,100,15),G(2,['Cart'])]+V+rest,
 'C2 기사→연구소→차고→수레':[P('TrainingCamp',0,100,5),G(0,['Knight']),P('Research',None,200,15),P('Garage',2,100,15),G(2,['Cart'])]+V+[x for x in rest if x[1]!='Research']}
for early in(0,1):
  for nm,st in R.items():
    b=[3.6,6.0,7.1,7.3,8.8]; sim2.INC['ST']=b; sim2.MINE['ST']=[(70,50)] if nm=='지금' or not early else [(50,50)]
    o,c,dn=sim(st,'ST',1,0,300); print('채굴소',sim2.MINE['ST'][0][0],nm,{k:[round(x) for x in v] for k,v in c.items()},dn[:6])

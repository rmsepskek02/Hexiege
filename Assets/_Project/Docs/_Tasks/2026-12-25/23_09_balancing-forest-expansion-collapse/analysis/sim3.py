import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/forest_fix')
import sim2
from sim2 import *
X3=[P('FeralAltar',1,125,5),G(1,['Fox']),P('Research',None,200,45),P('PrimalAltar',0,125,25),G(0,['Rabbit'])]+FE[7:]+[P('SporePatch',2,125,25),G(2,['Mush'])]
X4=[P('FeralAltar',1,125,5),G(1,['Fox']),P('PrimalAltar',0,125,60),G(0,['Rabbit'])]+FE[6:]+[P('SporePatch',2,125,25),G(2,['Mush'])]
for nm,st in(('지금',FE),('X2 여우→토끼 25초',X2),('X4 여우→토끼 60초',X4),('X3 여우→연구→토끼',X3)):
    for k in(.8,1.,1.2):
        base=[4.1,5.8,4.7,4.6,5.2]; sim2.INC['FE']=[x*k for x in base]
        r=[]
        for T in(60,90,120,180,240): o,c,d=sim(st,'FE',1,0,T); r.append(f'{T}:'+'+'.join(f'{a}{b}' for a,b in o.items()))
        print(nm,'수입',k,' '.join(r),'건설',d[:4])
# 수레 1대 대 여우 n기, 사거리 같음(3). lead = 수레가 먼저 쏘기 시작한 시간(초)
def duel(n,lead,hp=250,atk=108,cd=4,first=17/6):
    cart=620; h=[hp]*n; t=0; fs=[lead+first]*n; cs=4.
    while cart>0 and any(x>0 for x in h):
        nf=min([fs[i] for i in range(n) if h[i]>0]+[cs]); t=nf
        if cs<=nf+1e-9:
            i=next(i for i in range(n) if h[i]>0); h[i]-=186; cs+=4
            if h[i]<=0: continue
        for i in range(n):
            if h[i]>0 and abs(fs[i]-t)<1e-9: cart-=atk; fs[i]+=cd
    return ('이김' if cart<=0 else '짐'),round(t,1),sum(x>0 for x in h)
for lead in(0,2,4): print('수레가',lead,'초 먼저:',{n:duel(n,lead) for n in(1,2,3,4)})

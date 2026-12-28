# 팀 하나의 골드 → 건물 → 유닛 흐름(1초 단위, 평균값 흐름 모형). 입력은 data.pkl(기록).
import pickle,sys
D=pickle.load(open('data.pkl','rb'))
def mines(t):  # 채굴소 '몇 개분'(기록 goldq/g.txt, 60초 창 평균)
    for lim,v in((60,1.17),(120,1.53),(180,1.47),(240,1.52),(300,1.36),(360,1.45),(420,1.44),(480,1.64),(540,1.86),(600,1.91),(660,2.07),(9999,2.08)):
        if t<lim: return v
LIFE={'기록':((180,150),(420,135),(9999,80))}  # 생존 수를 기록에 맞춘 값(되맞춤)
def life(t,k):
    for lim,v in LIFE['기록']:
        if t<lim: return v*k
def run(v=3.5,kT=1.0,kc=1.0,mode='ai',mk=1.0,lk=1.0,start=400,base=0.0,other_k=1.0,extra=(),end=720,ramp=None,flatlife=None,fixed=None,popcap=52,cost_bld=100):
    gold=float(start); alive=0.0; nl=0; pipe={}; hist=[]
    other='other' if mode=='ai' else 'othernp'
    prev=0.0; debt=0.0; idle_until=0
    for t in range(0,end+1):
        if ramp: v=[val for st_,val in ramp if t>=st_][-1]
        gold+=mines(t)*mk*v+base if t>0 else 0
        debt+=(D[other][t]-prev)*other_k; prev=D[other][t]
        for et,ec in extra:
            if t==et: debt+=ec
        pay=min(gold,debt); gold-=pay; debt-=pay
        price=D['price'][t]*kc; T=D['ptime'][t]*kT
        if fixed is not None: nl=fixed
        elif mode=='ai': nl=D['lines'][t] if t>=5 else 0
        else:  # 더 짓는 경우: 골드가 남으면(건물값+유닛 2기 값) 생산 건물을 하나 더, 25초 간격, 최대 5
            if t>=5 and nl==0: nl=1; gold-=cost_bld
            elif t>=5 and nl<5 and t>=idle_until and gold>=cost_bld+2*price and debt<=0: nl+=1; gold-=cost_bld; idle_until=t+25
        cap=nl/T  # 초당 시작할 수 있는 유닛
        room=max(popcap-8-alive,0)
        n=min(cap,max(gold,0)/price,room)
        gold-=n*price
        a=t+int(round(T)); pipe[a]=pipe.get(a,0)+n
        born=pipe.pop(t,0)
        alive+=born-alive/(flatlife or life(t,lk))
        hist.append(dict(t=t,nl=nl,born=born,start=n,cap=cap,alive=alive,gold=gold,inc=mines(t)*mk*v+base))
    return hist
def win(h,t,w=120):
    z=h[max(t-w+1,0):t+1]
    bound=sum(x['start']>=x['cap']-1e-9 and x['cap']>0 for x in z)/len(z)
    return dict(pr=sum(x['born'] for x in z)/len(z)*60,alive=h[t]['alive'],nl=h[t]['nl'],gold=h[t]['gold'],bound=bound,inc=sum(x['inc'] for x in z)/len(z))

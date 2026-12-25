# 돈과 순서만 계산하는 단순 모형. 싸움 · 파괴 · 칸 부족은 없다. 수입 곡선은 240판에서 잰 값(채굴소 값은 따로 뺀다).
from collections import Counter
C=dict(Rabbit=(115,7.5),Fox=(150,7.5),Mush=(310,18),Eagle=(260,18),Rhino=(330,25),Bloom=(250,24),Cart=(250,25),Knight=(130,7.5),Tank=(400,30),Spear=(250,15),Pist=(130,7.5))
P=lambda n,l,c,d:('pay',n,l,c,d)
G=lambda l,pat,d=5:('pat',l,pat,0,d)
FE=[P('PrimalAltar',0,125,5),G(0,['Rabbit']),P('SporePatch',2,125,25),G(2,['Mush']),P('FeralAltar',1,125,15),G(1,['Fox']),P('Research',None,200,15),P('연구',None,160,10),P('Magic',None,200,25),P('HealShrine',None,100,25),P('PrimalDen',0,150,15),G(0,['Rhino','Rabbit'])]
# X1: 버섯 건물을 뒤로(12-24의 A)  X2: 거기에 여우 건물을 맨 처음으로, 토끼 건물을 그다음 자리로
X1=FE[:2]+[P('FeralAltar',1,125,15),G(1,['Fox'])]+FE[6:]+[P('SporePatch',2,125,25),G(2,['Mush'])]
X2=[P('FeralAltar',1,125,5),G(1,['Fox']),P('PrimalAltar',0,125,25),G(0,['Rabbit'])]+FE[6:]+[P('SporePatch',2,125,25),G(2,['Mush'])]
ST=[P('Garage',2,100,5),G(2,['Cart']),P('TrainingCamp',0,100,15),G(0,['Knight']),P('VehicleBay',2,150,15),G(2,['Tank','Cart','Tank']),P('Research',None,200,15),P('연구',None,80,10),P('Flight',None,200,25),P('WarAcademy',0,150,25),G(0,['Spear','Knight']),P('연구2',None,120,15),P('Gunsmith',1,100,20),G(1,['Pist'])]
INC={'FE':[4.1,5.8,4.7,4.6,5.2],'ST':[3.6,6.0,7.1,7.3,8.8]}; MINE={'FE':[(50,100),(110,100)],'ST':[(70,50)]}
def sim(steps,who,U,L,end=300):
    gold=400.;i=0;tm=0.;turn=False;lines={};order=[];out=Counter();cnt={};done=[];blk=rel=0.;retry=0;last={};n=0;mines=list(MINE[who])
    dt=.5;t=0.
    def head(l): return lines[l]['pat'][lines[l]['k']%len(lines[l]['pat'])]
    while t<end:
        t+=dt; gold+=INC[who][min(4,int(t//60))]*dt
        if mines and t>=mines[0][0] and gold>=mines[0][1]: gold-=mines.pop(0)[1]
        # 생산 진행
        for l in order:
            q=lines[l]
            if q['cur'] is None and q['pend']: q['cur']=[q['pend'].pop(0),0.]
            if q['cur']:
                q['cur'][1]+=dt
                if q['cur'][1]>=C[q['cur'][0]][1]: out[q['cur'][0]]+=1; cnt.setdefault(q['cur'][0],[]).append(t); q['cur']=None
        def enq(l,seed=False):
            nonlocal gold,turn,n
            q=lines[l]
            if q['pend']: return False
            if L and not seed:
                fr=[x for x in order if not lines[x]['pend']]; tl=min(fr,key=lambda x:last.get(x,0))
                if tl!=l: return False
            if L and seed and any(last.get(x,0)<last.get(l,0) and not lines[x]['pend'] for x in order): return False
            h=C[head(l)][0]
            if h>=200 and gold<h: return False
            for off in range(len(q['pat'])):
                u=q['pat'][(q['k']+off)%len(q['pat'])]; c=C[u][0]
                if not(U and turn) and i<len(steps) and tm>=steps[i][4] and steps[i][0]=='pay' and gold<steps[i][3]+c: continue
                if not L and c<200 and rel<=0 and any(C[head(x)][0]>=200 and gold<C[head(x)][0] for x in order): continue
                if gold<c: continue
                gold-=c; q['pend'].append(u); q['k']+=off+1; turn=False; n+=1; last[l]=n; return True
            return False
        if i<len(steps):
            s=steps[i]; tm+=dt
            if tm>=s[4]:
                if s[0]=='pat':
                    l=s[1]
                    if l in lines: lines[l]['pat']=s[2]; lines[l]['k']=0
                    else: lines[l]=dict(pat=s[2],k=0,pend=[],cur=None); order.append(l)
                    enq(l,True); i+=1; tm=0
                elif not(U and turn and any(not lines[x]['pend'] for x in order)) and gold>=s[3]:
                    gold-=s[3]; done.append((round(t),s[1])); i+=1; tm=0; turn=True
        retry+=dt
        if retry>=2:
            retry=0
            for l in (sorted(order,key=lambda x:last.get(x,0)) if L else order): enq(l)
        un=any(C[head(x)][0]>=200 and gold<C[head(x)][0] for x in order)
        if rel>0:
            rel-=dt
            if rel<=0: blk=0
        elif not un: blk=0
        else:
            blk+=dt
            if blk>=20: rel=5
    return out,cnt,done
if __name__=='__main__':
    for nm,st,who in(('확장형 지금 순서',FE,'FE'),('확장형 버섯 뒤로',X1,'FE'),('확장형 여우 먼저+버섯 뒤로',X2,'FE'),('공성형',ST,'ST')):
        for rn,U,L in(('번갈아(지금 기준)',1,0),('번갈아+라인 차례',1,1)):
            r=[]
            for T in(120,180,240,300): o,c,d=sim(st,who,U,L,T); r.append(f'{T}초 '+' '.join(f'{k}{v}' for k,v in o.items()))
            print(f'{nm:16s} | {rn:12s} |',' / '.join(r),'| 300초까지 건설',len(d),d[:5])

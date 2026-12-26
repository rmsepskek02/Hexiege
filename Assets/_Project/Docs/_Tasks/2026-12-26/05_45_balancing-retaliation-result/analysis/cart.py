# 핵심 두 대진에서 인간 수레와 약한 종족 유닛이 얼마나 살았나 (유닛 기록만 사용)
import sys
src=open(sys.argv[0].replace('cart.py','recount.py')).read().split("print('판 필드'")[0]; exec(src)
for weak in('Transcendence','Spirit'):
    for a in D:
        n=k=0;life=[];kills=Counter();tot=0;both=Counter();by300=0
        for m,u,ev in D[a]['core']:
            if weak not in(m['blueRace'],m['redRace']):continue
            me=('Blue' if m['blueRace']==weak else 'Red')
            dead={x[1]:x[0] for x in u['deaths']}
            for x in u['units']:
                if x[1]!=me[0] and x[2]=='CannonCart':
                    n+=1; k+=x[0] in dead; by300+=dead.get(x[0],1e9)<=300
            for f in ev:
                if f['k']=='RETDEATH' and f['Team']==me: tot+=1; kills[f['KillerType']]+=1
        print(weak,a,'수레 나옴',n,'잡힘',k,'300초 안',by300,'| 약한 쪽 죽음 기록(RETDEATH)',tot,kills.most_common(4))

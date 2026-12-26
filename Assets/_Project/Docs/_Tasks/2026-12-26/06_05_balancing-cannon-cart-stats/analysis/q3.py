# Q3. 수레와의 만남의 모양: 사거리에 들어온 시각, 죽기까지, 처치 간격, 동시에 사거리에 있던 수, 먼저 수레를 친 유닛
import sys,pickle,statistics as st;from collections import Counter
from load import dist
G=pickle.load(open(sys.argv[1]+'/U.pkl','rb'))
for weak in('Transcendence','Spirit'):
    gaps=[];expo=[];conc=Counter();tg=Counter();never=0;tot=0;dd=Counter();dc=Counter()
    cartd=[]
    for g in G:
        m=g['m']
        if g['kind']!='core' or weak not in(m['blueRace'],m['redRace']):continue
        h='B' if m['blueRace']=='Human' else 'R';U=g['units']
        for c in [u for u in U.values() if u['type']=='CannonCart' and u['team']==h]:
            vic=sorted((v for v in U.values() if v['k'] and v['k'][0]==c['id'] and v['team']!=h),key=lambda v:v['dead'])
            for a,b in zip(vic,vic[1:]): gaps.append(b['dead']-a['dead'])
            for v in vic:
                t0=None
                for t in sorted(v['pos']):
                    if t in c['pos'] and dist(v['pos'][t],c['pos'][t])<=3: t0=t;break
                if t0 is None: never+=1
                else: expo.append(v['dead']-t0)
                tg[v['k'][3][0]+('cart' if v['k'][3]=='U%d'%c['id'] else '')]+=1
                if v['dtile'] is not None:
                    dd[dist(v['dtile'],g['castle'][h])]+=1
                    tt=int(v['dead']//2*2)
                    if tt in c['pos']: dc[dist(v['dtile'],c['pos'][tt])]+=1
            for t,p in c['pos'].items():
                n=sum(1 for v in U.values() if v['team']!=h and t in v['pos'] and dist(v['pos'][t],p)<=3)
                if n: conc[min(n,4)]+=1
    q=lambda a:(round(st.quantiles(a,n=4)[0],1),round(st.median(a),1),round(st.quantiles(a,n=4)[2],1))
    print(weak,'처치 간격 사분위(초)',q(gaps),'간격 4초±0.2 비율',round(sum(abs(x-4)<.2 or abs(x-8)<.2 or abs(x-12)<.3 for x in gaps)/len(gaps),2),Counter(round(x) for x in gaps).most_common(8))
    print('  사거리 진입→죽음 사분위',q(expo),'진입 기록 없음',never)
    print('  죽을 때 대상',dict(tg),' 인간 성까지 거리',sorted(dd.items()),' 수레까지 거리',sorted(dc.items()))
    s=sum(conc.values());print('  수레 사거리(3칸) 안 약한 유닛 수(있을 때의 표본 비율)',{k:f'{100*v/s:.0f}%' for k,v in sorted(conc.items())})

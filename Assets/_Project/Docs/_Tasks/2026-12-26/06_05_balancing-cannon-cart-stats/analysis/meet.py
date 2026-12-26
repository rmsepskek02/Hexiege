# Q12. 만남 단위 결과: 수레 3칸 안에 약한 유닛이 있던 끊김 없는 구간(8초 넘게 비면 새 만남)마다 함께 있던 최대 수, 죽은 수, 수레가 죽었는가
import sys,pickle
from load import dist
from collections import defaultdict
G=pickle.load(open(sys.argv[1]+'/U.pkl','rb'))
for w in('Transcendence','Spirit'):
    R=defaultdict(lambda:[0,0,0,0])
    for g in G:
        if g['kind']!='core' or w not in(g['m']['blueRace'],g['m']['redRace']):continue
        h='B' if g['m']['blueRace']=='Human' else 'R';U=g['units']
        c=next(u for u in U.values() if u['type']=='CannonCart' and u['team']==h)
        eps=[];last=-99
        for t in sorted(c['pos']):
            near={i for i,v in U.items() if v['team']!=h and t in v['pos'] and dist(v['pos'][t],c['pos'][t])<=3}
            if not near: continue
            if t-last>8: eps.append(dict(a=t,n=0,ids=set()))
            e=eps[-1];e['n']=max(e['n'],len(near));e['ids']|=near;e['b']=t;last=t
        for e in eps:
            x=R[min(e['n'],3)];x[0]+=1;x[1]+=len(e['ids']);x[2]+=sum(1 for i in e['ids'] if U[i]['k'] and U[i]['k'][0]==c['id']);x[3]+=c['dead'] is not None and e['a']<=c['dead']<=e['b']+10
    print(w)
    for k,v in sorted(R.items()): print(f'  동시에 최대 {k}{"기 이상" if k==3 else "기"}: 만남 {v[0]}회, 들어온 약한 유닛 {v[1]}기, 그중 수레에 죽음 {v[2]} ({100*v[2]/v[1]:.0f}%), 수레가 그때 잡힘 {v[3]}회')

# Q2. 지킴(교차) 96판에서 인간 전략별 승률, 수레 유무 / 핵심 외 대진
import sys,pickle;from collections import defaultdict
for arm in('U','UR'):
    G=pickle.load(open(sys.argv[1]+f'/{arm}.pkl','rb'))
    r=defaultdict(lambda:[0,0,0,0,0]);
    for g in G:
        if g['kind']!='cross': continue
        m=g['m']
        if 'Human' not in(m['blueRace'],m['redRace']): continue
        h='blue' if m['blueRace']=='Human' else 'red';o='red' if h=='blue' else 'blue'
        cart=any(u['type']=='CannonCart' and u['team']==h[0].upper() for u in g['units'].values())
        for key in(m[h+'Scenario'], '수레 나온 판' if cart else '수레 없는 판', ('SiegeTech' if 'SiegeTech' in m[h+'Scenario'] else '그 밖 3전략')+' vs '+m[o+'Race']):
            x=r[key];x[0]+=m['winner'].lower()==h;x[1]+=1;x[2]+=m['durationGameSec']<300;x[3]+=m['durationGameSec']>=600;x[4]+=m['endReason']!='CastleDestroyed'
    print(arm)
    for k,v in sorted(r.items()):print(f'  {k:28s} 인간승 {v[0]}/{v[1]} ({100*v[0]/v[1]:.0f}%)  300초미만 {v[2]} 600초이상 {v[3]} 강제 {v[4]}')

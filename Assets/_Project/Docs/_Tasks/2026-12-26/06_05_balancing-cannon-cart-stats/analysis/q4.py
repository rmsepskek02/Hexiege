# Q4. 약한 종족 성을 누가 깨나: 수레가 적 성에서 몇 칸에 오래 섰는지, 성 체력 감소와의 관계
import sys,pickle,statistics as st;from collections import Counter
from load import dist
G=pickle.load(open(sys.argv[1]+'/U.pkl','rb'))
stay=Counter();rows=[]
for g in G:
    m=g['m']
    if g['kind']!='core':continue
    h='Blue' if m['blueRace']=='Human' else 'Red';e='Red' if h=='Blue' else 'Blue';U=g['units']
    ec=g['castle'][e[0]]
    cart=[u for u in U.values() if u['type']=='CannonCart' and u['team']==h[0]][0]
    ts=sorted(cart['pos'])
    for a,b in zip(ts,ts[1:]):
        if cart['pos'][a]==cart['pos'][b]: stay[min(dist(cart['pos'][a],ec),8)]+=1
    # 정지 상태로 성 4칸 안
    at=[t for a,t in zip(ts,ts[1:]) if cart['pos'][a]==cart['pos'][t] and dist(cart['pos'][t],ec)<=4]
    sm=m['samples'];drop=24000-m['castleHp'+e]
    first=next((s['t'] for s in sm if s['castleHp'+e]<24000),None)
    rows.append((2*len(at)*93,drop,at[0] if at else None,first,cart['dead'],g['T'],m['winner']==h))
print('수레가 멈춰 선 곳의 적 성 거리(표본 수)',sorted(stay.items()))
won=[r for r in rows if r[6] and r[1]>=23999]
print('인간이 성을 깨고 이긴 판',len(won),'수레 멈춤(성 4칸 안) 시간×93 / 24000: 중앙',round(st.median(min(r[0],24000)/24000 for r in won),2),'사분위',[round(x,2) for x in st.quantiles([r[0]/24000 for r in won],n=4)])
print('성 4칸 안에 수레가 처음 선 시각 중앙',st.median(r[2] for r in won if r[2]), ' 적 성이 처음 깎인 시각(60초 표본) 중앙',st.median(r[3] for r in won if r[3]),' 종료 중앙',st.median(r[5] for r in won))

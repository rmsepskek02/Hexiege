# 약한 전략: 질 때 상대 성에 남은 체력 · 만든 유닛 · 상위 유닛 도달
from common import *
ALL=D['UCcore']+D['UCguard']+D['Uref']+D['Ucross_old']
for s in sorted({scen(g,x) for g in ALL for x in('Blue','Red')}):
    X=[(g,'Blue' if scen(g,'Blue')==s else 'Red') for g in ALL if s in(scen(g,'Blue'),scen(g,'Red'))]
    o=lambda x:'Red' if x=='Blue' else 'Blue'
    lose=[(g,x) for g,x in X if wside(g)==o(x)]
    hp=[g['m']['castleHp'+o(x)] for g,x in lose]
    made=Counter();
    for g,x in X: made.update(g['m']['producedByType'+x])
    tot=sum(made.values())
    print(f'{s:24s} 패 {len(lose):3d}/{len(X):3d} 질 때 상대 성 잔량 중앙 {st.median(hp):6.0f} (100%인 판 {100*sum(h>=23900 for h in hp)/len(hp):.0f}%) 판당 유닛 {tot/len(X):.1f}',{k:round(100*v/tot) for k,v in made.most_common(4)})

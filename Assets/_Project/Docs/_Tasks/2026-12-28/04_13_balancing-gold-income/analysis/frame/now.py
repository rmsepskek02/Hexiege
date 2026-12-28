# 지금 값의 '재미 지표'(AI U + 수레124, 296판). 읽기만.
import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/sudden')
from base import *
A,U,EV=load()
med=st.median
first=[min(x[4] for x in U[m['matchKey']]['units'] if x[1]==c) for m in A for c in 'BR' if any(x[1]==c for x in U[m['matchKey']]['units'])]
print('첫 유닛(팀) 중앙',round(med(first),1),'초')
print('역전 A(중간에 땅 앞선 쪽 패) %.0f%% · B(5칸+ 열세 승) %.0f%%'%tuple(100*st.mean(bool(m.get(k)) for m in A) for k in('reversalA','reversalB')))
# 끌리는 시간: 승자가 (땅, 성 체력%) 둘 다 앞선 상태가 끝까지 이어진 첫 표본부터 끝까지
drag=[];frac=[]
for m in A:
    w=m['winner']
    if w not in('Blue','Red'): continue
    l='Red' if w=='Blue' else 'Blue'; d=dur(m); start=d
    for s in reversed([s for s in m['samples'] if s['t']<=d]):
        ah=s['tiles'+w]>s['tiles'+l] and s['castleHp'+w]>=s['castleHp'+l]
        if not ah: break
        start=s['t']
    drag.append(d-start); frac.append((d-start)/d)
print('결과가 안 뒤집힌 채 흐른 시간(60초 표본) 중앙',round(med(drag)),'초 · 경기의',round(100*med(frac)),'%')
ty=Counter(x[2] for v in U.values() for x in v['units']); n=sum(ty.values())
print('유닛 종류 전체',len(ty),'· 비중 2% 이상',sum(v/n>=.02 for v in ty.values()))
for nm in(2,4):
    for t in(60,240,420,600):
        al=[sample(m,t)['units'+c] for m in A if m['neutralMineCount']==nm and dur(m)>=t for c in('Blue','Red')]
        print(f'광산{nm} {t}초 생존 {st.mean(al):.1f}',end=' | ')
    print()
# 성 피해 속도: 파괴된 성의 첫 피해~파괴 시간
x=[]
for m in A:
    for c in('Blue','Red'):
        if m['castleHp'+c]<=0:
            ss=[s for s in m['samples'] if s['castleHp'+c]>=24000]
            x.append(dur(m)-(ss[-1]['t'] if ss else 0))
print('부서진 성: 마지막으로 멀쩡했던 표본부터 파괴까지 중앙',round(med(x)),'초 (n',len(x),')')

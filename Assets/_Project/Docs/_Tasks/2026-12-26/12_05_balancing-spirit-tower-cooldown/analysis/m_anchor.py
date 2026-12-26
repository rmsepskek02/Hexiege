# 모형 되맞추기: U→UC 실측(수레 -33%)의 승률 변화를 로지스틱 이동으로 적합 → 묶음끼리 서로 맞히는지 → 타워에 옮겨 쓸 때의 범위
import math
from common import *
from stats import U
L=lambda p:math.log(p/(1-p));I=lambda x:1/(1+math.exp(-x))
def opp(X,s='Human-SiegeTech'): 
    return sum(wside(g) is not None and scen(g,wside(g))!=s for g in X),len(X)
def share(X,s,killer):
    """s 쪽이 죽인 상대 유닛(골드) 가운데 killer(수레 · 타워) 몫"""
    a=b=0
    for g in X:
        side='Blue' if scen(g,'Blue')==s else 'Red'
        for e in g['ev'].get('RETDEATH',[]):
            if e['Team']==side: continue
            v=U[e['Type']]['goldCost'];b+=v
            if (killer=='타워' and e['KillerType']=='-' and e['Writer']=='Other') or e['KillerType']==killer: a+=v
    return a/b
FE,SE='Trans-ForestExpansion','Spirit-Expansion'
sets={'핵심 초월':lambda a:[g for g in D[a+'core'] if FE in(scen(g,'Blue'),scen(g,'Red'))],'핵심 정령':lambda a:[g for g in D[a+'core'] if SE in(scen(g,'Blue'),scen(g,'Red'))],'지킴':lambda a:D[a+'guard']}
d={}
for k,f in sets.items():
    (a,n),(b,_)=opp(f('U')),opp(f('UC'));d[k]=(a,b,n,L(b/n)-L(a/n),share(f('U'),'Human-SiegeTech','CannonCart'))
    print(f'{k}: 상대 승 {a} → {b} /{n}  로짓 이동 {d[k][3]:.2f}  U 에서 수레 처치 몫 {d[k][4]:.2f}')
print('-- 한 묶음의 이동으로 다른 묶음 맞히기')
for k in d:
    for j in d:
        if j!=k:
            a,b,n,_,_=d[j];print(f'  {k}로 맞춤 → {j}: 예측 {n*I(L(a/n)+d[k][3]):.0f}, 실제 {b}')
beta=[v[3]/math.log(186/124) for v in d.values()];sh=st.mean(v[4] for v in d.values())
print('beta(처치력 1 log 당 로짓):',[round(x,1) for x in beta],'수레 처치 몫 평균',round(sh,2))
AR=D['UCcore']+D['UCguard']+D['Uref']+D['Ucross_old']
for s in('Spirit-TowerElite','Human-TowerEconomy'):
    X=[g for g in AR if s in(scen(g,'Blue'),scen(g,'Red')) and race(g,'Blue')!=race(g,'Red')]
    side=lambda g:'Blue' if scen(g,'Blue')==s else 'Red'
    p=sum(wside(g)==side(g) for g in X)/len(X);ts=share(X,s,'타워')
    print(f'{s}: 승 {p:.2f} (n={len(X)}) 타워 처치 몫 {ts:.2f}')
    for cd in(6,6.25,7):
        dl=math.log(cd/5)
        for lab,sc_ in(('몫 보정 없음',1),('처치 몫 비례',ts/sh)):
            r=[I(L(p)-b*dl*sc_) for b in(min(beta),max(beta))]
            print(f'   주기 5→{cd} {lab}: 승률 {100*min(r):.0f} ~ {100*max(r):.0f}%')

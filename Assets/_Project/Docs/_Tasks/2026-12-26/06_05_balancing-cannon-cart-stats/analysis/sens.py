# Q9. 민감도(수레 아닌 인간 유닛의 성 공격이 1.5배·2배일 때) + 지킴 교차 96판에의 영향 + 전체 분포
import sys,statistics as st
sys.argv=[sys.argv[0],sys.argv[1]]
from model import *
CAND=[('B 150',150),('C 124',124),('D 110',110),('E 93',93)]
def newT(g,a,others):
    f=a/186;d=castle(g,f,atk=a,others=others)[0]-castle(g,1,others=others)[0]
    return min(720,max(g['T'],g['T']+d))
def won(g): return g['m'][g['m']['winner'].lower()+'Race']=='Human' and g['m']['endReason']=='CastleDestroyed'
for w in('Transcendence','Spirit'):
    for o in(1,1.5,2):
        print(w,'그 밖 유닛 ×%g:'%o,' / '.join(f"{n} 300초 미만 {sum((newT(g,a,o) if won(g) else g['T'])<300 for g in core(w))}" for n,a in CAND))
X=[g for g in G if g['kind']=='cross']
def scen(g,h): return g['m'][('blue' if g['m']['blueRace']=='Human' else 'red')+'Scenario']
S=[g for g in X if 'Human-SiegeTech' in(g['m']['blueScenario'],g['m']['redScenario'])]
def dist_(T,forced):
    n=len(T);return f'300초 미만 {sum(t<300 for t in T)} ({100*sum(t<300 for t in T)/n:.0f}%) · 300~600 {sum(300<=t<600 for t in T)} ({100*sum(300<=t<600 for t in T)/n:.0f}%) · 600↑ {sum(t>=600 for t in T)} ({100*sum(t>=600 for t in T)/n:.0f}%) · 중앙 {st.median(T):.0f}'
print('교차 96 현재:',dist_([g['T'] for g in X],0),'강제',sum(g['m']['endReason']!='CastleDestroyed' for g in X))
for n,a in CAND:
    T=[newT(g,a,1) if g in S and won(g) else g['T'] for g in X]
    flips=0
    for g in S:
        if not won(g): continue
        h='Blue' if g['m']['blueRace']=='Human' else 'Red';sm=g['m']['samples'];old=next((s for s in reversed(sm) if s['t']<=g['T']-90),sm[0])
        r=max(0,(old['castleHp'+h]-g['m']['castleHp'+h])/(g['T']-old['t']))
        flips+=(24000-g['m']['castleHp'+h])+r*(newT(g,a,1)-g['T'])>=24000
    print(f'  {n}: {dist_(T,0)} · SiegeTech 16판 중 늘어난 시간에 인간 성이 먼저 깨질 판(추정) {flips} · SiegeTech 300초 미만 {sum(newT(g,a,1)<300 for g in S)} (현재 {sum(g["T"]<300 for g in S)})')
# SiegeTech 지킴: 인간 성 남은 체력, 길이
print('교차 SiegeTech 16판: 인간 성 남은 체력 중앙',st.median(g['m']['castleHp'+('Blue' if g['m']['blueRace']=='Human' else 'Red')] for g in S),'/24000, 길이 중앙',st.median(g['T'] for g in S))
for w in('Transcendence','Spirit'):
    C=core(w);r=[g['m']['castleHp'+('Blue' if g['m']['blueRace']=='Human' else 'Red')] for g in C]
    print(w,'핵심 인간 성 남은 체력 사분위',st.quantiles(r,n=4))

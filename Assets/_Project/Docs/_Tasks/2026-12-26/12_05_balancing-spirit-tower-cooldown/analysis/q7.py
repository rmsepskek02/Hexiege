# Q1-d 타워와 긴 판 · 600초 이후 유닛이 어디에 있나
from common import *
ALL=D['UCcore']+D['UCguard']+D['Uref']
def towers(g): return sum(g['m'][f'buildingsPlacedByType{s}'].get('AutoTower',0) for s in('Blue','Red'))
TS={'Human-TowerEconomy','Spirit-TowerElite'}
for nm,f in(('타워 전략 있음',lambda g:{scen(g,'Blue'),scen(g,'Red')}&TS),('타워 전략 없음',lambda g:not({scen(g,'Blue'),scen(g,'Red')}&TS))):
    for dn,X in(('296',ALL),('old96',D['Ucross_old'])):
        Y=[g for g in X if f(g)];n=len(Y)
        print(f'{nm:14s} {dn:6s} n={n} >=600 {100*sum(dur(g)>=600 for g in Y)/n:.1f}% 강제 {100*sum(map(forced,Y))/n:.1f}% 타워/판 {st.mean(map(towers,Y)):.2f}')
C=cells('UC');tot=sum(w for _,w in C)
for nm,p in(('타워 전략 포함 칸',lambda g:{scen(g,'Blue'),scen(g,'Red')}&TS),):
    w=sum(w for g,w in C if p(g));print(nm,f'무게 {w}/{tot:.0f}; >=600 기여 {sum(w for g,w in C if p(g) and dur(g)>=600)/tot*100:.1f}%p, 강제 기여 {sum(w for g,w in C if p(g) and forced(g))/tot*100:.1f}%p; 나머지 칸만: ',fmt(goals([(g,w) for g,w in C if not p(g)])))
# 600초 이후 적 성 4칸 안 유닛
X=[g for g in ALL if forced(g)]
r=[]
for g in X:
    info={x[0]:x for x in g['u']['units']};cas=g['u']['castles'];ts=[(t,L) for t,L in g['u']['samples'] if t>600]
    near={'B':0,'R':0};alive=[]
    for t,L in ts:
        alive.append(len(L))
        for i,tile in L:
            s=info[i][1];e=cas[1 if s=='B' else 0]
            if dist(tile,e)<=4: near[s]+=1
    r.append((st.mean(alive),max(near.values())/len(ts),min(near.values())/len(ts)))
print('강제 판 600초 뒤: 필드 유닛 평균(양팀 합) 중앙',round(st.median(x[0] for x in r),1),'적 성 4칸 안 유닛 수 평균(많은 팀) 중앙',round(st.median(x[1] for x in r),2),'(적은 팀)',round(st.median(x[2] for x in r),2))
# 긴 판에서 누가 생산 못 하나: 끝 시점 생산건물 수
pb={'TrainingCamp','Gunsmith','Garage','FireSpire','AquaSpring','StoneMound','PrimalAltar','FeralAltar','SporePatch'}
z=Counter()
for g in ALL:
    if not forced(g): continue
    for s in('Blue','Red'):
        o=g['m'][f'popUsed{s}'];z['pop 가득' if o>=g['m'][f'popMax{s}'] else 'pop 여유']+=1
print(z)

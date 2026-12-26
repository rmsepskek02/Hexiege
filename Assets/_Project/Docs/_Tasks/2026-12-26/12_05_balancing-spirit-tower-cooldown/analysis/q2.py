# Q1-b 긴 판(>=600)은 왜 안 끝났나. 60초 표본 · 유닛 2초 위치 · UNITENQ(유닛 주문)
from common import *
MX=24000
ALL=D['UCcore']+D['UCguard']+D['Uref']
L=[g for g in ALL if dur(g)>=600];M=[g for g in ALL if 300<=dur(g)<600]
q=lambda X:[round(x) for x in st.quantiles(X,n=4)] if len(X)>1 else X
def smp(g,t):
    s=[x for x in g['m']['samples'] if x['t']<=t+1]
    return s[-1]
def enemyb(g,side): return g['u']['castles'][1 if side=='B' else 0]
def near(g,r):
    """팀별: 적 성 r칸 안에 유닛이 있었던 마지막 시각, 처음 시각, 누적 유닛-초"""
    team={x[0]:x[1] for x in g['u']['units']}
    first={'B':None,'R':None};last={'B':0,'R':0};acc={'B':0,'R':0};byt=defaultdict(lambda:{'B':0,'R':0})
    for t,Ls in g['u']['samples']:
        for i,tile in Ls:
            s=team[i]
            if dist(tile,enemyb(g,s))<=r:
                if first[s] is None:first[s]=t
                last[s]=t;acc[s]+=2;byt[int(t//60)][s]+=2
    return first,last,acc,byt
def hp(g,s,t=None):
    if t is None: return g['m']['castleHp'+s]
    return smp(g,t)['castleHp'+s]
print('긴 판',len(L),'강제',sum(map(forced,L)),'끝난 이유',Counter(g['m']['endReason'] for g in L))
for nm,X in(('긴 판(>=600)',L),('보통 판(300~600)',M)):
    print('=====',nm,len(X))
    for t in(300,600):
        Y=[g for g in X if dur(g)>=t]
        if not Y: continue
        lo=[min(hp(g,'Blue',t),hp(g,'Red',t))/MX*100 for g in Y];hi=[max(hp(g,'Blue',t),hp(g,'Red',t))/MX*100 for g in Y]
        print(f' t={t} n={len(Y)} 더 깎인 성 % 사분위{q(lo)} 덜 깎인 성 %{q(hi)}  양쪽 100% {sum(min(hp(g,"Blue",t),hp(g,"Red",t))>=MX for g in Y)}')
        print(f'        타일비 큰쪽 % {q([100*max(smp(g,t)["tilesBlue"],smp(g,t)["tilesRed"])/g["m"]["totalTiles"] for g in Y])}  유닛수 양쪽 합 {q([smp(g,t)["unitsBlue"]+smp(g,t)["unitsRed"] for g in Y])}  골드 많은쪽 {q([max(smp(g,t)["goldBlue"],smp(g,t)["goldRed"]) for g in Y])}')
# 긴 판 분류
def classify(g,at=600):
    hb,hr=hp(g,'Blue'),hp(g,'Red')
    end=dur(g)
    lo=min(hb,hr)/MX
    first,last,acc,byt=near(g,4)
    if first['B'] is None and first['R'] is None: return 'A 서로 성에 못 닿음'
    if lo>=0.75: return 'B 닿지만 거의 못 깎음(양 성 75%+)'
    if lo>=0.5: return 'C 25~50% 깎음'
    if lo>0: return 'D 한쪽 절반 넘게 깎고도 못 끝냄'
    return 'E 늦게라도 성 파괴(600~720)'
C=Counter(classify(g) for g in L);print('분류',sorted(C.items()))
for k in sorted(C):
    X=[g for g in L if classify(g)==k]
    print(' ',k,len(X),'강제',sum(map(forced,X)),Counter(scen(g,s) for g in X for s in('Blue','Red')).most_common(4))
F=[g for g in L if forced(g)]
print('== 강제 판정',len(F),Counter(g['m']['endReason'] for g in F))
def lead(g,key):
    return g['m'][key+'Blue'],g['m'][key+'Red']
for key in('castleHp','finalTiles','finalUnits','finalGold','popUsed','popMax'):
    print(' ',key,'이긴쪽 사분위',q([g['m'][key+(wside(g) or 'Blue')] for g in F]),'진쪽',q([g['m'][key+('Red' if wside(g)=='Blue' else 'Blue')] for g in F]))
print(' 이긴 쪽 타일 % ',q([100*g['m']['finalTiles'+wside(g)]/g['m']['totalTiles'] for g in F if wside(g)]),'70% 도달',sum(max(g['m']['finalTilesBlue'],g['m']['finalTilesRed'])>=.7*g['m']['totalTiles'] for g in F))
print(' 타일 60% 이상 간 판',sum(max(g['m']['finalTilesBlue'],g['m']['finalTilesRed'])>=.6*g['m']['totalTiles'] for g in F))
print(' 타일 승자 = 성HP 우세자',sum((g['m']['castleHpBlue']>g['m']['castleHpRed'])==(wside(g)=='Blue') for g in F if wside(g) and g['m']['castleHpBlue']!=g['m']['castleHpRed']),'/',sum(1 for g in F if g['m']['castleHpBlue']!=g['m']['castleHpRed']))
# 600~720 구간에 무슨 일이: 성 피해 · 타일 변화 · 생산
print('== 600초 이후(긴 판)')
d=[];dt=[];prod=[];nop=0;ndmg=0
for g in L:
    a=smp(g,600);e=g['m'];sp=dur(g)-600
    if sp<30: continue
    d.append((a['castleHpBlue']-e['castleHpBlue']+a['castleHpRed']-e['castleHpRed'])/sp)
    ndmg+=(a['castleHpBlue']==e['castleHpBlue'] and a['castleHpRed']==e['castleHpRed'])
    dt.append((max(e['finalTilesBlue'],e['finalTilesRed'])-max(a['tilesBlue'],a['tilesRed']))/e['totalTiles']*100)
print(' 양 성 초당 피해 합 사분위',q(d),'성 피해 0 인 판',ndmg,'/',len(d),' 선두 타일 %p 변화',q(dt))

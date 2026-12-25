import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/forest_fix')
from load import *
# ForestExpansion U: 짧은 판과 긴 판의 차이, 맵/광산, 이긴 판, 짝(old) 대비
U=[g for g in load('U') if g['sc']=='Trans-ForestExpansion']; O={g['u']['matchKey']+g['b']:g for g in load('old') if g['sc']=='Trans-ForestExpansion'}
def val(g,t,k): 
    return next((s[k+g['me']] for s in g['m']['samples'] if s['t']==t),None)
def feat(g):
    c=g['me'][0]; pa=[float(f['T']) for f in g['ev'] if f['k']=='LOST' and f['Team']==g['me']]
    return dict(mines=sum(f['k']=='STEPDONE' and f['Team']==g['me'] and f['What']=='MiningPost' and float(f['T'])<=180 for f in g['ev']),
      lost1=pa[0] if pa else 999, lostn=sum(x<=240 for x in pa), units=sum(x[1]==c and 60<x[4]<=240 for x in g['u']['units']), op=sum(x[1]!=c and x[4]<=120 for x in g['u']['units']), c180=val(g,180,'castleHp'))
for nm,sel in(('300초 미만',lambda g:g['dur']<300),('300초 이상 짐',lambda g:g['dur']>=300 and not g['win']),('이김',lambda g:g['win'])):
    Q=[g for g in U if sel(g)]; fs=[feat(g) for g in Q]
    print(nm,len(Q),{k:round(st.mean(f[k] for f in fs),1) for k in fs[0]},'광산',Counter(g['m']['neutralMineCount'] for g in Q),'진영',Counter(g['me'] for g in Q))
print('짝 길이차(U-old) 중앙',st.median(g['dur']-O[g['u']['matchKey']+g['b']]['dur'] for g in U),'U가 짧은 판',sum(g['dur']<O[g['u']['matchKey']+g['b']]['dur'] for g in U))
# 토끼가 하나씩 나가는 까닭: 60초 뒤 유닛 등록 사이 간격, 유닛 차례 중 고른 라인
gap=[];first=[]
for g in U:
    e=[float(f['T']) for f in g['ev'] if f['k']=='UNITENQ' and f['Team']==g['me'] and float(f['T'])<=300]; l=[t for t in e if t>40]
    first.append(l[0] if l else 999); gap+=[b-a for a,b in zip(l,l[1:])]
print('4번째 유닛 등록 시각 중앙',st.median(first),'그 뒤 등록 간격 중앙',round(st.median(gap),1))
# 60~180초 돈 쓴 곳 평균
for nm,G in(('U',U),('old',list(O.values()))):
    c=Counter()
    for g in G:
        for f in g['ev']:
            if f.get('Team')!=g['me'] or not 35<float(f.get('T',0))<=180: continue
            if f['k']=='STEPDONE': c[f['Kind']+':'+f['What']]+=int(f['Cost'])
            if f['k']=='UNITENQ': c['unit:'+f['Type']]+=COST[f['Type']]
    print(nm,'35~180초 판당 지출',{k:round(v/40) for k,v in c.most_common(12)})
# 채굴소 수 추정: 수입/3.5
# 첫 유닛 3기가 상대 성에 준 피해
print('60초 상대 성 피해 중앙',st.median(24000-next(s['castleHp'+g['op']] for s in g['m']['samples'] if s['t']==60) for g in U))
# 첫 수레가 없을 때와 비교: 같은 토끼 오프닝 대 MassRush
R=[g for g in load('U') if g['sc']=='Trans-RegenHold']
print('RegenHold(MassRush 상대) 60/120초 상대 성 피해',[st.median(24000-next(s['castleHp'+g['op']] for s in g['m']['samples'] if s['t']==t) for g in R) for t in(60,120,180)])
print('랠리/도착: ForestExpansion 첫 토끼가 상대 성 2칸 안 도착한 판', end=' ')
# 단순 계산: 수레 한 대 vs 근접 n기(동시에 덤빔)
import math
for name,hp,atk,cd,spd,cost in(('토끼',250,65,2,2,115),('여우(사거리3)',250,108,4,.5,150),('버섯(사거리2)',500,72,3,1,310),('잔물결',380,69,3,1,115)):
    print('\n ',name,'수레 포탄 몇 발에 죽나',math.ceil(hp/186),'한 기 잡는 데',4*math.ceil(hp/186),'초 / 수레를 잡는 데 필요한 타격',math.ceil(620/atk),end='')
print()

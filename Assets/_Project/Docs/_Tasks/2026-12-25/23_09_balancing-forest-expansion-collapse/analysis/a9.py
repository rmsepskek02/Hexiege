# 문서 담당이 더한 확인: 비싼 유닛(버섯 · 전차)이 언제 나왔나. 경기 길이가 다르므로 판 · 분으로 나눈다.
import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/forest_fix')
from load import *
for arm in('old','U'):
    G=[g for g in load(arm) if g['osc']=='Human-SiegeTech']
    for name,sel,side,ty in(('ForestExpansion 버섯','Trans-ForestExpansion','me','MushroomBomber'),('ForestExpansion 토끼','Trans-ForestExpansion','me','RabbitTrickster'),('SiegeTech 전차(두 대진)',None,'op','Tank'),('SiegeTech 근접기사(두 대진)',None,'op','LittleKnight'),('SiegeTech 권총병(두 대진)',None,'op','Pistoleer')):
        Q=[g for g in G if sel in(None,g['sc'])]; r=[]
        for a,b in((0,180),(180,240),(240,360),(360,900)):
            n=sum(x[1]==g[side][0] and x[2]==ty and a<x[4]<=b for g in Q for x in g['u']['units']); m=sum(max(0,min(b,g['dur'])-a) for g in Q)/60
            r.append(f'{a}~{b}초 {n}기({n/m:.2f}/판·분)')
        print(arm,name,'판',len(Q),' | '.join(r))
# 버섯이 나온 시각에 살아 있던 생산 라인: SporePatch 를 잃었는지
for arm in('old','U'):
    G=[g for g in load(arm) if g['sc']=='Trans-ForestExpansion']
    print(arm,'버섯이 한 기라도 나온 판',sum(any(x[2]=='MushroomBomber' for x in g['u']['units']) for g in G),'/',len(G),'| 여우가 나온 판',sum(any(x[2]=='FoxMagician' for x in g['u']['units']) for g in G),
     '| LOST 종류',dict(Counter(f['Type'] for g in G for f in g['ev'] if f['k']=='LOST' and f['Team']==g['me'])))
# 첫 수레 260초(가장 이른 판) 확인용: 수레가 300초 안에 죽은 판, 상대 승
U=[g for g in load('U') if g['osc']=='Human-SiegeTech']; print('U SiegeTech 승',sum(g['m']['winner']==g['op'] for g in U),'/',len(U))

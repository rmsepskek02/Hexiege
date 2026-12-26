# 자연 비교: 같은 「토끼 3기 시작」이 상대 첫 유닛에 따라 어떻게 됐나 (16_03 U, 40판씩)
import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/forest')
import load as L; L.F=L.F.replace("stallrun/final","stallrun/round3/final"); from load import *; import statistics as st
for arm in('old','U'):
  for sc in('Trans-ForestExpansion','Trans-RegenHold','Spirit-Expansion'):
    G=[g for g in L.load(arm) if g['sc']==sc]; n=0; cs=[]
    for g in G:
        dead={x[1]:x[0] for x in g['u']['deaths']}; mine=sorted((x for x in g['u']['units'] if x[1]==g['me'][0]),key=lambda x:x[4])[:3]
        n+=all(dead.get(x[0],999)<75 for x in mine); cs.append(24000-next(s['castleHp'+g['op']] for s in g['m']['samples'] if s['t']==180))
    print(arm,sc,'상대',G[0]['osc'],'첫 3기 75초 안 전멸',n,'/40 · 180초까지 상대 성 피해',round(st.median(cs)),'· 승',sum(g['win'] for g in G),'· 중앙 길이',round(st.median(g['dur'] for g in G)),'· <300',sum(g['dur']<300 for g in G))

# 문서 정리 때 한 대조: 초월 RegenHold 의 「180초 이후 생산 0」 판을 세고 경기가 끝난 때의 골드를 본다.
# 기준은 유닛이 나온 시각(t > 180). 생산을 시작한 시각으로 세면 2차 기준만 13 → 14판이 된다.
import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/cause')
from lib import *
def row(L): return f'{len(L)}판 {sum(a[2] for a in L)}승, 최종 골드 중앙 {st.median(a[3] for a in L) if L else "-"}'
for s in('s2A','s2base','s1A','s1base','def'):
    r=[]
    for g in load(s,HT):
        x=g.by('Trans-RegenHold'); up=[i for i,q in enumerate(x.steps) if q[0]=='Upgr' and q[1]=='PrimalDen'][0]
        r.append((any(u['t']>180 for u in x.units),any(u['t']-UPT[u['type']]>180 for u in x.units),x.win,g.j['finalGold'+('Blue' if x.c=='B' else 'Red')],x.last<up,x.last))
    print(f'## {s} n={len(r)}')
    print('  180초 이후 나온 유닛 0  :',row([a for a in r if not a[0]]),'| 나머지',row([a for a in r if a[0]]))
    print('  180초 이후 시작한 생산 0:',row([a for a in r if not a[1]]))
    print('  업그레이드 단계 앞 정지 :',row([a for a in r if a[4]]),'| 그중 180초 이후 생산 0:',sum(1 for a in r if a[4] and not a[0]))
    print('  생산 0 이지만 정지 아님 (최종 골드, 마지막 단계 번호):',[(a[3],a[5]) for a in r if not a[0] and not a[4]])
for s in('s2A','def'):
    G=load(s,HS); print(s,'180초까지 죽은 유닛',{n:sum(1 for g in G for u in g.by(n).units if u['dead'] is not None and u['dead']<=180) for n in('Spirit-Expansion','Human-SiegeTech')})

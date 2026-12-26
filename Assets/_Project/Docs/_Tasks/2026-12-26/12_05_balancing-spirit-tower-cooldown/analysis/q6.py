# Q2 정령은 어떻게 이기나: 끝난 이유 · 길이 · 스킬/타워 처치 · 유닛 골드 교환비
from common import *
from stats import U
ALL=D['UCcore']+D['UCguard']+D['Uref']
T={'B':'Blue','R':'Red'}
for nm,X in(('참고 80(U)',D['Uref']),('UC 296',ALL),('옛 교차96(U)',D['Ucross_old'])):
    print('=====',nm)
    for r in('Human','Spirit','Transcendence'):
        G=[g for g in X if r in(race(g,'Blue'),race(g,'Red')) and race(g,'Blue')!=race(g,'Red')]
        W=[g for g in G if wside(g) and race(g,wside(g))==r]
        ex=Counter();n=0;sp=Counter();kills=Counter()
        for g in G:
            s='Blue' if race(g,'Blue')==r else 'Red';n+=1
            for e in g['ev'].get('RETDEATH',[]):
                enemy = e['Team']!=s
                cat='타워' if e['KillerType']=='-' and e['Writer']=='Other' else '스킬' if e['Writer']=='Skill' else '지속피해' if e['KillerType']=='-' else '유닛'
                kills[cat,'잡음' if enemy else '죽음']+=U[e['Type']]['goldCost']
        print(f"{r:13s} 승 {len(W)}/{len(G)} 이긴 판: 길이 중앙 {st.median(map(dur,W)):.0f}s 강제 {sum(map(forced,W))} 300미만 {sum(dur(g)<300 for g in W)}  잡은골드/죽은골드 {sum(v for k,v in kills.items() if k[1]=='잡음')/sum(v for k,v in kills.items() if k[1]=='죽음'):.2f}",
              ' 판당 잡은 골드',{k[0]:round(v/n) for k,v in kills.items() if k[1]=='잡음'})

# TowerElite 는 무엇으로 이기고 왜 길어지나: 타워 수, 끝난 방식, 싼 유닛 생산
import re
exec(re.split(r"\nprint\(len",open('/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/cartres/v.py').read())[0])
def rows(ms,s):
    for m in ms:
        for x,y in(('Blue','Red'),('Red','Blue')):
            if m[x.lower()+'Scenario']==s:
                yield dict(tw=m['buildingsPlacedByType'+x].get('AutoTower',0),win=m['winner']==x,fc=m['endReason'].startswith('Forced'),T=m['durationGameSec'],p=m['producedByType'+x],n=m['produced'+x],opp=m[y.lower()+'Scenario'],hp=m['castleHp'+x],ohp=m['castleHp'+y],ti=m['finalTiles'+x],oti=m['finalTiles'+y])
for s in('Spirit-TowerElite','Human-TowerEconomy','Spirit-Expansion','Spirit-ElementalRush','Spirit-AreaAttrition','Human-MassRush'):
    r=[a for ms in(base,old) for a in rows(ms,s)]; print('==',s,len(r))
    print('  승',sum(a['win'] for a in r),'그중 강제승',sum(a['win'] and a['fc'] for a in r),'강제 전체',sum(a['fc'] for a in r),'600+',sum(a['T']>=600 for a in r),'강제승 때 내 성<상대 성',sum(a['win'] and a['fc'] and a['hp']<a['ohp'] for a in r))
    for t in sorted({a['tw'] for a in r}):
        q=[a for a in r if a['tw']==t]; print('   타워',t,'판',len(q),'승',sum(a['win'] for a in q),'강제',sum(a['fc'] for a in q),'중앙길이',round(st.median(a['T'] for a in q)))
    c=Counter()
    for a in r:c.update(a['p'])
    print('   분당 생산 %.2f'%(sum(a['n'] for a in r)/sum(a['T'] for a in r)*60),{k:round(v/len(r),1) for k,v in c.most_common(6)})

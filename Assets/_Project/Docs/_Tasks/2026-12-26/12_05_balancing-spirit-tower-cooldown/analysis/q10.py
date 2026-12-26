# 두 타워 전략의 승률을 함께 옮겼을 때의 96칸 종족 승률(산술)
from common import *
C=cells('UC')
T={'Spirit-TowerElite','Human-TowerEconomy'}
def rate(s):
    Y=[(g,w) for g,w in C if s in(scen(g,'Blue'),scen(g,'Red')) and race(g,'Blue')!=race(g,'Red')]
    return sum(w for g,w in Y if scen(g,wside(g))==s)/sum(w for _,w in Y)
def joint(ns,nh):
    cs,ch=rate('Spirit-TowerElite'),rate('Human-TowerEconomy')
    o={r:[0,0] for r in('Human','Spirit','Transcendence')}
    for g,w in C:
        if race(g,'Blue')==race(g,'Red'):continue
        pb=1.0 if wside(g)=='Blue' else 0.0
        for s,new,cur in(('Spirit-TowerElite',ns,cs),('Human-TowerEconomy',nh,ch)):
            for side in('Blue','Red'):
                if scen(g,side)==s:
                    p=pb if side=='Blue' else 1-pb
                    p=p*new/cur if new<cur else p
                    pb=p if side=='Blue' else 1-p
        for side,p in(('Blue',pb),('Red',1-pb)):
            o[race(g,side)][0]+=w*p;o[race(g,side)][1]+=w
    return {r[:5]:round(100*a/b,1) for r,(a,b) in o.items()}
print('지금',rate('Spirit-TowerElite'),rate('Human-TowerEconomy'))
for ns,nh,lab in((.60,.625,'정령 타워만(75→60)'),(.50,.625,'정령 타워만(75→50)'),(.42,.625,'정령 타워만(75→42)'),(.60,.55,'둘 다 약한 효과'),(.50,.50,'둘 다 중간'),(.42,.40,'둘 다 센 효과')):
    print(lab,joint(ns,nh))

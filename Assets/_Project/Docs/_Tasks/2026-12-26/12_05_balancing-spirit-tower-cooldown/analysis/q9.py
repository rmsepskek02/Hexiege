# 96칸에서 타워 전략 두 개의 몫, 그리고 「타워 전략 칸의 결과가 X% 만큼 보통 전략처럼 바뀌면」의 산술(조건부 · 예측 아님)
from common import *
C=cells('UC');tot=sum(w for _,w in C)
for s in('Spirit-TowerElite','Human-TowerEconomy'):
    Y=[(g,w) for g,w in C if s in(scen(g,'Blue'),scen(g,'Red'))];W=sum(w for _,w in Y)
    print(s,'무게',W,'>=600 몫 %.1f%%p 강제 몫 %.1f%%p'%(sum(w for g,w in Y if dur(g)>=600)/tot*100,sum(w for g,w in Y if forced(g))/tot*100),fmt(goals(Y)))
print('둘 다 낀 칸 무게',sum(w for g,w in C if {scen(g,'Blue'),scen(g,'Red')}=={'Spirit-TowerElite','Human-TowerEconomy'}))
def shift(s,newwr):
    """s 가 낀 비-동족 칸의 승패 무게를 s 승률 newwr 이 되게 옮겼을 때의 종족 승률"""
    Y=[(g,w) for g,w in C if s in(scen(g,'Blue'),scen(g,'Red'))]
    side=lambda g:'Blue' if scen(g,'Blue')==s else 'Red'
    cur=sum(w for g,w in Y if wside(g)==side(g))/sum(w for _,w in Y)
    o={r:[0,0] for r in('Human','Spirit','Transcendence')}
    for g,w in C:
        if race(g,'Blue')==race(g,'Red'):continue
        for x in('Blue','Red'):
            p=1.0 if wside(g)==x else 0.0
            if s in(scen(g,'Blue'),scen(g,'Red')):
                me=side(g);pm=1.0 if wside(g)==me else 0.0
                pm=pm*newwr/cur if newwr<cur else pm
                p=pm if x==me else 1-pm
            o[race(g,x)][0]+=w*p;o[race(g,x)][1]+=w
    return cur,{r:round(100*a/b,1) for r,(a,b) in o.items()}
for s in('Spirit-TowerElite','Human-TowerEconomy'):
    for n in(.65,.55,.45):
        cur,o=shift(s,n);print(f'{s} 승률 {100*cur:.0f} → {100*n:.0f}:',o)

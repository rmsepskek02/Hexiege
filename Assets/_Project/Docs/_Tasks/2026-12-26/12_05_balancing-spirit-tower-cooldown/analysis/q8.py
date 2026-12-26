# 타워: 언제 몇 개, 무엇을 잡나, 타워 수에 따른 길이(300초 전에 지은 타워 수 — 길이가 타워를 늘리는 역방향을 뺌)
from common import *
from stats import U
ALL=D['UCcore']+D['UCguard']+D['Uref']+D['Ucross_old']
for s,o in(('Human-TowerEconomy',None),('Spirit-TowerElite',None)):
    X=[g for g in ALL if s in(scen(g,'Blue'),scen(g,'Red'))]
    T=[];vg=[];cnt=Counter();where=Counter()
    for g in X:
        side='Blue' if scen(g,'Blue')==s else 'Red'
        tb=[float(e['T']) for e in g['ev'].get('PAY',[]) if e['Type']=='AutoTower' and e['Team']==side and e['ok']]
        T+=tb
        ds=[e for e in g['ev'].get('RETDEATH',[]) if e['KillerType']=='-' and e['Writer']=='Other' and e['Team']!=side]
        vg.append(sum(U[e['Type']]['goldCost'] for e in ds))
        cnt[min(sum(t<300 for t in tb),3)]+=1
        info={x[1]:x[2] for x in g['u']['deaths']};cas=g['u']['castles'];own=cas[0 if side=='Blue' else 1]
        for e in ds:
            t=info.get(int(e['Unit']))
            if t is not None: where['자기성 4칸 안' if dist(t,own)<=4 else '자기성 5~7' if dist(t,own)<=7 else '더 멂']+=1
    print(s,len(X),'타워 지은 시각 중앙',round(st.median(T)) if T else None,'판당 타워',round(len(T)/len(X),2),'타워 처치 골드/판 중앙',round(st.median(vg)),'평균',round(st.mean(vg)),'잡은 곳',dict(where),'300초 전 타워수 분포',dict(cnt))
    for k in sorted(cnt):
        Y=[g for g in X if min(sum(float(e['T'])<300 for e in g['ev'].get('PAY',[]) if e['Type']=='AutoTower' and e['Team']==('Blue' if scen(g,'Blue')==s else 'Red')),3)==k and dur(g)>=300]
        if Y:print(f'   300초 전 타워 {k} (300초 넘긴 판 {len(Y)}): >=600 {100*sum(dur(g)>=600 for g in Y)/len(Y):.0f}% 강제 {100*sum(map(forced,Y))/len(Y):.0f}% 그 전략 승 {100*sum(wside(g)==('Blue' if scen(g,'Blue')==s else 'Red') for g in Y)/len(Y):.0f}%')

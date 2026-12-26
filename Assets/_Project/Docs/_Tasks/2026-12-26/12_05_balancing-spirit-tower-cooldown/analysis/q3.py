# Q1-c 긴 판의 골드 쓰임 · 유닛 생산 · 유닛 수명 · 죽는 곳. 시간 창별
from common import *
from stats import U
ALL=D['UCcore']+D['UCguard']+D['Uref']
W=[(0,120),(120,300),(300,600),(600,720)]
KN={'Mine':'채굴소','Place':'건물','Rebuild':'다시짓기','Restore':'다시짓기','Upgrade':'단계올림','Research':'연구','Lab':'연구','DeferredResearch':'연구'}
for nm,X in(('보통 판(300~600)',[g for g in ALL if 300<=dur(g)<600]),('긴 판(>=600)',[g for g in ALL if dur(g)>=600])):
    print('=====',nm,len(X))
    for a,b in W:
        sec=0;sp_=Counter();enq=0;death=0;lost=0
        for g in X:
            d=dur(g)
            if d<=a: continue
            end=min(b,d);sec+=(end-a)*2
            inw=lambda e:a<=float(e['T'])<end
            for e in g['ev'].get('STEPDONE',[]):
                if inw(e): sp_[KN[e['Kind']]]+=int(e['Cost'])
            for e in g['ev'].get('UNITENQ',[]):
                if inw(e): enq+=1;sp_['유닛']+=U[e['Type']]['goldCost']
            death+=sum(map(inw,g['ev'].get('RETDEATH',[])));lost+=sum(map(inw,g['ev'].get('LOST',[])))
        if not sec: continue
        tot=sum(sp_.values())
        print(f' {a}~{b}s 팀·분당: 지출 {tot/sec*60:.0f}g',{k:round(v/sec*60) for k,v in sp_.most_common()},f'| 유닛 주문 {enq/sec*60:.2f} 유닛 죽음 {death/sec*60:.2f} 건물 손실 {lost/sec*60:.2f}')
    life=[];where=Counter()
    for g in X:
        cas=g['u']['castles'];info={x[0]:x for x in g['u']['units']}
        for t,i,tile in g['u']['deaths']:
            x=info[i];life.append(t-x[4]);own=cas[0 if x[1]=='B' else 1];en=cas[1 if x[1]=='B' else 0]
            de,do=dist(tile,en),dist(tile,own)
            where['적성4칸안' if de<=4 else '자기성4칸안' if do<=4 else '중간(적쪽)' if de<do else '중간(자기쪽)']+=1
    print(' 유닛 수명(태어남→죽음) 사분위',[round(v) for v in st.quantiles(life,n=4)],'죽는 곳 %',{k:round(100*v/sum(where.values())) for k,v in where.items()})
    ev=[e for g in X for e in g['ev'].get('RETDEATH',[])]
    print(' 처치자 비중 %: 타워/무명',round(100*sum(e['KillerType']=='-' and e['Writer']=='Other' for e in ev)/len(ev),1),'스킬',round(100*sum(e['Writer']=='Skill' for e in ev)/len(ev),1))
    print(' 타워 건설/판',round(st.mean(sum(g['m'][f'buildingsPlacedByType{s}'].get('AutoTower',0) for s in('Blue','Red')) for g in X),2))
    st_=[e for g in X for e in g['ev'].get('STEPSTALL',[])]
    print(' AI 멈춤 기록(팀당): GoldSec 중앙',st.median(float(e['GoldSec']) for e in st_),'NoTile',st.median(float(e['NoTileSec']) for e in st_),'Other',st.median(float(e['OtherSec']) for e in st_))
    ut=[e for g in X for e in g['ev'].get('UNITTURN',[])]
    print(' 유닛 주문 없이 지난 가장 긴 시간(팀당) 사분위',[round(v) for v in st.quantiles([float(e['LongestSec']) for e in ut],n=4)],'60초 넘는 팀 %',round(100*sum(float(e['LongestSec'])>60 for e in ut)/len(ut),1))

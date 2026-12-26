# 반격 한 번 한 번의 결과를 핵심 두 대진에서 약한 종족 쪽만 모아 본다
import sys,statistics as st
sys.argv=[sys.argv[0],sys.argv[1]]
import io,contextlib
src=open(sys.argv[0].replace('why.py','recount.py')).read().split("print('판 필드'")[0]; exec(src)
from collections import Counter,defaultdict
m0=D['U']['core'][0][0]; print([k for k in m0 if 'gold' in k.lower() or 'spent' in k.lower() or 'produced' in k.lower()])
for weak in('Transcendence','Spirit'):
    for who in('약한','인간'):
        R=[];death=Counter();alone=[]
        for m,u,ev in D['UR']['core']:
            if weak not in(m['blueRace'],m['redRace']):continue
            me='Blue' if m['blueRace']==weak else 'Red'
            t=me if who=='약한' else('Red' if me=='Blue' else 'Blue')
            dead={x[1]:x[0] for x in u['deaths']}
            for f in ev:
                if f['k']=='RETEND' and f['Team']==t:
                    R.append(f); T=float(f['T'])
                    alone.append(sum(x[1]==t[0] and x[4]<=T-.01<=dead.get(x[0],1e9) for x in u['units']))
        by=defaultdict(list)
        for f in R:by[(f['Type'],f['FoeType'])].append(f)
        n=len(R);print('==',weak,who,'반격',n,dict(Counter(f['Reason'] for f in R)),'평균 준피해',round(st.mean(float(f['Damage']) for f in R)),'초',round(st.mean(float(f['Sec']) for f in R),1),'그때 살아 있던 자기편',Counter(alone).most_common(5))
        for k,v in sorted(by.items(),key=lambda z:-len(z[1]))[:6]: print('  ',k,len(v),dict(Counter(f['Reason'] for f in v)),'준피해',round(st.mean(float(f['Damage']) for f in v)))
    for a in D:
        p=Counter();q=Counter();n=0
        for m,u,ev in D[a]['core']:
            if weak not in(m['blueRace'],m['redRace']):continue
            me=('Blue' if m['blueRace']==weak else 'Red')[0]
            for x in u['units']:(p if x[1]==me else q)[x[2]]+=1
        print('  생산',a,'약한',p.most_common(5),'인간',q.most_common(5))

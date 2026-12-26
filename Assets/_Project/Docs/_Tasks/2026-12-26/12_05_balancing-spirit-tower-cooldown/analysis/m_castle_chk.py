# 성 체력 재생의 보간 점검: 60초 표본 대신 120초 표본만 주고 가운데 값을 맞히는지(직선 대 DPS 가중)
from common import *
import m_castle as mc
err={'lin':[],'dps':[]}
for g in D['UCcore']+D['UCguard']+D['Uref']:
    for side in('Blue','Red'):
        C0=mc.coarse(g,side);W=mc._weights(g,side)
        for (t0,d0),(tm,dm),(t1,d1) in zip(C0,C0[1:],C0[2:]):
            if d1-d0<1000: continue
            ts=[t for t in W if t0<t<=t1];tot=sum(W[t] for t in ts)
            err['lin'].append(abs(d0+(d1-d0)*(tm-t0)/(t1-t0)-dm))
            if tot: err['dps'].append(abs(d0+(d1-d0)*sum(W[t] for t in ts if t<=tm)/tot-dm))
            else: err['dps'].append(err['lin'][-1])
for k,v in err.items(): print(k,'n',len(v),'오차 중앙',round(st.median(v)),'평균',round(st.mean(v)))

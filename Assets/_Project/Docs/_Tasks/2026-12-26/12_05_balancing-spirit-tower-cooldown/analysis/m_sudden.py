# 후보: 서든데스부터 성이 받는 피해 ×k (코드 변경). 기록 재생 — 600초 전은 그대로라 300초 미만은 안 바뀐다
from common import *
import m_castle as mc
def late(pts,T0,k):
    d0=None;out=[];prev=(0,0)
    for t,d in pts:
        if t<=T0: out.append((t,d))
        else:
            if d0 is None:
                p0,p1=prev,(t,d);d0=p0[1]+(p1[1]-p0[1])*(T0-p0[0])/(p1[0]-p0[0]) if p1[0]>p0[0] else p1[1];out.append((T0,d0))
            out.append((t,d0+k*(d-d0)))
        prev=(t,d)
    return out
C=cells('UC')
for T0 in(600,480):
    for k in(2,3,5):
        mc.CURVE=lambda g,side:late(mc.fine(g,side),T0,k)
        X=mc.run({r:24000 for r in mc.RACES},'dps',C)
        fl=sum(w for (a,w),(b,_) in zip(X,C) if wside(a)!=wside(b))
        print(f'T0={T0} k={k}',fmt(goals(X)),f'승자 바뀜 {fl:.1f}/96')
# 조합: 성 22800 + 서든데스 배수
for k in(2,3):
    mc.CURVE=lambda g,side:late(mc.fine(g,side),600,k)
    X=mc.run({r:22800 for r in mc.RACES},'dps',C);print(f'성 22800 + 600초 ×{k}',fmt(goals(X)))
F=[g for g,_ in C if forced(g)]
# 강제 판정 판: 마지막 120초에 더 깎인 성에 들어간 피해
def dmg(g,side,a,b):
    pts=mc.fine(g,side)
    f=lambda x:max([d for t,d in pts if t<=x]+[0])
    return f(b)-f(a)
rem=[];rate=[]
for g in D['UCcore']+D['UCguard']+D['Uref']:
    if not forced(g): continue
    s=min(('Blue','Red'),key=lambda s:g['m']['castleHp'+s])
    rem.append(g['m']['castleHp'+s]);rate.append(dmg(g,s,600,720))
print('강제 판: 더 깎인 성의 남은 체력 사분위',[round(x) for x in st.quantiles(rem,n=4)],'600~720 에 그 성에 들어간 피해',[round(x) for x in st.quantiles(rate,n=4)], 'n',len(rem))

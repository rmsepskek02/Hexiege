# [철회된 안의 근거] 채굴 10만 · 생산 시간 2배 · 시간에 따라 오르는 수입을 견준 앞 원고의 계산이다. 지금 계산은 frame/ 에 있다(2026-12-28).
from model import *
R1=[(0,8),(180,11),(360,15)]; R3=[(0,10),(180,13),(360,18)]
print('채굴10만(시간x1), 더 짓는 경우 1.5·4·7·10분')
h=run(v=10,mode='more'); print([ (round(w['nl']),round(w['pr'],1),round(w['alive'])) for w in(win(h,t,60) for t in(90,240,420,600))])
for n,kw in(('상승8/11/15 x2',dict(ramp=R1,kT=2)),('상승10/13/18 x2',dict(ramp=R3,kT=2))):
    print(n,'생존 폭(x0.6/1/1.5)',[ (t//60,[round(run(mode='more',lk=k,**kw)[t]['alive']) for k in(.6,1,1.5)]) for t in(180,420,600)])

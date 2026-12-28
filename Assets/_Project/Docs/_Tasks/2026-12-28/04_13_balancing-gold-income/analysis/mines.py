# [철회된 안의 근거] 채굴 10만 · 생산 시간 2배 · 시간에 따라 오르는 수입을 견준 앞 원고의 계산이다. 지금 계산은 frame/ 에 있다(2026-12-28).
# 메인 세션 확인: 수입이 저절로 오르지 않아도, 채굴소가 늘고(전투가 유지돼 땅을 지키면) 생존 시간이 짧아지지 않으면 자라는가
import sys; sys.path.insert(0,'.')
import model
from model import *
rec=model.mines
g=lambda a,b:(lambda t:a+(b-a)*min(max((t-60)/540,0),1))
for nm,mf in(('기록 1.2→2.1',rec),('1.2→3.0',g(1.2,3.0)),('1.2→4.0',g(1.2,4.0))):
  model.mines=mf
  for n,kw in(('지금',{}),('고정10 x2',dict(v=10,kT=2)),('고정12 x2',dict(v=12,kT=2)),('상승 x2',dict(ramp=[(0,8),(180,11),(360,15)],kT=2))):
    for life_n,e in(('생존시간 기록맞춤',{}),('100초 일정',dict(flatlife=100))):
      h=run(mode='more',**kw,**e); print(nm,'|',n,'|',life_n,'|',' · '.join(f"{w['nl']:.0f}채/{w['pr']:.1f}/{w['alive']:.0f}기" for w in(win(h,t,60) for t in(90,240,420,600))))

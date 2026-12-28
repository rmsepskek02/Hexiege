# [철회된 안의 근거] 채굴 10만 · 생산 시간 2배 · 시간에 따라 오르는 수입을 견준 앞 원고의 계산이다. 지금 계산은 frame/ 에 있다(2026-12-28).
# 손잡이별 수입 · 살 수 있는 유닛 · 생존 수(어림). 채굴소 '몇 개분'은 기록(goldq/g.txt)의 실제 값.
import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/sudden')
from base import *
A,U,EV=load()
rc=[k for v in EV.values() for t,tm,ty,k in v if ty=='Research']
print('연구 1회 값 사분위',q(rc),' 건물·연구 총 지불/팀 중앙',st.median(sum(k for t,tm,ty,k in EV[m['matchKey']] if tm==s and not ty.startswith('unit')) for m in A for s in('Blue','Red')))
me={60:1.17,180:1.47,300:1.36,480:1.64,600:1.91}   # 채굴소 몇 개분(직전 60초 평균)
other={60:3.7,180:2.2,300:2.0,480:1.0,600:0.7}     # 건물·연구 지출/초(기록). 수입이 늘면 달라질 수 있음
price={60:130,180:135,300:140,480:150,600:158}
arms={'지금 3.5':lambda t:(3.5,0),'대안 7':lambda t:(7,0),'추천 10':lambda t:(10,0),'대안 7+기본4':lambda t:(7,4),'참고 14':lambda t:(14,0),'참고 시간형(~180초 6, 이후 12)':lambda t:(6 if t<=180 else 12,0)}
for n,f in arms.items():
    print('==',n)
    for t in me:
        m,b=f(t); I=me[t]*m+b
        r=max(I-other[t],0)/price[t]*60
        print(f'  {t:>3}초 수입 {I:5.1f}/초 · 건물·연구를 지금만큼 쓰면 분당 유닛 {r:4.1f} · 살아 있는 수 어림 {r*60/60:4.1f}(60초 삶) ~ {r*90/60:4.1f}(90) ~ {r*140/60:4.1f}(140) | 250골드 모으기 {250/I:4.0f}초 | 채굴소 0개면 {b}/초')
print('\n성 24,000 을 때리는 유닛 수별 걸리는 시간(초). 방어·죽음 무시')
for n in(1,4,8,12,18): print(f' {n:>2}기: 초당 20 피해씩 {24000/(20*n):4.0f} · 초당 40 피해씩 {24000/(40*n):4.0f}')

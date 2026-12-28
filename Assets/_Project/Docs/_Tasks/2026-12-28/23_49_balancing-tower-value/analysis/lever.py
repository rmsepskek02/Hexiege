# 타워 값을 내리면(잡는 수가 그대로라고 놓고) 가성비가 어떻게 바뀌나 + 모으는 시간. 실행: python3 -I lever.py
exec(open(__file__.replace('lever.py','towers.py')).read().split("print('== 팔")[0])
v=[r for r in R if r['arm']!='P0']
for k in(1.0,0.75,0.65,0.5):
    c=lambda r:round(r['cost']*k/5)*5
    f=lambda s:(f"본전 못 함 {100*st.mean(r['gold']<c(r) for r in s):.0f}% · 2배 이상 {100*st.mean(r['gold']>=2*c(r) for r in s):.0f}% · 합 {sum(r['gold'] for r in s)/sum(c(r) for r in s):.1f}")
    print(f"값 x{k}: 전체 {f(v)} | 부서진 것 {f([r for r in v if r['lost']])} | 값 {[round(x*k/5)*5 for x in(200,300,225)]} | 초당 16골드면 {[round(x*k/16) for x in(200,300,225)]}초")
# 부서진 타워가 살아 있던 초와 쏜 발수(5초마다, 첫 발은 즉시)
d=[r for r in v if r['lost']]; print('부서진 타워 살아 있던 초: 5초 미만',pct([r['live']<5 for r in d]),'10초 미만',pct([r['live']<10 for r in d]),'15초 미만',pct([r['live']<15 for r in d]))

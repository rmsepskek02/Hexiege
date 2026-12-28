from model import *
h=run()
print('되맞춤(지금 값, AI 건설 순서): 시각 | 분당 생산 모형/기록 | 생존 모형/기록 | 보유 골드')
ep=[];ea=[]
for t,(pr,al) in D['obs'].items():
    w=win(h,t); ep.append(abs(w['pr']-pr)/pr); ea.append(abs(w['alive']-al)/al)
    print(f"{t:>4}  {w['pr']:.2f}/{pr:.2f}  {w['alive']:.2f}/{al:.2f}  {w['gold']:.0f}")
print('평균 상대 오차 생산 %.0f%% · 생존 %.0f%%'%(100*sum(ep)/6,100*sum(ea)/6))

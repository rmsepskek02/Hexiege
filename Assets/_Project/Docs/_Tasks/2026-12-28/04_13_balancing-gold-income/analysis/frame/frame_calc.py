# 전체 틀 시작값(채굴 10, 유닛 값 x0.65, 생산 시간 그대로)을 광산 수별로. 추정.
import re,model
from model import *
P=(.15,.217,.15,.217,.10,.167)
def mf(n,f):  # 팀당 최대 1+n/2 개, 60초 1.1개분 → 600초에 f*최대
    e=max(f*(1+n/2),1.1)
    return lambda t:min(t/60,1)*1.0 if t<60 else 1.1+(e-1.1)*min((t-60)/420,1)
TS=(60,240,420,600)
for f,nm in((0.7,'광산을 지금 AI 만큼 지킴(최대의 70%)'),(0.95,'대부분 지킴(95%)')):
    print('=====',nm,'| 칸: 수입/초 · 생산줄 · 분당생산 · 팀 생존(기록 수명 / 70초) · 생산이 쉰 비율')
    for n in range(1,7):
        model.mines=mf(n,f); out=[]
        for t in TS:
            h=run(v=10,kc=.65,mode='more'); g=run(v=10,kc=.65,mode='more',flatlife=70)
            w=win(h,t,60); z=h[max(t-59,0):t+1]; idle=1-sum(x['start'] for x in z)/max(sum(x['cap'] for x in z),1e-9)
            out.append(f"{t//60}분 {w['inc']:.0f}·{w['nl']:.0f}·{w['pr']:.0f}·{w['alive']:.0f}/{win(g,t,60)['alive']:.0f}·{100*idle:.0f}%")
        print(f'광산{n}({P[n-1]*100:.0f}%) ',' | '.join(out))

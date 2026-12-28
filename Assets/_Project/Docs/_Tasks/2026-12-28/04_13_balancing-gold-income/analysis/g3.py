# [철회된 안의 근거] 채굴 10만 · 생산 시간 2배 · 시간에 따라 오르는 수입을 견준 앞 원고의 계산이다. 지금 계산은 frame/ 에 있다(2026-12-28).
# 성장 판정 G3 의 모형 값과 지금 기록 값(document-manager, 2026-12-28). data.pkl 과 원본 기록이 있어야 한다.
# 살아 있는 유닛: (7분+10분)/2 ÷ 1.5분 >= 2.0, 10분 ÷ 7분 >= 0.8 / 분당 생산: 10분 ÷ 1.5분 >= 1.5
import io,contextlib
import model
from model import *
rec=model.mines
g=lambda b:(lambda t:1.2+(b-1.2)*min(max((t-60)/540,0),1))
ARMS=(('A',{}),('B',dict(v=10,kT=2)),('C',dict(v=12,kT=2)),('D',dict(ramp=[(0,8),(180,11),(360,15)],kT=2)))
LIFE=(('기록맞춤',{}),('100초',dict(flatlife=100)))
def st90(h,t): z=h[t-89:t+1]; return sum(x['start'] for x in z)/90*60
def ratio(kw):
    h=run(mode='more',**kw); a=[h[t]['alive'] for t in(90,420,600)]
    return (a[1]+a[2])/2/a[0],a[2]/a[1],win(h,600,60)['pr']/win(h,90,60)['pr'],st90(h,600)/st90(h,90)
ok=lambda r:r[0]>=2 and r[1]>=.8 and r[2]>=1.5 and r[3]>=1.5
print('채굴소 | 팔 | 생존 시간 | 살아 있는 유닛 후반÷1.5분 | 10분÷7분 | 생산(나온 유닛, 직전 60초) | 생산(뽑기 시작, 직전 90초) | 판정')
for nm,mf in(('1.2→3.0',g(3.0)),('기록 1.2→2.1',rec)):
    model.mines=mf
    for n,kw in ARMS:
        for ln,e in LIFE:
            r=ratio(dict(kw,**e)); print(nm,'|',n,'|',ln,'|',' | '.join(f'{x:.2f}' for x in r),'|','통과' if ok(r) else '어김')
print('\n10분 채굴소 개분을 0.1씩 올릴 때 네 값을 모두 처음 넘는 곳')
for n,kw in ARMS[:3]:
    for ln,e in LIFE:
        hit=None
        for k in range(18,41):
            model.mines=g(k/10)
            if ok(ratio(dict(kw,**e))): hit=k/10; break
        print(n,ln,hit)
with contextlib.redirect_stdout(io.StringIO()):
    from data import *
al=lambda m,c,t:sample(m,t)['units'+c]
pr=lambda ev,t,w:sum(x[2].startswith('unit:') and t-w<x[0]<=t for x in ev)*60/w
print('\n지금 기록(1.5분 표본이 없어 1분과 2분의 평균)')
for nm,sel in(('그 시각까지 간 팀',None),('10분까지 간 같은 팀',600)):
    f=lambda t:[x for x in teams if dur(x[0])>=(sel or t)]
    a={t:st.mean(al(m,c,t) for m,c,ev in f(t)) for t in(60,120,420,600)}; b=(a[60]+a[120])/2
    p={(t,w):st.mean(pr(ev,t,w) for m,c,ev in f(t)) for t in(90,600) for w in(60,90)}
    print(nm,f'살아 있는 유닛 {b:.2f} / {a[420]:.2f} / {a[600]:.2f} 비율 {(a[420]+a[600])/2/b:.2f} · {a[600]/a[420]:.2f} | 생산 90초 창 {p[90,90]:.2f}→{p[600,90]:.2f} = {p[600,90]/p[90,90]:.2f} (60초 창이면 {p[600,60]/p[90,60]:.2f})')

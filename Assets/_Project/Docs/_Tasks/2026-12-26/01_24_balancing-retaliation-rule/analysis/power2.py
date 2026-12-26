# E1 전체 조건(합 >= +15 이고 대진마다 >= +4 / 어김: 합 <= +6 또는 어느 대진 <= -4)의 통과 · 애매 · 어김 확률.
# 대진마다 60맵, 두 대진은 서로 독립으로 본 계산(같은 맵을 쓰는 상관은 넣지 않음). p = UR만 이길 확률, q = U만.
from math import comb
exec(open(__file__.replace('power2.py','power.py')).read().split("P=lambda")[0])
def run(a,b):
    A=dist(60,*a);B=dist(60,*b);ok=bad=sumonly=0
    for i,x in A.items():
        for j,y in B.items():
            v=x*y
            if i+j>=15: sumonly+=v
            if i+j>=15 and min(i,j)>=4: ok+=v
            elif i+j<=6 or min(i,j)<=-4: bad+=v
    return f'합만 {sumonly:5.1%} → 통과 {ok:5.1%}  애매 {1-ok-bad:5.1%}  어김 {bad:5.1%}'
N=(.05,.05);M=(.15,.03);L=(.20,.03);V=(.28,.03)
for nm,a,b in(('둘 다 효과 없음(5/5)',N,N),('둘 다 효과 없음(10/10)',(.1,.1),(.1,.1)),('둘 다 +7%p',(.10,.03),(.10,.03)),('둘 다 +12%p',M,M),('둘 다 +17%p',L,L),('둘 다 +25%p',V,V),('한쪽만 +25%p, 한쪽 없음',V,N),('+25%p 와 +7%p',V,(.10,.03))):
    print(f'{nm:22s} {run(a,b)}')

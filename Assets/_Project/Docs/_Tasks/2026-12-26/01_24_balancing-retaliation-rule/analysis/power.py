# 승 순증(UR만 이긴 맵 수 - U만 이긴 맵 수) 기준이 맵 수에 견줘 가릴 수 있는 크기인지 확인. 맵마다 독립이라고 본 계산.
# p = UR만 이길 확률, q = U만 이길 확률. 두 대진이 같은 맵을 쓰는 상관은 넣지 않음(실제 분해능은 이보다 나쁠 수 있음).
from math import comb
def dist(n,p,q):
    D={0:1.0}
    for _ in range(n):
        E={}
        for k,v in D.items():
            for dk,pr in((1,p),(-1,q),(0,1-p-q)): E[k+dk]=E.get(k+dk,0)+v*pr
        D=E
    return D
P=lambda n,p,q,lo=None,hi=None:sum(v for k,v in dist(n,p,q).items() if (lo is None or k>=lo) and (hi is None or k<=hi))
for n,pas,fail in((120,15,6),(60,8,3)):
    print(f'맵·대진 {n}개: 통과 순증>=+{pas}, 어김 <=+{fail}')
    for name,p,q in(('효과 없음(뒤집힘 5%/5%)',.05,.05),('효과 없음(뒤집힘 10%/10%)',.10,.10),('작음 +7%p',.10,.03),('중간 +12%p',.15,.03),('큼 +17%p',.20,.03),('아주 큼 +25%p',.28,.03)):
        a=P(n,p,q,lo=pas);c=P(n,p,q,hi=fail); print(f'   {name:24s} 통과 {a:5.1%}  애매 {1-a-c:5.1%}  어김 {c:5.1%}')
def sign(b,c): n=b+c; return min(1,2*sum(comb(n,i) for i in range(min(b,c)+1))/2**n)
print('부호 검정 p: (늘어난 맵, 줄어든 맵)',{(b,c):round(sign(b,c),3) for b,c in((6,0),(12,3),(20,5),(25,10))})

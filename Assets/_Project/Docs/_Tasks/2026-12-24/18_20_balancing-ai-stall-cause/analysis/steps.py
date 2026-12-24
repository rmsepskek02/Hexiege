# 단계별 실행: 건물 지불 시각 vs 계획 누적 시각, 어디서 멈췄나
from lib import *
def run(G,n,label):
    X=[(g,g.by(n)) for g in G]; st0=X[0][1].steps; print(f'\n== {label} {n} n={len(X)}'); cum=0
    for i,s in enumerate(st0):
        cum+=s[2]
        w=sorted(x.when[i] for g,x in X if i in x.when); r=sum(x.last>=i for g,x in X); stuck=sum(x.last==i for g,x in X)
        print(f'  {i:2d} {s[0]:5s} {s[1]:44s} 계획 {cum:4.0f}s  도달 {r:2d}/{len(X)}  여기서 끝남 {stuck:2d}  실측중앙 '+(f'{st.median(w):.0f}s (지연 {st.median(w)-cum:+.0f}, 10~90% {w[len(w)//10]:.0f}~{w[-1-len(w)//10]:.0f}, n={len(w)})' if w else '-'))
if __name__=='__main__':
    A=('Spirit-Expansion','Human-SiegeTech');B=('Trans-RegenHold','Human-MassRush')
    for s,p in(('s2A',A),('def',A),('s2A',B),('s2base',B),('def',B)):
        G=load(s,frozenset(p))
        for n in p: run(G,n,s)

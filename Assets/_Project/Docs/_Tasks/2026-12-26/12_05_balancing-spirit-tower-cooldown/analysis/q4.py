# Q2 정령 승률: 전략별 · 상대별 승률, 유닛별 처치/골드 효율
from common import *
from stats import U
def wil(k,n,z=1.96):
    p=k/n;d=1+z*z/n;c=(p+z*z/(2*n))/d;h=z*((p*(1-p)/n+z*z/(4*n*n))**.5)/d;return f'[{100*(c-h):.0f},{100*(c+h):.0f}]'
RACE=lambda s:s.split('-')[0]
def rec(data):
    R=defaultdict(lambda:[0,0]);P=defaultdict(lambda:[0,0])
    for g,w in data:
        b,r=scen(g,'Blue'),scen(g,'Red')
        if RACE(b)==RACE(r): continue
        for s,o,side in((b,r,'Blue'),(r,b,'Red')):
            win=wside(g)==side
            R[s][0]+=w*win;R[s][1]+=w
            P[s,o.split('-')[0]][0]+=w*win;P[s,o.split('-')[0]][1]+=w
    return R,P
C=cells('UC');R,P=rec(C)
print('## 96칸 무게(SiegeTech 상대 칸은 8~60판 평균). 전략별 비-동족 승률')
for s in sorted(R): 
    o={'Human':'Trans','Spirit':'Human','Trans':'Human'}
    print(f'  {s:24s} {100*R[s][0]/R[s][1]:5.1f}% (무게 {R[s][1]:.1f}) '+' '.join(f'vs{k[1]} {100*v[0]/v[1]:.0f}%/{v[1]:.1f}' for k,v in P.items() if k[0]==s))
for r in('Human','Spirit','Trans'):
    ss=[s for s in R if s.startswith(r)]
    print(r,'전략 평균',round(100*sum(R[s][0] for s in ss)/sum(R[s][1] for s in ss),1),'전략 최저~최고',round(min(100*R[s][0]/R[s][1] for s in ss)),round(max(100*R[s][0]/R[s][1] for s in ss)))
# 원자료(참고 80 + UC core/guard + 옛 교차 96(U, 수레 186))
for nm,X in(('참고 80(U)',D['Uref']),('옛 교차 96(U, 수레186)',D['Ucross_old']),('UC core+guard 216',D['UCcore']+D['UCguard']),('참고+옛교차 176',D['Uref']+D['Ucross_old'])):
    R,P=rec([(g,1) for g in X])
    print('##',nm)
    for s in sorted(R): print(f'  {s:24s} {int(R[s][0])}/{int(R[s][1])} {100*R[s][0]/R[s][1]:.0f}% {wil(R[s][0],R[s][1])}')
    for r in('Human','Spirit','Trans'):
        ss=[s for s in R if s.startswith(r)];k=sum(R[s][0] for s in ss);n=sum(R[s][1] for s in ss)
        if n: print(f'  == {r} {int(k)}/{int(n)} {100*k/n:.1f}% {wil(k,n)}')
    pr=Counter();tot=Counter()
    for g in X:
        a,b=sorted([race(g,'Blue'),race(g,'Red')])
        if a!=b and wside(g): tot[a,b]+=1;pr[a,b]+=race(g,wside(g))==a
    print('  종족쌍(앞 종족 승)',{k:f'{pr[k]}/{tot[k]}' for k in tot})
# 96칸의 종족쌍
pr=Counter();tot=Counter()
for g,w in C:
    a,b=sorted([race(g,'Blue'),race(g,'Red')])
    if a!=b and wside(g): tot[a,b]+=w;pr[a,b]+=w*(race(g,wside(g))==a)
print('96칸 종족쌍',{k:f'{pr[k]:.1f}/{tot[k]:.0f}={100*pr[k]/tot[k]:.0f}%' for k in tot})

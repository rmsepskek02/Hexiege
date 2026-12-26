# Q1-a 긴 경기(>=600)·강제 판정이 어디에 몰리나. 96칸 무게(W)와 원자료(N) 둘 다.
import json
from common import *
MT={int(k):v for k,v in json.load(open('maps.json')).items()}
ALL=D['UCcore']+D['UCguard']+D['Uref']
C=cells('UC')
def wilson(k,n,z=1.96):
    if n==0: return (0,0)
    p=k/n;d=1+z*z/n;c=(p+z*z/(2*n))/d;h=z*((p*(1-p)/n+z*z/(4*n*n))**.5)/d;return round(100*(c-h)),round(100*(c+h))
def table(title,key,data):
    print('##',title)
    G=defaultdict(list)
    for g in data:
        for k in key(g): G[k].append(g)
    for k,v in sorted(G.items(),key=lambda x:-sum(dur(g)>=600 for g in x[1])/len(x[1])):
        n=len(v);l=sum(dur(g)>=600 for g in v);f=sum(forced(g) for g in v);s=sum(dur(g)<300 for g in v)
        print(f'  {str(k):42s} n={n:3d} >=600 {100*l/n:5.1f}% CI{wilson(l,n)}  forced {100*f/n:5.1f}% <300 {100*s/n:5.1f}% med {st.median(map(dur,v)):.0f}')
for nm,data in(('UC 새 296판(core+guard+ref)',ALL),('참고 80판',D['Uref']),('옛 교차 96판 U-ret',D['Ucross_old'])):
    print('=====',nm,len(data))
    table('종족쌍',lambda g:['-'.join(sorted([g['m']['blueRace'][:5],g['m']['redRace'][:5]]))],data)
    table('전략(참가한 판)',lambda g:{scen(g,'Blue'),scen(g,'Red')},data)
    table('맵 종류',lambda g:[MT.get(g['m']['mapSeed'])],data)
    table('광산 수',lambda g:[g['m']['neutralMineCount']],data)
    table('이긴 전략',lambda g:[scen(g,wside(g))] if wside(g) else ['무'],data)
print('=== 전략쌍별 (96칸 16+80 에서 600+ 가 많은 것은 원자료 296판)')
table('전략쌍',lambda g:['|'.join(sorted([scen(g,'Blue'),scen(g,'Red')]))],ALL)

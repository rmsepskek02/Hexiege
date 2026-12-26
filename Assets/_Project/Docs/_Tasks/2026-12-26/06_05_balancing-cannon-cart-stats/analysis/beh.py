# Q11. 동작 확인 지표가 U에서 어떤 값인지: 첫 수레 타격(RETHIT) → 죽음 시간, 수레 성 피해 계수(q5 회귀)를 U·UR 각각
import sys,pickle,statistics as st,re,io,contextlib
from collections import Counter,defaultdict
src=open(sys.argv[1]+'/q5.py').read()
for arm in('U','UR'):
    s=src.replace("'/U.pkl'",f"'/{arm}.pkl'").split('# 수레가 잡힌 판')[0]
    print(arm);exec(s,{})
G=pickle.load(open(sys.argv[1]+'/U.pkl','rb'))
d=defaultdict(list)
for g in G:
    hit={}
    for e in g['ev']:
        if e['k']=='RETHIT' and e['FoeType']=='CannonCart': hit.setdefault(int(e['Unit']),(float(e['T']),int(e['Foe'])))
    for i,v in g['units'].items():
        if v['k'] and v['k'][1]=='CannonCart' and i in hit and v['k'][0]==hit[i][1]: d[v['type']].append(v['k'][4]-hit[i][0])
for k,a in d.items():
    if len(a)>=10: print(f'U {k}: 수레에 첫 타격→죽음 n={len(a)} 중앙 {st.median(a):.2f}초, 분포',Counter(round(x) for x in a).most_common(5))

import pickle,math,statistics as st
from collections import defaultdict,Counter
exec(open('range.py').read().split("mv=")[0].replace('print(','(lambda *a:None)('))
for r in (4,3.5,3.2,3):
    R=r*0.866+0.05
    nv=[v for v in units.values() if all(dist(s)>R+1e-3 for s in v)]
    kill=sum(v[-1]['hp']==0 for v in nv)
    print(f'사거리 {r}: 밖에서 쏜 발 {sum(x>R+1e-3 for x in d)/len(d):.1%} · 모든 발이 밖이던 유닛 {len(nv)/len(units):.1%} (그중 타워가 죽인 {kill}, 처치의 {kill/953:.1%})')
    stat=Counter(v[0]['type'] for v in nv); print('    종류',stat.most_common(5))
# 밖 유닛이 제자리였나
for v0 in [[v for v in units.values() if all(dist(s)>2.65 for s in v) and len(v)>1]]:
    m=[math.hypot(v[-1]['imp'][0]-v[0]['imp'][0],v[-1]['imp'][2]-v[0]['imp'][2]) for v in v0]
    print(f'사거리 3 밖에서만 2발 이상 맞은 유닛 {len(v0)}, 첫·끝 발 사이 이동 0.2 미만 {sum(x<0.2 for x in m)/len(m):.1%}')

# 생산 줄(건물) 수를 늘리면(돈이 있을 때만 뽑음) 유닛 수가 어떻게 되나. 맞춤 두 가지. 실행: python3 lines.py
from lane2 import *
from multiprocessing import Pool
def job(a):
    cal,n,prod=a; b=dict(uu=0.55,spread=4.0) if cal=='기본' else dict(uu=0.45,spread=3.0)
    o=stats(runs(4,third=n>2,maxl=n,prod=prod,**b)); return cal,n,prod,{k:o[k] for k in('생존4분','생존7분','6v6%','길이','5분미만%','최대(한팀)')}
if __name__=='__main__':
    with Pool(3) as p: res=p.map(job,[(c,n,pr) for c in('기본','대안') for pr in(0.55,0.8) for n in(2,3,4)])
    for r in res: print(*r)

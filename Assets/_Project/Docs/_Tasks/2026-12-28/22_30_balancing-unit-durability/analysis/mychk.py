# 메인 세션 확인: 새 씨앗으로 지금/×1.5/×2/자기 땅/둘 다. 같은 순서로 2기 앞선 쪽 승률도.
import sys; sys.path.insert(0,'.')
import re
from concurrent.futures import ProcessPoolExecutor as P
src=open('arms.py').read(); 
import lane,statistics as st
m=re.search(r'dict\(([^)]*spread[^)]*)\)',open('arms.py').read()+open('frame.py').read())
BASE=dict(uu=0.55,spread=4.0,third=False,prod=0.55)
A={'지금':{},'x1.5':dict(hp=1.5),'x2':dict(hp=2.0),'성쪽70%':dict(home=.7),'x1.5+성쪽70%':dict(hp=1.5,home=.7)}
def job(k):
    kw={**BASE,**A[k]}; R=[lane.play(s,777000+100*i+j,**kw) for i,s in enumerate(lane.SET) for j in range(3)]
    o=lane.stats(R); w=[]
    for i,s in enumerate(lane.SET):
        for q in (s[0],s[1]):
            for j in range(3): w.append(lane.play((q,q,s[2],s[3]),555000+100*i+j,handi=2,mines=2,**kw)['w']==1)
    return k,{x:o[x] for x in('6v6%','생존4분','생존7분','만난뒤','되찾음%','길이','강제%','5분미만%')},f"2기 앞선 쪽 승 {100*st.mean(w):.0f}% ({len(w)})"
if __name__=='__main__':
    print(BASE)
    with P(4) as p:
        for r in p.map(job,A): print(*r,flush=True)

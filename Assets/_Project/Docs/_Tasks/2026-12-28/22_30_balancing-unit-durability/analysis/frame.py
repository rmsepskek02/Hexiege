# 큰 틀의 다른 길: 자기 진영 방어 이점 · 성의 반격 · 밀린 쪽 수입 보탬. 실행: python3 frame.py
from lane import *
from multiprocessing import Pool
BASE={'기본':dict(uu=0.55,spread=4.0),'대안2':dict(uu=0.45,spread=3.0)}
ARMS=[('지금',{}),('체력 1.5',dict(hp=1.5)),('자기 진영 피해 70%',dict(home=0.7)),('체력 1.5 + 자기 진영 70%',dict(hp=1.5,home=0.7)),
      ('성이 3기씩 쏨',dict(cfire=3)),('밀리면 수입 1.5배',dict(catch=1.5)),('수입 1.5배(항상)',dict(_prod=1.5))]
def job(a):
    cal,name,kw=a; kw=dict(kw); b=dict(BASE[cal]); b.update(third=False,prod=0.55); b['prod']*=kw.pop('_prod',1.0); b.update(kw)
    o=stats(runs(6,**b))
    M=[(s[0],s[0],s[2],s[3]) for s in SET]+[(s[1],s[1],s[2],s[3]) for s in SET]
    o['거울 2기 앞 승%']=round(100*st.mean(play(s,500+1000*i+j,handi=2,mines=2,**b)['w']==1 for i,s in enumerate(M) for j in range(4)))
    return cal,name,{k:o[k] for k in('생존4분','6v6%','만난뒤','되찾음%','90초 덜잃은쪽 승%','거울 2기 앞 승%','길이','5분미만%','강제%','기운때')}
if __name__=='__main__':
    with Pool(4) as p: res=p.map(job,[(c,n,k) for c in BASE for n,k in ARMS],chunksize=1)
    for c,n,o in res: print(c,'|',n,'|',o)

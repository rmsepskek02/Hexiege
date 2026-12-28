# 후보 비교. 맞춘 모형 세 가지(기본 · 대안 둘)에서 같은 팔을 돌린다. 실행: python3 arms.py
from lane import *
from multiprocessing import Pool
BASE={'기본':dict(uu=0.55,spread=4.0),'대안1':dict(uu=0.6,spread=4.0),'대안2':dict(uu=0.45,spread=3.0)}
ARMS=[('지금',{}),('체력 1.25',dict(hp=1.25)),('체력 1.5',dict(hp=1.5)),('체력 2',dict(hp=2.0)),('체력 2.5',dict(hp=2.5)),('체력 3',dict(hp=3.0)),
      ('유닛끼리 피해 ÷1.5',dict(_uu=1/1.5)),('유닛끼리 피해 ÷2',dict(_uu=0.5)),('공격 주기 1.5배(성 포함)',dict(cdx=1.5)),('방어 연구 5단계(피해 75%)',dict(_uu=0.75,late=True)),
      ('지금·성 24,000',dict(castle=24000)),('체력 1.5·성 24,000',dict(hp=1.5,castle=24000)),('체력 2·성 24,000',dict(hp=2.0,castle=24000)),('체력 1.5·서든데스',dict(hp=1.5,sudden=True))]
def job(a):
    cal,name,kw=a; kw=dict(kw); b=dict(BASE[cal]); kw.pop('late',None)
    b['uu']*=kw.pop('_uu',1.0); b.update(kw); b.update(third=False,prod=0.55)
    R=runs(6,**b); o=stats(R)
    o['이긴다(2기 앞)%']=round(100*st.mean(play(s,9000+1000*i+j,handi=2,**b)['w']==1 for i,s in enumerate(SET) for j in range(6)))
    # 양 팀에 같은 생산 순서를 주고 한쪽의 첫 2기만 뺀 대칭 대결
    M=[(s[0],s[0],s[2],s[3]) for s in SET]+[(s[1],s[1],s[2],s[3]) for s in SET]
    o['거울 2기 앞 승%']=round(100*st.mean(play(s,500+1000*i+j,handi=2,mines=2,**b)['w']==1 for i,s in enumerate(M) for j in range(4)))
    return cal,name,o
if __name__=='__main__':
    with Pool(8) as p: res=p.map(job,[(c,n,k) for c in BASE for n,k in ARMS],chunksize=1)
    for c,n,o in res: print(c,'|',n,'|',o)

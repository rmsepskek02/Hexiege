# 팔 P2 · P3 의 건물 설정(탐색 C 의 성 72,000 + 타워 체력 2100 · 3150, 세 종족 모두)을 만들고 검사한다.  python3 -I make_home_variants.py make|check
import os,re,sys,hashlib
V=os.path.dirname(os.path.abspath(__file__))+'/'; rd=lambda f:open(V+f,'rb').read().decode()
o,c=rd('orig/BuildingStatsConfig.asset'),rd('BuildingStatsConfig.C.asset')
assert rd('BuildingStatsConfig.C.asset')==open(V+'../../framerun/variants/BuildingStatsConfig.C.asset','rb').read().decode()
for arm,hp in(('P2',2100),('P3',3150)):
    a=re.search(r'(?m)^  - buildingType: 2$',c).start(); b=c.index('\n  - buildingType:',a+5); k=c[a:b]
    for r in('human','spirit','transcendence'):
        assert k.count(f'    {r}MaxHp: 1050\n')==1; k=k.replace(f'    {r}MaxHp: 1050\n',f'    {r}MaxHp: {hp}\n')
    t=c[:a]+k+c[b:]; f=f'BuildingStatsConfig.{arm}.asset'
    if sys.argv[1]=='make': open(V+f,'x',newline='').write(t)
    assert rd(f)==t,f; d=lambda x:[(p,q) for p,q in zip(x.split('\n'),t.split('\n')) if p!=q]
    assert len(d(c))==3 and len(d(o))==6 and t.count('\n')==o.count('\n'); print(f,'C 와 다른 줄 3 · 원본과 다른 줄 6',hashlib.md5(t.encode()).hexdigest()[:12])

# 팔의 설정 파일을 만들고 검사한다. 원본은 variants/orig(저장소와 같음을 실행 때마다 확인).  python3 -I make_value_variants.py make|check
#   유닛 UnitStatsConfig.B(값 ×0.65 + 수레 124) · 채굴 10 은 앞 시험(framerun)의 파일 그대로
#   A1 건물 = 원본(성 24,000 · 타워 200 · 300 · 225)     A2 ~ A4 건물 = 원본에서 타워 값 세 줄만 130 · 195 · 145     A3 · A4 게임 = 채굴 12
import os,re,sys,hashlib
V=os.path.dirname(os.path.abspath(__file__))+'/'; rd=lambda f:open(V+f,'rb').read().decode()
o,g=rd('orig/BuildingStatsConfig.asset'),rd('orig/GameConfig.asset')
for f in('UnitStatsConfig.B.asset','GameConfig.B.asset'): assert rd(f)==open(V+'../../framerun/variants/'+f,'rb').read().decode(),f
a=re.search(r'(?m)^  - buildingType: 0$',o).start(); k=o[a:o.index('\n  - buildingType:',a+5)]; assert all(f'    {r}MaxHp: 24000\n' in k for r in('human','spirit','transcendence'))
a=re.search(r'(?m)^  - buildingType: 2$',o).start(); b=o.index('\n  - buildingType:',a+5); k=o[a:b]
for r,x,y in(('human',200,130),('spirit',300,195),('transcendence',225,145)):
    assert k.count(f'    {r}GoldCost: {x}\n')==1 and k.count(f'    {r}MaxHp: 1050\n')==1; k=k.replace(f'    {r}GoldCost: {x}\n',f'    {r}GoldCost: {y}\n')
assert g.count('_miningGoldPerSecond: 3.5\n')==1
OUT={'BuildingStatsConfig.T65.asset':(o[:a]+k+o[b:],o,3),'GameConfig.M12.asset':(g.replace('_miningGoldPerSecond: 3.5\n','_miningGoldPerSecond: 12\n'),g,1)}
for f,(t,s,n) in OUT.items():
    if sys.argv[1]=='make': open(V+f,'x',newline='').write(t)
    assert rd(f)==t,f; d=[(p,q) for p,q in zip(s.split('\n'),t.split('\n')) if p!=q]; assert len(d)==n and s.count('\n')==t.count('\n'); print(f,'원본과 다른 줄',n,[q.strip() for _,q in d],hashlib.md5(t.encode()).hexdigest()[:12])

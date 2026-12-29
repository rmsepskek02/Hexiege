# 팔의 설정 파일을 만들고 검사한다. 원본은 variants/orig(저장소와 같음을 실행 때마다 확인).  python3 -I make_bar_variants.py make|check
#   유닛 UnitStatsConfig.B(값 ×0.65 + 수레 124) · 타워 130/195/145(T65, 성 24,000)는 앞 시험(valuerun A2)의 파일 그대로(M10 의 게임 설정도 그 파일)
#   L15 건물 = T65     M10 ~ M25 건물 = T65 에서 성 체력 세 줄만 48,000(T65H48)     M15 · L15 / M20 / M25 게임 = 원본에서 채굴 한 줄만 15 / 20 / 25
import os,re,sys,hashlib
V=os.path.dirname(os.path.abspath(__file__))+'/'; rd=lambda f:open(V+f,'rb').read().decode()
o=rd('orig/BuildingStatsConfig.asset'); b=rd('BuildingStatsConfig.T65.asset')
for f in('UnitStatsConfig.B.asset','GameConfig.B.asset','BuildingStatsConfig.T65.asset'): assert rd(f)==open(V+'../../valuerun/variants/'+f,'rb').read().decode(),f
def diff(s,t): assert s.count('\n')==t.count('\n'); return [q.strip() for p,q in zip(s.split('\n'),t.split('\n')) if p!=q]
assert diff(o,b)==['humanGoldCost: 130','spiritGoldCost: 195','transcendenceGoldCost: 145'],diff(o,b)
a=re.search(r'(?m)^  - buildingType: 0$',b).start(); e=b.index('\n  - buildingType:',a+5); k=b[a:e]
for r in('human','spirit','transcendence'): assert k.count(f'    {r}MaxHp: 24000\n')==1; k=k.replace(f'    {r}MaxHp: 24000\n',f'    {r}MaxHp: 48000\n')
t=b[:a]+k+b[e:]; f='BuildingStatsConfig.T65H48.asset'
if sys.argv[1]=='make': open(V+f,'x',newline='').write(t)
assert rd(f)==t and diff(b,t)==['humanMaxHp: 48000','spiritMaxHp: 48000','transcendenceMaxHp: 48000']; print(f,'T65 와 다른 줄',diff(b,t),hashlib.md5(t.encode()).hexdigest()[:12])
g=rd('orig/GameConfig.asset'); assert g.count('_miningGoldPerSecond: 3.5\n')==1 and diff(g,rd('GameConfig.B.asset'))==['_miningGoldPerSecond: 10']
for n in(15,20,25):
    f=f'GameConfig.M{n}.asset'; t=g.replace('_miningGoldPerSecond: 3.5\n',f'_miningGoldPerSecond: {n}\n')
    if sys.argv[1]=='make': open(V+f,'x',newline='').write(t)
    assert rd(f)==t and diff(g,t)==[f'_miningGoldPerSecond: {n}']; print(f,'원본과 다른 줄',diff(g,t),hashlib.md5(t.encode()).hexdigest()[:12])

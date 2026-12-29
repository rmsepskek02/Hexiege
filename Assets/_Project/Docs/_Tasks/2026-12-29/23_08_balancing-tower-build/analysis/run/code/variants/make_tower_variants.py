# 두 팔(H15 · W15)이 함께 쓰는 설정 파일 셋을 저장소 원본(orig)에서 만들고, 지난 시험의 지문과 견준다.  python3 -I make_tower_variants.py make|check
#   UnitStatsConfig.B       = 원본 + 수레 공격력 124 + 유닛 25종 값 ×0.65(plan-costs.md 의 3-1 표)
#   BuildingStatsConfig.T65H48 = 원본 + 타워 값 130 · 195 · 145 + 성 체력 48,000
#   GameConfig.M15          = 원본 + 채굴소 수입 15
# 지난 시험(barrun)의 make_variants.py · make_bar_variants.py 는 사라진 폴더(valuerun · stallrun)를 읽어서 그대로는 못 돌린다. 같은 규칙을 한 파일에 옮기고, 결과를 지난 지문(ready.md5)과 견준다.
import hashlib,os,re,sys
V=os.path.dirname(os.path.abspath(__file__))+'/'; R='/home/user/Hexiege/Assets/_Project/'
MD5={'orig/UnitStatsConfig.asset':'b6f6a2ae55b928bf4a2967b9b4d523d6','orig/BuildingStatsConfig.asset':'ba4214cdb5b9e9793b0ca08235b1ce1f','orig/GameConfig.asset':'7ac741cb58e720cc30662cfacadd83c2',
 'orig/AIScenarioConfig_Spirit.asset':'0b73a36eec6122d5d594da269d417fc0','orig/AIScenarioConfig_Transcendence.asset':'6964e347812e4d3a98b395e696441570','plan-costs.md':'b0f438c78e8ed51662df6d7650b86e1c','costs.txt':'8fbfd92e0ca794e5f0bf1393c1514b43',
 'UnitStatsConfig.B.asset':'3b48aad5d849b4f4e0f5aa61f9268c36','BuildingStatsConfig.T65H48.asset':'6cae6c32dfc897e69bddfbfeed132dc2','GameConfig.M15.asset':'cdf55ce7386b9a918e7ffe97c302f7d7'}      # 모두 지난 시험의 ready.md5 에 적힌 값
rd=lambda f:open(V+f,'rb').read().decode()
def sub(t,key,i,*prs):
    """목록에서 번호가 i 인 토막 하나 안의 줄만 바꾼다"""
    a=re.search(rf'(?m)^  - {key}: {i}\n',t).start(); b=t.find(f'\n  - {key}:',a+5); b=b if b>=0 else len(t); k=t[a:b]
    for old,new in prs: assert k.count(old)==1,(key,i,old,k.count(old)); k=k.replace(old,new)
    return t[:a]+k+t[b:]
enum=lambda f:{n:int(v) for n,v in re.findall(r'(\w+)\s*=\s*(\d+)',open(R+f).read())}; U,B=enum('Scripts/Domain/Unit/UnitType.cs'),enum('Scripts/Domain/Building/BuildingType.cs')
u=sub(rd('orig/UnitStatsConfig.asset'),'unitType',U['CannonCart'],('attackPower: 186\n','attackPower: 124\n'))
for l in rd('costs.txt').split('\n'):
    if l: n,a,b=l.split(); u=sub(u,'unitType',U[n],(f'goldCost: {a}\n',f'goldCost: {b}\n'))
b=rd('orig/BuildingStatsConfig.asset'); RC=('human','spirit','transcendence')
b=sub(b,'buildingType',B['Castle'],*((f'    {r}MaxHp: 24000\n',f'    {r}MaxHp: 48000\n') for r in RC))
b=sub(b,'buildingType',B['AutoTower'],*((f'    {r}GoldCost: {x}\n',f'    {r}GoldCost: {y}\n') for r,x,y in zip(RC,(200,300,225),(130,195,145))))
g=rd('orig/GameConfig.asset'); assert g.count('_miningGoldPerSecond: 3.5\n')==1; g=g.replace('_miningGoldPerSecond: 3.5\n','_miningGoldPerSecond: 15\n')
for f,t in {'UnitStatsConfig.B.asset':u,'BuildingStatsConfig.T65H48.asset':b,'GameConfig.M15.asset':g}.items():
    if sys.argv[1]=='make': open(V+f,'x',newline='').write(t)
    assert rd(f)==t,f
for f,m in MD5.items(): h=hashlib.md5(open(V+f,'rb').read()).hexdigest(); assert h==m,(f,h,m)
print(f'설정 파일 셋과 원본 다섯, 값 표 둘이 지난 시험의 지문과 같음({len(MD5)}개)')

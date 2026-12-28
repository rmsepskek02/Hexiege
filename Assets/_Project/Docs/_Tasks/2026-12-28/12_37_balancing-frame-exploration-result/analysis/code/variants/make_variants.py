# 팔 A ~ D 의 설정 파일을 만들고 검사한다. 원본(저장소)은 읽기만 한다.
#   python3 -I make_variants.py make|check
# A : 수레 공격력 124 만(앞 시험의 UC 와 같은 유닛 수치). 채굴 · 건물 수치는 원본
# B : A + 유닛 25종 값(Plan 3-1 표를 그대로 읽어 씀) + 채굴 10     C · D : B + 성 72,000
import re,sys,hashlib,os
R='/home/user/Hexiege/Assets/_Project/'; C=R+'Resources/Config/'; V=os.path.dirname(os.path.abspath(__file__))+'/'
PLAN=R+'Docs/_Tasks/2026-12-28/04_13_balancing-gold-income/Plan.md'
KO=dict(권총병='Pistoleer',근접기사='LittleKnight',돌격소총병='Assault',창병='SpearMan',저격총병='Sniper',도끼병='BattleAxe',수레='CannonCart',전차='Tank',잔불='EmberSpirit',먼지='DustSpirit',조수='TideSpirit',화염='FlameSpirit',바위='BoulderSpirit',물줄기='StreamSpirit',지옥불='InfernoSpirit',급류='TorrentSpirit',지진='QuakeSpirit',토끼='RabbitTrickster',여우='FoxMagician',독수리='EagleArcher',버섯='MushroomBomber',꽃='BloomFairy',사자='LionKnight',코뿔소='RhinoBreaker',곰='BearGuard')
ids={n:int(v) for n,v in re.findall(r'(\w+)\s*=\s*(\d+)',open(R+'Scripts/Domain/Unit/UnitType.cs').read())}
sec=open(PLAN).read().split('### 3-1.')[1].split('### 3-2.')[0]
cost={KO[k]:(int(a),int(b)) for k,a,b in re.findall(r'(\w+) (\d+)→(\d+)',sec)}
assert len(cost)==25 and set(cost)==set(KO.values())<=set(ids),sorted(set(KO.values())-set(cost))
rd=lambda f:open(C+f,'rb').read().decode()
def block(t,key,i):
    a=re.search(rf'(?m)^  - {key}: {i}\r?$',t).start(); b=t.find(f'\n  - {key}:',a+5); return a,(b if b>=0 else len(t))
def sub(t,key,i,old,new):
    a,b=block(t,key,i); k=t[a:b]; assert k.count(old)==1,(key,i,old,k.count(old)); return t[:a]+k.replace(old,new)+t[b:]
u,bd,g=rd('UnitStatsConfig.asset'),rd('BuildingStatsConfig.asset'),rd('GameConfig.asset')
ua=sub(u,'unitType',7,'attackPower: 186','attackPower: 124'); ub=ua
for n,(o,w) in cost.items(): ub=sub(ub,'unitType',ids[n],f'goldCost: {o}\n',f'goldCost: {w}\n')
bc=bd
for r in('human','spirit','transcendence'): bc=sub(bc,'buildingType',0,f'{r}MaxHp: 24000',f'{r}MaxHp: 72000')
assert g.count('_miningGoldPerSecond: 3.5\n')==1; gb=g.replace('_miningGoldPerSecond: 3.5\n','_miningGoldPerSecond: 10\n')
OUT={'UnitStatsConfig.A.asset':(ua,u,1),'UnitStatsConfig.B.asset':(ub,u,26),'BuildingStatsConfig.C.asset':(bc,bd,3),'GameConfig.B.asset':(gb,g,1)}
for f,(t,o,n) in OUT.items():
    if sys.argv[1]=='make': open(V+f,'x',newline='').write(t)
    assert open(V+f,'rb').read().decode()==t,f
    d=[(x,y) for x,y in zip(o.split('\n'),t.split('\n')) if x!=y]; assert len(d)==n and o.count('\n')==t.count('\n'),(f,len(d))
    print(f,'원본과 다른 줄',len(d),hashlib.md5(t.encode()).hexdigest()[:12])
assert ua.encode()==open(V+'../../stallrun/variants/cart/UnitStatsConfig.asset','rb').read(); print('A 의 유닛 수치 = 앞 시험의 수레 124 파일과 바이트까지 같음')
if sys.argv[1]=='make': open(V+'costs.txt','w').write('\n'.join(f'{n} {a} {b}' for n,(a,b) in cost.items())+'\n')

# 문턱값 표: 수레가 상대를 몇 발에 죽이나 / 상대가 수레를 몇 대에 죽이나. 값은 UnitStatsConfig.asset 직접 읽기.
import math,re
P='/home/user/Hexiege/Assets/_Project/Resources/Config/UnitStatsConfig.asset'
N={0:'Pistoleer',1:'Assault',2:'Sniper',3:'LittleKnight',4:'SpearMan',5:'BattleAxe',6:'Tank',7:'CannonCart',10:'FlameSpirit',11:'EmberSpirit',12:'InfernoSpirit',13:'DustSpirit',14:'BoulderSpirit',15:'QuakeSpirit',16:'TideSpirit',17:'StreamSpirit',18:'TorrentSpirit',20:'BearGuard',21:'FoxMagician',22:'LionKnight',23:'RhinoBreaker',24:'EagleArcher',25:'RabbitTrickster',26:'MushroomBomber',27:'BloomFairy'}
U={};cur=None;hf=False
for l in open(P):
    m=re.match(r'\s*- unitType: (\d+)',l)
    if m: cur=U.setdefault(N[int(m[1])],{'hits':0});continue
    m=re.match(r'\s+(\w+): ([\d.]+)',l)
    if m and cur is not None: cur[m[1]]=float(m[2]);hf=False
    elif 'hitFrameTimes' in l: hf=True
    elif hf and l.strip().startswith('- '): cur['hits']+=1
opp=[n for r in(range(10,28),) for i in r if i in N for n in [N[i]]]
def shots(hp,a,d=0):
    dmg=max(1,int(a*120/(120+d)+0.5)) if d else a; return math.ceil(hp/dmg)
ATKS=[186,180,166,150,140,126,124,110,93]
print('## 수레가 상대를 몇 발에 죽이나 (상대 방어 0). 발 간격 4초, 첫 발은 붙은 지 최대 4초')
print('유닛 | 체력 | 값 | '+' | '.join(f'공격{a}' for a in ATKS))
for n in opp: print(f"{n} | {U[n]['maxHp']:.0f} | {U[n]['goldCost']:.0f} | "+' | '.join(str(shots(U[n]['maxHp'],a)) for a in ATKS))
print('\n인간 상대(동족전은 없지만 사람 경기 참고)')
for n in ('Pistoleer','Assault','Sniper','LittleKnight','SpearMan','BattleAxe','Tank','CannonCart'):
    print(f"{n} | {U[n]['maxHp']:.0f} | {U[n]['goldCost']:.0f} | "+' | '.join(str(shots(U[n]['maxHp'],a)) for a in ATKS))
print('\n## 상대 유닛이 수레를 몇 대(공격 한 번 = 타격 수 반영) / 몇 초에 잡나 (혼자, 붙은 뒤)')
HPS=[620,560,500,440,380]
print('유닛 | 공격x타수/주기 | '+' | '.join(f'체력{h}' for h in HPS))
for n in opp:
    u=U[n]; a=u['attackPower']*max(1,u['hits']); 
    if not a: continue
    print(f"{n} | {u['attackPower']:.0f}x{max(1,u['hits'])}/{u['attackCooldown']:g}s | "+' | '.join(f"{math.ceil(h/a)}대 {math.ceil(h/a)*u['attackCooldown']:.0f}s" for h in HPS))
print('\n## 건물을 치는 초당 피해 (×2는 CannonCart·Tank만)')
for n,m in(('CannonCart',2),('Tank',2),('LittleKnight',1),('SpearMan',1),('Pistoleer',1),('BattleAxe',1),('Sniper',1),('Assault',1),('InfernoSpirit',1),('RabbitTrickster',1),('TideSpirit',1)):
    u=U[n];d=u['attackPower']*max(1,u['hits'])*m/u['attackCooldown'];print(f"{n}: {d:.0f}/초, 값 {u['goldCost']:.0f}, 100골드당 {100*d/u['goldCost']:.0f}; 유닛 대상 초당 {d/m:.0f}, 100골드당 {100*d/m/u['goldCost']:.0f}; 체력/100골드 {100*u['maxHp']/u['goldCost']:.0f}; 사거리 {u['attackRange']:g}")
print('CannonCart 공격값별 건물 초당:',{a:a*2/4 for a in ATKS},' 성 24000 혼자 깨는 초:',{a:math.ceil(24000/(2*a))*4 for a in ATKS})
print('일반 건물(체력1500/1050) 수레 발수:',{a:(shots(1500,2*a),shots(1050,2*a)) for a in ATKS})

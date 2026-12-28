# 공통: 지금 기준값(AI U + 수레 124) 296판, 96칸 무게. 읽기만.
import json,glob,gzip,re,statistics as st,math
from collections import defaultdict,Counter
F='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/final/'
def load():
    A=[];U={};EV=defaultdict(list)
    for p in ('UC-cart-core','UC-cart-guard','U-cart-ref'):
        for f in sorted(glob.glob(F+p+'-*.jsonl')):
            isu=f.endswith('-units.jsonl')
            for l in open(f,encoding='utf-8-sig'):
                if not l.strip():continue
                d=json.loads(l)
                if isu:U[d['matchKey']]=d
                else:
                    d['_run']=f[:-6];A.append(d)
        for f in sorted(glob.glob(F+p+'-*.key.log.gz')):
            keys=[json.loads(l)['matchKey'] for l in open(f[:-11]+'.jsonl',encoding='utf-8-sig') if l.strip()];i=-1
            for l in gzip.open(f,'rt',errors='replace'):
                m=re.match(r'\[Balancing\] Match (\d+)/',l)
                if m:i=int(m[1])-1;continue
                if l.startswith('[Balancing] PAY OK') and i>=0:
                    d=dict(re.findall(r'(\w+)=(\S+)',l));EV[keys[i]].append((float(d['T']),d['Team'],d['Type'],int(d['Cost'])))
                elif l.startswith('[Balancing] UNITENQ'):
                    d=dict(re.findall(r'(\w+)=(\S+)',l));EV[d['Match']].append((float(d['T']),d['Team'],'unit:'+d['Type'],0))
    c=defaultdict(list)
    for m in A:c[m['blueScenario'],m['redScenario']].append(m)
    for m in A:m['_w']=1/len(c[m['blueScenario'],m['redScenario']])
    return A,U,EV
def share(X,p):
    t=sum(m['_w'] for m in X);return 100*sum(m['_w'] for m in X if p(m))/t if t else float('nan')
def q(v):
    v=sorted(v)
    if not v:return '-'
    return '/'.join(str(round(v[int(k*(len(v)-1))],2)) for k in(.25,.5,.75))
def sample(m,t):
    for s in m['samples']:
        if s['t']==t:return s
def dur(m):return m['durationGameSec']
forced=lambda m:m['endReason'].startswith('Forced')
COST={'Pistoleer':(120,7.5),'Assault':(240,15),'Sniper':(380,30),'LittleKnight':(120,7.5),'SpearMan':(240,15),'BattleAxe':(380,30),'Tank':(350,30),'CannonCart':(250,25),'FlameSpirit':(230,15),'EmberSpirit':(115,7.5),'InfernoSpirit':(350,30),'DustSpirit':(115,7.5),'BoulderSpirit':(230,22.5),'TideSpirit':(115,7.5),'StreamSpirit':(230,15),'TorrentSpirit':(350,30),'BearGuard':(470,32),'FoxMagician':(155,7.5),'LionKnight':(345,22.5),'RhinoBreaker':(345,25),'EagleArcher':(275,18),'RabbitTrickster':(115,7.5),'MushroomBomber':(335,24),'BloomFairy':(300,24)}
# 가격·생산 시간은 설정 파일에서 직접 읽는다(위 표를 덮어쓴다)
_cfg=open('/home/user/Hexiege/Assets/_Project/Resources/Config/UnitStatsConfig.asset').read()
_nm={int(n):v for v,n in re.findall(r'(\w+)\s*=\s*(\d+)',open('/home/user/Hexiege/Assets/_Project/Scripts/Domain/Unit/UnitType.cs').read())}
COST={}
for _b in _cfg.split('- unitType: ')[1:]:
    _d=dict(re.findall(r'^\s+(productionTime|goldCost): ([\d.]+)',_b,re.M));COST[_nm[int(_b.split()[0])]]=(float(_d['goldCost']),float(_d['productionTime']))

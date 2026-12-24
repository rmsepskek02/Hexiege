# 공통 로더: 경기별 기록 + 유닛 기록 + 로그 사건을 한 묶음으로 만든다.
import json,gzip,re,sys,statistics as st
from collections import defaultdict,Counter
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'
sys.path.insert(0,S+'cause')
import dump_cfg as C
UC={k:int(v['goldCost']) for k,v in C.US.items()}; UPT={k:float(v['productionTime']) for k,v in C.US.items()}
UPCOST={k:int(v['upgradeCost']) for k,v in C.BS.items()}
P=C.P+'Resources/Config/AIScenarioConfig_%s.asset'
SC={}; [SC.update(C.scen(P%r)) for r in('Human','Spirit','Transcendence')]
SCA=dict(SC); SCA.update(C.scen(S+'racerun/variants/A/AIScenarioConfig_Transcendence.asset'))
SETS={'s2A':['a-s2-a-1','a-s2-a-2','a-s2-a-3','a-s2-b-1','a-s2-b-2','a-s2-b-3'],'s2base':['base-s2-base-ht-a','base-s2-base-ht-b'],
 'def':['def-a-off','def-b-off'],'s1A':['a-s1-ht'],'s1base':['base-s1-ht']}
def path(n): return S+('defrun/final/' if n.startswith('def') else 'racerun/final/')+n
kv=re.compile(r'(\w+)=([^,\s]*)')
def events(n):
    out=[];cur=None;m=None;typ=None
    for l in gzip.open(S+'cause/ev/'+n+'.gz','rt',errors='replace'):
        if 'MapPreparationSucceeded' in l: typ=dict(kv.findall(l));continue
        if l.startswith('[Balancing] Match'): cur=dict(map=typ,pay=[],hit=[],skill=[],act=[]);out.append(cur);continue
        if cur is None: continue
        if l.startswith('[Balancing] PAY OK'):
            d=dict(kv.findall(l));a,b=d['Gold'].split('->')
            cur['pay'].append((float(d['T']),d['Team'][0],d['Type'],int(d['Cost']),int(a),int(b)))
        elif l.startswith('[Balancing] MINE-WAIT'): cur['wait']=dict(kv.findall(l))
        elif 'Stage=hp-dispatch' in l:
            d=dict(kv.findall(l))
            if d.get('Status')=='Applied': cur['hit'].append((float(d['Now']),C.U[int(d['Type'])],int(d['Unit']),int(d['Target']),d['TargetIsUnit']=='True',int(d['HpBefore'])-int(d['HpAfter']),int(d['HpAfter'])))
        elif 'stage=hit' in l:
            d=dict(kv.findall(l))
            if 'applied' in d: cur['hit'].append((float(d['time']),C.U.get(int(d['type'])),int(d['attacker']),int(d['target']),d['targetIsUnit']=='True',int(d['applied']),int(d['hp'])))
        elif 'ImpactApplied' in l: cur['skill'].append(dict(kv.findall(l)))
        elif 'ActivationConfirmed' in l: cur['act'].append(dict(kv.findall(l)))
    return out
def load(setname,want=None,withev=True):
    G=[]
    for n in SETS[setname]:
        J=[json.loads(x) for x in open(path(n)+'.jsonl')]; U={}
        for x in open(path(n)+'-units.jsonl'):
            u=json.loads(x);U[u['matchKey']]=u
        E=events(n); assert len(E)==len(J),(n,len(E),len(J))
        for j,e in zip(J,E):
            if want and frozenset((j['blueScenario'],j['redScenario']))!=want: continue
            assert int(e['map']['Seed'])==j['actualMapSeed']
            G.append(Game(setname,j,U[j['matchKey']],e))
    return G
class Side: pass
class Game:
    def __init__(g,setname,j,u,e):
        g.set=setname;g.j=j;g.u=u;g.e=e;g.T=j['durationGameSec'];g.map=e['map']['MapType'];g.nm=j['neutralMineCount'];g.side=e['map']['StartingMineSide']
        g.s={}
        dead={d[1]:(d[0],d[2]) for d in u['deaths']}
        for c,name in(('B','Blue'),('R','Red')):
            x=Side();x.c=c;x.name=j[name.lower()+'Scenario'];x.win=j['winner']==name;x.other='R' if c=='B' else 'B'
            x.units=[dict(id=q[0],type=q[2],t=q[4],tile=q[5],dead=dead.get(q[0],(None,None))[0],dtile=dead.get(q[0],(None,None))[1],prod=q[6]) for q in u['units'] if q[1]==c]
            x.pay=[p for p in e['pay'] if p[1]==c]
            x.samp={s['t']:{k:s[k+name] for k in('tiles','gold','units','castleHp')} for s in j['samples']}
            sc=(SCA if setname in('s2A','s1A') else SC)[x.name]['steps']
            x.steps=[]
            pp=[[],[],[],[]]
            for q in sc: pp[int(q['phaseIndex'])].append(q)
            for q in sum(pp,[]):
                a=int(q['actionType']); x.steps.append(('Place','Upgr','Prod','Res')[a:a+1]+((C.B[int(q['buildingType'])] if a<2 else '/'.join(q['pattern'] or [C.U[int(q['unitType'])]]) if a==2 else 'g%s%s'%(q.get('upgradeGroup',0),q.get('upgradeStat',0))),float(q['delaySecondsNormal']),int(q['targetBuildingLine'])))
            infer(x); g.s[c]=x
    def by(g,name): return [x for x in g.s.values() if x.name==name][0]
PRE={'WarAcademy':'TrainingCamp','HumanBarracks':'WarAcademy','Armory':'Gunsmith','WeaponForge':'Armory','VehicleBay':'Garage','BlazeConduit':'FireSpire','InfernoCore':'BlazeConduit','TidalNexus':'AquaSpring','OceanicHeart':'TidalNexus','TerraForge':'StoneMound','GaeaSanctum':'TerraForge','PrimalDen':'PrimalAltar','PrimalSanctuary':'PrimalDen','FeralDen':'FeralAltar','FeralSanctuary':'FeralDen','FloralNursery':'SporePatch'}
RES=[80,120,180,260,360]
def infer(x):
    """순서가 엄격하므로 마지막으로 확인된 단계 이전은 모두 끝난 것으로 본다. 확인: 건물 지불, 그 단계 뒤에만 나오는 유닛."""
    last=-1;x.when={}
    pays=[p for p in x.pay if p[2]!='MiningPost'];pi=0
    prodtypes_before=set()
    for i,s in enumerate(x.steps):
        if s[0]=='Place' and pi<len(pays) and pays[pi][2]==s[1]:
            x.when[i]=pays[pi][0];last=max(last,i);pi+=1
        if s[0]=='Prod':
            new=set(s[1].split('/'))-prodtypes_before
            f=[u['t']-UPT[u['type']] for u in x.units if u['type'] in new]
            if f: last=max(last,i);x.when[i]=min(f)
            prodtypes_before|=set(s[1].split('/'))
    x.last=last; x.upg=[]
    rl=Counter()
    for i,s in enumerate(x.steps[:last+1]):
        if s[0]=='Upgr':x.upg.append((i,s[1],UPCOST[PRE[s[1]]]))
        if s[0]=='Res': x.upg.append((i,s[1],RES[rl[s[1]]]));rl[s[1]]+=1
def mean(a): a=list(a); return sum(a)/len(a) if a else float('nan')
HS=frozenset(('Spirit-Expansion','Human-SiegeTech')); HT=frozenset(('Trans-RegenHold','Human-MassRush'))

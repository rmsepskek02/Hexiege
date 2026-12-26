import sys,math
from load import dist
from model import HP
# (공격력, 주기) UnitStatsConfig.asset
ST={'RabbitTrickster':(65,2),'TideSpirit':(69,3),'EmberSpirit':(59,2.2),'StreamSpirit':(59,1.15),'DustSpirit':(59,3),'BoulderSpirit':(80,4),'FlameSpirit':(30*6,3),'MushroomBomber':(70,3),'FoxMagician':(105,4),'EagleArcher':(42,1),'BloomFairy':(0,3)}
RNG={'StreamSpirit':3,'MushroomBomber':2,'FoxMagician':3,'EagleArcher':3}
def cartdmg(g,h,c,hp=620,arm=True):
    """수레가 hp 를 잃는 시각(초). 없으면 None"""
    res=sorted(float(e) for e in g.get('vres',[]))
    ev=[]
    for v in g['units'].values():
        if v['team']==h or v['type'] not in ST: continue
        if v['k'] and v['k'][3].startswith('B'): continue
        rng=RNG.get(v['type'],1)
        atk,cd=ST[v['type']]
        ts=[t for t in sorted(v['pos']) if t in c['pos'] and dist(v['pos'][t],c['pos'][t])<=rng]
        if not ts: continue
        for t in ts: ev.append((t,atk*2/cd))
    acc=0
    for t,d in sorted(ev):
        acc+=d
        if acc>=hp: return t
    return None

def dead(g,atk,hp):
    """수레 누적 피해가 hp 를 넘는가. 공격력이 낮으면 상대가 더 오래 살아 있으므로 그만큼 피해를 늘린다(발수 비)."""
    h='B' if g['m']['blueRace']=='Human' else 'R'
    c=next(u for u in g['units'].values() if u['type']=='CannonCart' and u['team']==h)
    ks=[math.ceil(HP[v['type']]/atk)/math.ceil(HP[v['type']]/186) for v in g['units'].values() if v['team']!=h and v['type'] in HP]
    m=sum(ks)/len(ks) if ks else 1
    return cartdmg(g,h,c,hp/m) is not None

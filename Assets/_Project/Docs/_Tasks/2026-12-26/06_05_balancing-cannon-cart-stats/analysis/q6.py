# Q6. 수레 피해 누적 검증: 수레 1칸 안에 있던 약한 유닛(죽을 때 대상이 건물이 아닌 것)의 초당 피해로 수레가 잡히는지 재현되나
import sys,pickle,statistics as st,math
from load import dist
G=pickle.load(open(sys.argv[1]+'/U.pkl','rb'))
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
for w in('Transcendence','Spirit'):
    X=[g for g in G if g['kind']=='core' and w in(g['m']['blueRace'],g['m']['redRace'])]
    for hp in(620,500,440,380):
        tp=fp=fn=tn=0;early=0
        for g in X:
            h='B' if g['m']['blueRace']=='Human' else 'R'
            c=next(u for u in g['units'].values() if u['type']=='CannonCart')
            p=cartdmg(g,h,c,hp) is not None;a=c['dead'] is not None
            tp+=p and a;fp+=p and not a;fn+=a and not p;tn+=not p and not a
        print(w,'수레 체력',hp,'→ 모형이 잡힘이라 한 판',tp+fp,'/',len(X),f'(실제 잡힘 {tp+fn}; 맞춤 {tp}, 거짓 잡힘 {fp}, 놓침 {fn})')

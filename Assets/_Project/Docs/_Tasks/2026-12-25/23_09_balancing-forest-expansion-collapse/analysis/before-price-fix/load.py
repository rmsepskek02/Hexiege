import json,gzip,statistics as st
from collections import defaultdict,Counter
F='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/final/'
COST=dict(Pistoleer=130,Assault=250,Sniper=380,LittleKnight=130,SpearMan=250,BattleAxe=380,Tank=400,CannonCart=250,FoxMagician=150,BearGuard=440,LionKnight=330,RhinoBreaker=330,EagleArcher=260,RabbitTrickster=115,MushroomBomber=310,BloomFairy=250,EmberSpirit=115,FlameSpirit=230,InfernoSpirit=400,DustSpirit=115,BoulderSpirit=230,QuakeSpirit=540,TideSpirit=115,StreamSpirit=230,TorrentSpirit=400)
def load(arm,bs=('ht-1','ht-2','ht-3','ht-4','hs-1','hs-2')):
    for b in bs:
        p=F+f'{arm}-alt-{b}'
        ms=[json.loads(l) for l in open(p+'.jsonl')]; us=[json.loads(l) for l in open(p+'-units.jsonl')]
        ev=defaultdict(list)
        for l in gzip.open(p+'.key.log.gz','rt'):
            if '[Balancing] ' not in l: continue
            k=l.split('[Balancing] ')[1].split()[0]; f=dict(x.split('=',1) for x in l.split() if '=' in x); f['k']=k
            if 'Match' in f: ev[f['Match']].append(f)
        for m,u in zip(ms,us):
            me='Blue' if m['blueRace']!='Human' else 'Red'; op='Red' if me=='Blue' else 'Blue'
            yield dict(b=b,m=m,u=u,ev=ev[u['matchKey']],me=me,op=op,sc=m[me.lower()+'Scenario'],osc=m[op.lower()+'Scenario'],win=m['winner']==me,dur=m['durationGameSec'])

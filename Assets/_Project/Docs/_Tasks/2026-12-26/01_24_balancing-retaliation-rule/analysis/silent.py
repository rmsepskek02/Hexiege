# 「반응 못 하고 죽은 유닛」 세기 (기존 U 기록 200판 = 번갈아 쓰기 120판 + X3의 U 80판. 새 경기는 돌리지 않음)
# 죽기 직전 위치 표본(2초 간격)에서: 자기 감지 범위 안에 적 유닛이 없고, 자기를 공격 사거리에 둔 적 유닛은 있던 죽음
# = 반격 규칙이 새로 작동할 수 있는 죽음. 실제 때린 사람 기록은 없어 거리로 본 근사값. 여유 0.5칸.
import json,glob
from collections import Counter,defaultdict
R='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/'
ST={'Pistoleer':(1,1),'Assault':(2,2),'Sniper':(5,5),'LittleKnight':(.5,1),'SpearMan':(1,1.5),'BattleAxe':(.75,1),'Tank':(3,4),'CannonCart':(3,4),'FlameSpirit':(.5,1),'EmberSpirit':(.5,1),'InfernoSpirit':(4,4),'DustSpirit':(.5,1),'BoulderSpirit':(.5,1),'TideSpirit':(.5,1),'StreamSpirit':(3,3),'TorrentSpirit':(3,3),'BearGuard':(.5,1),'FoxMagician':(3,3),'LionKnight':(.5,1),'RhinoBreaker':(.5,1),'EagleArcher':(3,3),'RabbitTrickster':(.5,1),'BloomFairy':(4,4),'MushroomBomber':(2,2),'QuakeSpirit':(.5,1)}
def cube(t): q,r=t%11,t//11; return q,r-(q-(q&1))//2
def d(a,b):
    q1,r1=cube(a);q2,r2=cube(b);return (abs(q1-q2)+abs(r1-r2)+abs(q1+r1-q2-r2))//2
tot=Counter();sil=Counter();by=Counter();typ=defaultdict(Counter);near=Counter();dist=Counter();home=Counter();games=Counter()
fs=glob.glob(R+'round3/final/U-alt-*-units.jsonl')+glob.glob(R+'final/U-x3-*-units.jsonl')
for f in sorted(fs):
    for l,ml in zip(open(f),open(f.replace('-units',''))):
        u=json.loads(l);m=json.loads(ml);assert u['mapSeed']==m['mapSeed'];T={x[0]:x for x in u['units']};S=u['samples'];race={'B':m['blueRace'],'R':m['redRace']};c={'B':u['castles'][0],'R':u['castles'][1]}
        mt='-'.join(sorted(race.values()));games[mt]+=1;i=0
        for x in sorted(u['deaths']):
            while i+1<len(S) and S[i+1][0]<=x[0]: i+=1
            s=dict(S[i][1]); me=T[x[1]]; p=x[2] if len(x)>2 else s.get(x[1])
            if p is None or me[2]=='BloomFairy': continue
            k=(mt,race[me[1]]); tot[k]+=1
            E=[(d(q,p),T[j][2]) for j,q in s.items() if T[j][1]!=me[1]]
            if any(a<=ST[me[2]][1] for a,_ in E): continue
            h=[(a,t) for a,t in E if a<=ST[t][0]+.5]
            if not h: continue
            sil[k]+=1; typ[race[me[1]]][me[2]]+=1; a,t=max(h); by[(race[me[1]],t)]+=1; dist[min(h)[0]]+=1
            other='R' if me[1]=='B' else 'B'
            near['적 성 3칸 안' if d(p,c[other])<=3 else '내 성 3칸 안' if d(p,c[me[1]])<=3 else '그 밖(길 · 적 건물)']+=1
print('경기 수',dict(games))
for k in sorted(tot): print(k,'죽음',tot[k],'반응 못 한 죽음',sil[k],f'{sil[k]/tot[k]:.0%}','경기당',round(sil[k]/games[k[0]],1))
for r in typ: print(r,'유닛별',typ[r].most_common(8)); print('   때릴 수 있던 적',[(t,n) for (q,t),n in by.most_common() if q==r][:6])
print('어디서',dict(near)); print('그 적까지 칸 수(가장 가까운)',dict(sorted(dist.items())))

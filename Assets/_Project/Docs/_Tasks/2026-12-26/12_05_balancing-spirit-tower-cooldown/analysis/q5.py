# Q2 유닛별: 골드 대비 수치, 처치한 골드, 성 피해 몫(어림: 60초마다 줄어든 성 체력을 사거리 안에 멈춰 선 유닛의 DPS×시간으로 나눔)
from common import *
from stats import U,NAME
UN={u:(U[u]) for u in U}
def dps(n,b=False): d=U[n];return d['attackPower']*d['hits']/d['attackCooldown']*(2 if b and n in('Tank','CannonCart') else 1)
print('## 설정값 효율 (100골드당)')
for n,d in U.items():
    g=d['goldCost']
    print(f"  {n:16s} {int(g):4d}g hp/100g {100*d['maxHp']/g:5.0f} dps/100g {100*dps(n)/g:5.1f} 건물dps/100g {100*dps(n,True)/g:5.1f} range {d['attackRange']} spd {d['moveSpeed']} prod {d['productionTime']}")
ALL=D['UCcore']+D['UCguard']+D['Uref']
made=Counter();kill_g=Counter();kill_n=Counter();castle=Counter();pres=Counter()
def reach(n): return int(U[n]['attackRange']/0.866)+1
for g in ALL:
    info={x[0]:x for x in g['u']['units']}
    for i,x in info.items(): made[x[2]]+=1
    for e in g['ev'].get('RETDEATH',[]):
        k=e['KillerType'] if e['KillerType']!='-' else ('(타워)' if e['Writer']=='Other' else '('+e['Writer']+':'+e['Team']+'편 사망)')
        kill_g[k]+=U[e['Type']]['goldCost'];kill_n[k]+=1
    # 성 피해
    cas=g['u']['castles'];pos={}
    W=defaultdict(float);prev={}
    for t,L in g['u']['samples']:
        cur=dict(L)
        for i,tile in cur.items():
            x=info[i];en=cas[1 if x[1]=='B' else 0]
            if prev.get(i)==tile and dist(tile,en)<=reach(x[2]): W[int((t-1)//60),x[1],x[2]]+=2*dps(x[2],True)
        prev=cur
    S=g['m']['samples'];pts=[(s['t'],s['castleHpBlue'],s['castleHpRed']) for s in S if s['t']<dur(g)-1]+[(dur(g),g['m']['castleHpBlue'],g['m']['castleHpRed'])]
    for (t0,b0,r0),(t1,b1,r1) in zip(pts,pts[1:]):
        for side,dmg in(('B',r0-r1),('R',b0-b1)):
            if dmg<=0: continue
            win=int(t0//60);items={k:v for k,v in W.items() if k[0]==win and k[1]==side}
            tot=sum(items.values())
            if tot==0: castle['(설명 안 됨)']+=dmg
            else:
                for k,v in items.items(): castle[k[2]]+=dmg*v/tot
spent={n:made[n]*U[n]['goldCost'] for n in made}
tc=sum(castle.values())
print('\n## 296판(UC core+guard+ref U). 유닛별: 생산수, 골드, 처치 골드/생산 골드, 성 피해(천)/생산 골드')
for n in sorted(made,key=lambda n:(n in('x',),U[n]['goldCost'])):
    race_='H' if n in('Pistoleer','Assault','Sniper','LittleKnight','SpearMan','BattleAxe','Tank','CannonCart') else 'S' if NAME and n.endswith('Spirit') else 'T'
    print(f"  {race_} {n:16s} {made[n]:5d}기 {spent[n]:7.0f}g  처치 {kill_g[n]/spent[n]:.2f}g/g  성피해 {castle[n]/spent[n]:.1f}/g  합산몫 처치{100*kill_g[n]/sum(kill_g.values()):.1f}% 성{100*castle[n]/tc:.1f}%")
for k in kill_g:
    if k.startswith('('): print('  ',k,kill_n[k],'처치',round(kill_g[k]),'g')
print('  성 피해 설명 안 됨',round(100*castle['(설명 안 됨)']/tc,1),'%')
for r,names in(('Human',['Pistoleer','Assault','Sniper','LittleKnight','SpearMan','BattleAxe','Tank','CannonCart']),('Spirit',[n for n in U if n.endswith('Spirit')]),('Trans',['BearGuard','FoxMagician','LionKnight','RhinoBreaker','EagleArcher','RabbitTrickster','MushroomBomber','BloomFairy'])):
    s=sum(spent.get(n,0) for n in names);print(f'{r} 유닛 골드당 처치 {sum(kill_g[n] for n in names)/s:.2f} 성피해 {sum(castle[n] for n in names)/s:.1f}')

# 타워 한두 개가 실제 기록의 부대를 몇 초 막고 몇 기를 잡나 (추정 모형). 실행: python3 sim.py
# 부대 = 기운 뒤 이긴 쪽 유닛이 진 쪽 성 5칸 안에 처음 들어온 순서 · 시각(B·C·D 72판의 실제 기록).
# 단순화: 타워만 상대(수비 유닛 · 회피 · 힐 · 방어 연구 · 스플래시 피해 무시), 적은 타워부터 때림,
# 타워 사거리 4칸에 들어온 뒤 자기 사거리(근접 0.7칸)까지 걸어감. Tank · CannonCart 는 건물에 2배.
import re,statistics as st
exec(open(__file__.replace('sim','tilt')).read().split('res={}')[0])
nm={int(n):v for v,n in re.findall(r'(\w+)\s*=\s*(\d+)',open('/home/user/Hexiege/Assets/_Project/Scripts/Domain/Unit/UnitType.cs').read())}
US={}
for b in open('/home/user/Hexiege/Assets/_Project/Resources/Config/UnitStatsConfig.asset').read().split('- unitType: ')[1:]:
    d=dict(re.findall(r'^\s+(\w+): ([\d.]+)',b,re.M)); US[nm[int(b.split()[0])]]={k:float(v) for k,v in d.items()}
cost=dict((l.split()[0],int(l.split()[2])) for l in open(S+'framerun/variants/costs.txt'))
med=lambda v: round(st.median(v),1) if v else '-'
squads=[]; rates=[]
for a in 'BCD':
    for g in G[a]:
        tl=tilt(g)
        if not tl: continue
        t0,L=tl; W={'B':'R','R':'B'}[L]; u=g['u']; U={x[0]:x for x in u['units']}; cs=u['castles'][0 if L=='B' else 1]
        first={}
        for t,s in u['samples']:
            if t<t0-20: continue
            for i,p in s:
                if U[i][1]==W and i not in first and di(p,cs)<=5: first[i]=t
        arr=sorted((t,U[i][2]) for i,t in first.items())
        if arr: squads.append(arr)
        ar=[x for x in arr if x[0]<=t0+90]
        if g['m']['durationGameSec']>t0+90: rates.append(len(ar)/90*60)
def sim(sq,hp=1050,dmg=210,cd=5.0,n=1,splash=1,rng=4.0,horizon=120):
    t0=sq[0][0]
    E=[]
    for t,ty in sq:
        s=US[ty]; r=max(s['attackRange'],0.7)
        E.append(dict(a=t-t0,go=t-t0+max(0,rng-r)/s['moveSpeed'],hp=s['maxHp'],r=r,ty=ty,next=None,
                      atk=s['attackPower']*(2 if ty in('Tank','CannonCart') else 1),cd=s['attackCooldown']))
    tw=[hp]*n; nxt=[0.0]*n; t=0.0; kills=[]; cum=[]
    while t<horizon and any(h>0 for h in tw):
        for k in range(n):
            if tw[k]<=0 or nxt[k]>t: continue
            c=[e for e in E if e['hp']>0 and e['a']<=t and e['r']<=rng]
            if not c: continue
            c.sort(key=lambda e:(max(e['r'],rng-(t-e['a'])*US[e['ty']]['moveSpeed']),e['a']))
            for e in c[:splash]:
                e['hp']-=dmg
                if e['hp']<=0: kills.append(e['ty'])
            nxt[k]=t+cd
        for e in E:
            if e['hp']>0 and e['go']<=t and (e['next'] is None or e['next']<=t):
                for k in range(n):
                    if tw[k]>0: tw[k]-=e['atk']; break
                e['next']=t+e['cd']
        t=round(t+0.1,1)
    return t,len(kills),sum(cost[x] for x in kills)
print('부대 수',len(squads),'| 기운 뒤 90초 동안 진 쪽 성 5칸에 새로 온 적 (기/분) 중앙',med(rates),f'({len(rates)}판)')
for N in(5,8,15):
    v=[s for s in squads if len(s)>=N]
    print(f'\n== 처음 {N}기 부대 {len(v)}개 | {N}기가 다 오는 데 걸린 초 중앙 {med([s[N-1][0]-s[0][0] for s in v])} | 값 중앙 {med([sum(cost[t] for _,t in s[:N]) for s in v])}골드')
    print('  구성(많은 순):',', '.join(f'{k} {c}' for k,c in Counter(t for s in v for _,t in s[:N]).most_common(8)))
    print('  팔 | 타워가 버틴 초 | 잡은 기 | 잡은 골드 | 끝까지 안 부서진 비율(120초)')
    for lab,kw in [('지금 타워 1개',{}),('체력 2100',dict(hp=2100)),('체력 3150',dict(hp=3150)),('피해 250',dict(dmg=250)),('피해 420',dict(dmg=420)),
                   ('주기 3초',dict(cd=3.0)),('범위 3기',dict(splash=3)),('체력 2100 + 주기 3초',dict(hp=2100,cd=3.0)),('체력 2100 + 범위 3',dict(hp=2100,splash=3)),
                   ('지금 타워 2개',dict(n=2)),('체력 2100 2개',dict(n=2,hp=2100)),('체력 3150 + 주기 3초 2개',dict(n=2,hp=3150,cd=3.0))]:
        r=[sim(s[:N],**kw) for s in v]
        # 부대를 다 잡아 타워가 남은 판은 버틴 초 = 120 으로 센다
        print(f'  {lab} | {med([x[0] for x in r])} | {med([x[1] for x in r])} | {med([x[2] for x in r])} | {100*sum(x[0]>=120 for x in r)/len(r):.0f}%')
# 성이 스스로 쏘는 안: 부서지지 않는 사수 하나
print('\n성 자체 공격(210 · 5초 · 4칸), 60초 동안 잡는 수 중앙:',med([sim(s,hp=10**9,horizon=60)[1] for s in squads]))
# 새 적이 계속 올 때 90초 동안 잡는 수(안 부서진다고 놓고)
for lab,kw in[('타워 1개',{}),('타워 2개',dict(n=2)),('2개 · 3초',dict(n=2,cd=3.0))]:
    v=[s for s in squads if s[-1][0]-s[0][0]>=90]
    print(f'90초 동안 {lab}: 잡음 {med([sim(s,hp=10**9,horizon=90,**kw)[1] for s in v])} / 온 적 {med([sum(t-s[0][0]<=90 for t,_ in s) for s in v])} ({len(v)}판)')
# 생산 건물 · 채굴소(체력 1500)가 부대에 부서지는 초 (쏘지 않는 건물)
for N in(3,5,8):
    v=[s for s in squads if len(s)>=N]
    print(f'체력 1500 건물을 {N}기가 때려 부수는 초 중앙',med([round(1500/sum(US[t]['attackPower']*(2 if t in('Tank','CannonCart') else 1)/US[t]['attackCooldown'] for _,t in s[:N]),1) for s in v]))

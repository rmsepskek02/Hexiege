# 외길 전투 모형 (추정). 실행: python3 lane.py  (결과 lane.txt)
# 두 성이 한 줄의 양 끝(L칸). 유닛은 성에서 나와 걸어가 가장 가까운 적을 치고, 적이 없으면 성을 친다.
# 생산: 팀 골드(시작 + 광산 수 x 10/초)로 그 경기에 실제 뽑힌 유닛 순서를 돌려 쓰며, 생산 줄 2개(120초부터 3개).
# 유닛 수치 = UnitStatsConfig.asset(수레 124), 값 = ×0.65. 한 적에게 붙는 근접은 K명까지.
# 안 넣은 것: 스킬 · 타워 · 힐 · 연구 · 광산 상실 · 건물 파괴 · 땅 · AI 판단.
import sys,glob,re,random,statistics as st
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; sys.path.insert(0,S+'framerun')
from framelib import load,costs
K_=costs('B')
nm={int(n):v for v,n in re.findall(r'(\w+)\s*=\s*(\d+)',open('/home/user/Hexiege/Assets/_Project/Scripts/Domain/Unit/UnitType.cs').read())}
US={}
for b in open('/home/user/Hexiege/Assets/_Project/Resources/Config/UnitStatsConfig.asset').read().split('- unitType: ')[1:]:
    g=lambda k:float(re.search(r'^\s+'+k+r': ([\d.]+)',b,re.M)[1]); h=re.search(r'hitFrameTimes:\n((?:\s+- [\d.]+\n)*)',b)
    n=nm[int(b.split()[0])]
    US[n]=dict(hp=g('maxHp'),atk=124 if n=='CannonCart' else g('attackPower'),n=max(1,len(h[1].split())//2),cd=g('attackCooldown'),r=g('attackRange'),det=g('detectRange'),v=g('moveSpeed'),pt=g('productionTime'))
# 실제 경기의 (두 팀 생산 순서, 광산, 시작 골드)
SET=[]
for root,l in [(S+'framerun/explore',f'{a}-frame-x-{i}') for a in 'C' for i in(1,2,3,4)]+[(S+'homerun/explore',f.split('/')[-1][:-5]) for f in sorted(glob.glob(S+'homerun/explore/final/P0-*.done'))]:
    for g in load(root,l):
        seq={c:[x[2] for x in sorted(g['u']['units'],key=lambda x:x[4]) if x[1]==c] for c in 'BR'}
        if seq['B'] and seq['R']: SET.append((seq['B'],seq['R'],g['m']['neutralMineCount'],g['m']['initialGold']))
def play(setup,seed,L=16.0,K=2,mines=None,hp=1.0,uu=1.0,cdx=1.0,castle=72000,handi=0,dt=0.25,sudden=False,spread=1.0,third=True,maxl=3,mloss=0.0,prod=1.0,home=1.0,cfire=0,catch=1.0):
    rng=random.Random(seed); sa,sb,nmine,gold0=setup; seqs=[sa,sb]
    gold=[gold0,gold0]; idx=[0,0]; lines=[[None,None],[None,None]]; U=[]; hpC=[castle,castle]
    mn=[rng.choice((1,2,2)) if mines is None else mines for _ in (0,1)]
    if nmine>=4 and mines is None: mn=[m+rng.choice((0,0,1)) for m in mn]
    T=0.0; samp=[]; hold=[handi,0]; dead=[0,0]; made=[0,0]; life=[]; ftime=[]
    while T<720:
        boost=1.25 if sudden and T>=480 else 1.0
        for s in(0,1):
            gold[s]+=(catch if sum(u['s']==s for u in U)*2<=sum(u['s']!=s for u in U) else 1.0)*10*prod*max(0.5,mn[s]-(mloss if any(u['s']!=s and abs(u['x']-(0 if s==0 else L))<L*0.4 for u in U) else 0))*dt
            if third and len(lines[s])<maxl and T>=120*(len(lines[s])-1): lines[s].append(None)
            for i,x in enumerate(lines[s]):
                if x is not None:
                    x[1]-=dt*boost
                    if x[1]<=0:
                        ty=x[0]; u=US[ty]; lines[s][i]=None
                        if hold[s]>0: hold[s]-=1; continue
                        U.append(dict(s=s,ty=ty,x=0.0 if s==0 else L,y=rng.uniform(-spread,spread),hp=u['hp']*hp,cd=rng.uniform(0,1),born=T,c=None)); made[s]+=1
                if lines[s][i] is None and seqs[s]:
                    ty=seqs[s][idx[s]%len(seqs[s])]
                    if gold[s]>=K_[ty]: gold[s]-=K_[ty]; idx[s]+=1; lines[s][i]=[ty,US[ty]['pt']]
        side=[[u for u in U if u['s']==s] for s in(0,1)]; load_={}
        for u in rng.sample(U,len(U)):
            if u['hp']<=0: continue
            d=US[u['ty']]; reach=max(d['r'],0.6); melee=d['r']<=1; best=None; bd=1e9
            for e in side[1-u['s']]:
                if e['hp']<=0: continue
                dist=((e['x']-u['x'])**2+(e['y']-u['y'])**2)**.5
                if melee and load_.get(id(e),0)>=K and dist<=reach+0.3: continue
                if dist<bd: bd=dist; best=e
            goal=L if u['s']==0 else 0.0
            if u['cd']>0: u['cd']-=dt*boost
            if best is not None and bd<=reach+0.3:
                if melee: load_[id(best)]=load_.get(id(best),0)+1
                if u['c'] is None: u['c']=T
                if best['c'] is None: best['c']=T
                if u['cd']<=0:
                    best['hp']-=d['atk']*d['n']*uu*(home if abs(best['x']-(0 if best['s']==0 else L))<=L*0.35 else 1.0); u['cd']+=d['cd']*cdx
            elif abs(goal-u['x'])<=reach:
                if u['cd']<=0:
                    hpC[1-u['s']]-=d['atk']*d['n']*(2 if u['ty'] in('Tank','CannonCart') else 1); u['cd']+=d['cd']*cdx
            else:
                step=d['v']*dt*boost
                if best is not None and bd<=max(d['det'],1.5):
                    u['x']+=(best['x']-u['x'])/bd*step; u['y']+=(best['y']-u['y'])/bd*step
                else: u['x']+=step if goal>u['x'] else -step
        if cfire and abs(T%5)<1e-9:
            for s in(0,1):
                c=[u for u in U if u['s']!=s and u['hp']>0 and abs(u['x']-(0 if s==0 else L))<=4]
                c.sort(key=lambda u:abs(u['x']-(0 if s==0 else L)))
                for e in c[:cfire]: e['hp']-=210
        for u in U:
            if u['hp']<=0:
                dead[u['s']]+=1; life.append(T-u['born'])
                if u['c'] is not None: ftime.append(T-u['c'])
        U=[u for u in U if u['hp']>0]
        T+=dt
        if abs(T%2)<1e-9:
            a=[sum(u['s']==s for u in U) for s in(0,1)]
            front=sum(u['x'] for u in U)/len(U) if U else L/2
            samp.append((T,a[0],a[1],dead[0],dead[1],front))
        if min(hpC)<=0: break
    if min(hpC)<=0: w=0 if hpC[1]<=0 else 1; forced=False
    else:
        forced=True; fr=st.mean(x[5] for x in samp[-15:]); w=0 if fr>L/2 else 1
    return dict(w=w,T=T,forced=forced,s=samp,life=sum(life)+sum(T-u['born'] for u in U),nd=max(1,len(life)),ft=ftime,made=made)
def tilt(s):
    run=None
    for t,a,b,*_ in s:
        w=0 if a>=2*max(1,b) and a-b>=4 else (1 if b>=2*max(1,a) and b-a>=4 else None)
        if w is not None and run and run[0]==w:
            if t-run[1]>=10: return run[1],1-w
        else: run=(w,t) if w is not None else None
def stats(R):
    med=lambda v:st.median(v) if v else 0; o={}
    al=lambda t:[x for r in R for row in r['s'] if row[0]==t for x in row[1:3]]
    for t in(60,240,420): v=al(t); o[f'생존{t//60}분']=round(st.mean(v),1) if v else '-'
    o['수명']=round(sum(r['life'] for r in R)/sum(r['nd'] for r in R)); o['만난뒤']=round(med([x for r in R for x in r['ft']]))
    o['6v6%']=round(100*st.mean(sum(a>=6 and b>=6 for _,a,b,*_ in r['s'])/len(r['s']) for r in R),1)
    tl=[(r,tilt(r['s'])) for r in R]; k=[(r,x) for r,x in tl if x]
    o['기운판%']=round(100*len(k)/len(R)); o['기운때']=round(med([x[0] for _,x in k]))
    bk=[]
    for r,(t,L_) in k:
        ok=[row[0]>t and row[1+L_]>=row[2-L_]>0 for row in r['s']]
        bk.append(any(all(ok[i:i+15]) and len(ok[i:i+15])==15 for i in range(len(ok))))
    o['되찾음%']=round(100*st.mean(bk)) if bk else 0
    for tt in(90,120):
        v=[]
        for r in R:
            row=[x for x in r['s'] if x[0]==tt]
            if row and r['T']>tt and row[0][3]!=row[0][4]: v.append((row[0][3]<row[0][4])==(r['w']==0))
        o[f'{tt}초 덜잃은쪽 승%']=round(100*st.mean(v)) if v else '-'
    o['길이']=round(med([r['T'] for r in R])); o['강제%']=round(100*st.mean(r['forced'] for r in R)); o['5분미만%']=round(100*st.mean(r['T']<300 for r in R))
    o['최대(한팀)']=round(st.median(max(max(a,b) for _,a,b,*_ in r['s']) for r in R))
    return o
def runs(n=4,**kw): return [play(s,1000*i+j,**kw) for i,s in enumerate(SET) for j in range(n)]

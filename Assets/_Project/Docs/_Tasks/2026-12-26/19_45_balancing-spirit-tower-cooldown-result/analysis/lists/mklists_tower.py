# 정령 타워 주기 시험의 판 목록: 1단계 128 · 추가 128 · 2단계 320 · 확인용. 만든 파일을 다시 읽어 검사한다.
#   python3 -I mklists_tower.py make   (이미 있으면 거부)   |   check
# 맵: 표본표 towergen/gen/seeds12000.csv(시드 12000 ~ 12999)에서 광산 2 · 4개인 맵만. 칸(전략 짝 × 진영)마다 서로 다른 맵.
# 1단계와 추가는 판마다 다른 맵(128개씩). 2단계는 남은 맵이 모자라(특히 FullyOpen) 한 맵을 최대 6칸이 나눠 쓴다(몫은 맵마다 5 이하로 잡았으나 같은 묶음 안에서 겹치지 않게 하느라 2개가 6). 세 목록 사이에 겹치는 맵은 없다.
import csv,glob,random,re,sys
from collections import Counter,defaultdict
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; L=S+'stall/'
TY=['Canyon','FullyOpen','ObstacleOpen','Outer','ThreeLane']; ST={'Human':['MassRush','RangedFire','SiegeTech','TowerEconomy'],'Spirit':['ElementalRush','TowerElite','AreaAttrition','Expansion'],'Transcendence':['MobilityAssassin','RegenHold','RangedHarass','ForestExpansion']}
for r,v in ST.items():
    q=re.findall(r'^  - scenarioName: \w+-(\w+)',open(f'/home/user/Hexiege/Assets/_Project/Resources/Config/AIScenarioConfig_{r}.asset').read(),re.M); assert q==v,(r,q)
rows=[r for r in csv.reader(open(S+'towergen/gen/seeds12000.csv')) if len(r)==4 and r[0].isdigit()]
assert [int(r[0]) for r in rows]==list(range(12000,13000)) and len({r[1] for r in rows})==1000
CELL={r[0]:(r[2],r[3]) for r in rows}; HASH={r[0]:r[1] for r in rows}
OLDH={r[1] for p in('r13/gen/seeds10000.csv','ret/gen/seeds11000.csv') for r in csv.reader(open(S+p)) if len(r)==4 and r[0].isdigit()}
S1C=[(o,k,b) for o in('Human','Transcendence') for k in range(4) for b in(0,1)]   # (상대 종족, 전략, 상대가 Blue 인가)
S2C=[c for x,y in(('Human','Spirit'),('Human','Transcendence'),('Spirit','Transcendence')) for a in range(4) for b in range(4) for c in((x,a,y,b),(y,b,x,a)) if ('Spirit',1) not in((x,a),(y,b))]
assert len(S1C)==16 and len(S2C)==len(set(S2C))==80
def used_seeds():
    """앞 시험 때와 같은 훑기(ret/basis.py). 이번에 만든 것(이름에 tower)은 뺀다"""
    src=open(S+'ret/basis.py').read().split('strata=defaultdict')[0].replace("if not f.endswith((","if 'tower' in p or f in('seeds11000.csv','re10000.csv','seeds10000.csv') or not f.endswith((")
    g={}; exec(src,g); return g['used']
def l1(c,s): o,k,b=c; return f'{o},Spirit,{s},{k},1' if b else f'Spirit,{o},{s},1,{k}'
def assign(cells,quota,rng,per,cost,steps=60000):
    """칸마다 per 개의 (종류, 광산). 전체 몫은 quota 그대로 두고 두 자리를 맞바꾸며 치우침(cost)을 줄인다"""
    pool=[k for k,v in sorted(quota.items()) for _ in range(v)]; assert len(pool)==len(cells)*per; rng.shuffle(pool); A=[pool[i*per:(i+1)*per] for i in range(len(cells))]; cur=cost(A)
    for _ in range(steps):
        i,j=rng.randrange(len(cells)),rng.randrange(len(cells)); p,q=rng.randrange(per),rng.randrange(per)
        if A[i][p]==A[j][q]: continue
        A[i][p],A[j][q]=A[j][q],A[i][p]; n=cost(A)
        if n<=cur: cur=n
        else: A[i][p],A[j][q]=A[j][q],A[i][p]
    return A,cur
def sq(c): return sum(v*v for v in c.values())
def make():
    if glob.glob(L+'tower-*.txt'): sys.exit('tower 목록이 이미 있음 — 다시 만들지 않는다')
    used=used_seeds(); free=defaultdict(list)
    for r in rows:
        if r[3] in '24' and r[0] not in used: free[r[2],r[3]].append(r[0])
    print('쓸 수 있는 맵',{f'{a}-{b}':len(v) for (a,b),v in sorted(free.items())}); rng=random.Random(12000); out={}
    for tag in('s1','x'):
        # 종류 × 광산 10칸에 13개씩, 맵이 모자란 FullyOpen-4 와 ObstacleOpen-2 만 12개
        q={(t,m):13 for t in TY for m in '24'}; q['FullyOpen','4']=q['ObstacleOpen','2']=12
        def cost(A):
            c=0
            for i,a in enumerate(A): c+=6*sq(Counter(m for _,m in a))+6*sq(Counter(t for t,_ in a))
            for r in range(8): c+=3*sq(Counter(a[r][0] for a in A))+3*sq(Counter(a[r][1] for a in A))
            for f in(lambda c:c[0],lambda c:c[2],lambda c:(c[0],c[1])): c+=sq(Counter((f(S1C[i]),x) for i,a in enumerate(A) for x in a))
            return c
        A,v=assign(S1C,q,rng,8,cost)
        for r in range(8):
            B=[l1(c,free[A[i][r]].pop(0)) for i,c in enumerate(S1C)]; rng.shuffle(B); out[f'tower-{tag}-{r+1}']=B
    # 2단계: 몫은 남은 맵 × 5 를 넘지 않게
    q={('Canyon','2'):36,('Canyon','4'):37,('FullyOpen','2'):35,('FullyOpen','4'):10,('ObstacleOpen','2'):30,('ObstacleOpen','4'):35,('Outer','2'):36,('Outer','4'):36,('ThreeLane','2'):33,('ThreeLane','4'):32}
    for k,n in q.items(): assert n<=5*len(free[k]),(k,n,len(free[k]))
    pair=lambda c:tuple(sorted((c[0],c[2])))
    def cost(A):
        c=0
        for a in A: c+=20*sq(Counter(t for t,_ in a))+4*sq(Counter(m for _,m in a))
        for i in range(4): c+=sq(Counter(a[i] for a in A))
        for f in(pair,lambda c:c[0],lambda c:c[2]): c+=sq(Counter((f(S2C[i]),x) for i,a in enumerate(A) for x in a))
        return c
    A,v=assign(S2C,q,rng,4,cost,40000); left={k:list(v) for k,v in free.items()}; use=Counter()
    for p in range(4):
        o=list(range(80)); rng.shuffle(o); o.sort(key=lambda i:pair(S2C[i])); b=[[] for _ in range(4)]
        for n,i in enumerate(o):
            k=A[i][p]; s=min((s for s in left[k] if all(s!=z.split(',')[2] for z in b[n%4])),key=lambda s:(use[s],int(s))); use[s]+=1; x,a,y,c=S2C[i]; b[n%4].append(f'{x},{y},{s},{a},{c}')
        for j in range(4): rng.shuffle(b[j]); out[f'tower-s2-{4*p+j+1}']=b[j]
    # 확인용: 이미 쓴 맵에서 TowerElite 가 낀 판(앞 시험들의 목록). 네 판 · 세 판 두 묶음
    old=[]
    for f in sorted(glob.glob(L+'cart-guard-*.txt')+glob.glob(L+'ret-cross-*.txt')+glob.glob(L+'alt-*.txt')):
        for l in open(f).read().strip().split(';'):
            r=l.split(',')
            if len(r)==5 and ((r[0]=='Spirit' and r[3]=='1' and r[1]!='Spirit') or (r[1]=='Spirit' and r[4]=='1' and r[0]!='Spirit')) and l not in old: old.append(l)
    H=[l for l in old if 'Human' in l]; T=[l for l in old if 'Trans' in l]; print('이미 쓴 TowerElite 판',len(H),len(T)); out['tower-chk-1']=[H[0],T[0],H[1],T[1]]; out['tower-chk-2']=[T[2],H[2],T[3]]; out['tower-chk-3']=[H[3],T[4]]; out['tower-chk-4']=[T[5],H[4]]
    for k,v in out.items(): open(L+k+'.txt','x').write(';'.join(v))
def check():
    rd=lambda p,n:[open(f'{L}tower-{p}-{i}.txt').read().split(';') for i in range(1,n+1)]
    G={'s1':rd('s1',8),'x':rd('x',8),'s2':rd('s2',16)}; sd=lambda q:[l.split(',')[2] for l in q]; M={}
    for k,n,w in(('s1',16,128),('x',16,128),('s2',20,320)):
        B=G[k]; A=sum(B,[]); assert all(len(b)==n for b in B) and len(set(A))==w; M[k]=set(sd(A)); assert all(CELL[s][1] in '24' and 12000<=int(s)<=12999 for s in M[k])
        cell=Counter(tuple(l.split(',')[i] for i in(0,1,3,4)) for l in A); per=defaultdict(list)
        for l in A: per[tuple(l.split(',')[i] for i in(0,1,3,4))].append(l.split(',')[2])
        te=[(r[0]=='Spirit' and r[3]=='1')+(r[1]=='Spirit' and r[4]=='1') for r in(l.split(',') for l in A)]; assert all(r.split(',')[0]!=r.split(',')[1] for r in A)
        assert (len(cell),set(cell.values()))==((80,{4}) if k=='s2' else (16,{8})) and set(te)==({0} if k=='s2' else {1}) and all(len(set(v))==len(v) for v in per.values())
        print(f'\n[{k}] {w}판, 묶음 {len(B)}×{n}, 칸 {len(cell)}, 맵 {len(M[k])}개, 한 맵을 쓰는 판 수 {dict(sorted(Counter(Counter(sd(A)).values()).items()))}')
        print('  종류 × 광산(판)',{f'{a}-{b}':v for (a,b),v in sorted(Counter(CELL[s] for s in sd(A)).items())}); print('  칸마다 광산 2 의 수',dict(sorted(Counter(sum(CELL[s][1]=='2' for s in v) for v in per.values()).items())),'· 칸마다 종류 수',dict(Counter(len({CELL[s][0] for s in v}) for v in per.values())))
        print('  종족 짝 × 종류',{f'{a}/{b}':v for (a,b),v in sorted(Counter(('-'.join(sorted(l.split(',')[:2])),CELL[l.split(',')[2]][0]) for l in A).items())}); print('  묶음마다 광산 2 의 수',[sum(CELL[s][1]=='2' for s in sd(b)) for b in B],'· 묶음 안에서 같은 맵이 두 번',sum(len(set(sd(b)))<len(b) for b in B))
    for k in('s1','x'): assert len(M[k])==128
    a=M['s1']|M['x']|M['s2']; assert len(a)==sum(map(len,M.values())); u=used_seeds(); assert len(u)>300; print('\n맵',len(a),'개, 세 목록 사이 겹침 0. 앞서 쓴 시드',len(u),'개(가장 큰 것',max(map(int,u)),')와 겹침',len(a&u),'· 앞 표본표와 맵 내용이 같은 것',sum(HASH[s] in OLDH for s in a)); assert not a&u and not {HASH[s] for s in a}&OLDH
    k=sum((open(f'{L}tower-chk-{i}.txt').read().split(';') for i in range(1,5)),[]); assert len(set(k))==11 and set(sd(k))<=u; print('확인용',len(k),'판, 모두 이미 쓴 맵'); print('검사 모두 통과')
{'make':make,'check':check}[sys.argv[1]]()

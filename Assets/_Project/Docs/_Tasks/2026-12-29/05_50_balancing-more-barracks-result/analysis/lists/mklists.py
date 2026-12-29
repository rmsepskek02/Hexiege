# 점검 · 본 시험용 판 목록을 만들고(make) 다시 읽어 검사한다(check). 첫 경기 전에 한 번만 만든다(이미 있으면 거부). 앞 시험(valuerun)의 mklists.py 에서 만듦.
#   python3 -I mklists.py make|check
# 맵: towergen/gen/seeds12000.csv(시드 12000 ~ 12999, 광산 1 ~ 6개)에서 한 번도 안 쓴 것만(앞 시험 framerun 30개 · homerun 52개 · valuerun 50개도 쓴 것으로 뺀다). 맵 하나 = 판 하나, 네 팔이 같은 목록을 쓴다.
# 본 시험 48판 = 광산 6가지 × 8. 종족 짝 3 × 전략 짝 8 × 좌우 2 = 48칸을 한 번씩(전략마다 8번). 한 묶음(6판)에 광산 1 ~ 6이 하나씩, 여섯 방향이 하나씩.
# 점검(chk) 2판은 네 팔 모두.
import csv,gzip,glob,os,random,re,sys
from collections import Counter,defaultdict
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; D=S+'barrun/'; L=D+'lists/'
ST={'Human':['MassRush','RangedFire','SiegeTech','TowerEconomy'],'Spirit':['ElementalRush','TowerElite','AreaAttrition','Expansion'],'Transcendence':['MobilityAssassin','RegenHold','RangedHarass','ForestExpansion']}
for r,v in ST.items():
    assert re.findall(r'^  - scenarioName: \w+-(\w+)',open(f'/home/user/Hexiege/Assets/_Project/Resources/Config/AIScenarioConfig_{r}.asset').read(),re.M)==v
rows=[r for r in csv.reader(open(S+'towergen/gen/seeds12000.csv')) if len(r)==4 and r[0].isdigit()]
CELL={r[0]:(r[2],int(r[3])) for r in rows}; HASH={r[0]:r[1] for r in rows}; assert len(set(HASH.values()))==len(rows)==1000
OLDH={r[1] for p in('r13/gen/seeds10000.csv','ret/gen/seeds11000.csv') for r in csv.reader(open(S+p)) if len(r)==4 and r[0].isdigit()}
def used():
    """시드 12000번대가 판 목록이나 결과에 한 번이라도 나온 것(이 시험 폴더는 뺌). 맵 표본표 자체는 「쓴 것」이 아니다"""
    R='(?:Human|Spirit|Transcendence)'; pat=re.compile(rf'"mapSeed":\s*(12\d\d\d)\b|{R},{R},(12\d\d\d),\d,\d|{R}-{R}-s(12\d\d\d)-b\d|seed=(12\d\d\d)\b'); u=set(open(S+'stallrun/forbidden-seeds.txt').read().split())
    for b in(S,'/home/user/Hexiege/Assets/_Project/Docs/_Tasks/'):
        for d,ds,fs in os.walk(b):
            ds[:]=[x for x in ds if x not in('Library','Packages','buildcheck','.git','m1','m2','wk1','wk2','Assets','barrun')]
            for f in fs:
                p=os.path.join(d,f)
                if not f.endswith(('.txt','.jsonl','.key.log','.key.log.gz','.csv','.json')) or os.path.getsize(p)>5e7: continue
                if re.match(r'(M10|M15|M20|M25|L15)-bar-',f): continue   # 이 시험이 돌린 결과(사본의 Logs)는 뺀다
                # 앞 시험이 목록만 만들고 돌리지 않은 것(추가 x · 2단계 s2)은 「쓴 것」이 아니다(서든데스 Plan 4-4의 289개). 돌렸다면 결과 jsonl 에서 잡힌다
                if re.match(r'tower-(x|s2)-\d+\.txt$',f): continue
                try: s=(gzip.open if p.endswith('.gz') else open)(p,'rt',errors='replace').read()
                except (OSError,EOFError): continue
                for x in pat.findall(s): u.add(next(filter(None,x)))
    for p in glob.glob(S+'racerun/up[12]/Logs/*.jsonl'):
        if re.search(r'/(M10|M15|M20|M25|L15)-bar-',p): continue
        for x in pat.findall(open(p,errors='replace').read()): u.add(next(filter(None,x)))
    return u
PAIR=[('Human','Spirit'),('Human','Transcendence'),('Spirit','Transcendence')]
def make():
    if os.listdir(L): sys.exit('이미 목록이 있음 — 다시 만들지 않는다')
    U=used(); free=defaultdict(list)
    for r in rows:
        if r[0] not in U and r[1] not in OLDH: free[r[2],int(r[3])].append(r[0])
    left=lambda: {f'{a}-{b}':len(v) for (a,b),v in sorted(free.items())}
    print('쓴 시드(12000번대 포함)',len(U),'· 남은 맵',sum(map(len,free.values())),left()); rng=random.Random(20261231)
    TY={m:[t for t in('Canyon','FullyOpen','ObstacleOpen','Outer','ThreeLane') if free.get((t,m))] for m in range(1,7)}
    # 전략 짝: 앞 네 묶음과 뒤 네 묶음이 서로 다른 어긋남을 쓴다 → 전략 짝 24개가 좌우를 바꿔 두 번씩, 전략마다 8번
    SH=[(0,1,2),(2,3,1)]; best=None
    for _ in range(6000):
        B=[]
        for b in range(8):
            mines=list(range(1,7)); rng.shuffle(mines)
            for i,(p,side) in enumerate((p,s) for p in range(3) for s in(0,1)):
                k=(b%4+2*side)%4; B.append(dict(b=b,p=PAIR[p],side=side,a=k,c=(k+SH[b//4][p])%4,m=mines[i]))
        for m in range(1,7):
            G=[x for x in B if x['m']==m]; t=(TY[m]*8)[:8] if len(TY[m])<4 else (rng.sample(TY[m],len(TY[m]))*2)[:8]; rng.shuffle(t)
            for x,y in zip(G,t): x['t']=y
        q=lambda f:sum(v*v for v in Counter(map(f,B)).values())
        c=3*q(lambda x:(x['p'],x['m']))+3*q(lambda x:(x['side'],x['m']))+q(lambda x:(x['p'],x['side'],x['m']))+3*q(lambda x:x['t'])+2*q(lambda x:(x['p'],x['t']))+q(lambda x:(x['b'],x['t']))
        # 같은 전략이 광산이 적은 맵(1~3)과 많은 맵(4~6)에 네 번씩, 앞뒤 네 묶음에서도 고르게
        c+=2*sum(v*v for v in Counter((r,k,x['m']>3) for x in B for r,k in((x['p'][0],x['a']),(x['p'][1],x['c']))).values())
        if best is None or c<best[0]: best=(c,B)
    def line(x,s):
        (r1,r2),a,c=x['p'],x['a'],x['c']; return f'{r2},{r1},{s},{c},{a}' if x['side'] else f'{r1},{r2},{s},{a},{c}'
    pop=lambda t,m: free[t,m].pop(rng.randrange(len(free[t,m])))
    for b in range(8):
        O=[line(x,pop(x['t'],x['m'])) for x in best[1] if x['b']==b]; rng.shuffle(O); open(L+f'bar-x-{b+1}.txt','x').write(';'.join(O))
    X=lambda p,side,a,c,t,m: line(dict(p=PAIR[p],side=side,a=a,c=c),pop(t,m))
    open(L+'bar-chk-1.txt','x').write(X(0,0,0,1,TY[6][0],6)); open(L+'bar-chk-2.txt','x').write(X(1,1,2,1,TY[5][0],5))
    print('이 시험이 가져간 뒤 남은 맵',sum(map(len,free.values())),left())
def check():
    rd=lambda n:[l.split(',') for l in open(L+n+'.txt').read().split(';')]
    X=[rd(f'bar-x-{b}') for b in range(1,9)]; A=sum(X,[]); K=sum((rd(f'bar-{k}-{i}') for k in('chk',) for i in(1,2)),[]); al=[l[2] for l in A+K]
    assert len(A)==48 and len(set(al))==len(al)==50 and all(l[0]!=l[1] for l in A+K); U=used(); assert not set(al)&U and not {HASH[s] for s in al}&OLDH
    fr={x for f in glob.glob(S+'framerun/lists/*.txt') for x in re.findall(r',(12\d\d\d),',open(f).read())}; assert len(fr)==30 and fr<=U; hr={x for f in glob.glob(S+'homerun/lists/*.txt') for x in re.findall(r',(12\d\d\d),',open(f).read())}; assert len(hr)==52 and hr<=U and not hr&fr; vr={x for f in glob.glob(S+'valuerun/lists/*.txt') for x in re.findall(r',(12\d\d\d),',open(f).read())}; assert len(vr)==50 and vr<=U and not vr&(hr|fr)
    print('맵 50개 모두 다름 · 쓴 시드',len(U),'개(앞 세 시험의 132개 포함)와 겹침 0 · 앞 표본표와 같은 맵 0')
    assert Counter(CELL[l[2]][1] for l in A)==Counter({m:8 for m in range(1,7)}); assert all(sorted(CELL[l[2]][1] for l in b)==[1,2,3,4,5,6] and len({(l[0],l[1]) for l in b})==6 for b in X)
    s=Counter(x for l in A for x in((l[0],l[3]),(l[1],l[4]))); assert len(s)==12 and set(s.values())=={8}
    q=Counter((min((l[0],l[3]),(l[1],l[4])),max((l[0],l[3]),(l[1],l[4]))) for l in A); assert len(q)==24 and set(q.values())=={2}
    assert len({tuple(l[i] for i in(0,1,3,4)) for l in A})==48; assert Counter(l[0] for l in A)==Counter(l[1] for l in A)
    h=[Counter(x for l in A if (CELL[l[2]][1]>3)==z for x in((l[0],l[3]),(l[1],l[4]))) for z in(0,1)]
    print('본 시험 48판: 광산 수마다 8판, 묶음마다 광산 1~6 하나씩 · 여섯 방향 하나씩, 전략 12개가 8번씩, 전략 짝 24개가 좌우를 바꿔 2번씩, 적은 광산(1~3)에 나온 횟수',sorted(h[0].values()))
    print('  맵 종류',dict(sorted(Counter(CELL[l[2]][0] for l in A).items())),'\n  종류 × 광산',{f'{t}-{m}':v for (t,m),v in sorted(Counter(CELL[l[2]] for l in A).items(),key=lambda x:x[0][1])})
    print('  종족 짝 × 광산',{f"{'-'.join(x[:2] for x in p)}/{m}":v for (p,m),v in sorted(Counter((tuple(sorted(l[:2])),CELL[l[2]][1]) for l in A).items())})
    print('점검 2판:',[(','.join(l),*CELL[l[2]]) for l in K]); print('검사 모두 통과')
{'make':make,'check':check}[sys.argv[1]]()

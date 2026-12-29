# 점검 · 추가 · 본 시험의 판 목록을 만들고(make) 다시 읽어 검사한다(check). 첫 경기 전에 한 번만 만든다(이미 있으면 거부). 앞 시험(minerun)의 mklists.py 에서 만듦.
#   python3 -I mklists.py make|check|used
# 맵: maps/seeds15000.csv(시드 15000 ~ 15999). 15000번대는 _Tasks 의 모든 목록 · 기록에 한 번도 나오지 않는다(make 와 check 가 매번 센다). 맵 지문도 10000 · 12000 · 13000 · 14000번대의 표본표와 겹치지 않는지 본다(11000번대 표는 저장소에 없다).
# 본 시험 96판 = 종족 짝 3 × 전략 짝 16 × 좌우 2 를 한 번씩(전략마다 16번). 한 묶음(6판)에 광산 1 ~ 6이 하나씩, 여섯 방향이 하나씩 → 광산 1~2 · 3~4 · 5~6 이 32판씩. 두 팔이 같은 목록을 쓴다.
# 점검(chk) 4판은 두 팔 모두, 추가(add) 4판은 「존재 확인」이 안 됐을 때 W15 만. 자리가 자주 모자라던 전략(확장 · 숲 확장 · 원거리 화력 · 정령 돌격 · 재생)을 넣는다.
import csv,gzip,os,random,re,sys
from collections import Counter,defaultdict
D=os.path.dirname(os.path.abspath(__file__))+'/'; L=D+'lists/'; T='/home/user/Hexiege/Assets/_Project/Docs/_Tasks/'
ST={'Human':['MassRush','RangedFire','SiegeTech','TowerEconomy'],'Spirit':['ElementalRush','TowerElite','AreaAttrition','Expansion'],'Transcendence':['MobilityAssassin','RegenHold','RangedHarass','ForestExpansion']}
for r,v in ST.items(): assert re.findall(r'^  - scenarioName: \w+-(\w+)',open(f'/home/user/Hexiege/Assets/_Project/Resources/Config/AIScenarioConfig_{r}.asset').read(),re.M)==v
def table(f): return [r for r in csv.reader(open(f)) if len(r)>=4 and r[0].isdigit()]
rows=table(D+'maps/seeds15000.csv'); assert [int(r[0]) for r in rows]==list(range(15000,16000)) and len({r[1] for r in rows})==1000 and all(r[4]=='0' for r in rows)
CELL={r[0]:(r[2],int(r[3])) for r in rows}; HASH={r[0]:r[1] for r in rows}
OLDH={r[1] for f in(T+'2026-12-24/11_10_balancing-race-paid-buildings-result/lists/seeds10000.csv',D+'maps/seeds12000.csv',D+'maps/seeds13000.csv',D+'maps/seeds14000.csv') for r in table(f)}
def used():
    """_Tasks 의 판 목록 · 결과 · 기록 · 문서에 한 번이라도 나온 맵 시드(자릿수 상관없이 모두). 이 시험의 폴더(이름에 tower-build)는 뺀다. 맵 표본표 자체는 「쓴 것」이 아니다"""
    R='(?:Human|Spirit|Transcendence)'; pat=re.compile(rf'"(?:mapSeed|actualMapSeed)":\s*(\d+)|{R},{R},(\d+),\d,\d|{R}-{R}-s(\d+)-b\d|\b[Ss]eed=(\d+)\b'); u=set(); md=set(); n=0
    for d,ds,fs in os.walk(T):
        ds[:]=[x for x in ds if 'tower-build' not in x]
        for f in fs:
            p=os.path.join(d,f)
            if re.match(r'seeds\d+\.csv$',f) or f.endswith(('.png','.jpg')): continue
            s=(gzip.open if p.endswith('.gz') else open)(p,'rt',errors='replace').read(); n+=1
            for x in pat.findall(s): u.add(next(filter(None,x)))
            if f.endswith('.md'): md|=set(re.findall(r'(?<![\d.,])(1[0-9]\d\d\d)(?![\d.,%])',s))     # 문서의 다섯 자리 수도 시드일 수 있으니 넉넉히 쓴 것으로 치고 뺀다
    assert not [s for s in u if 15000<=int(s)<=15999],'15000번대를 쓴 목록 · 기록이 있음'
    return u|md,n
PAIR=[('Human','Spirit'),('Human','Transcendence'),('Spirit','Transcendence')]; NB=16
def line(x,s):
    (r1,r2),a,c=x['p'],x['a'],x['c']; return f'{r2},{r1},{s},{c},{a}' if x['side'] else f'{r1},{r2},{s},{a},{c}'
def cost(B):
    q=lambda f:sum(v*v for v in Counter(map(f,B)).values())
    two=lambda f: sum(v*v for v in Counter(k for x in B for k in((x['p'][0],x['a'],f(x)),(x['p'][1],x['c'],f(x)))).values())
    # 종족 짝 × 광산, 좌우 × 광산, 방향 × 광산 묶음, 맵 종류, 짝 × 종류, 묶음 × 종류, 전략 × 광산 묶음, 전략 × 앞뒤 절반, 전략 × 종류
    return 3*q(lambda x:(x['p'],x['m']))+3*q(lambda x:(x['side'],x['m']))+2*q(lambda x:(x['p'],x['side'],(x['m']+1)//2))+3*q(lambda x:x['t'])+2*q(lambda x:(x['p'],x['t']))+q(lambda x:(x['b'],x['t']))+3*two(lambda x:(x['m']+1)//2)+two(lambda x:x['b']//8)+two(lambda x:x['t'])
def make():
    if os.listdir(L): sys.exit('이미 목록이 있음 — 다시 만들지 않는다')
    U,n=used(); free=defaultdict(list)
    for r in rows:
        if r[0] not in U and r[1] not in OLDH: free[r[2],int(r[3])].append(r[0])
    print('파일',n,'개에서 쓴 시드',len(U),'· 남은 맵',sum(map(len,free.values()))); rng=random.Random(20261231)
    TY={m:sorted(t for t,k in free if k==m) for m in range(1,7)}; best=None
    for start in range(4):
        B=[]
        for p in range(3):
            for side in(0,1):
                S=[(a,c) for a in range(4) for c in range(4)]; rng.shuffle(S); B+=[dict(b=b,p=PAIR[p],side=side,a=a,c=c) for b,(a,c) in enumerate(S)]
        for b in range(NB):
            m=list(range(1,7)); rng.shuffle(m)
            for x,k in zip([x for x in B if x['b']==b],m): x['m']=k
        for m in range(1,7):
            G=[x for x in B if x['m']==m]; t=(TY[m]*NB)[:NB]; rng.shuffle(t)
            for x,y in zip(G,t): x['t']=y
        c=cost(B)
        for _ in range(25000):
            # 바꿔도 묶음의 짜임(광산 1~6 하나씩, 여섯 방향 하나씩)이 깨지지 않는 세 가지 맞바꿈만 쓴다
            k=rng.randrange(3); x=rng.choice(B)
            if k==0: y=rng.choice([z for z in B if z['b']==x['b'] and z is not x]); K=('m','t')
            elif k==1: y=rng.choice([z for z in B if z['p']==x['p'] and z['side']==x['side'] and z is not x]); K=('a','c')
            else: y=rng.choice([z for z in B if z['m']==x['m'] and z is not x]); K=('t',)
            for f in K: x[f],y[f]=y[f],x[f]
            n_=cost(B)
            if n_<=c: c=n_
            else:
                for f in K: x[f],y[f]=y[f],x[f]
        print('  시도',start,'치우침',c)
        if best is None or c<best[0]: best=(c,B)
    pop=lambda t,m: free[t,m].pop(rng.randrange(len(free[t,m])))
    for b in range(NB):
        O=[line(x,pop(x['t'],x['m'])) for x in best[1] if x['b']==b]; rng.shuffle(O); open(L+f'tower-x-{b+1}.txt','x').write(';'.join(O))
    X=lambda p,side,a,c,m: line(dict(p=PAIR[p],side=side,a=a,c=c),pop(rng.choice(TY[m]),m))
    # 점검과 추가: 지난 384판에서 「지을 칸 없음」이 잦던 전략끼리(Spirit-Expansion 25/40 · Trans-ForestExpansion 28/61 · Human-RangedFire 17/55 · Spirit-ElementalRush 21/54 · Trans-RegenHold 18/63)
    open(L+'tower-chk-1.txt','x').write(';'.join((X(0,0,1,3,2),X(1,1,1,3,4)))); open(L+'tower-chk-2.txt','x').write(';'.join((X(2,0,3,3,3),X(2,1,0,3,5))))
    open(L+'tower-add-1.txt','x').write(';'.join((X(2,1,3,3,4),X(1,0,1,3,2)))); open(L+'tower-add-2.txt','x').write(';'.join((X(0,1,1,3,5),X(2,0,3,1,3))))
def check():
    rd=lambda n:[l.split(',') for l in open(L+n+'.txt').read().split(';')]
    X=[rd(f'tower-x-{b}') for b in range(1,NB+1)]; A=sum(X,[]); K=sum((rd(f'tower-{k}-{i}') for k in('chk','add') for i in(1,2)),[]); al=[l[2] for l in A+K]; U,n=used()
    assert len(A)==96 and len(K)==8 and len(set(al))==len(al)==104 and all(l[0]!=l[1] for l in A+K); assert not set(al)&U and not {HASH[s] for s in al}&OLDH and all(s in CELL for s in al)
    print(f'맵 104개 모두 다름 · 파일 {n}개에 나온 시드 {len(U)}개와 겹침 0 · 앞 표본표(10000 · 12000 · 13000 · 14000번대)와 같은 맵 0')
    mi=lambda l:CELL[l[2]][1]; assert Counter(map(mi,A))==Counter({m:16 for m in range(1,7)}) and all(sorted(map(mi,b))==[1,2,3,4,5,6] and len({(l[0],l[1]) for l in b})==6 for b in X)
    assert len({tuple(l[i] for i in(0,1,3,4)) for l in A})==96 and set(Counter((l[0],l[1]) for l in A).values())=={16}; s=Counter(x for l in A for x in((l[0],l[3]),(l[1],l[4]))); assert len(s)==12 and set(s.values())=={16}
    h=[sorted(Counter(x for l in A if (mi(l)+1)//2==z for x in((l[0],l[3]),(l[1],l[4]))).values()) for z in(1,2,3)]
    print('본 시험 96판: 광산 수마다 16판(1~2 · 3~4 · 5~6 이 32판씩), 묶음마다 광산 1~6 하나씩 · 여섯 방향 하나씩, 전략 짝 48개가 좌우를 바꿔 한 번씩, 전략 12개가 16번씩\n  전략이 광산 1~2 / 3~4 / 5~6 에 나온 횟수',h)
    c=lambda f: {str(k):v for k,v in sorted(Counter(map(f,A)).items())}
    print('  방향 × 광산 묶음',c(lambda l:f'{l[0][:2]}-{l[1][:2]}/{(mi(l)+1)//2}'),'\n  맵 종류',c(lambda l:CELL[l[2]][0]),'\n  종류 × 광산',c(lambda l:f'{mi(l)}-{CELL[l[2]][0]}'))
    print('점검 · 추가 8판',[(','.join(l),*CELL[l[2]]) for l in K]); print('검사 모두 통과')
if __name__=='__main__':
    if sys.argv[1]=='used': U,n=used(); print(n,len(U),sorted(Counter(int(x)//1000 for x in U).items())[:40])
    else: dict(make=make,check=check)[sys.argv[1]]()

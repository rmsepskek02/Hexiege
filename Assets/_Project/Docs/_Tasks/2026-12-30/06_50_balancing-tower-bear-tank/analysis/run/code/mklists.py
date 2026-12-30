# 점검 · 추가 · 본 시험의 판 목록을 만들고(make) 다시 읽어 검사한다(check). 첫 경기 전에 한 번만 만든다(이미 있으면 거부). 앞 시험(siegerun)의 mklists.py 에서 만듦.
#   python3 -I mklists.py make|check|table|used
# 맵: maps/seeds17000.csv(시드 17000 ~ 17999). 17000번대는 _Tasks 의 모든 목록 · 기록에 한 번도 나오지 않는다(make 와 check 가 매번 센다). 맵 지문도 10000 · 12000 ~ 16000번대의 표본표와 겹치지 않는지 본다(11000번대 표는 저장소에 없다).
# 본 시험 96판(두 팔이 같은 목록)
#   곰 절반 48판 = 곰을 뽑는 전략 둘(Trans-MobilityAssassin · RegenHold) × 초월의 자리(왼쪽 · 오른쪽) × 상대 종족 둘 × 광산 1 ~ 6. 모든 칸이 정확히 1판. 상대의 전략은 곰 전략마다 넷이 3판씩
#   나머지 48판 = 종족 짝 셋이 16판씩. 인간-정령은 전략 짝 16개를 한 번씩(좌우는 바둑판으로 갈라 전략마다 2:2), 초월이 든 두 짝은 「상대 전략 4 × 곰을 안 뽑는 전략 2(RangedHarass · ForestExpansion)」를 좌우 바꿔 한 번씩
#   한 묶음(6판)에 광산 1 ~ 6이 하나씩, 곰 판이 셋씩
# 점검(chk) · 추가(add · more)는 8판씩 두 팔 모두. 곰과 타워 잡는 유닛이 타워와 만난 적이 많은 대진(지난 siegerun 96짝에서 셈)을 고른다. 본 시험의 목록과 겹치지 않는 맵을 쓴다.
import csv,gzip,os,random,re,sys
from collections import Counter,defaultdict
D=os.path.dirname(os.path.abspath(__file__))+'/'; L=D+'lists/'; T='/home/user/Hexiege/Assets/_Project/Docs/_Tasks/'
ST={'Human':['MassRush','RangedFire','SiegeTech','TowerEconomy'],'Spirit':['ElementalRush','TowerElite','AreaAttrition','Expansion'],'Transcendence':['MobilityAssassin','RegenHold','RangedHarass','ForestExpansion']}
for r,v in ST.items(): assert re.findall(r'^  - scenarioName: \w+-(\w+)',open(f'/home/user/Hexiege/Assets/_Project/Resources/Config/AIScenarioConfig_{r}.asset').read(),re.M)==v
def table(f): return [r for r in csv.reader(open(f)) if len(r)>=4 and r[0].isdigit()]
rows=table(D+'maps/seeds17000.csv'); assert [int(r[0]) for r in rows]==list(range(17000,18000)) and len({r[1] for r in rows})==1000 and all(r[4]=='0' for r in rows)
CELL={r[0]:(r[2],int(r[3])) for r in rows}; HASH={r[0]:r[1] for r in rows}
OLDH={r[1] for f in(T+'2026-12-24/11_10_balancing-race-paid-buildings-result/lists/seeds10000.csv',*(D+f'maps/seeds{n}000.csv' for n in(12,13,14,15,16))) for r in table(f)}
def used():
    """_Tasks 의 판 목록 · 결과 · 기록 · 문서에 한 번이라도 나온 맵 시드(자릿수 상관없이 모두). 이 시험의 폴더(이름에 tower-bear-tank)는 뺀다. 맵 표본표 자체는 「쓴 것」이 아니다"""
    R='(?:Human|Spirit|Transcendence)'; pat=re.compile(rf'"(?:mapSeed|actualMapSeed)":\s*(\d+)|{R},{R},(\d+),\d,\d|{R}-{R}-s(\d+)-b\d|\b[Ss]eed=(\d+)\b'); u=set(); md=set(); n=0
    for d,ds,fs in os.walk(T):
        ds[:]=[x for x in ds if 'tower-bear-tank' not in x]
        for f in fs:
            p=os.path.join(d,f)
            if re.match(r'seeds\d+\.csv$',f) or f.endswith(('.png','.jpg')): continue
            s=(gzip.open if p.endswith('.gz') else open)(p,'rt',errors='replace').read(); n+=1
            for x in pat.findall(s): u.add(next(filter(None,x)))
            if f.endswith('.md'): md|=set(re.findall(r'(?<![\d.,])(1[0-9]\d\d\d)(?![\d.,%])',s))     # 문서의 다섯 자리 수도 시드일 수 있으니 넉넉히 쓴 것으로 치고 뺀다
    assert not [s for s in u if 17000<=int(s)<=17999],'17000번대를 쓴 목록 · 기록이 있음'
    assert any(16000<=int(s)<=16999 for s in u),'지난 시험(16000번대)의 시드가 안 보임: 찾는 방법이 잘못됨'
    return u|md,n
NB=16; RACE=('Human','Spirit'); TR='Transcendence'
def line(x,s):
    """x: p=(첫 종족, 둘째 종족), a · c = 그 전략 번호, side=1 이면 좌우를 바꿔 적는다"""
    (r1,r2),a,c=x['p'],x['a'],x['c']; return f'{r2},{r1},{s},{c},{a}' if x['side'] else f'{r1},{r2},{s},{a},{c}'
def cost(B):
    q=lambda f,G=B:sum(v*v for v in Counter(map(f,G)).values()); bear=[x for x in B if x['bear']]; rest=[x for x in B if not x['bear']]
    two=lambda f: sum(v*v for v in Counter(k for x in B for k in((x['p'][0],x['a'],f(x)),(x['p'][1],x['c'],f(x)))).values()); z=lambda x:(x['m']+1)//2
    # 상대 전략 × 곰 전략 · 자리(곰 판), 짝 × 광산 · 좌우 × 광산(나머지), 묶음 × 방향, 맵 종류, 짝 × 종류, 묶음 × 종류, 전략 × 광산 묶음 · 앞뒤 절반 · 맵 종류
    return 20*q(lambda x:(x['p'][0],x['a'],x['c']),bear)+8*q(lambda x:(x['p'][0],x['a'],x['side']),bear)+4*q(lambda x:(x['p'][0],x['a'],z(x)),bear)+4*q(lambda x:(x['p'],x['m']),rest)+3*q(lambda x:(x['side'],x['m']),rest) \
        +3*q(lambda x:(x['b'],x['p'],x['side']))+2*q(lambda x:(x['b'],x['p']))+3*q(lambda x:x['t'])+2*q(lambda x:(x['p'],x['t']))+2*q(lambda x:(x['bear'],x['t']))+q(lambda x:(x['b'],x['t']))+3*two(z)+two(lambda x:x['b']//8)+two(lambda x:x['t'])
def make():
    if os.listdir(L): sys.exit('이미 목록이 있음 — 다시 만들지 않는다')
    U,n=used(); free=defaultdict(list)
    for r in rows:
        if r[0] not in U and r[1] not in OLDH: free[r[2],int(r[3])].append(r[0])
    print('파일',n,'개에서 쓴 시드',len(U),'· 남은 맵',sum(map(len,free.values()))); rng=random.Random(20261230)
    TY={m:sorted(t for t,k in free if k==m) for m in range(1,7)}; best=None
    for start in range(4):
        P=[dict(bear=1,p=(r,TR),a=None,c=c,side=s,m=m) for r in RACE for c in(0,1) for s in(0,1) for m in range(1,7)]
        for r in RACE:      # 상대 전략: 종족마다 24판에 넷이 6판씩
            v=[0,1,2,3]*6; rng.shuffle(v)
            for x,y in zip([x for x in P if x['p'][0]==r],v): x['a']=y
        Q=[dict(bear=0,p=RACE,a=a,c=c,side=(a+c)%2) for a in range(4) for c in range(4)]+[dict(bear=0,p=(r,TR),a=a,c=c,side=s) for r in RACE for a in range(4) for c in(2,3) for s in(0,1)]
        rng.shuffle(Q)
        for i,x in enumerate(Q): x['m']=i%6+1
        B=P+Q; half={}      # 묶음마다 곰 판이 셋: 광산 수마다 곰 판이 들어갈 묶음 여덟을 고르되 묶음의 합이 3이 되게
        while True:
            tot=[0]*NB; ok=1
            for m in range(1,7):
                o=sorted(range(NB),key=lambda b:(tot[b],rng.random()))[:8]; half[m]=o
                for b in o: tot[b]+=1
            if set(tot)=={3}: break
        for m in range(1,7):
            for G,bs in(([x for x in P if x['m']==m],half[m]),([x for x in Q if x['m']==m],[b for b in range(NB) if b not in half[m]])):
                bs=list(bs); rng.shuffle(bs)
                for x,b in zip(G,bs): x['b']=b
            G=[x for x in B if x['m']==m]; t=(TY[m]*NB)[:NB]; rng.shuffle(t)
            for x,y in zip(G,t): x['t']=y
        c=cost(B)
        for _ in range(40000):
            # 바꿔도 짜임(곰 판의 칸마다 1판, 묶음의 광산 1~6 하나씩, 곰 판 셋씩)이 깨지지 않는 네 가지 맞바꿈만 쓴다
            k=rng.randrange(4); x=rng.choice(B)
            if k==0: y=rng.choice([z for z in P if z['p']==x['p'] and z is not x]) if x['bear'] else None; K=('a',)
            elif k==1: y=rng.choice([z for z in B if z['bear']==x['bear'] and z['m']==x['m'] and z is not x]); K=('b',)
            elif k==2: y=rng.choice([z for z in Q if z is not x]) if not x['bear'] else None; K=('m','b','t')
            else: y=rng.choice([z for z in B if z['m']==x['m'] and z is not x]); K=('t',)
            if y is None: continue
            for f in K: x[f],y[f]=y[f],x[f]
            n_=cost(B)
            if n_<=c: c=n_
            else:
                for f in K: x[f],y[f]=y[f],x[f]
        print('  시도',start,'치우침',c)
        if best is None or c<best[0]: best=(c,B)
    pop=lambda t,m: free[t,m].pop(rng.randrange(len(free[t,m])))
    for b in range(NB):
        O=[line(x,pop(x['t'],x['m'])) for x in best[1] if x['b']==b]; rng.shuffle(O); open(L+f'bear-x-{b+1}.txt','x').write(';'.join(O))
    X=lambda r,a,c,side,m: line(dict(p=(r,TR),side=side,a=a,c=c),pop(rng.choice(TY[m]),m)); H,E=RACE
    # 지난 96짝에서: 곰은 두 전략만, 전차는 Human-SiegeTech 만, 저격총병은 Human-MassRush · RangedFire 만, 인페르노는 Spirit-ElementalRush · AreaAttrition 만 뽑았다. 타워를 많이 짓는 쪽은 Human-TowerEconomy(포탄) · Spirit-TowerElite(즉발)
    for n_,q in {'chk-1':((H,3,1,0,3),(E,1,1,1,4),(H,1,0,0,3),(E,0,1,1,5)),'chk-2':((E,1,0,0,3),(H,3,1,1,4),(H,2,0,0,2),(H,0,1,1,5)),'add-1':((H,1,1,0,3),(E,0,1,1,4),(H,0,1,0,2),(H,2,1,1,5)),'add-2':((H,1,0,1,4),(E,1,1,0,3),(H,3,0,0,5),(H,0,0,1,3)),
                 'more-1':((H,1,2,0,3),(H,3,1,1,5),(H,1,1,1,4),(E,2,1,0,3)),'more-2':((H,0,1,0,4),(E,1,1,1,5),(H,3,1,0,3),(H,1,2,1,2))}.items(): open(L+f'bear-{n_}.txt','x').write(';'.join(X(*x) for x in q))
def games():
    rd=lambda n:[l.split(',') for l in open(L+n+'.txt').read().split(';')]; return [rd(f'bear-x-{b}') for b in range(1,NB+1)],sum((rd(f'bear-{k}-{i}') for k in('chk','add','more') for i in(1,2)),[])
teams=lambda l: ((l[0],ST[l[0]][int(l[3])],'왼'),(l[1],ST[l[1]][int(l[4])],'오')); mi=lambda l:CELL[l[2]][1]
isbear=lambda l: any(r==TR and s in ST[TR][:2] for r,s,_ in teams(l))
def show_table(A):
    """전략별 판 수와 고르기"""
    B=[l for l in A if isbear(l)]; print('전략 | 판 | 곰 판의 상대로 | 왼쪽 | 오른쪽 | 광산 1~2 | 3~4 | 5~6')
    for r,v in ST.items():
        for s in v:
            G=[(l,t) for l in A for t in teams(l) if t[:2]==(r,s)]
            print(f"{'Trans' if r==TR else r}-{s} | {len(G)} | {sum(isbear(l) for l,_ in G)} | {sum(t[2]=='왼' for _,t in G)} | {sum(t[2]=='오' for _,t in G)} | "+' | '.join(str(sum((mi(l)+1)//2==z for l,_ in G)) for z in(1,2,3)))
    print('종족 짝',dict(Counter('-'.join(sorted((l[0],l[1]))) for l in A)),'· 종족별 팀 수',dict(Counter(r for l in A for r in l[:2])))
    print('곰 전략 × 상대 전략',{f'{a[:4]}×{b}':n for (a,b),n in sorted(Counter((next(s for r,s,_ in teams(l) if r==TR),next(s for r,s,_ in teams(l) if r!=TR)) for l in B).items())})
def check():
    X,K=games(); A=sum(X,[]); al=[l[2] for l in A+K]; U,n=used()
    assert len(A)==96 and len(K)==24 and len(set(al))==len(al)==120 and all(l[0]!=l[1] for l in A+K); assert not set(al)&U and not {HASH[s] for s in al}&OLDH and all(s in CELL for s in al)
    print(f'맵 120개 모두 다름 · 파일 {n}개에 나온 시드 {len(U)}개와 겹침 0 · 앞 표본표(10000 · 12000 ~ 16000번대)와 같은 맵 0')
    assert Counter(map(mi,A))==Counter({m:16 for m in range(1,7)}) and all(sorted(map(mi,b))==[1,2,3,4,5,6] and sum(map(isbear,b))==3 for b in X)
    B=[l for l in A if isbear(l)]; key=lambda l: next((s,w,mi(l)) for r,s,w in teams(l) if r==TR)+(next(r for r in l[:2] if r!=TR),)
    assert len(B)==48 and len(set(map(key,B)))==48 and all(isbear(l) for l in K if 'RangedHarass' not in str(teams(l)))
    s=Counter((r,s) for l in A for r,s,_ in teams(l)); assert {s[TR,x] for x in ST[TR][:2]}=={24} and {s[TR,x] for x in ST[TR][2:]}=={16} and {s[r,x] for r in RACE for x in ST[r]}=={14},s
    w=Counter((r,s,w) for l in A for r,s,w in teams(l)); assert all(abs(w[r,x,'왼']-w[r,x,'오'])<=2 for r in ST for x in ST[r]),w
    o=Counter((next(s for r,s,_ in teams(l) if r==TR),next(s for r,s,_ in teams(l) if r!=TR)) for l in B); assert set(o.values())=={3} and len(o)==16,o
    print('곰 판 48: 곰 전략 2 × 자리 2 × 상대 종족 2 × 광산 1~6 의 48칸이 1판씩, 곰 전략 × 상대 전략 16칸이 3판씩. 광산 수마다 16판, 묶음마다 광산 1~6 하나씩 · 곰 판 셋씩'); show_table(A)
    print('맵 종류',dict(Counter(CELL[l[2]][0] for l in A)),'· 곰 판',dict(Counter(CELL[l[2]][0] for l in B))); print('검사 모두 통과')
if __name__=='__main__':
    if sys.argv[1]=='used': U,n=used(); print(n,len(U),sorted(Counter(int(x)//1000 for x in U).items())[:40])
    elif sys.argv[1]=='table': show_table(sum(games()[0],[]))
    else: dict(make=make,check=check)[sys.argv[1]]()

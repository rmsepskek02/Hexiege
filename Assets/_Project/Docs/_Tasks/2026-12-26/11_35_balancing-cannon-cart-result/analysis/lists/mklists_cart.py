# 수레 시험의 판 목록(핵심 120 · 지킴 96 · 참고 80)과 확인용 10판을 만들고, 만든 파일을 다시 읽어 검사한다.
#   python3 -I mklists_cart.py make   (이미 있으면 거부)   |   check
# 맵: 표본표 ret/gen/seeds11000.csv(시드 11000 ~ 11999)에서 광산 2개 · 4개인 맵만, 표에 적힌 차례대로 앞에서부터. 핵심 → 지킴 → 참고 차례로 가져가고 한 번 쓴 맵은 다시 안 쓴다.
import csv,glob,re,sys
from collections import Counter,defaultdict
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; L=S+'stall/'
TY=['Canyon','FullyOpen','ObstacleOpen','Outer','ThreeLane']; ST={'Human':['MassRush','RangedFire','SiegeTech','TowerEconomy'],'Spirit':['ElementalRush','TowerElite','AreaAttrition','Expansion'],'Transcendence':['MobilityAssassin','RegenHold','RangedHarass','ForestExpansion']}
# 전략 번호는 설정 파일에 적힌 차례다. 위 표가 저장소의 AIScenarioConfig 와 같은지 본다
for r,v in ST.items():
    q=re.findall(r'^  - scenarioName: \w+-(\w+)',open(f'/home/user/Hexiege/Assets/_Project/Resources/Config/AIScenarioConfig_{r}.asset').read(),re.M); assert q==v,(r,q)
print('전략 번호 확인:',{r:dict(enumerate(v)) for r,v in ST.items()})
rows=[r for r in csv.reader(open(S+'ret/gen/seeds11000.csv')) if len(r)==4 and r[0].isdigit()]
assert [int(r[0]) for r in rows]==list(range(11000,12000)) and len({r[1] for r in rows})==1000
CELL={r[0]:(r[2],r[3]) for r in rows}
# ── 이미 쓴 시드: 앞 시험 때와 같은 훑기(ret/basis.py)를 그대로 쓴다. 이번에 만든 cart 목록은 뺀다 ──
def used_seeds():
    src=open(S+'ret/basis.py').read().split('strata=defaultdict')[0].replace("if not f.endswith((","if f.startswith('cart-') or 'cartgen' in p or f=='seeds11000.csv' or not f.endswith((")
    g={}; exec(src,g); return g['used']
def make():
    if glob.glob(L+'cart-*.txt'): sys.exit('cart 목록이 이미 있음 — 다시 만들지 않는다')
    used=used_seeds(); forb=set(open(S+'stallrun/forbidden-seeds.txt').read().split()); free=defaultdict(list)
    for r in rows:
        if r[3] in '24' and r[0] not in used|forb: free[r[2],r[3]].append(r[0])
    print('쓸 수 있는 맵',{f'{a}-{b}':len(v) for (a,b),v in sorted(free.items())}); take=lambda t,m:free[t,m].pop(0)
    out=defaultdict(list); line=lambda h,x,s,a,b,hb:f'{h},{x},{s},{a},{b}' if hb else f'{x},{h},{s},{b},{a}'
    # 핵심: 종류마다 12개(광산 2 · 4 번갈아). 묶음 b 는 종류마다 (2b, 2b+1)번째 맵. 맵마다 초월 1판 + 정령 1판이고, 두 판의 인간 진영은 서로 반대
    core={t:[take(t,'24'[n%2]) for n in range(12)] for t in TY}
    for b in range(6):
        for i,t in enumerate(TY):
            for n in(2*b,2*b+1):
                f=(b+i)%2==0; s=core[t][n]; out[f'cart-core-{b+1}']+=[line('Human','Transcendence',s,2,3,f),line('Human','Spirit',s,2,3,not f)]
    # 지킴: 상대 전략 6 × 인간 진영 2 = 12칸, 칸마다 8판. 묶음마다 칸마다 2판
    opp=[('Spirit',a) for a in(0,1,2)]+[('Transcendence',a) for a in(0,1,2)]; GT=['Outer','FullyOpen','Canyon','ObstacleOpen','ThreeLane']   # 20판이 되는 종류를 맵이 가장 많은 Outer 로 둔다
    for c in range(4):
        for h in(0,1):
            for r in range(12):
                k=24*c+12*h+r; x,a=opp[r//2]; out[f'cart-guard-{c+1}'].append(line('Human',x,take(GT[k%5],'24'[(c+h+r+r//2)%2]),2,a,r%2==0))
    # 참고: 앞 시험의 교차 96(종족 쌍 × 전략 짝 × 진영)에서 SiegeTech 가 든 16판을 뺀 80판
    g=0
    for x,y in(('Human','Transcendence'),('Human','Spirit'),('Transcendence','Spirit')):
        for a in range(4):
            for b in range(4):
                if x=='Human' and a==2: continue
                for side in(0,1):
                    s=take(TY[g%5],'24'[(g//5+g//10)%2]); out[f'cart-ref-{(g//2)%4+1}'].append(line(x,y,s,a,b,side==0)); g+=1
    # 확인용 10판: 이미 쓴 맵(앞 시험의 핵심 목록)에서 두 대진 5판씩. 묶음 1 ~ 5 의 첫 번째 맵
    for i in range(1,6): out['cart-chk'].append(next(l for l in open(f'{L}ret-core-{i}.txt').read().split(';') if ('Transcendence' in l)))
    for i in range(1,6): out['cart-chk'].append([l for l in open(f'{L}ret-core-{i}.txt').read().split(';') if 'Spirit' in l][3])
    for k,v in out.items(): open(L+k+'.txt','x').write(';'.join(v))
    left={f'{a}-{b}':len(v) for (a,b),v in sorted(free.items())}; print('남은 맵(추가 측정용)',left); tl={t:left[t+'-2']+left[t+'-4'] for t in TY}
    print('추가 핵심(종류마다 12):',{t:tl[t]>=12 for t in TY},'· 추가 지킴(종류마다 19 ~ 20):',{t:tl[t]>=19 for t in TY},'· 둘 다(31 ~ 32):',{t:tl[t]>=31 for t in TY})
def check():
    rd=lambda p,n:[open(f'{L}cart-{p}-{i}.txt').read().split(';') for i in range(1,n+1)]
    C,G,X=rd('core',6),rd('guard',4),rd('ref',4); sizes=[[len(b) for b in q] for q in(C,G,X)]; print('묶음 크기',sizes); assert sizes==[[20]*6,[24]*4,[20]*4]
    c,g,x=(sum(q,[]) for q in(C,G,X)); sd=lambda q:[l.split(',')[2] for l in q]; tot=2*(len(c)+len(g))+len(x); print('합(두 팔)',tot,'판'); assert tot==512 and len(set(c+g+x))==296
    mc,mg,mx=set(sd(c)),set(sd(g)),set(sd(x)); assert len(mc)==60 and len(mg)==96 and len(mx)==80 and not(mc&mg or mc&mx or mg&mx) and set(Counter(sd(c)).values())=={2}
    allm=mc|mg|mx; assert all(CELL[s][1] in '24' and 11000<=int(s)<=11999 for s in allm); u=used_seeds(); forb=set(open(S+'stallrun/forbidden-seeds.txt').read().split()); print('맵',len(allm),'개. 앞서 쓴 시드와 겹침',len(allm&u),'· 금지 시드와 겹침',len(allm&forb)); assert not allm&(u|forb)
    side=lambda l:'인간Blue' if l.startswith('Human') else '인간Red'
    def opp(l): r=l.split(','); i=1 if r[0]=='Human' else 0; return ST[r[i]][int(r[3+i])]
    def names(l): r=l.split(','); return frozenset((r[i],ST[r[i]][int(r[3+i])]) for i in(0,1))
    for l in c+g: assert ('Human','SiegeTech') in names(l)
    for l in x: assert ('Human','SiegeTech') not in names(l)
    print('\n핵심: 상대 × 진영',dict(Counter((opp(l),side(l)) for l in c))); assert set(Counter((opp(l),side(l)) for l in c).values())=={30} and {opp(l) for l in c}=={'ForestExpansion','Expansion'}
    q=Counter((opp(l),*CELL[l.split(',')[2]],side(l)) for l in c); print('  상대 × 종류 × 광산 × 진영(칸마다):',set(q.values()),'· 칸',len(q)); assert set(q.values())=={3} and len(q)==40
    print('  종류 × 광산(맵)',dict(sorted(Counter(CELL[s] for s in mc).items())))
    print('  묶음마다 종류 · 진영(초월전)',[(dict(Counter(CELL[l.split(',')[2]][0] for l in b)),dict(Counter(side(l) for l in b if 'Trans' in l))) for b in C][:2],'...')
    q=Counter((opp(l),side(l)) for l in g); print('\n지킴: 상대 × 진영',dict(q)); assert len(q)==12 and set(q.values())=={8}
    print('  종류',dict(Counter(CELL[s][0] for s in mg)),'· 종류 × 광산',dict(sorted(Counter(CELL[s] for s in mg).items()))); assert set(Counter(CELL[s][0] for s in mg).values())<={19,20}
    print('  상대 × 광산',dict(sorted(Counter((opp(l),CELL[l.split(',')[2]][1]) for l in g).items()))); print('  종류 × 진영',dict(sorted(Counter((CELL[l.split(',')[2]][0],side(l)) for l in g).items())))
    print('  상대 × 종류',dict(sorted(Counter((opp(l),CELL[l.split(',')[2]][0]) for l in g).items()))); print('  묶음마다 상대',[set(Counter(map(opp,b)).values()) for b in G])
    old=[l for f in sorted(glob.glob(L+'ret-cross-*.txt')) for l in open(f).read().split(';')]; k=lambda l:tuple(l.split(',')[i] for i in(0,1,3,4))
    want=Counter(k(l) for l in old if ('Human','SiegeTech') not in names(l)); have=Counter(map(k,x)); print('\n참고: 앞 교차 96에서 SiegeTech 를 뺀 전략 짝 · 진영과 같음',want==have,len(have)); assert want==have and len(have)==80
    print('  종족 쌍',dict(Counter(tuple(sorted(l.split(',')[:2])) for l in x)),'· 종류 × 광산',dict(sorted(Counter(CELL[s] for s in mx).items()))); print('  종족 쌍 × 종류',dict(sorted(Counter(('/'.join(sorted(l.split(',')[:2])),CELL[l.split(',')[2]][0]) for l in x).items())))
    k=open(L+'cart-chk.txt').read().split(';'); print('\n확인용',len(k),'판, 모두 이미 쓴 맵',set(sd(k))<=u,'· 상대',dict(Counter(map(opp,k))),'· 진영',dict(Counter(map(side,k)))); assert len(set(k))==10 and set(sd(k))<=u and not set(sd(k))&allm and dict(Counter(map(opp,k)))=={'ForestExpansion':5,'Expansion':5}
    print('검사 모두 통과')
{'make':make,'check':check}[sys.argv[1]]()

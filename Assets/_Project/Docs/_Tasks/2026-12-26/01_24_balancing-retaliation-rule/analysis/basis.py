# 반격 시험 설계용 기준 숫자. 읽기만 함(새 경기 없음).
# 1) X3 시험 때 센 「남은 맵」에서 X3이 쓴 40개를 뺀 것을 지금 파일로 다시 셈  2) 기존 U 기록의 대진별 승 · 길이(맵 단위)  3) 「반응 못 한 죽음」의 적 성까지 거리
import csv,glob,gzip,os,re,json,statistics as st
from collections import Counter,defaultdict
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'
ROOTS=(S,'/tmp/claude-0/-home-user-Hexiege/','/home/user/Hexiege/Assets/_Project/Docs/_Tasks/')
R='(?:Human|Spirit|Transcendence)'; pat=re.compile(rf'"mapSeed":\s*(\d+)|{R},{R},(\d+),\d,\d|{R}-{R}-s(\d+)-b\d|\] Match \d+/\d+ .*? seed=(\d+)')
used=set()
for b in ROOTS:
    for d,ds,fs in os.walk(b):
        ds[:]=[x for x in ds if x not in('Library','Packages','buildcheck','.git','m1','m2','Assets')]
        for f in fs:
            p=os.path.join(d,f)
            if not f.endswith(('.txt','.jsonl','.key.log','.key.log.gz','.csv','.json')) or os.path.getsize(p)>3e7: continue
            try: s=(gzip.open if p.endswith('.gz') else open)(p,'rt',errors='replace').read()
            except (OSError,EOFError): continue
            for x in pat.findall(s): used.add(next(filter(None,x)))
for p in glob.glob(S+'racerun/up[12]/Logs/*.jsonl'):
    for x in pat.findall(open(p,errors='replace').read()): used.add(next(filter(None,x)))
strata=defaultdict(list);seen=set()
for r in csv.reader(open(S+'r13/gen/seeds10000.csv')):
    if len(r)!=4: continue
    seed,h,t,m=r
    if h in seen or m not in('2','4'): continue
    seen.add(h); strata[t+'-'+m].append(seed)
free={k:sum(x not in used for x in v) for k,v in sorted(strata.items())}
print('1) 남은 맵',free,'합',sum(free.values()))
def cube(t): q,r=t%11,t//11; return q,r-(q-(q&1))//2
def d(a,b):
    q1,r1=cube(a);q2,r2=cube(b);return (abs(q1-q2)+abs(r1-r2)+abs(q1+r1-q2-r2))//2
rows=defaultdict(list)
for f in glob.glob(S+'stallrun/round3/final/U-alt-*.jsonl')+glob.glob(S+'stallrun/final/U-x3-*.jsonl'):
    if 'units' in f: continue
    for l in open(f):
        m=json.loads(l); rows[(m['blueScenario'],m['redScenario'])].append(m)
g=defaultdict(list)
for (b,r),v in rows.items(): g[tuple(sorted((b,r)))]+=v
print('2) 대진별(기존 U)')
for k,v in sorted(g.items()):
    w=Counter((m['blueScenario'] if m['winner']=='Blue' else m['redScenario'] if m['winner']=='Red' else 'none') for m in v)
    print('  ',k,'판',len(v),'맵',len({m['mapSeed'] for m in v}),'승',dict(w),'300초미만',sum(m['durationGameSec']<300 for m in v),'중앙',round(st.median(m['durationGameSec'] for m in v),1))
ST={'Pistoleer':(1,1),'Assault':(2,2),'Sniper':(5,5),'LittleKnight':(.5,1),'SpearMan':(1,1.5),'BattleAxe':(.75,1),'Tank':(3,4),'CannonCart':(3,4),'FlameSpirit':(.5,1),'EmberSpirit':(.5,1),'InfernoSpirit':(4,4),'DustSpirit':(.5,1),'BoulderSpirit':(.5,1),'TideSpirit':(.5,1),'StreamSpirit':(3,3),'TorrentSpirit':(3,3),'BearGuard':(.5,1),'FoxMagician':(3,3),'LionKnight':(.5,1),'RhinoBreaker':(.5,1),'EagleArcher':(3,3),'RabbitTrickster':(.5,1),'BloomFairy':(4,4),'MushroomBomber':(2,2),'QuakeSpirit':(.5,1)}
c3=Counter();n=0
for f in glob.glob(S+'stallrun/round3/final/U-alt-*-units.jsonl')+glob.glob(S+'stallrun/final/U-x3-*-units.jsonl'):
    for l in open(f):
        u=json.loads(l);T={x[0]:x for x in u['units']};Sm=u['samples'];c={'B':u['castles'][0],'R':u['castles'][1]};i=0
        for x in sorted(u['deaths']):
            while i+1<len(Sm) and Sm[i+1][0]<=x[0]: i+=1
            s=dict(Sm[i][1]);me=T[x[1]];p=x[2] if len(x)>2 else s.get(x[1])
            if p is None or me[2]=='BloomFairy': continue
            E=[(d(q,p),T[j][2]) for j,q in s.items() if T[j][1]!=me[1]]
            if any(a<=ST[me[2]][1] for a,_ in E) or not any(a<=ST[t][0]+.5 for a,t in E): continue
            n+=1;k=d(p,c['R' if me[1]=='B' else 'B']);c3['적 성 1칸' if k<=1 else '2~3칸' if k<=3 else '더 멂']+=1
print('3) 반응 못 한 죽음',n,'적 성까지',dict(c3))

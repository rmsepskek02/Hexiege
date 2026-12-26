# 1차 · 2차 판정기가 함께 쓰는 읽기 · 셈 · 가짜 자료. 결과를 보기 전에 작성(2026-12-24).
import csv, gzip, json, os, re, statistics as st
from collections import defaultdict
SP='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad'
H,S,T='Human','Spirit','Transcendence'; RACES=(H,S,T); KO={H:'인간',S:'정령',T:'초월'}
_r=[r for r in csv.reader(open(SP+'/r13/gen/seeds10000.csv')) if r[0].isdigit() and r[3].isdigit()]
MTYPE={int(r[0]):r[2] for r in _r}; MINES={int(r[0]):int(r[3]) for r in _r}
spec=lambda l:open(f'{SP}/stall/{l}.txt').read().strip().strip(';').split(';')
CON={H:['Human-MassRush','Human-RangedFire','Human-SiegeTech','Human-TowerEconomy'],S:['Spirit-ElementalRush','Spirit-TowerElite','Spirit-AreaAttrition','Spirit-Expansion'],
     T:['Trans-MobilityAssassin','Trans-RegenHold','Trans-RangedHarass','Trans-ForestExpansion']}
# 1단계 생산 건물 → 라인, 유닛 → 라인 (AIScenarioConfig 의 targetBuildingLine 과 같은 번호)
LINE1={'TrainingCamp':0,'Gunsmith':1,'Garage':2,'FireSpire':0,'AquaSpring':1,'StoneMound':2,'PrimalAltar':0,'FeralAltar':1,'SporePatch':2}
# 모든 단계의 생산 건물 → 라인. LOST 의 Line 이 -1 일 때 종류로 찾는다
BLINE={b:i for r in ('TrainingCamp WarAcademy HumanBarracks|Gunsmith Armory WeaponForge|Garage VehicleBay','FireSpire BlazeConduit InfernoCore|AquaSpring TidalNexus OceanicHeart|StoneMound TerraForge GaeaSanctum',
       'PrimalAltar PrimalDen PrimalSanctuary|FeralAltar FeralDen FeralSanctuary|SporePatch FloralNursery') for i,s in enumerate(r.split('|')) for b in s.split()}
ULINE={u:i for r in (('LittleKnight SpearMan BattleAxe','Pistoleer Assault Sniper','CannonCart Tank'),('EmberSpirit FlameSpirit InfernoSpirit','TideSpirit StreamSpirit TorrentSpirit','DustSpirit BoulderSpirit QuakeSpirit'),
       ('RabbitTrickster RhinoBreaker BearGuard','FoxMagician EagleArcher LionKnight','MushroomBomber BloomFairy')) for i,s in enumerate(r) for u in s.split()}
rules=lambda arm:'none' if arm=='old' else 'FU' if arm in('U','UX') else 'FL' if 'L' in arm else 'F'
class Refuse(Exception): """판정 거부. 조건이 틀린 자료로는 어떤 결론도 내지 않는다."""

# ── 읽기 ──
KV=re.compile(r'(\w+)=(\S*)')
def parse_log(lines,games):
    """key.log → 경기마다 사건 묶음. PAY 줄에는 경기 이름이 없으므로 바로 앞의 「Match i/n」 줄에 붙이고, 새 진단 줄은 줄에 적힌 Match= 로 붙인다.
    한 묶음(실행 하나) 안에서만 쓰므로 묶음끼리 matchKey 가 겹쳐도 섞이지 않는다."""
    E={m['matchKey']:defaultdict(list) for m in games}; cur=None; heads=[]; bad=[]
    if len(E)!=len(games): bad.append('한 묶음 안에서 matchKey 가 겹침')
    for no,l in enumerate(lines):                 # no = 줄 순서. 부서진 순간 바로 다시 지으면 T 가 같으므로 앞뒤는 줄 순서로 가린다
        if not l.startswith('[Balancing] '): continue
        w=l[12:].split(None,1); k=w[0] if w else ''
        if k=='Match' and (h:=re.match(r'(\d+)/(\d+) .*?seed=(\d+)',w[1])):
            i=int(h[1])-1; heads.append((i,int(h[3]))); cur=games[i]['matchKey'] if i<len(games) else None
        elif k=='PAY' and w[1].startswith('OK'):
            d=dict(KV.findall(l))
            if cur: E[cur]['PAY'].append(dict(t=float(d['T']),team=d['Team'],type=d['Type'],cost=int(d['Cost']),n=no))
            else: bad.append('어느 경기인지 모르는 PAY 줄')
        elif k in('RULES','LOST','REBUILD','SKIPLAB','REBUILDWAIT','STEPEND','STEPDEFER','DEFERDONE','STEPSTALL','STEPDONE','UNITENQ','TODO180','UNITTURN'):
            d=dict(KV.findall(l))
            if d.get('Match') not in E: bad.append(f'{k} 줄의 경기 이름이 목록에 없음: {d.get("Match")}'); continue
            if k=='LOST' and d.get('Kind')=='Barracks' and int(d['Line'])<0: d['Line']=BLINE.get(d.get('Type'),-1)
            if k=='STEPSTALL':        # 필요한 건물이 없는 채 한 단계에 서 있던 시간의 이유별 최댓값(초)과 그 단계
                E[d['Match']][k].append(dict(n=no,t=float(d['T']),team=d['Team'],left=int(d['ResearchLeft']),**{r:(float(d[r+'Sec']),d[r+'At']) for r in('NoTile','Gold','Other')})); continue
            if k in('STEPDONE','UNITENQ'):      # 값을 낸 일 하나가 끝남 / 유닛 하나를 대기 줄에 등록
                E[d['Match']][k].append(dict(n=no,t=float(d['T']),team=d['Team'],kind=d.get('Kind'),what=d.get('What') or d.get('Type'),cost=int(d.get('Cost',0)),skip=d.get('Skip'),ends=d.get('EndsTurn')=='1')); continue
            if k in('TODO180','UNITTURN'):      # 180초에 남은 할 일의 수 / 경기 전체의 유닛 차례 요약. 값은 모두 숫자
                E[d['Match']][k].append(dict(n=no,t=float(d['T']),team=d['Team'],**{q:float(v) for q,v in d.items() if q not in('Match','T','Team')})); continue
            E[d['Match']][k].append(dict(n=no,t=float(d['T']) if 'T' in d else None,team=d.get('Team'),kind=d.get('Kind'),line=int(d.get('Line',-1)),type=d.get('Type'),
                sec=float(d.get('Sec',0)),rules=d.get('Rules'),phase=d.get('Phase'),step=d.get('Step'),action=d.get('Action'),blocked=d.get('Blocked'),gold=d.get('Gold')))
    if heads!=[(i,m['mapSeed']) for i,m in enumerate(games)]: bad.append('로그의 Match 줄과 결과 줄의 순서 · 시드가 다름')
    return E,bad
def load_run(d,n):
    """실행(묶음) 하나. 파일이 없으면 빈 값 → 중단 조건에서 판 수 모자람 등으로 걸린다."""
    rd=lambda p:[json.loads(l) for l in open(p,encoding='utf-8-sig') if l.strip()] if os.path.exists(p) else []
    tx=lambda p:open(p).read().split() if os.path.exists(p) else []
    g=rd(f'{d}/{n}.jsonl'); E,bad={},[]
    for p,o in((f'{d}/{n}.key.log.gz',gzip.open),(f'{d}/../{n}.key.log',open)):      # 둘째는 지난 측정(racerun)의 자리
        if os.path.exists(p):
            with o(p,'rt',encoding='utf-8',errors='replace') as f: E,bad=parse_log(f,g)
            break
    else: bad=['key.log 없음']
    a=tx(f'{d}/{n}.assets')
    return dict(g=g,u={x['matchKey']:x for x in rd(f'{d}/{n}-units.jsonl')},ev=E,logbad=bad,exit=(tx(f'{d}/{n}.exit') or ['없음'])[0],pay=[int(x) for x in tx(f'{d}/{n}.pay')],assets=a[::2])
# ── 자료 조건 ──
def conditions(D,want):
    """D[(팔, 목록)], want = {(팔, 목록): 규칙}. 판이 모자란 것은 여기서 거부하지 않고 중단 조건이 잡는다."""
    bad=[]
    for (a,l),r in D.items():
        n=f'{a}-{l}'; g=r['g']
        if not g: continue
        if [m['specLine'] for m in g]!=spec(l)[:len(g)]: bad.append(f'{n}: 판 목록 · 순서가 다름')
        bad+=[f'{n}: {x}' for x in r['logbad']]
        for m in g:
            k=m['matchKey']; e=r['ev'].get(k,{})
            if m['mapSeed']!=m['actualMapSeed']: bad.append(f'{n}: 대체 맵 {m["mapSeed"]}→{m["actualMapSeed"]}')
            if m['neutralMineCount']!=MINES.get(m['mapSeed']): bad.append(f'{n}: 광산 수가 추출표와 다름 {m["mapSeed"]}')
            if m['startingGoldUsed']!=400 or m['timeScale']!=8: bad.append(f'{n}: 시작 골드 · 배속이 다름')
            if k not in r['u']: bad.append(f'{n}: 이동 기록 없음 {k}')
            elif r['u'][k].get('error'): bad.append(f'{n}: 이동 기록 오류 {k}')
            if [x['rules'] for x in e.get('RULES',[])]!=[want[a,l]]: bad.append(f'{n}: RULES 가 {want[a,l]} 하나가 아님 {k}')
            if want[a,l]=='none':
                if any(e.get(q) for q in('STEPDEFER','DEFERDONE','STEPSTALL')): bad.append(f'{n}: 규칙이 꺼졌는데 단계 미루기 줄이 있음 {k}')
                if e.get('REBUILD') or e.get('SKIPLAB'): bad.append(f'{n}: 규칙이 꺼졌는데 재건 · 건너뛰기 줄이 있음 {k}')
            else:
                for q in('STEPEND','STEPSTALL'):
                    if sorted(x['team'] for x in e.get(q,[]))!=['Blue','Red']: bad.append(f'{n}: {q} 가 양 팀 하나씩이 아님 {k}')
        if len(r['assets'])!=3: bad.append(f'{n}: 설정 파일 지문(.assets) 없음')
    R=[(a,r['assets']) for (a,l),r in D.items() if len(r['assets'])==3]
    if len({x[2] for _,x in R})>1: bad.append('건물 수치 파일이 묶음마다 다름')
    for i,c,nm in((0,'AX','초월'),(1,'E','정령')):      # 순서 파일을 바꾸는 팔 글자. 초월은 A(12-24) · X(여우 먼저), 정령은 E
        G=[{x[i] for a,x in R if set(a)&set(c)=={q}} for q in c]+[{x[i] for a,x in R if not set(a)&set(c)}]
        if any(len(g)>1 for g in G) or len(set().union(*G))!=sum(map(len,G)): bad.append(f'{nm} 순서 파일의 지문이 팔과 맞지 않음')
    if bad: raise Refuse('; '.join(sorted(set(bad))[:10]))
dt=lambda G:st.mean(m['avgDeltaTime'] for m in G)
def stops(D):
    """갱신 간격을 뺀 중단 조건: 종료 코드, 판 수, 오류 판, 값 지불 이상."""
    w=[]
    for (a,l),r in D.items():
        n=f'{a}-{l}'; N=len(spec(l))
        if r['exit']!='0': w.append(f'{n} 종료 코드 {r["exit"]}')
        if len(r['g'])!=N: w.append(f'{n} {len(r["g"])}/{N}판')
        e=sum(bool(m['error']) or m['winner'] not in('Blue','Red','Draw') for m in r['g'])
        if e: w.append(f'{n} 오류 {e}판')
        if len(r['pay'])!=2 or r['pay'][0]<=0 or r['pay'][1]!=0: w.append(f'{n} 값 지불 기록 이상 {r["pay"]}')
    return w
# ── 자주 쓰는 셈 ── 경기 하나는 (묶음 열쇠, 경기, 유닛 기록, 로그 사건)으로 다룬다
rows=lambda D,arm,kind='':[((a,l),m,r['u'][m['matchKey']],r['ev'].get(m['matchKey'],{})) for (a,l),r in D.items() if a==arm and l.startswith(kind) for m in r['g']]
races=lambda m:{m['blueRace'],m['redRace']}
won=lambda m,what='Race':m[m['winner'].lower()+what] if m['winner'] in('Blue','Red') else None    # 무승부는 어느 쪽 승도 아니다
wins=lambda X,race:sum(won(x[1])==race for x in X)
draws=lambda X:sum(x[1]['winner']=='Draw' for x in X)
side=lambda m,name,what='Race':'Blue' if m['blue'+what]==name else 'Red' if m['red'+what]==name else None
pct=lambda a,n:f'{a}/{n} ({100*a/n:.1f}%)' if n else '0/0'
made=lambda u,team:[x for x in u['units'] if x[1]==team[0]]     # 유닛 한 줄 = [번호, 진영, 종류, ?, 나온 시각, 타일, ?]
forced=lambda m:m['endReason'].startswith('Forced') or m['endReason']=='Draw'
def zero_after(x,race,t=180):
    """그 종족의 유닛이 t초 뒤로 한 기도 안 나왔나. 나온 시각 기준(Research 3-2 · analysis/chk_final.py 와 같음). t 초 전에 끝난 판도 0 으로 센다."""
    return not any(q[4]>t for q in made(x[2],side(x[1],race)))
def lengths(X):
    d=[x[1]['durationGameSec'] for x in X]
    return f'300초 미만 {sum(v<300 for v in d)} · 300 ~ 600초 {sum(300<=v<600 for v in d)} · 600초 이상 {sum(v>=600 for v in d)} · 강제 종료 {sum(forced(x[1]) for x in X)} · 중앙값 {st.median(d):.0f}초 (n={len(d)})'
def rebuilds(X):
    """재건 수 기록. 생산 건물 = REBUILD Kind=Place. 「경기당」이 양 팀 합인지 한 팀인지 Plan 에 없어 둘 다 적는다."""
    def c(k): return [[sum(r['kind']==k and r['team']==t for r in x[3].get('REBUILD',[])) for t in('Blue','Red')] for x in X]
    p=c('Place'); g=[a+b for a,b in p]; s=[v for q in p for v in q]; f=lambda v:f'중앙값 {st.median(v):g} · 최대 {max(v)}'+(' ← 중앙값 3회 초과: 다시 검토(Plan 1-2)' if st.median(v)>3 else '')
    return f'생산 건물 재건 경기당(양 팀 합) {f(g)} / 한 팀당 {f(s)} / 업그레이드 복구 합 {sum(map(sum,c("Upgrade")))} · 연구소 재건 합 {sum(map(sum,c("Lab")))} · 연구 건너뛰기 {sum(len(x[3].get("SKIPLAB",[])) for x in X)}'
def bins(X,sc,last=600):
    """60초 구간마다 새로 나온 유닛 수. 구간 시작 때 진행 중이던 판 1판당(지난 판정기와 같은 셈)."""
    o=[]
    for lo in range(0,last,60):
        n=c=0
        for x in X:
            t=side(x[1],sc,'Scenario')
            if t and x[1]['durationGameSec']>lo: n+=1; c+=sum(lo<=q[4]<lo+60 for q in made(x[2],t))
        o.append(f'{c/n:.2f}' if n else '-')
    return ' '.join(o)
def paired(X,Y,race):
    """같은 목록 줄(종족 · 맵 · 조합 · 진영)끼리: [둘 다 승, X 만 승, Y 만 승, 둘 다 못 이김]"""
    b={(x[0][1],x[1]['specLine']):x[1] for x in Y}; o=[0]*4
    for x in X: p,q=won(x[1])==race,won(b[x[0][1],x[1]['specLine']])==race; o[0 if p and q else 1 if p else 2 if q else 3]+=1
    return o
def split_by(X,f):
    d=defaultdict(list)
    for x in X: d[f(x[1])].append(x)
    return sorted(d.items())
# ── F 동작 자료 ── (판정은 1차에서만. 2차에서는 기록)
NOTILE_LIMIT,OTHER_LIMIT=70,60     # 다시 재기 전에 정한 값(decide-stall1.txt 12번)
def f_stalls(X):
    """STEPSTALL 에서: (칸이 없어 70초 넘게 선 팀, 그 밖의 이유로 60초 넘게 선 팀, 이유별 [(초, 설명)] 큰 순서). 골드를 모으며 선 시간은 적기만 한다."""
    a={r:[] for r in('NoTile','Gold','Other')}
    for key,m,u,e in X:
        for s in e.get('STEPSTALL',[]):
            for r in a: a[r].append((s[r][0],f'{key[0]}-{key[1]} {m["matchKey"]} {s["team"]} P{s[r][1]} {s[r][0]:g}초'))
    for r in a: a[r].sort(reverse=True)
    return [t for v,t in a['NoTile'] if v>NOTILE_LIMIT],[t for v,t in a['Other'] if v>OTHER_LIMIT],a
def stall_text(X):
    """이유별 최댓값과 미룬 수를 적은 글(참고)"""
    a=f_stalls(X)[2]; c=lambda k:sum(len(x[3].get(k,[])) for x in X)
    g=[v for v,_ in a['Gold']]
    return f'건물 없이 한 단계에 선 시간의 최댓값: 칸 없음 {a["NoTile"][0][0]:g}초 · 그 밖 {a["Other"][0][0]:g}초 · 골드 모으는 중 {g[0]:g}초(참고, 60초 초과 {sum(v>60 for v in g)}팀) / 미룬 단계 {c("STEPDEFER")} · 나중에 한 연구 {c("DEFERDONE")}'
def f_action(X,limit=60):
    """(재건이 안 된 줄, 참고: 건물이 없는 단계에서 끝난 줄, 참고: 파괴 뒤 60초 안에 재건이 없던 라인).
    REBUILDWAIT 의 Sec = 골드와 칸이 있는데 재건이 안 된 연속 시간의 최댓값(경기 끝에 라인마다 한 줄). STEPEND 의 NoBuilding · NoLab · NoTile 은 골드가 모자라지 않을 때만 찍힌다."""
    w=[];s=[];n=[]
    for key,m,u,e in X:
        nm=f'{key[0]}-{key[1]} {m["matchKey"]}'; end=m['durationGameSec']
        w+=[f'{nm} {r["team"]} 라인 {r["line"]} T={r["t"]} {r["sec"]:g}초' for r in e.get('REBUILDWAIT',[]) if r['sec']>limit]
        for r in e.get('STEPEND',[]):
            if r['blocked'] in('NoBuilding','NoLab','NoTile') and re.search('Upgrade|Research',r['action'] or ''):   # Plan 은 업그레이드 · 연구 단계만 적었다
                lost=[q['t'] for q in e.get('LOST',[]) if q['team']==r['team'] and q['kind']==('Lab' if 'Research' in r['action'] else 'Barracks')]
                s.append((f'{nm} {r["team"]} P{r["phase"]}-{r["step"]} {r["action"]} {r["blocked"]} 골드 {r["gold"]}, 마지막 파괴 뒤 '+(f'{end-max(lost):.0f}초 만에 종료' if lost else '파괴 기록 없음'),end-max(lost) if lost else None))
        for q in e.get('LOST',[]):
            if q['kind']=='Barracks' and not any(b['kind']=='Place' and b['team']==q['team'] and b['line']==q['line'] and q['t']<=b['t']<=q['t']+limit for b in e.get('REBUILD',[])) and end-q['t']>limit: n.append(f'{nm} {q["team"]} 라인 {q["line"]} T={q["t"]}')
    return w,s,n
def starved(X):
    """살아 있는 생산 라인인데 그 라인 유닛이 경기 끝까지 0기인 경우. [(설명, 마지막으로 지은 뒤 끝까지 초)]
    지은 것 = 1단계 건물의 PAY OK 또는 REBUILD Place. 로그에서 마지막 LOST 보다 뒤에 있으면 살아 있음."""
    o=[]
    for key,m,u,e in X:
        for t in('Blue','Red'):
            built={}
            for p in e.get('PAY',[]):
                if p['team']==t and p['type'] in LINE1: built.setdefault(LINE1[p['type']],[]).append((p['n'],p['t']))
            for p in e.get('REBUILD',[]):
                if p['team']==t and p['kind']=='Place': built.setdefault(p['line'],[]).append((p['n'],p['t']))
            has={ULINE.get(q[2]) for q in made(u,t)}
            for ln,b in sorted(built.items()):
                lost=[q['n'] for q in e.get('LOST',[]) if q['team']==t and q['kind']=='Barracks' and q['line']==ln]; at=max(b)[1]
                if ln not in has and max(b)[0]>max(lost,default=-1): o.append((f'{key[0]}-{key[1]} {m["matchKey"]} {t} {m[t.lower()+"Scenario"]} 라인 {ln}, 지은 뒤 {m["durationGameSec"]-at:.0f}초',m['durationGameSec']-at))
    return o
def listing(out,L,n=12):
    for x in L[:n]: out('    -',x)
    if len(L)>n: out(f'    … 그 밖에 {len(L)-n}건')
# ── 가짜 자료 ──
def fake_run(arm,l,race,k):
    """목록 l 의 판을 모두 만들고 앞의 k판을 race 가 이기게 한다. 새 진단 줄은 실제 글 형식으로 만들어 parse_log 로 읽는다."""
    g=[];u={}
    for i,s in enumerate(spec(l)):
        x,y,sd,p,q=s.split(','); t='Blue' if x==race else 'Red'; o='Red' if t=='Blue' else 'Blue'; mk=f'{x}-{y}-s{sd}-b{p}-r{q}#1'
        g.append(dict(specLine=s,matchKey=mk,blueRace=x,redRace=y,blueScenario=CON[x][int(p)],redScenario=CON[y][int(q)],mapSeed=int(sd),actualMapSeed=int(sd),neutralMineCount=MINES[int(sd)],
            startingGoldUsed=400,timeScale=8,winner=t if i<k else o,endReason='CastleDestroyed',durationGameSec=450.0,avgDeltaTime=.012,error=None))
        U=[]
        for c,r in(('B',x),('R',y)):
            for tm,ty in({H:((20,'CannonCart'),(300,'LittleKnight')),S:((20,'TideSpirit'),(150,'StreamSpirit'),(300,'EmberSpirit')),T:((20,'RabbitTrickster'),(300,'MushroomBomber'))}[r]): U.append([len(U),c,ty,0,float(tm),0,1])
        u[mk]=dict(units=U,deaths=[],error=None)
    return dict(g=g,u=u,exit='0',pay=[100,0],log={m['matchKey']:[f'RULES Match={m["matchKey"]} Rules={rules(arm)}']+[f'STEPSTALL Match={m["matchKey"]} T=450.0 Team={t} NoTileSec=0.0 NoTileAt=- GoldSec=0.0 GoldAt=- OtherSec=0.0 OtherAt=- ResearchLeft=0' for t in('Blue','Red') if rules(arm)!='none']+[f'STEPEND Match={m["matchKey"]} Team={t} Phase=3 Step=4 Action=UpgradeBuilding Blocked=Gold Gold=20' for t in('Blue','Red')]+
            [f'PAY OK T=60.0 Team={t} Type=AutoTower Cost=300 Gold=317->17' for t in('Blue','Red') if m[t.lower()+'Race']==S and 'E' in arm] for m in g},
        assets=['tA' if 'A' in arm else 't0','sE' if 'E' in arm else 's0','b0'])
def finish(D):
    """가짜 로그 글을 실제와 같은 길로 읽는다."""
    for r in D.values():
        L=[]
        for i,m in enumerate(r['g']):
            L.append(f'[Balancing] Match {i+1}/{len(r["g"])} {m["blueRace"]}(x) vs {m["redRace"]}(y) seed={m["mapSeed"]} timeScale=8')
            L+=['[Balancing] '+x for x in r['log'].get(m['matchKey'],[])]+[f'[Balancing] Done {i+1}/{len(r["g"])} x']
        r['ev'],r['logbad']=parse_log(L,r['g'])
    return D

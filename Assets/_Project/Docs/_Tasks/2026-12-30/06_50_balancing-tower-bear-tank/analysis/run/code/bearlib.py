# 채점기와 실행 검사가 함께 쓰는 읽기 함수. 읽기만 한다. 앞 시험의 siegelib.py 에서 만듦(폴더는 이 파일이 있는 곳).
import csv,gzip,json,os,re
D=os.path.dirname(os.path.abspath(__file__))+'/'
KV=re.compile(r'(\w+)=(\S+)')
SHIELD=re.compile(r'^\[[\d:.]+\] \[INFO\] \[Skill/SupportSkillEffectSystem\] \[SKILL-SHIELD\] Shield(AbsorbSample|Broken|Expired|Ended) .* Target=Building, ')      # 게임이 원래 적는 건물 보호막 줄(초월의 「신목의 각성」: 건물마다 500, 8초)
def num(v):
    try: return float(v)
    except ValueError: return v
def load(root,name):
    """묶음 하나 → 경기마다 {m: 결과 줄, u: 유닛 기록, F: {줄 이름: [값들]}, S: [SUDDEN 줄], H: [(이름, 값)] 밀렸을 때 행동의 기록 순서대로, E: 더 지은 생산 건물의 기록도 같은 꼴, Z: 시작 채굴소([HOMEMINE])의 기록도 같은 꼴, Y: 타워 잡는 유닛([SIEGE])의 기록도 같은 꼴, Q: 타워의 표적과 곰이 받은 피해([BEAR])의 기록도 같은 꼴, P: 건물 보호막([SKILL-SHIELD])의 기록도 같은 꼴}"""
    P=f'{root}/final/{name}'; rd=lambda f:[json.loads(l) for l in open(f,encoding='utf-8-sig') if l.strip()]
    G=[dict(m=m,F={},S=[],H=[],E=[],Z=[],Y=[],Q=[],P=[]) for m in rd(P+'.jsonl')]; U={u['matchKey']:u for u in rd(P+'-units.jsonl')}; by={g['m']['matchKey']:g for g in G}
    assert len(by)==len(G),'경기 이름이 겹침'
    for g in G: g['u']=U.get(g['m']['matchKey'])
    cur=None      # 지금 읽는 자리의 경기. 보호막 줄에는 경기 이름이 없어서, 바로 앞에 나온 경기 이름으로 가른다(경기마다 첫머리에 RETRULE Match= 줄이 있고, 보호막은 경기가 끝날 때 모두 닫힌다)
    for l in gzip.open(P+'.key.log.gz','rt',errors='replace'):
        z=re.search(r' Match=(\S+)',l); cur=z[1] if z else cur
        s=SHIELD.match(l)
        if s: by[cur]['P'].append((s[1],{k:num(v) for k,v in re.findall(r'(\w+)=([^,\s]+)',l)})); continue
        if l.startswith(('[FRAME] ','[SUDDEN] ','[HOMEDEF] ','[EXTRA] ','[HOMEMINE] ','[SIEGE] ','[BEAR] ')):
            tag,kind=l.split(None,2)[:2]; d={k:num(v) for k,v in KV.findall(l)}; g=by[d['Match']]
            if tag=='[FRAME]': g['F'].setdefault(kind,[]).append(d)
            elif tag=='[HOMEDEF]': g['H'].append((kind,d))
            elif tag=='[EXTRA]': g['E'].append((kind,d))
            elif tag=='[HOMEMINE]': g['Z'].append((kind,d))
            elif tag=='[SIEGE]': g['Y'].append((kind,d))
            elif tag=='[BEAR]': g['Q'].append((kind,d))
            else: g['S'].append((kind,d))
    return G
def maps():
    """맵 시드 → (맵 종류, 중립 광산 수). 이번 시험은 17000번대, 나머지는 지난 기록을 다시 볼 때만"""
    return {int(r[0]):(r[2],int(r[3])) for n in(12,13,14,15,16,17) for r in csv.reader(open(D+f'maps/seeds{n}000.csv')) if len(r)==5 and r[0].isdigit()}
def costs(arm):
    """유닛 값 (이름 → 골드). 모든 팔이 ×0.65"""
    return {n:int(b) for n,a,b in(l.split() for l in open(D+'variants/costs.txt'))}
def raw(root,name):
    """key.log 의 줄 가운데 밀렸을 때 행동과 지출의 순서를 볼 줄. 경기 → [(줄 이름, 값)] 을 기록된 순서대로"""
    o={}
    for l in gzip.open(f'{root}/final/{name}.key.log.gz','rt',errors='replace'):
        e=re.match(r'\[(EXTRA|HOMEMINE)\] (\w+) ',l)      # 더 지은 건물의 줄은 이름 앞에 X, 시작 채굴소의 줄은 Z 를 붙인다(타워의 Lost 와 섞이지 않게)
        if e:
            d={k:num(v) for k,v in KV.findall(l)}; o.setdefault(d['Match'],[]).append((('X' if e[1]=='EXTRA' else 'Z')+e[2],d)); continue
        m=re.match(r'\[(HOMEDEF|Balancing)\] (On|Hold|Wait|Skip|NoTile|BesideEnd|Paid|Release|Close|Out|Spot|SpotNone|SpotEnd|RallyCheck|Built|Lost|Mine|UNITENQ|STEPDONE|PAY OK) ',l)
        if not m: continue
        d={k:num(v) for k,v in KV.findall(l)}
        if m[2]=='PAY OK':
            if d.get('Type')=='AutoTower': o.setdefault(cur,[]).append(('PAY',d))
            if d.get('Type')=='MiningPost': o.setdefault(cur,[]).append(('PAYMINE',d))
            continue
        cur=d['Match']; o.setdefault(cur,[]).append((m[2],d))
    return o
def times():
    """설정 파일의 생산 시간(원본)"""
    nm={int(n):v for v,n in re.findall(r'(\w+)\s*=\s*(\d+)',open('/home/user/Hexiege/Assets/_Project/Scripts/Domain/Unit/UnitType.cs').read())}; o={}
    for b in open(D+'variants/orig/UnitStatsConfig.asset').read().split('- unitType: ')[1:]:
        o[nm[int(b.split()[0])]]=float(re.search(r'^\s+productionTime: ([\d.]+)',b,re.M)[1])
    return o
# A1(앞 시험의 팔)은 앞 시험 자료를 다시 셈할 때만 쓴다.
# 유닛의 단계. T3G = 게임의 표(ProductionLineUnits)에서 3단계인 일곱. T3 = 앞 시험의 성적표와 타워 분석(late.py)이 쓴 여섯(사자 기사가 빠져 있음)
T3={'Sniper','BattleAxe','InfernoSpirit','QuakeSpirit','TorrentSpirit','BearGuard'}; T3G=T3|{'LionKnight'}
def tcost(arm): return dict(Human=200,Spirit=300,Transcendence=225) if arm=='A1' else dict(Human=130,Spirit=195,Transcendence=145)
# 이번 시험의 팔: H15 = 지난 시험의 H15 그대로(-bearTank off), K15 = 타워 체력 2100 + 타워 잡는 유닛 + 앞에서 맞아 주는 곰 켬(-bearTank on). 나머지는 지난 시험들의 팔로, 지난 기록으로 이 도구들을 확인할 때만 쓴다:
#   G15 = 타워 체력 2배 + 종족별 타워 잡는 유닛 켬(siegerun, -towerSiege on. 그 시험의 H15 는 이번 H15 와 같은 행동이고 [BEAR] 기록만 없다), W15 = 밀리면 타워를 제대로 짓기 켬(towerrun. 그 시험의 H15 는 이번 H15 와 같은 행동이고 [SIEGE] 기록만 없다), B15 = 시작 채굴소 다시 짓기 끔(minerun. 그 시험의 H15 는 이번 H15 와 같은 행동이고 새 기록 칸만 없다), F15 = 밀린 쪽 골드 쓰기 끔 · N15 = 규칙 둘 다 켬(goldrun), M10 ~ L15 = barrun
ARMS=('H15','K15','G15','W15','B15','F15','N15','M10','M15','M20','M25','L15'); RATE=dict(H15=15,K15=15,G15=15,W15=15,B15=15,F15=15,N15=15,M10=10,M15=15,M20=20,M25=25,L15=15); HP=dict(dict.fromkeys(ARMS,48000),L15=24000)      # 팔의 채굴소 수입 · 성 체력
MORE=set(ARMS); CAP=8; GAP=3; STEADY=3      # 생산 건물을 더 짓는 팔(모두), 총 생산 건물 상한 · 지출 간격(초) · 조건 유지(초)
NEW={'F15','N15','B15','H15','W15','G15','K15'}               # 새 기록 칸(ReadySec · Refused · Reserve · EmptyLines …)이 있는 팔
EARLY={'N15'}; BUILD={'N15','B15','H15','W15','G15','K15'}    # -loserGold 의 두 규칙: 일찍 풀기(on), 밀려도 짓기(on · build)를 켠 팔
MINELOG={'B15','H15','W15','G15','K15'}; HOMEMINE={'H15','W15','G15','K15'}; EVERY=20      # 시작 채굴소 기록([HOMEMINE])이 있는 팔, 다시 짓기를 켠 팔, 짓기를 시도하는 간격(초, mineCheckInterval)
HOMETOWER={'W15'}; EXITS=2                    # 옆 칸에도 짓는 팔(타워 상한 4), 옆 칸에 지은 뒤 생산 건물마다 남아야 하는 나올 칸 수
def cap(arm): return 4 if arm in HOMETOWER else 2      # 성 6칸 안의 타워가 이만큼이면 더 짓지 않는다
def towerlog(lst): return lst.startswith(('tower-','siege-','bear-'))      # 타워 짓기의 새 기록(NoTile · BesideEnd 줄, Paid 줄의 뒷부분)이 있는 목록인가. H15 는 지난 시험에도 있어 팔 이름으로는 못 가른다
def siegelog(lst): return lst.startswith(('siege-','bear-'))      # 타워 잡는 유닛의 기록([SIEGE])과 -towerSiege 스위치가 있는 목록인가
def bearlog(lst): return lst.startswith('bear-')      # 타워의 표적과 곰이 받은 피해의 기록([BEAR])과 -bearTank 스위치가 있는 목록인가
SIEGE={'G15'}                                  # 타워 체력 2배 + 종족별 타워 잡는 유닛을 켠 팔(지난 시험)
BEAR={'K15'}                                   # 타워 체력 2100 + 타워 잡는 유닛 + 앞에서 맞아 주는 곰을 켠 팔(이번 시험)
def towerhp(arm): return 2100 if arm in SIEGE|BEAR else 1050      # 방어 타워의 최대 체력
def mult_out(arm,unit,building):
    """그 팔에서 유닛(스킬이면 Skill)이 건물에 주는 피해의 배수. 원래 규칙: 전차 · 포격수레는 모든 건물에 2배"""
    if arm in SIEGE and building=='AutoTower' and unit in('Tank','BearGuard'): return dict(Tank=4,BearGuard=3)[unit]
    if arm in BEAR and building=='AutoTower' and unit in('Tank','InfernoSpirit','Sniper','BearGuard'): return dict(Tank=4,InfernoSpirit=2,Sniper=2,BearGuard=3)[unit]
    return 2 if unit in('Tank','CannonCart') else 1
def tower_hit(arm,unit,x):
    """그 팔에서 타워의 피해 x(방어 연구 감쇄와 대지의 갑주가 끝난 값)가 유닛에게 얼마로 들어가나. 지난 팔 G15 는 곰만 절반, 이번 팔 K15 는 곰만 0.7배 뒤 다시 절반"""
    if unit!='BearGuard': return x
    return scale(x,500) if arm in SIEGE else bear_hit(arm,'Tower',x)
def scale(x,milli):
    """게임의 IncomingDamage.ScaleDamage 와 같은 셈: 0.001 단위로 곱하고, 반은 올리고, 최소 1. 0 이하는 그대로"""
    return max(1,(x*milli+500)//1000) if x>0 else x
def bear_hit(arm,writer,x):
    """그 팔에서 곰이 받는 피해 x 가 경로 writer 를 지나 얼마가 되나(보호막 앞). K15 는 모두 0.7배, 타워의 것(Tower · TowerShell)은 반올림한 뒤 다시 0.5배: 210 → 147 → 74"""
    if arm not in BEAR: return x
    y=scale(x,700); return scale(y,500) if writer in('Tower','TowerShell') else y
def plist(t):
    """[SIEGE] Out · In 줄의 Pairs → [(건물(In 은 빈 글자), 곱하기 전, 곱한 뒤, 횟수)]"""
    o=[]
    for x in t.split(';'):
        h,q=x.split(':') if ':' in x else ('',x); a,q=q.split('>'); b,n=q.split('x'); o.append((h,int(a),int(b),int(n)))
    return o
def by(t):
    """[SIEGE] Tower 줄의 By → {종류: (횟수, 배수 전 합, 배수 뒤 합, 줄어든 체력, 때린 유닛 수)}"""
    return {k:tuple(map(int,v)) for k,*v in(x.split(':') for x in t.split(','))} if t!='-' else {}
def took(t):
    """[BEAR] Life 줄의 Took → {경로: (횟수, 배수 전 합, 배수 뒤 합, 보호막이 받은 합, 줄어든 체력, 남은 체력을 넘어 버려진 피해)}"""
    return {k:tuple(map(int,v)) for k,*v in(x.split(':') for x in t.split(','))} if t!='-' else {}
def would(t):
    """[BEAR] Tower 줄의 Would → {원래 규칙이면 맞았을 유닛의 종류: 횟수}"""
    return {k:int(n) for k,n in(x.split(':') for x in t.split(','))} if t!='-' else {}
def duels(t):
    """[SIEGE] Tower 줄의 Bears → [(곰 번호, 처음 맞은 때, 처음 때린 때, 마지막으로 때린 때, 때린 횟수, 깎은 체력, 맞은 횟수, 잃은 체력)]. 때가 없으면 -1"""
    return [(int(v[0]),*map(float,v[1:4]),*map(int,v[4:])) for v in(x.split(':') for x in t.split(','))] if t!='-' else []
def absorbed(P):
    """건물 보호막의 기록 → {(팀, 건물 번호): (아래, 위)} 그 건물의 보호막이 대신 받은 피해의 합. 정확히 알면 아래 = 위. 표에 없는 건물은 0.
    게임은 모든 피격을 적지 않는다: 보호막 묶음(Seq)마다 「대상이 처음 맞은 때」와 「깨진 때」만 48줄까지, 만료는 8줄까지 적고, 묶음이 끝날 때 합계(AbsorbedTotal)를 적는다. 그래서 묶음마다
      깨짐 = 처음 양(Amount) 그대로 · 만료 줄이 있음 = Amount - 버린 양(Discarded)
      처음 맞은 줄만 있음(만료 줄이 상한에 잘림, 부서짐, 다시 걸려 교체됨) = 아래는 그 줄의 흡수, 위는 min(Amount, 합계 - 다른 건물들의 아래)
      아무 줄도 없음 = 잘린 표본(SamplesDropped)이 없으면 0, 있으면 아래 0 · 위는 같은 식(그런 건물은 묶음마다 (0, 위) 로 '*' 자리에 모은다)
    끝 줄이 없는 묶음은 위를 모른다. 그런 묶음이 있으면 검사(siege_bad)가 따로 이상으로 남긴다."""
    Q={}; o={}; any_={}
    for k,d in P: Q.setdefault((d['TargetTeam'],int(d['Seq'])),[]).append((k,d))
    for (team,_),L in Q.items():
        end=[d for k,d in L if k=='Ended']; low={}; exact=set()
        for k,d in L:
            if k=='Ended' or 'Id' not in d: continue
            i=int(d['Id'])
            if k=='Expired': low[i]=int(d['Amount']-d['Discarded']); exact.add(i)
            elif k=='Broken' or 'Break' in d['Moment']:
                # 끝 줄이 없으면 처음 양을 모른다. 그때는 알 수 있는 만큼(깨지기 전까지 남아 있던 양)만 센다
                low[i]=int(end[0]['Amount']) if end else max(low.get(i,0),int(d['Absorbed'])); exact.add(i)
            elif i not in exact: low[i]=int(d['Absorbed'])
        top=int(end[0]['Amount']) if len(end)==1 else 0; spare=int(end[0]['AbsorbedTotal'])-sum(low.values()) if len(end)==1 else 0      # 어느 건물의 것인지 아직 모르는 흡수
        for i,v in low.items():
            a,b=o.get((team,i),(0,0)); o[team,i]=(a+v,b+(v if i in exact or len(end)!=1 else min(top,v+spare)))
        if len(end)==1 and end[0]['SamplesDropped']: any_.setdefault(team,[]).append((set(low),max(0,min(top,spare))))
    for team,z in any_.items(): o[team,'*']=z
    return o
def absorbed_by(A,team,i):
    """absorbed() 의 표에서 건물 하나의 (아래, 위). 표본이 잘린 묶음에서 줄이 없던 건물이면 그 묶음의 (0, 위)를 더한다"""
    a,b=A.get((team,int(i)),(0,0)); return a,b+sum(w for ids,w in A.get((team,'*'),[]) if int(i) not in ids)
def bcosts():
    """건물 이름 → {종족: 값, Up: 올리는 값, Stage 는 없음}. 값은 팔의 설정 파일에서"""
    nm={int(n):v for v,n in re.findall(r'(\w+)\s*=\s*(\d+)',open('/home/user/Hexiege/Assets/_Project/Scripts/Domain/Building/BuildingType.cs').read())}; o={}
    for b in open(D+'variants/BuildingStatsConfig.T65H48.asset').read().split('- buildingType: ')[1:]:
        k=dict(re.findall(r'(\w+): (\S+)',b)); o[nm[int(b.split()[0])]]=dict(Human=int(k['humanGoldCost']),Spirit=int(k['spiritGoldCost']),Transcendence=int(k['transcendenceGoldCost']),Up=int(k['upgradeCost']))
    return o
def cube(i): c,r=i%11,i//11; rr=r-(c-(c&1))//2; return c,rr,-c-rr
def tiledist(a,b): return max(abs(x-y) for x,y in zip(cube(int(a)),cube(int(b))))

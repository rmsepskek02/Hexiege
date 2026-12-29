# 채점기와 실행 검사가 함께 쓰는 읽기 함수. 읽기만 한다. 앞 시험의 minelib.py 에서 만듦(폴더는 이 파일이 있는 곳).
import csv,gzip,json,os,re
D=os.path.dirname(os.path.abspath(__file__))+'/'
KV=re.compile(r'(\w+)=(\S+)')
def num(v):
    try: return float(v)
    except ValueError: return v
def load(root,name):
    """묶음 하나 → 경기마다 {m: 결과 줄, u: 유닛 기록, F: {줄 이름: [값들]}, S: [SUDDEN 줄], H: [(이름, 값)] 밀렸을 때 행동의 기록 순서대로, E: 더 지은 생산 건물의 기록도 같은 꼴, Z: 시작 채굴소([HOMEMINE])의 기록도 같은 꼴}"""
    P=f'{root}/final/{name}'; rd=lambda f:[json.loads(l) for l in open(f,encoding='utf-8-sig') if l.strip()]
    G=[dict(m=m,F={},S=[],H=[],E=[],Z=[]) for m in rd(P+'.jsonl')]; U={u['matchKey']:u for u in rd(P+'-units.jsonl')}; by={g['m']['matchKey']:g for g in G}
    assert len(by)==len(G),'경기 이름이 겹침'
    for g in G: g['u']=U.get(g['m']['matchKey'])
    for l in gzip.open(P+'.key.log.gz','rt',errors='replace'):
        if l.startswith(('[FRAME] ','[SUDDEN] ','[HOMEDEF] ','[EXTRA] ','[HOMEMINE] ')):
            tag,kind=l.split(None,2)[:2]; d={k:num(v) for k,v in KV.findall(l)}; g=by[d['Match']]
            if tag=='[FRAME]': g['F'].setdefault(kind,[]).append(d)
            elif tag=='[HOMEDEF]': g['H'].append((kind,d))
            elif tag=='[EXTRA]': g['E'].append((kind,d))
            elif tag=='[HOMEMINE]': g['Z'].append((kind,d))
            else: g['S'].append((kind,d))
    return G
def maps():
    """맵 시드 → (맵 종류, 중립 광산 수). 이번 시험은 15000번대, 나머지는 지난 기록을 다시 볼 때만"""
    return {int(r[0]):(r[2],int(r[3])) for n in(12,13,14,15) for r in csv.reader(open(D+f'maps/seeds{n}000.csv')) if len(r)==5 and r[0].isdigit()}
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
# 이번 시험의 팔: H15 = 지난 시험의 H15 그대로(-homeTower off), W15 = 밀리면 타워를 제대로 짓기 켬(-homeTower on). 나머지는 지난 시험들의 팔로, 지난 기록으로 이 도구들을 확인할 때만 쓴다:
#   B15 = 시작 채굴소 다시 짓기 끔(minerun. 그 시험의 H15 는 이번 H15 와 같은 행동이고 새 기록 칸만 없다), F15 = 밀린 쪽 골드 쓰기 끔 · N15 = 규칙 둘 다 켬(goldrun), M10 ~ L15 = barrun
ARMS=('H15','W15','B15','F15','N15','M10','M15','M20','M25','L15'); RATE=dict(H15=15,W15=15,B15=15,F15=15,N15=15,M10=10,M15=15,M20=20,M25=25,L15=15); HP=dict(dict.fromkeys(ARMS,48000),L15=24000)      # 팔의 채굴소 수입 · 성 체력
MORE=set(ARMS); CAP=8; GAP=3; STEADY=3      # 생산 건물을 더 짓는 팔(모두), 총 생산 건물 상한 · 지출 간격(초) · 조건 유지(초)
NEW={'F15','N15','B15','H15','W15'}               # 새 기록 칸(ReadySec · Refused · Reserve · EmptyLines …)이 있는 팔
EARLY={'N15'}; BUILD={'N15','B15','H15','W15'}    # -loserGold 의 두 규칙: 일찍 풀기(on), 밀려도 짓기(on · build)를 켠 팔
MINELOG={'B15','H15','W15'}; HOMEMINE={'H15','W15'}; EVERY=20      # 시작 채굴소 기록([HOMEMINE])이 있는 팔, 다시 짓기를 켠 팔, 짓기를 시도하는 간격(초, mineCheckInterval)
HOMETOWER={'W15'}; EXITS=2                    # 옆 칸에도 짓는 팔(타워 상한 4), 옆 칸에 지은 뒤 생산 건물마다 남아야 하는 나올 칸 수
def cap(arm): return 4 if arm in HOMETOWER else 2      # 성 6칸 안의 타워가 이만큼이면 더 짓지 않는다
def towerlog(lst): return lst.startswith('tower-')      # 타워 짓기의 새 기록(NoTile · BesideEnd 줄, Paid 줄의 뒷부분)이 있는 목록인가. H15 는 지난 시험에도 있어 팔 이름으로는 못 가른다
def bcosts():
    """건물 이름 → {종족: 값, Up: 올리는 값, Stage 는 없음}. 값은 팔의 설정 파일에서"""
    nm={int(n):v for v,n in re.findall(r'(\w+)\s*=\s*(\d+)',open('/home/user/Hexiege/Assets/_Project/Scripts/Domain/Building/BuildingType.cs').read())}; o={}
    for b in open(D+'variants/BuildingStatsConfig.T65H48.asset').read().split('- buildingType: ')[1:]:
        k=dict(re.findall(r'(\w+): (\S+)',b)); o[nm[int(b.split()[0])]]=dict(Human=int(k['humanGoldCost']),Spirit=int(k['spiritGoldCost']),Transcendence=int(k['transcendenceGoldCost']),Up=int(k['upgradeCost']))
    return o
def cube(i): c,r=i%11,i//11; rr=r-(c-(c&1))//2; return c,rr,-c-rr
def tiledist(a,b): return max(abs(x-y) for x,y in zip(cube(int(a)),cube(int(b))))

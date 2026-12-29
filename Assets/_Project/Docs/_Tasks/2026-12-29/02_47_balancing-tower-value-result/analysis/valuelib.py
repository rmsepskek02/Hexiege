# 성적표와 실행 검사가 함께 쓰는 읽기 함수. 읽기만 한다.
import csv,gzip,json,os,re
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; D=S+'valuerun/'
KV=re.compile(r'(\w+)=(\S+)')
def num(v):
    try: return float(v)
    except ValueError: return v
def load(root,name):
    """묶음 하나 → 경기마다 {m: 결과 줄, u: 유닛 기록, F: {줄 이름: [값들]}, S: [SUDDEN 줄], H: [(이름, 값)] 밀렸을 때 행동의 기록 순서대로}"""
    P=f'{root}/final/{name}'; rd=lambda f:[json.loads(l) for l in open(f,encoding='utf-8-sig') if l.strip()]
    G=[dict(m=m,F={},S=[],H=[]) for m in rd(P+'.jsonl')]; U={u['matchKey']:u for u in rd(P+'-units.jsonl')}; by={g['m']['matchKey']:g for g in G}
    assert len(by)==len(G),'경기 이름이 겹침'
    for g in G: g['u']=U.get(g['m']['matchKey'])
    for l in gzip.open(P+'.key.log.gz','rt',errors='replace'):
        if l.startswith(('[FRAME] ','[SUDDEN] ','[HOMEDEF] ')):
            tag,kind=l.split(None,2)[:2]; d={k:num(v) for k,v in KV.findall(l)}; g=by[d['Match']]
            if tag=='[FRAME]': g['F'].setdefault(kind,[]).append(d)
            elif tag=='[HOMEDEF]': g['H'].append((kind,d))
            else: g['S'].append((kind,d))
    return G
def maps(): return {int(r[0]):(r[2],int(r[3])) for r in csv.reader(open(S+'towergen/gen/seeds12000.csv')) if len(r)==4 and r[0].isdigit()}
def costs(arm):
    """유닛 값 (이름 → 골드). 네 팔 모두 ×0.65"""
    return {n:int(b) for n,a,b in(l.split() for l in open(D+'variants/costs.txt'))}
def raw(root,name):
    """key.log 의 줄 가운데 밀렸을 때 행동과 지출의 순서를 볼 줄. 경기 → [(줄 이름, 값)] 을 기록된 순서대로"""
    o={}
    for l in gzip.open(f'{root}/final/{name}.key.log.gz','rt',errors='replace'):
        m=re.match(r'\[(HOMEDEF|Balancing)\] (On|Hold|Wait|Skip|Paid|Release|Close|Out|Spot|SpotNone|SpotEnd|RallyCheck|Built|Lost|UNITENQ|STEPDONE|PAY OK) ',l)
        if not m: continue
        d={k:num(v) for k,v in KV.findall(l)}
        if m[2]=='PAY OK':
            if d.get('Type')=='AutoTower': o.setdefault(cur,[]).append(('PAY',d))
            continue
        cur=d['Match']; o.setdefault(cur,[]).append((m[2],d))
    return o
def times():
    """설정 파일의 생산 시간(원본)"""
    nm={int(n):v for v,n in re.findall(r'(\w+)\s*=\s*(\d+)',open('/home/user/Hexiege/Assets/_Project/Scripts/Domain/Unit/UnitType.cs').read())}; o={}
    for b in open(D+'variants/orig/UnitStatsConfig.asset').read().split('- unitType: ')[1:]:
        o[nm[int(b.split()[0])]]=float(re.search(r'^\s+productionTime: ([\d.]+)',b,re.M)[1])
    return o
# 유닛의 단계. T3G = 게임의 표(ProductionLineUnits)에서 3단계인 일곱. T3 = 앞 시험의 성적표와 타워 분석(late.py)이 쓴 여섯(사자 기사가 빠져 있음)
T3={'Sniper','BattleAxe','InfernoSpirit','QuakeSpirit','TorrentSpirit','BearGuard'}; T3G=T3|{'LionKnight'}
def tcost(arm): return dict(Human=200,Spirit=300,Transcendence=225) if arm=='A1' else dict(Human=130,Spirit=195,Transcendence=145)

#!/usr/bin/env python3
# 채점기(siegescore.py)의 새 지표를 「따로 다시 세는」 스크립트. 읽기만 한다. 채점기 · siegelib 와 코드를 하나도 나누지 않는다. 그래야 한쪽의 실수가 다른 쪽에서 드러난다.
#   python3 -I recount.py <결과 폴더>                  두 팔의 값과 짝지은 차이를 보여 준다
#   python3 -I recount.py <결과 폴더> <채점 출력 파일>   채점기의 출력(siegescore.py score)과 이름마다 견준다. 하나라도 다르면 실패
# 되도록 채점기와 다른 줄로 센다:
#   타워의 수명 = 채점기는 [HOMEDEF] Lost 의 LiveSec, 여기서는 Built 와 Lost 두 줄의 시각 차이
#   곰이 부순 수 · 때린 수 · 죽은 수 = 채점기는 [SIEGE] Bear 줄, 여기서는 Tower 줄의 Last · Bears 와 유닛 기록의 죽음
#   유닛이 나온 팀 = 채점기는 -units.jsonl, 여기서는 결과 줄의 producedByType
import collections,glob,gzip,json,os,random,re,statistics,sys
ROOT=os.path.abspath(sys.argv[1]); KV=re.compile(r'(\w+)=(\S+)')
TIER3=('Sniper','BattleAxe','Tank','InfernoSpirit','QuakeSpirit','TorrentSpirit','BearGuard','LionKnight')
NAMES=(('Tank','전차'),('BearGuard','곰'),('InfernoSpirit','인페르노'),('Sniper','저격총병'),('CannonCart','포격수레'))
def lines(path):
    with open(path,encoding='utf-8-sig') as f: return [json.loads(x) for x in f if x.strip()]
def games(arm):
    """경기 이름 → 다시 센 값"""
    out={}
    for done in sorted(glob.glob(f'{ROOT}/final/{arm}-*.done')):
        base=done[:-5]; ev=collections.defaultdict(list)
        with gzip.open(base+'.key.log.gz','rt',errors='replace') as f:
            for l in f:
                if l.startswith(('[HOMEDEF] ','[SIEGE] ')): p=l.split(' ',2); d=dict(KV.findall(l)); ev[d['Match']].append((p[0]+p[1],d))
        units={u['matchKey']:u for u in lines(base+'-units.jsonl')}
        for m in lines(base+'.jsonl'): assert m['matchKey'] not in out; out[m['matchKey']]=game(m,units[m['matchKey']],ev[m['matchKey']])
    return out
def game(m,u,ev):
    g=dict(forced=m['endReason'].startswith('Forced'),pts={},scen={},race={},made={}); siege=[d for k,d in ev if k=='[SIEGE]Tower']; g['has']=bool(siege) or any(k=='[SIEGE]End' for k,_ in ev)
    for side in('Blue','Red'):
        p=1. if m['winner']==side else 0. if m['winner'] in('Blue','Red') else .5; low=side.lower(); g['race'][m[low+'Race']]=p; g['scen'][m[low+'Scenario']]=p; g['made'][side]=(set(m['producedByType'+side]),p)
    born={(d['Team'],d['Id']):float(d['T']) for k,d in ev if k=='[HOMEDEF]Built'}; died={(d['Team'],d['Id']):float(d['T']) for k,d in ev if k=='[HOMEDEF]Lost'}
    g['quick']=[i in died and round(died[i]-t,3)<60 for i,t in born.items() if t<240]
    dead={str(x[1]) for x in u['deaths']}; kind={str(x[0]):x[2] for x in u['units']}
    g['bears']=sum(x=='BearGuard' for x in kind.values()); broken=[d for d in siege if d['End']=='Lost']; g['lost']=len(broken); g['fall']=[float(d['T'])-float(d['First']) for d in broken if float(d['T'])<240]
    g['touch']=collections.Counter(); g['dmg']=collections.Counter(); g['last']=collections.Counter(); hitters=set(); g['solo']=[]
    for d in broken:
        g['last'][d['Last']]+=1; cells=[c.split(':') for c in d['By'].split(',')]
        for c in cells: g['dmg'][c[0]]+=int(c[4]); g['touch'][c[0]]+=int(c[4])>0
        b=[c.split(':') for c in d['Bears'].split(',')] if d['Bears']!='-' else []; h=[c for c in b if int(c[4])]
        if {c[0] for c in cells}=={'BearGuard'} and len(h)==1 and int(h[0][5])==int(d['Max'])+int(d['Healed']): g['solo'].append((float(h[0][3])-float(h[0][2]),int(h[0][6])))
    for d in siege:
        if d['Bears']!='-': hitters|={c.split(':')[0] for c in d['Bears'].split(',') if int(c.split(':')[4])}
    g['hitters']=len(hitters); g['bydeath']=sum(d['End']=='Tower' and d['Id'] in dead and kind[d['Id']]=='BearGuard' for k,d in ev if k=='[SIEGE]Bear')
    return g
avg=lambda v: sum(v)/len(v) if v else None
mid=lambda v: statistics.median(v) if v else None
pct=lambda a,b: 100*a/b if b else None
def table():
    """이름(채점기의 줄 이름과 같게) → 경기 목록에서 값을 내는 함수"""
    o=collections.OrderedDict(); logged=lambda G:[g for g in G if g['has']]
    o['타워를 4분 전에 지은 것 가운데 60초 안에 부서진 비율(%)']=lambda G: pct(sum(sum(g['quick']) for g in G),sum(len(g['quick']) for g in G))
    o['타워가 4분 전에 부서진 것: 처음 맞고 부서질 때까지(중앙, 초)']=lambda G: mid([x for g in G for x in g['fall']])
    o['부서진 타워 수(두 팀 합, 판당)']=lambda G: avg([g['lost'] for g in logged(G)])
    for k,n in NAMES:
        s='이' if n in('곰','저격총병') else '가'
        o[f'부서진 타워 가운데 {n}{s} 때린 것(%)']=lambda G,k=k: pct(sum(g['touch'][k] for g in G),sum(g['lost'] for g in G))
        o[f'부서진 타워가 잃은 체력 가운데 {n}의 몫(%)']=lambda G,k=k: pct(sum(g['dmg'][k] for g in G),sum(sum(g['dmg'].values()) for g in G))
        o[f'{n}의 마지막 타격으로 부서진 것(판당)']=lambda G,k=k: avg([g['last'][k] for g in logged(G)])
    for k,n in NAMES[1],NAMES[0]: o[f'{n} 나온 팀의 승률(%)']=lambda G,k=k: (lambda v: 100*avg(v) if v else None)([p for g in G for s,p in g['made'].values() if k in s])
    o['나온 곰의 수(판당)']=lambda G: avg([g['bears'] for g in G]); o['그중 타워를 때린 곰(판당)']=lambda G: avg([g['hitters'] for g in logged(G)])
    o['곰이 마지막 타격으로 부순 타워(판당)']=lambda G: avg([g['last']['BearGuard'] for g in logged(G)]); o['타워에 죽은 곰(판당)']=lambda G: avg([g['bydeath'] for g in logged(G)])
    o['곰 혼자 부순 타워: 처음 때리고 부술 때까지(중앙, 초)']=lambda G: mid([x[0] for g in G for x in g['solo']]); o['곰 혼자 부순 타워: 그동안 그 타워에 맞은 수(평균)']=lambda G: avg([x[1] for g in G for x in g['solo']])
    t3=lambda g: any(set(TIER3)&s for s,_ in g['made'].values())
    o['3단계가 나온 판의 비율(%)']=lambda G: pct(sum(map(t3,G)),len(G)); o['3단계가 나온 판의 12분 강제 판정(%)']=lambda G: pct(sum(g['forced'] for g in G if t3(g)),sum(map(t3,G))); o['3단계가 안 나온 판의 12분 강제 판정(%)']=lambda G: pct(sum(g['forced'] for g in G if not t3(g)),sum(not t3(g) for g in G))
    for r in('Human','Spirit','Transcendence'): o[f'{r} 의 승률(%)']=lambda G,r=r: (lambda v: 100*avg(v) if v else None)([g['race'][r] for g in G if r in g['race']])
    for s in('Human-MassRush','Human-RangedFire','Human-SiegeTech','Human-TowerEconomy','Spirit-ElementalRush','Spirit-TowerElite','Spirit-AreaAttrition','Spirit-Expansion','Trans-MobilityAssassin','Trans-RegenHold','Trans-RangedHarass','Trans-ForestExpansion'):
        o[f'{s} 전략의 승률(%)']=lambda G,s=s: (lambda v: 100*avg(v) if v else None)([g['scen'][s] for g in G if s in g['scen']])
    return o
def pair(X,Y,f,n=2000):
    """같은 경기끼리의 차이와, 경기를 짝째 다시 뽑은 95% 폭(뽑는 차례가 채점기와 달라 폭은 조금 다를 수 있다)"""
    K=sorted(X.keys()&Y.keys()); r=random.Random(20261230); a,b=f([X[k] for k in K]),f([Y[k] for k in K])
    if a is None or b is None: return None
    d=[]
    for _ in range(n):
        k=[K[r.randrange(len(K))] for _ in K]; p,q=f([X[i] for i in k]),f([Y[i] for i in k])
        if p is not None and q is not None: d.append(q-p)
    d.sort(); return b-a,d[len(d)*25//1000],d[len(d)*975//1000-1],len(K)
if __name__=='__main__':
    A={a:games(a) for a in('H15','G15')}; A={a:g for a,g in A.items() if g}; print('판 수',{a:len(g) for a,g in A.items()}); V={}
    lost_={s for g in A.values() for x in g.values() for s in x['scen']}-{n.split(' 전략의')[0] for n in table()}; assert not lost_,('표에 없는 전략 이름',lost_)
    for name,f in table().items():
        v={a:f(list(g.values())) for a,g in A.items()}; V[name]=v; p=pair(A['H15'],A['G15'],f) if len(A)==2 else None; V[name,'차이']=p
        print(f"{name} | "+' | '.join(f"{a} {'-' if x is None else f'{x:.1f}'}" for a,x in v.items())+(f' | 차이 {p[0]:+.1f} [{p[1]:+.1f} ~ {p[2]:+.1f}] ({p[3]}짝)' if p else ''))
    if len(sys.argv)>2:
        S={}; D={}; sec=0
        for l in open(sys.argv[2]):
            if l.startswith('── '): sec=l.startswith('── G15 - H15:')
            elif l.startswith(('◆','=====')): sec=0
            m=re.match(r'\[[^\]]+\]\s+(.*?) \| (.*)',l)
            if m and not l.startswith('[광산'): S[m[1]]=dict(re.findall(r'(\w\d\d) (-?[\d.]+|-) \[',m[2]))
            m=re.match(r'\s+(.*?): ([+-][\d.]+) \[',l) if sec else None
            if m: D.setdefault(m[1],m[2])
        n=bad=0; near=lambda x,t: (t=='-') if x is None else t!='-' and abs(x-float(t))<=.0501
        for name in table():
            for a,x in V[name].items():
                n+=1; t=S.get(name,{}).get(a)
                if t is None or not near(x,t): bad+=1; print(f'다름 {name} {a}: 여기 {x} · 채점기 {t}')
            p=V[name,'차이']
            if p: n+=1; t=D.get(name); ok=t is not None and abs(p[0]-float(t))<=.0501; bad+=not ok; ok or print(f'다름 차이 {name}: 여기 {p[0]:.2f} · 채점기 {t}')
        print(f'채점기와 견준 값 {n}개 · 다름 {bad}'); sys.exit(bool(bad))

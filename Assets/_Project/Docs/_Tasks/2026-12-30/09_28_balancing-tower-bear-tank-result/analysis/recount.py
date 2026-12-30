#!/usr/bin/env python3
# 채점기(bearscore.py)의 새 지표를 「따로 다시 세는」 스크립트. 읽기만 한다. 채점기 · bearlib 와 코드를 하나도 나누지 않는다. 그래야 한쪽의 실수가 다른 쪽에서 드러난다.
#   python3 -I recount.py <결과 폴더>                  두 팔의 값과 짝지은 차이를 보여 준다
#   python3 -I recount.py <결과 폴더> <채점 출력 파일>   채점기의 출력(bearscore.py score)과 이름마다 견준다. 하나라도 다르면 실패
#   python3 -I recount.py early <이번 main> <지난 main> <bearscore.py early 의 출력>   초반 지표 다섯을 회차별 · 합친 값까지 따로 세어 견준다
# 되도록 채점기와 다른 줄로 센다:
#   타워의 수명 = 채점기는 [HOMEDEF] Lost 의 LiveSec, 여기서는 Built 와 Lost 두 줄의 시각 차이
#   곰이 부순 수 · 때린 수 · 죽은 수 = 채점기는 [SIEGE] Bear 줄, 여기서는 Tower 줄의 Last · Bears 와 유닛 기록의 죽음
#   4분 전에 부서진 타워 = 채점기는 LiveSec 로 되짚은 지은 때, 여기서는 Built · Lost 두 줄의 시각
#   곰이 대신 맞은 발 = 채점기는 Would 의 합, 여기서는 쏜 수 - 가장 가까운 유닛을 쏜 수(Shots - Nearest). 곰의 죽음 = 유닛 기록의 deaths. 곰이 타워에 맞은 발 = [SIEGE] Bear 의 Shots
#   곰이 나온 뒤 부순 타워 = 채점기는 [SIEGE] Tower, 여기서는 [HOMEDEF] Lost
#   후반 타워 = 거리를 식으로 내지 않고 이웃 칸을 네 번 번져 나가서 구한다. 기움 · 되찾음 = [FRAME] State 줄을 여기서 다시 읽는다
#   유닛이 나온 팀 = 채점기는 -units.jsonl, 여기서는 결과 줄의 producedByType
import collections,glob,gzip,json,os,random,re,statistics,sys
KV=re.compile(r'(\w+)=(\S+)')
TIER3=('Sniper','BattleAxe','Tank','InfernoSpirit','QuakeSpirit','TorrentSpirit','BearGuard','LionKnight')
NAMES=(('Tank','전차'),('BearGuard','곰'),('InfernoSpirit','인페르노'),('Sniper','저격총병'),('CannonCart','포격수레'))
LATE={'Sniper','BattleAxe','InfernoSpirit','QuakeSpirit','TorrentSpirit','BearGuard'}      # 후반 타워에서 세는 여섯 종(지난 시험 그대로)
def around(cell,steps=4,W=11):
    """칸 번호에서 이웃으로 steps 번 번져 닿는 칸들. 홀수 열이 반 칸 아래로 내려간 배치"""
    seen={(cell%W,cell//W)}; edge=set(seen)
    for _ in range(steps):
        edge={(c+a,r+b) for c,r in edge for a,b in((0,1),(0,-1),(1,0),(-1,0),*(((1,1),(-1,1)) if c%2 else ((1,-1),(-1,-1))))}-seen; seen|=edge
    return {r*W+c for c,r in seen if 0<=c<W and r>=0}
def lines(path):
    with open(path,encoding='utf-8-sig') as f: return [json.loads(x) for x in f if x.strip()]
def games(ROOT,arm):
    """경기 이름 → 다시 센 값"""
    out={}
    for done in sorted(glob.glob(f'{ROOT}/final/{arm}-*.done')):
        base=done[:-5]; ev=collections.defaultdict(list)
        with gzip.open(base+'.key.log.gz','rt',errors='replace') as f:
            for l in f:
                if l.startswith(('[HOMEDEF] ','[SIEGE] ','[BEAR] ','[FRAME] State ')): p=l.split(' ',2); d=dict(KV.findall(l)); ev[d['Match']].append((p[0]+p[1],d))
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
    # ── 초반 다섯: 기움 = 상대 유닛이 2배 이상(0기는 1기로 침) 이고 4기 이상 많은 10초 표본이 두 번 이어짐. 되찾음 = 그 뒤 밀린 쪽이 상대(0보다 큼) 이상인 표본이 세 번 이어짐
    g['dur']=m['durationGameSec']; S_=sorted(((float(d['T']),int(d['BlueUnits']),int(d['RedUnits'])) for k,d in ev if k=='[FRAME]State')); g['tilt']=None
    for i in range(len(S_)-1):
        for w,(a,b) in(('Blue',(1,2)),('Red',(2,1))):
            if g['tilt'] is None and all(s[b]>=2*max(1,s[a]) and s[b]-s[a]>=4 for s in S_[i:i+2]): g['tilt']=(S_[i][0],w,a,b)
    if g['tilt']:
        t0,w,a,b=g['tilt']; run=best=0
        for s in S_: run=run+1 if s[0]>t0 and s[b]>0 and s[a]>=s[b] else 0; best=max(best,run)
        g['back']=best>=3; g['turn']=m['winner']==w
    g['fell4']=[died.get(i,9e9)<240 for i,t in born.items() if t<240]
    # ── 앞에서 맞는 곰
    BT=[d for k,d in ev if k=='[BEAR]Tower']; BL=[d for k,d in ev if k=='[BEAR]Life']; g['blog']=any(k=='[BEAR]End' for k,_ in ev); I=lambda d,k: int(d[k])
    g['atbear']=sum(I(d,'AtBear') for d in BT); g['swap']=sum(I(d,'Shots')-I(d,'Nearest') for d in BT); g['with']=[sum(float(d[k]) for d in BT) for k in('WithSec','WithHits','WithKills','AllySec','AllyHits','AllyKills')]
    end={str(x[1]):x[0] for x in u['deaths']}; hitn={d['Id']:int(d['Shots']) for k,d in ev if k=='[SIEGE]Bear'}
    g['blife']=[(float(d['T'])-float(d['Born']),d['Id'] in end) for d in BL]; g['brange']=[(float(d['RangeSec']),hitn.get(d['Id'],0)) for d in BL if float(d['RangeSec'])>0]
    g['bfell']=[sum(k=='[HOMEDEF]Lost' and d['Team']!=t and float(d['T'])>min(float(x['Born']) for x in BL if x['Team']==t) for k,d in ev) for t in sorted({d['Team'] for d in BL})]
    g['bplan']=[p for s,p in g['scen'].items() if s in('Trans-MobilityAssassin','Trans-RegenHold')]
    # ── 후반 타워를 공격한 종족별로
    who={x[0]:(x[1],x[2]) for x in u['units']}; g['late']=[]
    for k,d in ev:
        if k not in('[HOMEDEF]Lost','[HOMEDEF]Alive'): continue
        zone=around(int(d['Tile'])); t0=born[d['Team'],d['Id']]; foe='R' if d['Team']=='Blue' else 'B'
        met=[t for t,al in u['samples'] if t0<=t<=float(d['T'])+2 and any(who[i][0]==foe and who[i][1] in LATE and c in zone for i,c in al)]
        if met and met[0]-t0>10: g['late'].append((k=='[HOMEDEF]Lost',m[('red' if foe=='R' else 'blue')+'Race']))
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
    J=lambda G: [g for g in G if g['blog']]; W_=lambda G,i: sum(g['with'][i] for g in G); per=lambda G,i,j: 100*W_(G,i)/W_(G,j) if W_(G,j) else None
    o['타워를 4분 전에 지은 것 가운데 4분 전에 부서진 비율(%)']=lambda G: pct(sum(sum(g['fell4']) for g in G),sum(len(g['fell4']) for g in G))
    o['처음 밀린 팀이 끝내 이김(%)']=lambda G: pct(sum(g['turn'] for g in G if g['tilt']),sum(bool(g['tilt']) for g in G)); o['30초 이상 되찾음(%)']=lambda G: pct(sum(g['back'] for g in G if g['tilt']),sum(bool(g['tilt']) for g in G)); o['5분 미만(%)']=lambda G: pct(sum(g['dur']<300 for g in G),len(G))
    o['타워가 곰을 쏜 판 수']=lambda G: sum(g['atbear']>0 for g in J(G)) if J(G) else None; o['타워가 곰을 쏜 발(판당)']=lambda G: avg([g['atbear'] for g in J(G)]); o['곰이 대신 맞은 발(판당)']=lambda G: avg([g['swap'] for g in J(G)])
    o['타워 하나가 곰과 다른 유닛을 함께 쏠 수 있던 시간(판당 초)']=lambda G: avg([g['with'][0] for g in J(G)])
    for n,i,j in(('그동안 다른 유닛이 그 타워에 맞은 발(100초당)',1,0),('그동안 다른 유닛이 그 타워에 죽은 수(100초당)',2,0),('타워 앞에 곰 없이 다른 유닛만 있던 시간: 맞은 발(100초당)',4,3),('타워 앞에 곰 없이 다른 유닛만 있던 시간: 죽은 수(100초당)',5,3)): o[n]=lambda G,i=i,j=j: per(G,i,j)
    o['죽은 곰이 산 시간(중앙, 초)']=lambda G: mid([t for g in G for t,x in g['blife'] if x]); o['곰이 산 시간(끝까지 산 것은 끝까지로, 중앙, 초)']=lambda G: mid([t for g in G for t,_ in g['blife']])
    o['타워 앞에 선 곰이 타워 앞에 있던 시간(중앙, 초)']=lambda G: mid([t for g in G for t,_ in g['brange']]); o['타워 앞에 선 곰이 타워에 맞은 발(평균)']=lambda G: avg([n for g in G for _,n in g['brange']])
    o['곰이 나온 뒤 그 팀이 부순 타워(곰이 나온 팀마다)']=lambda G: avg([n for g in G for n in g['bfell']]); o['곰 전략이 든 판의 초월 승률(%)']=lambda G: (lambda v: 100*avg(v) if v else None)([p for g in G for p in g['bplan']])
    for r in('Human','Spirit','Transcendence'): o[f'3단계를 만난 앞선 타워가 끝까지 부서진 비율: {r} 가 공격(%)']=lambda G,r=r: (lambda v: pct(sum(v),len(v)))([a for g in G for a,x in g['late'] if x==r])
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
def early(new,old,text):
    """초반 다섯을 회차별로 짝지어 세고, 차이를 짝의 수로 무게 매겨 합쳐, 채점기의 출력과 견준다. 점 추정만 견준다(폭은 다시 뽑는 차례가 달라 조금 다르다)"""
    t=open(text).read(); F=table(); n=bad=0; R=[(games(new,'H15'),games(new,'K15')),(games(old,'H15'),games(old,'G15'))]
    for part in re.split(r'(?m)^\[초반, 회차별과 합침\] ',t)[1:]:
        name=part.split('\n')[0]; f=F[name]; row=[]; w=[]
        for X,Y in R: K=sorted(X.keys()&Y.keys()); a,b=f([X[k] for k in K]),f([Y[k] for k in K]); row+=[a,b,b-a]; w.append((b-a,len(K)))
        row.append(sum(d*k for d,k in w)/sum(k for _,k in w)); z=re.findall(r': ([+-][\d.]+) \[',part); y=re.findall(r'(-?[\d.]+) → (-?[\d.]+):',part); got=[*y[0],z[0],*y[1],z[1],z[2]]
        for x,s in zip(row,got): n+=1; ok=abs(x-float(s))<=.0501; bad+=not ok; ok or print('다름',name,x,s)
        print(name,' '.join(f'{x:.1f}' for x in row))
    print(f'채점기와 견준 값 {n}개 · 다름 {bad}'); sys.exit(bool(bad) or n!=35)
if __name__=='__main__':
    if sys.argv[1]=='early': early(*sys.argv[2:])
    ROOT=os.path.abspath(sys.argv[1]); A={a:games(ROOT,a) for a in('H15','K15','G15')}; A={a:g for a,g in A.items() if g}; TWO=[a for a in A if a!='H15'][0] if len(A)==2 else '-'; print('판 수',{a:len(g) for a,g in A.items()}); V={}
    lost_={s for g in A.values() for x in g.values() for s in x['scen']}-{n.split(' 전략의')[0] for n in table()}; assert not lost_,('표에 없는 전략 이름',lost_)
    for name,f in table().items():
        v={a:f(list(g.values())) for a,g in A.items()}; V[name]=v; p=pair(A['H15'],A[TWO],f) if len(A)==2 else None; V[name,'차이']=p
        print(f"{name} | "+' | '.join(f"{a} {'-' if x is None else f'{x:.1f}'}" for a,x in v.items())+(f' | 차이 {p[0]:+.1f} [{p[1]:+.1f} ~ {p[2]:+.1f}] ({p[3]}짝)' if p else ''))
    if len(sys.argv)>2:
        S={}; D={}; sec=0
        for l in open(sys.argv[2]):
            if l.startswith('── '): sec=l.startswith(f'── {TWO} - H15:')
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

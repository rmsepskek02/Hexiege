# 반격 시험의 1단계 · 2단계 판정이 함께 쓰는 읽기와 동작(B) 계산. 결과를 보기 전에 작성(2026-12-26).
# 이 파일의 함수는 승자 · 경기 길이를 읽지 않는다(2단계의 E · G 계산은 analyze_ret.py 에 따로 있다).
import gzip,json,os,re
from collections import Counter,defaultdict
KV=re.compile(r'(\w+)=(\S*)')
HITS={'Direct','Splash','DotNew','DotRefresh'}
REASONS={'Kill','OtherKill','TooFar','Timeout','NoPath','SelfDead','Interrupted','MatchEnd'}
ALLOWED_REASON='Kill OtherKill TooFar Timeout NoPath SelfDead'.split()   # 기준 4-4절에 적힌 이유. Interrupted · MatchEnd 는 구현하며 생긴 것이라 따로 센다
SKIP_FIELDS=('winner','endReason','durationGameSec','castleHpBlue','castleHpRed','reversalA')
OK,NG,ASK='통과','어김','애매'
class Refuse(Exception): """자료가 계획과 달라 판정하지 않는다."""
def ret_events(path):
    """key.log(.gz) → 경기 이름마다 RET* 줄. 같은 경기 이름이 한 묶음에 두 번 나오면 거부한다."""
    E=defaultdict(lambda:defaultdict(list)); order=[]
    with (gzip.open if path.endswith('.gz') else open)(path,'rt',encoding='utf-8',errors='replace') as f:
        for l in f:
            if not l.startswith('[Balancing] RET'): continue
            d=dict(KV.findall(l)); k=l.split()[1]; m=d['Match']
            if k=='RETRULE': order.append(m)
            for q in('T','Wait','Dist','Sec','MaxTiles','Cycle','Cd'):
                if q in d: d[q]=float(d[q])
            for q in('Unit','Foe','Damage','Hits','Tick','BanHits','Killer','InRange'):
                if q in d: d[q]=int(d[q])
            E[m][k].append(d)
    if len(order)!=len(set(order)): raise Refuse(f'한 묶음에서 경기 이름이 겹침: {path}')
    return E,order
def play_errors(path):
    """전체 로그에서 첫 경기가 시작된 뒤의 (새 예외 수, 새 [ERROR] 줄 수). 늘 있는 SuddenDeathHudUI 예외는 뺀다."""
    L=gzip.open(path,'rt',encoding='utf-8',errors='replace').read().split('\n')
    s=next((i for i,l in enumerate(L) if l.startswith('[Balancing] RULES ')),0); ex=er=0
    for i in range(s,len(L)):
        if re.match(r'[A-Za-z.]*Exception: ',L[i]) and 'SuddenDeathHudUI' not in '\n'.join(L[i:i+12]): ex+=1
        if '[ERROR]' in L[i] and 'SuddenDeathHudUI' not in '\n'.join(L[max(0,i-12):i+12]): er+=1
    return ex,er
def load(root,name):
    """묶음 하나. 결과 줄은 필요한 것만 남긴다: 경기 이름 · 맵 · 대진 · 갱신 간격 · 프레임 수."""
    F=f'{root}/final/{name}'; r=dict(name=name)
    if not os.path.exists(F+'.jsonl'): raise Refuse(f'{name}: 결과 없음')
    G=[json.loads(l) for l in open(F+'.jsonl',encoding='utf-8-sig') if l.strip()]
    r['g']=[{k:m[k] for k in('matchKey','mapSeed','blueScenario','redScenario','avgDeltaTime','frames','error','producedByTypeBlue','producedByTypeRed')} for m in G]
    r['ev'],order=ret_events(F+'.key.log.gz')
    if order!=[m['matchKey'] for m in r['g']]: raise Refuse(f'{name}: 로그와 결과의 경기 차례가 다름')
    r['pay']=[int(x) for x in open(F+'.pay').read().split()]; r['err']=play_errors(f'{root}/arm/{name}.log.gz'); return r
def episodes(d):
    """죽음 한 줄의 Ep= 를 푼다. (적 Id, 종류, 맞은 뒤 산 시간, 답했나, 길 없음, 적이 맞힌 뒤 죽기까지 또는 None)"""
    if d['Ep']=='-': return []
    o=[]
    for x in d['Ep'].split(','):
        i,t,s,a,n,q=x.split(':'); o.append((int(i),t,float(s),a=='1',n=='1',None if q=='-' else float(q)))
    return o
def b1(runs):
    """B1. 분모 = 건물을 노리다 맞고 한 주기 넘게 산 뒤 죽은 유닛, 분자 = 그중 처음 때린 적을 끝내 대상으로 삼지 않은 유닛.
    포기 뒤 10초 안에 맞은 것은 기록 때 이미 빠져 있고, 길 없음으로 끝난 것은 여기서 뺀다.
    참고값 = 한 주기가 끝나기 전에 그 적이 먼저 죽어 대상으로 삼을 수 없던 것도 뺀 값."""
    den=num=den2=num2=0; who=Counter(); bad=[]
    for r in runs:
        for m,e in r['ev'].items():
            for d in e.get('RETDEATH',[]):
                E=[x for x in episodes(d) if x[2]>d['Cycle'] and not x[4]]
                if E:
                    den+=1
                    if any(not x[3] for x in E): num+=1
                E2=[x for x in E if x[3] or x[5] is None or x[5]>d['Cycle']]
                if E2:
                    den2+=1; miss=[x for x in E2 if not x[3]]
                    if miss: num2+=1; who[d['Type']]+=1; bad.append((r['name'],m,d['Unit'],d['Type'],d['T'],d['Target'],d['Ep'],d['Cycle']))
    return dict(num=num,den=den,num2=num2,den2=den2,who=who,bad=bad)
def pair_ends(runs):
    """반격 시작과 끝을 유닛마다 짝짓는다. 짝이 안 맞으면 거부한다."""
    o=[]
    for r in runs:
        for m,e in r['ev'].items():
            by=defaultdict(list)
            for d in e.get('RETSTART',[]): by[d['Unit']].append(('S',d))
            for d in e.get('RETEND',[]): by[d['Unit']].append(('E',d))
            for u,L in by.items():
                L.sort(key=lambda x:(x[1]['T'],0)); s=sorted((d for k,d in L if k=='S'),key=lambda d:d['T']); q=sorted((d for k,d in L if k=='E'),key=lambda d:d['T'])
                if len(s)!=len(q): raise Refuse(f'{r["name"]} {m} 유닛 {u}: 시작 {len(s)} · 끝 {len(q)}')
                for a,b in zip(s,q):
                    if a['Foe']!=b['Foe'] or b['T']<a['T']-.002: raise Refuse(f'{r["name"]} {m} 유닛 {u}: 시작과 끝이 어긋남')
                    o.append((r['name'],m,a,b))
    return o
def b345(ur,core):
    """B3 · B4 · B5 의 숫자. ur = UR 묶음들, core(이름, 경기) = 핵심 대진인가."""
    P=pair_ends(ur); R={}; R['starts']=len(P); R['hit']=sum(b['Damage']>0 for *_,b in P)
    st={(n,m) for n,m,_,_ in P}; games=[(r['name'],g['matchKey']) for r in ur for g in r['g'] if core(r['name'],g)]
    R['core']=len(games); R['core_with']=sum(x in st for x in games)
    last={}; back=[]
    for n,m,a,b in sorted(P,key=lambda x:(x[0],x[1],x[2]['T'])):
        k=(n,m,a['Unit'],a['Foe'])
        if k in last and a['T']-last[k]<10: back.append((*k,last[k],a['T']))
        last[k]=a['T']
    R['back']=back; R['far']=[(n,m,b['Unit'],b['Type'],b['Reason'],b['MaxTiles']) for n,m,_,b in P if b['MaxTiles']>5.5]
    R['near5']=sum(5<b['MaxTiles']<=5.5 for *_,b in P); R['max']=max([b['MaxTiles'] for *_,b in P] or [0])
    A=[(r['name'],m,d) for r in ur for m,e in r['ev'].items() for d in e.get('RETAFTER',[])]
    R['stall']=[(n,m,d['Unit'],d['Type'],d['T'],d['Target']) for n,m,d in A if d['Result']=='Stall']; R['after']=Counter(d['Result'] for *_,d in A)
    R['kind']=Counter(a['Kind'] for *_,a,_ in P); R['badkind']=sum(v for k,v in R['kind'].items() if k not in HITS)
    R['reason']=Counter(b['Reason'] for *_,b in P); R['badreason']={k:v for k,v in R['reason'].items() if k not in REASONS}
    W=Counter(d['Writer'] for r in ur for e in r['ev'].values() for d in e.get('RETHIT',[])); R['writer']=W
    R['badwriter']=sum(v for k,v in W.items() if k not in('Direct','Projectile','Sweep','Wave','Splash','DotApply'))
    R['units']=Counter(a['Type'] for *_,a,_ in P); R['foes']=Counter(a['FoeType'] for *_,a,_ in P); R['pairs']=P; return R
def gap(u,ur):
    """화면 갱신 간격의 차(UR/U − 1). 앞선 시험(stallcommon.dt)과 같이 판마다의 평균을 다시 평균한 값."""
    f=lambda L:sum(g['avgDeltaTime'] for r in L for g in r['g'])/sum(len(r['g']) for r in L); return f(ur)/f(u)-1
# ── B2: 옛 방식(ret/silent.py 의 거리 계산을 그대로 옮김) ──
ST={'Pistoleer':(1,1),'Assault':(2,2),'Sniper':(5,5),'LittleKnight':(.5,1),'SpearMan':(1,1.5),'BattleAxe':(.75,1),'Tank':(3,4),'CannonCart':(3,4),'FlameSpirit':(.5,1),'EmberSpirit':(.5,1),'InfernoSpirit':(4,4),'DustSpirit':(.5,1),'BoulderSpirit':(.5,1),'TideSpirit':(.5,1),'StreamSpirit':(3,3),'TorrentSpirit':(3,3),'BearGuard':(.5,1),'FoxMagician':(3,3),'LionKnight':(.5,1),'RhinoBreaker':(.5,1),'EagleArcher':(3,3),'RabbitTrickster':(.5,1),'BloomFairy':(4,4),'MushroomBomber':(2,2),'QuakeSpirit':(.5,1)}
def cube(t): q,r=t%11,t//11; return q,r-(q-(q&1))//2
def hexd(a,b):
    (q1,r1),(q2,r2)=cube(a),cube(b); return (abs(q1-q2)+abs(r1-r2)+abs(q1+r1-q2-r2))//2
def silent(u):
    """유닛 기록 한 판 → (힐러를 뺀 죽음 수, 반응 못 한 죽음 수, 종족 글자별 [죽음, 반응 못 함])"""
    T={x[0]:x for x in u['units']}; S=u['samples']; n=k=i=0; by=defaultdict(lambda:[0,0])
    for x in sorted(u['deaths']):
        while i+1<len(S) and S[i+1][0]<=x[0]: i+=1
        s=dict(S[i][1]); me=T[x[1]]; p=x[2] if len(x)>2 else s.get(x[1])
        if p is None or me[2]=='BloomFairy': continue
        n+=1; by[me[1]][0]+=1; E=[(hexd(q,p),T[j][2]) for j,q in s.items() if T[j][1]!=me[1]]
        if any(a<=ST[me[2]][1] for a,_ in E) or not any(a<=ST[t][0]+.5 for a,t in E): continue
        k+=1; by[me[1]][1]+=1
    return n,k,by
def silent_file(path,want=None):
    """-units.jsonl 하나 → (죽음, 반응 못 함, 종족별). want(줄 번호) 로 일부 판만 센다."""
    n=k=0; by=defaultdict(lambda:[0,0])
    for i,l in enumerate(x for x in open(path,encoding='utf-8-sig') if x.strip()):
        if want and not want(i): continue
        u=json.loads(l); a,b,c=silent(u); n+=a; k+=b; race=dict(zip('BR',u['matchKey'].split('-')[:2])) if 'matchKey' in u else {}
        for q,(x,y) in c.items(): z=by[race.get(q,q)]; z[0]+=x; z[1]+=y
    return n,k,by
def judge_b(u,ur,core,out=print):
    """B1 · B3 · B4 · B5 를 판정하고 적는다. 돌려주는 값: {'B1':통과/어김, ...}"""
    V={}; x=b1(ur); y=b1(u); pc=lambda a,b:f'{a}/{b} = {100*a/b:.1f}%' if b else f'{a}/{b}'
    V['B1']=OK if x['den']==0 or x['num']<=.05*x['den']+1e-9 else NG
    out(f"B1 맞고도 그 적을 대상으로 삼지 않고 죽음: UR {pc(x['num'],x['den'])} (5% 이하) — {V['B1']}. 참고: 한 주기 안에 그 적이 먼저 죽은 것을 빼면 {pc(x['num2'],x['den2'])}, U 는 {pc(y['num'],y['den'])}")
    for b in x['bad'][:12]: out('      '+str(b))
    r=b345(ur,core); a=r['starts']>0 and r['hit']>=.6*r['starts']-1e-9; b=r['core']>0 and r['core_with']>=.7*r['core']-1e-9; V['B3']=OK if a and b else NG
    out(f"B3 반격 중 그 적에게 피해를 준 것 {pc(r['hit'],r['starts'])} (60% 이상) · 반격이 있던 핵심 UR 판 {pc(r['core_with'],r['core'])} (70% 이상) — {V['B3']}")
    V['B4']=OK if not(r['back'] or r['stall'] or r['far']) else NG
    out(f"B4 왕복 {len(r['back'])} · 멈춤 {len(r['stall'])} · 5.5칸 초과 {len(r['far'])} (모두 0) — {V['B4']}. 5.0 ~ 5.5칸 {r['near5']}건, 가장 멀어진 거리 {r['max']:.3f}칸, 끝난 뒤 {dict(r['after'])}")
    for k in('back','stall','far'):
        for z in r[k][:10]: out(f'      {k} {z}')
    g=gap(u,ur); pay=sum(q['pay'][1] for q in u+ur); er=[(q['name'],q['err']) for q in u+ur if q['err']!=(0,0)]; no=[g_['matchKey'] for q in u+ur for g_ in q['g'] if g_['error']]
    V['B5']=OK if not(r['badkind'] or r['badwriter'] or er or pay or no) and abs(g)<=.15+1e-9 else NG
    out(f"B5 스킬 · 타워 · 틱으로 시작한 반격 {r['badkind']+r['badwriter']} · 새 게임 오류 {er or 0} · 오류 판 {no or 0} · 지불 이상 {pay} (모두 0) · 갱신 간격 차 {100*g:+.1f}% (15% 이내) — {V['B5']}")
    out(f"   맞은 종류 {dict(r['kind'])} · 끝난 이유 {dict(r['reason'])}"+(f" · 모르는 이유 {r['badreason']}" if r['badreason'] else ''))
    if r['badreason']: raise Refuse('모르는 끝 이유')
    out(f"   반격한 유닛 {dict(r['units'].most_common())}"); out(f"   반격당한 적 {dict(r['foes'].most_common())}")
    return V,r

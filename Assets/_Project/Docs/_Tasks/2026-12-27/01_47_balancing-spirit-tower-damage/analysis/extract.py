# 전체 로그에서 정령 타워 발사(ServerConfirm) · 타워 무력화(EMP) 줄만 뽑아 판 단위 자료로 저장한다. 읽기만. 로그 내용은 옮기지 않는다.
import gzip,json,re,pickle,statistics as st
from multiprocessing import Pool
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/'
P=S+'../power/'
SC=re.compile(r'Stage=ServerConfirm, Match=(\d+), Lifetime=(\d+), Sequence=(\d+), Attacker=(\d+), Target=(\d+), Visual=Tower, Race=(\w+), ImpactTime=([\d.]+), Now=[\d.]+, Applied=(\d+), HP=(\d+).*?Source=([\d.:eE+-]+), Impact=([\d.:eE+-]+),')
MH=re.compile(r'^\[Balancing\] Match (\d+)/')
EMP=re.compile(r'Event=(GateFirstBlock|TowerDisableExpired).*?TowerId=(\d+)(?:, DurationMs=\d+, ElapsedMs=(\d+))?')
KV=re.compile(r'(\w+)=(\S*)')
def run(n):
    J=[json.loads(l) for l in open(S+'final/'+n+'.jsonl',encoding='utf-8-sig') if l.strip()]
    U={}
    for l in open(S+'final/'+n+'-units.jsonl'):
        u=json.loads(l);U[u['matchKey']]=u
    ev=[dict(shots=[],emp={},place=[],deaths=[],lost=[]) for _ in J];i=-1
    for l in gzip.open(S+'arm/'+n+'.log.gz','rt',errors='replace'):
        if l.startswith('[Balancing]'):
            m=MH.match(l)
            if m: i=int(m[1])-1;continue
            if i>=0 and ' STEPDONE ' in l and 'What=AutoTower' in l:
                d=dict(KV.findall(l));ev[i]['place'].append((float(d['T']),d['Team']))
            continue
        if i<0: continue
        if 'Stage=ServerConfirm' in l:
            m=SC.search(l)
            if m: ev[i]['shots'].append(dict(tw=int(m[4]),tg=int(m[5]),race=m[6],it=float(m[7]),ap=int(m[8]),hp=int(m[9]),src=tuple(map(float,m[10].split(':'))),imp=tuple(map(float,m[11].split(':')))))
        elif 'Event=TowerDisableExpired' in l:
            m=EMP.search(l)
            if m: ev[i]['emp'][int(m[2])]=ev[i]['emp'].get(int(m[2]),0)+int(m[3])/1000
    out=[]
    for k,(m,e) in enumerate(zip(J,ev)):
        u=U[m['matchKey']]
        side='Blue' if m['blueScenario']=='Spirit-TowerElite' else 'Red'
        types={x[0]:(x[1],x[2],x[4]) for x in u['units']}
        dt={d[1]:d[0] for d in u['deaths']}
        offs=[s['it']-dt[s['tg']] for s in e['shots'] if s['hp']==0 and s['tg'] in dt]
        off=st.median(offs) if offs else None
        for s in e['shots']:
            s['t']=s['it']-off if off is not None else None
            s['type']=types.get(s['tg'],(None,None,None))[1];s['team']=types.get(s['tg'],(None,None,None))[0]
        out.append(dict(run=n,arm=n.split('-')[0],m=m,side=side,shots=e['shots'],emp=e['emp'],
            place=[t for t,tm in e['place'] if tm==side],off=off,offspread=(max(offs)-min(offs)) if offs else 0,
            types=types,deaths=dt,samples=u['samples']))
    return out
if __name__=='__main__':
    names=[f'{a}-tower-s1-{i}' for a in ('UC','UT','UN') for i in range(1,9)]
    R=Pool(4).map(run,names)
    D=[g for r in R for g in r]
    pickle.dump(D,open(P+'D.pkl','wb'))
    for a in ('UC','UT','UN'):
        A=[g for g in D if g['arm']==a]
        print(a,len(A),'발사',sum(len(g['shots']) for g in A),'설치',sum(len(g['place']) for g in A),
          '종족',set(s['race'] for g in A for s in g['shots']),'offset최대편차',round(max(g['offspread'] for g in A),3),'offset없는 판(발사있음)',sum(g['off'] is None and len(g['shots'])>0 for g in A))

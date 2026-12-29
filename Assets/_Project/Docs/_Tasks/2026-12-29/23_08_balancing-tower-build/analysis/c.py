from lib import *
G=load(); H=21
NB={i:[j for j in range(W*H) if dist(i,j)==1] for i in range(W*H)}
# 유닛 발자취(2초 표본)로 성 둘레 1~2칸의 마지막 주인을 어림. 처음 주인 = 성 옆 6칸, 건물 지을 때 옆 칸 차지는 타워 말고는 자리를 몰라 뺌
def raw(arm):
    run,tag=('goldrun','gold') if arm in('F15','N15') else ('minerun','mine')
    for f in sorted(glob.glob(f'{S}{run}/main/final/{arm}-{tag}-x-*-units.jsonl')):
        for l in open(f,encoding='utf-8-sig'):
            if l.strip(): yield json.loads(l)
EV=[]
for arm in('F15','N15','B15','H15'):
    for u in raw(arm):
        g=G[arm,u['matchKey']]; ev=[]
        for a in TM:
            for d in g['rel']:
                if d['Team']==a and d['Reason']=='NoTile': ev.append((d['T'],a,'없음',d))
            for x in g['tw']:
                if x['team']==a and x['by']=='Action': ev.append((x['t0'],a,'지음',x))
        if not ev: continue
        ev.sort(key=lambda e:e[0]); own={}; U={x[0]:x for x in u['units']}
        spawns=defaultdict(lambda:defaultdict(set))
        for x in u['units']: spawns[x[1]][x[7]].add((x[4],x[5]))
        it=iter(u['samples']); cur=next(it,None); D=g['D']
        for T,a,kind,d in ev:
            while cur and cur[0]<=T:
                seen=defaultdict(set)
                for i,t in cur[1]: seen[t].add(U[i][1])
                for t,s in seen.items():
                    if len(s)==1: own[t]=next(iter(s))
                cur=next(it,None)
            c=g['cs'][a]; e='R' if a=='Blue' else 'B'; me='B' if a=='Blue' else 'R'
            r1=NB[c]; r2=[t for t in range(W*H) if dist(t,c)==2]
            o1=[own.get(t,'0') for t in r1]; o2=[own.get(t,'0') for t in r2]
            # 생산 건물 자리: 나온 칸들의 공통 이웃
            bs=0
            for b,sp in spawns[me].items():
                tl={t for tt,t in sp if tt<=T}
                if tl and min(dist(t,c) for t in tl)<=2: bs+=1
            EV.append(dict(kind=kind,T=T,n1=len(r1),n2=len(r2),e1=o1.count(e),e2=o2.count(e),m2=o2.count(me),z2=o2.count('0'),b=bs,arm=arm,k=u['matchKey'],a=a,towers=int(d['Towers']) if kind=='없음' else None,near=int(d['Near']) if kind=='없음' else None))
pickle.dump(EV,open('ev.pkl','wb'))
for kind in('지음','없음'):
    for lo,hi in((0,90),(90,150),(150,300),(300,999)):
        v=[x for x in EV if x['kind']==kind and lo<=x['T']<hi and (kind=='지음' or x['towers']==0)]
        if v: print(kind,f'{lo}~{hi}초',len(v),'성 옆 칸',avg([x['n1'] for x in v]),'중 상대가 마지막에 밟음',avg([x['e1'] for x in v]),'| 2칸째',avg([x['n2'] for x in v]),'중 상대',avg([x['e2'] for x in v]),'나',avg([x['m2'] for x in v]),'아무도',avg([x['z2'] for x in v]),'| 성 2칸 안에서 유닛이 나온 생산 건물',avg([x['b'] for x in v]))
v=[x for x in EV if x['kind']=='없음' and x['towers']==0]
f=lambda x:(x['e1']+x['e2'])/(x['n1']+x['n2'])
print('못 지은 것(타워 0일 때)',len(v),': 둘레 칸 중 상대가 마지막에 밟은 몫',Counter('0%' if f(x)==0 else '<25%' if f(x)<.25 else '<50%' if f(x)<.5 else '50%+' for x in v))
w=[x for x in EV if x['kind']=='지음']; print('지은 것',len(w),Counter('0%' if f(x)==0 else '<25%' if f(x)<.25 else '<50%' if f(x)<.5 else '50%+' for x in w))
print('생산 건물 수별 못 지음 몫',{b:pc([x['kind']=='없음' for x in EV if x['b']==b and (x['kind']=='지음' or x['towers']==0)]) for b in range(7)})

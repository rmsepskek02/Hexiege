from lib import *
import sys
from multiprocessing import Pool
H=21; NB={i:[j for j in range(W*H) if dist(i,j)==1] for i in range(W*H)}
def idx(q,r): row=r+(q-(q&1))//2; return row*W+q if 0<=q<W and 0<=row<H else None
def ax(i): c,r=i%W,i//W; return c,r-(c-(c&1))//2
OFF=[(1,-1),(1,0),(0,1),(-1,1),(-1,0),(0,-1)]
def order(t,a):
    q,r=ax(t); s=3 if a=='Red' else 0
    return [idx(q+OFF[(s+i)%6][0],r+OFF[(s+i)%6][1]) for i in range(6)]
MAP={}
for f in('mapdump/m13.txt','mapdump/m14.txt'):
    for l in open(f): s,t,k,nm,sm=l.strip().split('|'); MAP[int(s)]=(t,[int(c) for c in k],{int(x) for x in nm.split(',') if x},{int(x) for x in sm.split(',') if x})
NONPROD={'Research','MagicBuilding','AutoTower'}
def job(a):
    arm,f,tag,run=a; keys=defaultdict(list)
    for l in gzip.open(f[:-12]+'.key.log.gz','rt',errors='replace'):
        for p,k in(('[Balancing] STEPDONE ','step'),('[Balancing] LOST ','lost'),('[Balancing] REBUILD ','reb'),('[EXTRA] Build ','xb'),('[EXTRA] Lost ','xl'),('[HOMEDEF] Built ','tb'),('[HOMEDEF] Lost ','tl'),('[HOMEDEF] Release ','rel'),('[HOMEDEF] Mine ','mine')):
            if l.startswith(p): d=kv(l); d['T']=float(d['T']); keys[d['Match']].append((d['T'],k,d)); break
    out=[]
    for l in open(f,encoding='utf-8-sig'):
        if not l.strip(): continue
        u=json.loads(l); mt,kind,mines,smine=MAP[u['mapSeed']]; cs=dict(zip(TM,u['castles'])); own={}
        occ={c:('Castle',t) for t,c in cs.items()}
        def claim(t,a):
            own[t]=a
            for n in NB[t]:
                if kind[n]!=2: own[n]=a
        for t,c in cs.items(): claim(c,t)
        for m in smine:
            a=min(TM,key=lambda t:dist(m,cs[t])); claim(m,a); occ[m]=('Mine',a)
        ok=lambda t,a:t is not None and kind[t]==0 and t not in occ and t not in mines and t not in smine and own.get(t)==a
        def res(a): return {n for t,(k,x) in occ.items() if k=='P' and x==a for n in NB[t]}
        def place(a,k):
            r=res(a); seen={cs[a]}; q=[cs[a]]
            while q:
                c=q.pop(0)
                for n in order(c,a):
                    if n is None or n in seen: continue
                    seen.add(n)
                    if ok(n,a) and n not in r: occ[n]=(k,a); claim(n,a); return n
                    if own.get(n)==a: q.append(n)
        line={}; other=defaultdict(list); cnt=Counter(); U={x[0]:x for x in u['units']}; it=iter(u['samples']); cur=next(it,None); xl={}
        ev=sorted(keys[u['matchKey']],key=lambda e:e[0]); reb_t=set(); firstB={}
        for T,k,d in ev:
            while cur and cur[0]<=T:
                s=defaultdict(set)
                for i,t in cur[1]: s[t].add(U[i][1])
                for t,v in s.items():
                    if len(v)==1 and kind[t]!=2: own[t]='Blue' if 'B' in v else 'Red'
                cur=next(it,None)
            a=d['Team']
            if k=='step' and d['Kind']=='Place' and d['What']!='AutoTower':
                p='N' if d['What'] in NONPROD else 'P'; t=place(a,p)
                if p=='P': line[a,str(cnt[a])]=t; firstB.setdefault((a,cnt[a]),t); cnt[a]+=1
                else: other[a,d['What']].append(t)
            elif k=='xb': t=int(d['Tile']); occ[t]=('P',a); claim(t,a); line[a,d['Line']]=t
            elif k=='tb': t=int(d['Tile']); q=(t,a in own and 0)
            elif k=='mine':
                t=int(d['Tile'])
                if d['What']=='Built': occ[t]=('Mine',a); claim(t,a)
                else: occ.pop(t,None); own[t]=None
            if k in('lost','xl'):
                L=d.get('Line')
                t=line.pop((a,L),None) if d.get('Kind','Barracks')=='Barracks' else (other[a,d['Type']].pop() if other[a,d.get('Type')] else None)
                if t is not None: occ.pop(t,None); own[t]=None
            elif k=='tl': t=int(d['Tile']); occ.pop(t,None); own[t]=None
            elif k=='reb' and d['Kind']=='Place':
                p='N' if d['Type'] in NONPROD else 'P'; t=place(a,p)
                if p=='P': line[a,d['Line']]=t
                else: other[a,d['Type']].append(t)
            if (k=='rel' and d['Reason']=='NoTile') or (k=='tb' and d['By']=='Action'):
                c=cs[a]; r=res(a); C=Counter(); cand=[t for t in range(W*H) if 1<=dist(t,c)<=2]; e=OPP[a]
                for t in cand:
                    if kind[t]==2 : w='막힌 지형'
                    elif kind[t]==1 : w='건설 불가 지형'
                    elif t in mines or t in smine: w='광산 칸'
                    elif t in occ: w={'P':'내 생산 건물','N':'내 다른 건물','T':'타워','Mine':'광산 칸'}.get(occ[t][0],'?')
                    elif t in r and own.get(t)==a: w='내 땅인데 생산 건물 옆(규칙으로 못 지음)'
                    elif own.get(t)==e: w='상대 땅'
                    elif own.get(t)!=a: w='주인 없는 땅'
                    else: w='지을 수 있음'
                    C[w]+=1
                np=sum(k2=='P' and x==a and dist(t,c)<=3 for t,(k2,x) in occ.items())
                out.append(dict(arm=arm,k=u['matchKey'],a=a,T=T,kind='없음' if k=='rel' else '지음',tw=int(d['Towers']) if k=='rel' else None,C=dict(C),n=len(cand),np=np,map=mt,okt=None if k=='rel' else (int(d['Tile']) not in r and int(d['Tile']) not in occ and own.get(int(d['Tile']))==a)))
            if k=='tb': t=int(d['Tile']); occ[t]=('T',a); claim(t,a)
        # 검산: 첫 생산 건물 두 채의 칸이 실제 유닛이 나온 칸과 붙어 있나
        sp=defaultdict(set)
        for x in u['units']: sp[x[1],x[7]].add(x[5])
        for (a,i),t in firstB.items():
            if i<2:
                ids=sorted(b for (s,b) in sp if s==a[0]); out.append(dict(chk=any(all(dist(z,t)==1 for z in sp[a[0],b]) for b in ids)))
    return out
J=[(arm,f,tag,run) for run,arms,tag in(('goldrun',('F15','N15'),'gold'),('minerun',('B15','H15'),'mine')) for arm in arms for f in sorted(glob.glob(f'{S}{run}/main/final/{arm}-{tag}-x-*-units.jsonl'))]
if __name__=='__main__':
    J=[(a,f,t,r) for a,f,t,r in J]
    R=[x for o in Pool(4).map(job,J) for x in o]; pickle.dump(R,open('sim.pkl','wb'))
    ch=[x['chk'] for x in R if 'chk' in x]; E=[x for x in R if 'kind' in x]
    print('검산: 재현한 생산 건물 자리가 유닛이 나온 칸과 맞음',pc(ch)); print('검산: 실제로 타워를 지은 칸이 재현에서도 지을 수 있는 칸',pc([x['okt'] for x in E if x['kind']=='지음']))
    print('검산: 재현에서 지을 칸이 0 — 실제 못 지음',pc([x['C'].get('지을 수 있음',0)==0 for x in E if x['kind']=='없음']),'· 실제 지음',pc([x['C'].get('지을 수 있음',0)==0 for x in E if x['kind']=='지음']))
    K=['내 땅인데 생산 건물 옆(규칙으로 못 지음)','내 생산 건물','내 다른 건물','타워','광산 칸','건설 불가 지형','막힌 지형','상대 땅','주인 없는 땅','지을 수 있음']
    for nm,v in(('못 지음(타워 0)',[x for x in E if x['kind']=='없음' and x['tw']==0]),('못 지음(타워 1)',[x for x in E if x['kind']=='없음' and x['tw']==1]),('지음',[x for x in E if x['kind']=='지음'])):
        print(nm,len(v),'둘레 칸',avg([x['n'] for x in v]),{k:avg([x['C'].get(k,0) for x in v]) for k in K},'성 3칸 안 생산 건물',avg([x['np'] for x in v]))
    print('맵 종류별 못 지음 몫(타워 0)',{m:pc([x['kind']=='없음' for x in E if x['map']==m and (x['kind']=='지음' or x['tw']==0)]) for m in sorted({x['map'] for x in E})})
    v=[x for x in E if x['kind']=='없음' and x['tw']==0]
    print('못 지은 순간 「내 땅인데 생산 건물 옆」 칸이 하나라도 있었음',pc([x['C'].get(K[0],0)>0 for x in v]),'평균',avg([x['C'].get(K[0],0) for x in v]))

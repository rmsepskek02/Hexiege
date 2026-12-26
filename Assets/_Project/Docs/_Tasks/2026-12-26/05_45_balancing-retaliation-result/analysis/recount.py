# 판정기와 따로 짠 재집계 + 효과가 없던 이유 살펴보기
import json,gzip,statistics as st,sys
from collections import Counter,defaultdict
F=sys.argv[1]
def cube(t): q,r=t%11,t//11; return q,r-(q-(q&1))//2
def d(a,b):
    q1,r1=cube(a);q2,r2=cube(b);return (abs(q1-q2)+abs(r1-r2)+abs(q1+r1-q2-r2))//2
def load(arm,part,n):
    o=[]
    for i in range(1,n+1):
        p=f'{F}/{arm}-ret-{part}-{i}'; ms=[json.loads(l) for l in open(p+'.jsonl')]; us=[json.loads(l) for l in open(p+'-units.jsonl')]
        ev=defaultdict(list)
        for l in gzip.open(p+'.key.log.gz','rt'):
            if '[Balancing] ' in l and 'Match=' in l:
                k=l.split('[Balancing] ')[1].split()[0]; f=dict(x.split('=',1) for x in l.split() if '=' in x); f['k']=k; ev[f['Match']].append(f)
        assert len(ms)==len(us)
        for m,u in zip(ms,us):
            assert m['mapSeed']==u['mapSeed']; o.append((m,u,ev[u['matchKey']]))
    return o
med=lambda v: round(st.median(v),1) if v else None
D={a:{p:load(a,p,n) for p,n in(('core',6),('cross',4))} for a in('U','UR')}
def key(m): return (m['mapSeed'],m['blueRace'],m['redRace'],m.get('scenarioBlue'),m.get('scenarioRed'))
print('판 필드',sorted(D['U']['core'][0][0])[:60])
for a in D:
    A=[x[0] for x in D[a]['cross']]; L=[m['durationGameSec'] for m in A]
    w=Counter();n=Counter()
    for m in A:
        n[m['blueRace']]+=1;n[m['redRace']]+=1
        if m['winner'] in('Blue','Red'): w[m['blueRace' if m['winner']=='Blue' else 'redRace']]+=1
    print(a,'고른',len(A),'<300',sum(x<300 for x in L),'강제',sum(str(m['endReason']).startswith('Forced') for m in A),{r:f'{w[r]}/{n[r]}' for r in n},'중앙',med(L),'끝난 이유',dict(Counter(m['endReason'] for m in A)))
for weak in('Transcendence','Spirit'):
    print('=====',weak)
    sel={a:{} for a in D}
    for a in D:
        for m,u,ev in D[a]['core']:
            if weak in(m['blueRace'],m['redRace']) : sel[a][m['mapSeed']]=(m,u,ev)
    print('짝',len(sel['U']),len(set(sel['U'])&set(sel['UR'])),Counter((m['blueRace'],m['redRace']) for m,_,_ in sel['U'].values()))
    diffs=[]
    for a in('U','UR'):
        ks=sorted(sel[a]); W=0;L=[];S=defaultdict(list);kill=defaultdict(int)
        for k in ks:
            m,u,ev=sel[a][k]; me='Blue' if m['blueRace']==weak else 'Red'; op='Red' if me=='Blue' else 'Blue'; s=me[0]
            W+=m['winner']==me; L.append(m['durationGameSec']); my=u['castles'][0 if s=='B' else 1]
            dead={x[1]:x[0] for x in u['deaths']}
            for x in u['units']:
                side='내' if x[1]==s else '적'; S['생산'+side].append(1)
                if x[0] in dead:S['사망'+side].append(1)
            for t in(120,180,240):
                for side in'내적':
                    S[f'생존{t}{side}'].append(sum(((x[1]==s)==(side=='내')) and x[4]<=t<dead.get(x[0],1e9) for x in u['units']))
            for x in m['samples']:
                if x['t'] in(120,180,240): S[f'내성{x["t"]}'].append(x['castleHp'+me]); S[f'적성{x["t"]}'].append(x['castleHp'+op])
        print(a,'승',W,'/',len(ks),'<300',sum(x<300 for x in L),'중앙',med(L))
        print('   판당',{k:round(sum(v)/len(ks),1) for k,v in S.items() if k[:2] in('생산','사망','생존')},{k:med(v) for k,v in S.items() if '성1' in k or '성2' in k})
    ds=[sel['UR'][k][0]['durationGameSec']-sel['U'][k][0]['durationGameSec'] for k in sel['U']]
    same=sum(abs(x)<5 for x in ds); print('짝 길이차 중앙',med(ds),'5초 안',same,'10초 넘게 길어짐',sum(x>10 for x in ds),'짧아짐',sum(x<-10 for x in ds),'평균',round(st.mean(ds),1))
ks=Counter()
for a in D:
    ex=defaultdict(list)
    for p in D[a]:
        for m,u,ev in D[a][p]:
            for f in ev:
                if f['k'].startswith('RET') and len(ex[f['k']])<1: ex[f['k']].append(f)
    print(a,dict(ex))
u=D['UR']['core'][0][1]; print('유닛 필드',{k:(v[:2] if isinstance(v,list) else v) for k,v in u.items()})

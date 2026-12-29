import json,glob,gzip,re,random,statistics as st
from collections import defaultdict,Counter
M='/tmp/claude-0/s/902346096828/scratchpad/minerun/main/final/'
kv=lambda l:dict(re.findall(r'(\w+)=(\S+)',l)); G={}
for a in('B15','H15'):
    for f in sorted(glob.glob(M+a+'-mine-x-*.jsonl')):
        if 'units' in f: continue
        for l in open(f,encoding='utf-8-sig'):
            if l.strip(): m=json.loads(l); G[a,m['matchKey']]=dict(m=m,S=[],rel=[],b=[],up=[],lost=[],alive=[],T=[],lt=[])
        for l in open(f[:-6]+'-units.jsonl',encoding='utf-8-sig'):
            if l.strip(): u=json.loads(l); G[a,u['matchKey']]['u']=u
        for l in gzip.open(f[:-6]+'.key.log.gz','rt',errors='replace'):
            for p,k in(('[FRAME] State','S'),('[HOMEDEF] Release','rel'),('[EXTRA] Build','b'),('[EXTRA] Upgrade','up'),('[FRAME] Alive','alive'),('[HOMEDEF] Built','T'),('[HOMEDEF] Out','lost')):
                if l.startswith(p+' '): d=kv(l); G[a,d['Match']][k].append(d)
def ana(g):
    m=g['m'];S=g['S'];n=lambda s,c:int(s[c+'Units']); r=dict(dur=m['durationGameSec'],lt5=m['durationGameSec']<300,forced='Forced' in m['endReason'],mines=m['neutralMineCount'])
    L=None
    for i in range(len(S)-1):
        for a,b in(('Blue','Red'),('Red','Blue')):
            if all(n(S[j],b)-n(S[j],a)>=4 and n(S[j],b)>=2*max(1,n(S[j],a)) for j in(i,i+1)): L=(a,b,i);break
        if L:break
    r['L']=L and L[0]
    if L:
        r['win']=m['winner']==L[0]; run=0;r['back']=False
        for s in S[L[2]+1:]:
            run=run+1 if n(s,L[0])>=n(s,L[1])>0 else 0
            if run>=3:r['back']=True
    side={x[0]:x[1] for x in g['u']['units']}; born={x[0]:x[4] for x in g['u']['units']}; dead={x[1]:x[0] for x in g['u']['deaths']}
    q=0;N=0
    for t,al in g['u']['samples']:
        c=Counter(side[i] for i,_ in al);N+=1;q+=c['B']>=6 and c['R']>=6
    r['six']=100*q/N
    r['u4']=[s['units'+c] for s in m['samples'] if s['t']==240 and r['dur']>=240 for c in('Blue','Red')]
    r['early']=sum(d['Reason']=='Gold' and int(d['EmptyLines'])<int(d['Lines']) for d in g['rel'])
    r['wait']=sum(float(d['ReadySec']) for d in g['rel'])
    r['pb']=sum(int(d['Enemies'])-int(d['Allies'])>=2 or d['State']=='Hold' for d in g['b'])
    r['nb']=len(g['b'])
    ids=[int(d['Id']) for d in g['lost'] if d.get('Batch') not in(None,'0') and int(d['Id']) in born]
    r['young']=[(i in dead and dead[i]-born[i]<15) for i in ids if i in dead or r['dur']-born[i]>=15]
    al4={d['Team']:d for d in g['alive'] if float(d['T'])==240 and d.get('Last')!='1'}
    r['al4']=al4; return r
R={k:ana(g) for k,g in G.items()}
keys=sorted(k for a,k in R if a=='B15'); assert len(keys)==96 and all(('H15',k) in R for k in keys)
P=lambda v:100*sum(v)/len(v)
MET={'되찾음':lambda X:P([r['back'] for r in X if r['L']]),'끝내이김':lambda X:P([r['win'] for r in X if r['L']]),'양팀6기':lambda X:st.mean(r['six'] for r in X),'4분유닛':lambda X:st.mean(x for r in X for x in r['u4']),
'길이중앙':lambda X:st.median(r['dur'] for r in X),'길이평균':lambda X:st.mean(r['dur'] for r in X),'5분미만':lambda X:P([r['lt5'] for r in X]),'강제':lambda X:P([r['forced'] for r in X]),'15초사망':lambda X:P([y for r in X for y in r['young']]),
'일찍풀기/판':lambda X:st.mean(r['early'] for r in X),'기다림/판':lambda X:st.mean(r['wait'] for r in X),'밀릴때건설/판':lambda X:st.mean(r['pb'] for r in X),'밀릴때건설판%':lambda X:P([r['pb']>0 for r in X]),'건설/판':lambda X:st.mean(r['nb'] for r in X)}
random.seed(5)
B=[[random.choice(keys) for _ in keys] for _ in range(2000)]
for n,f in MET.items():
    v=[f([R[a,k] for k in keys]) for a in('B15','H15')]; d=sorted(f([R['H15',k] for k in b])-f([R['B15',k] for k in b]) for b in B)
    print(f'{n}: {v[0]:.1f} / {v[1]:.1f}  차 {v[1]-v[0]:+.1f} [{d[50]:+.1f} ~ {d[1949]:+.1f}]')
print('모든 판 정상:',Counter(g['m']['endReason'] for g in G.values()),'error',sum(g['m']['error'] is not None for g in G.values()))
print('--- 5분 미만 판은 어떻게 끝났나 (두 팔 합)')
for lab,sel in(('5분 미만',lambda r:r['lt5']),('5분 이상',lambda r:not r['lt5'])):
    ks=[k for k in R if sel(R[k])]; o=Counter(); mi=Counter()
    for k in ks:
        g=G[k];m=g['m'];w=m['winner'];l='Red' if w=='Blue' else 'Blue'
        if w not in('Blue','Red'):continue
        A={(float(d['T']),d['Team']):d for d in g['alive']}
        for t in(60,120,180):
            a,b=A.get((t,w)),A.get((t,l))
            if a and b:
                o[t,'n']+=1
                for q in('Mines','Barracks','Towers'): o[t,q,'w']+=int(a[q]);o[t,q,'l']+=int(b[q])
        mi['졌는데 성 부서짐']+=m['endReason']=='CastleDestroyed'; mi['진 팀이 처음 밀린 팀']+=R[k]['L']==l
    print(lab,len(ks),dict(mi),'광산',Counter((R[k]['mines']+1)//2 for k in ks))
    for t in(60,120,180): print('  ',t,'초 이긴/진 팀 평균',{q:(round(o[t,q,'w']/o[t,'n'],2),round(o[t,q,'l']/o[t,'n'],2)) for q in('Mines','Barracks','Towers')},'n',o[t,'n'])
print('--- 묶음 크기별 15초 안 사망')
c=defaultdict(list)

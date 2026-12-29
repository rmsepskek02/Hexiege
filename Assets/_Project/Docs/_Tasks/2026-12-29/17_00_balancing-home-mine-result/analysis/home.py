# 시작 채굴소 지표를 [HOMEMINE] 줄에서 따로 셈(채점기 코드 안 씀) + 12분 판정 · 5분 미만의 짝 + 값
import json,glob,gzip,re,statistics as st
from collections import Counter,defaultdict
M='/tmp/claude-0/s/902346096828/scratchpad/minerun/main/final/'
kv=lambda l:dict(re.findall(r'(\w+)=(\S+)',l)); D={};E=defaultdict(list)
for a in 'BH':
    for f in glob.glob(M+a+'15-mine-x-*.jsonl'):
        if 'units' in f: continue
        for l in open(f,encoding='utf-8-sig'):
            if l.strip(): m=json.loads(l); D[a,m['matchKey']]=m
        for l in gzip.open(f[:-6]+'.key.log.gz','rt',errors='replace'):
            if l.startswith('[HOMEMINE] '): d=kv(l); d['k']=l.split()[1]; E[a,d['Match'],d['Team']].append(d)
for a in 'BH':
    nl=nb=el=ok=e1=ok1=0; up=[];again=0;tr=Counter();races=Counter();mt=set()
    for (x,k,t),ev in E.items():
        if x!=a: continue
        dur=D[a,k]['durationGameSec']; L=[float(d['T']) for d in ev if d['k']=='Lost']; B=[float(d['T']) for d in ev if d['k']=='Built']
        tr.update(d['Result'] for d in ev if d['k']=='Try'); nl+=len(L); nb+=len(B)
        if L: mt.add(k)
        for i,x0 in enumerate(L):
            b=next((y for y in B if y>=x0 and (i+1==len(L) or y<=L[i+1])),None)
            if dur-x0>=45:
                g=b is not None and b-x0<=45; el+=1; ok+=g
                if i==0: e1+=1; ok1+=g
        for b in B:
            n=next((x0 for x0 in L if x0>b),None); again+=n is not None; up.append((n or dur)-b)
    print(a,'판',sum(x==a for x,_ in D),'잃음',nl,'잃은 판',len(mt),'다시 지음',nb,'| 45초 안',ok,'/',el,'| 처음만',ok1,'/',e1,'| 또 부서짐',again,'선 시간 중앙',round(st.median(up),1),'| 시도',dict(tr))
ks=sorted(k for a,k in D if a=='B')
for n,f in(('5분 미만',lambda m:m['durationGameSec']<300),('12분 판정',lambda m:'Forced' in m['endReason'])):
    c=Counter((f(D['B',k]),f(D['H',k])) for k in ks); print(n,'B만',c[True,False],'H만',c[False,True],'둘 다',c[True,True])
print('끝난 까닭',{a:Counter(m['endReason'] for (x,_),m in D.items() if x==a) for a in 'BH'})
print('12분 판정 판(H)',[(k,D['H',k]['neutralMineCount']) for k in ks if 'Forced' in D['H',k]['endReason']],'(B)',[(k,D['B',k]['neutralMineCount']) for k in ks if 'Forced' in D['B',k]['endReason']])
# 새 규칙을 실제로 쓴 판만: H에서 By=Home 으로 지은 짝
use=[k for k in ks if any(d['k']=='Built' and d.get('By')=='Home' for t in('Blue','Red') for d in E['H',k,t])]
print('H에서 이 규칙으로 지은 판',len(use),'그중 판정',sum('Forced' in D['H',k]['endReason'] for k in use),'5분 미만',sum(D['H',k]['durationGameSec']<300 for k in use))

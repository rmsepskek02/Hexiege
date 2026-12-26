# 두 번째 타워를 지은 시각과, 그 시각까지 간 판끼리의 비교
import json,glob,gzip,re,statistics as st
from collections import defaultdict
F='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/final/'
r=[];ex=None
for p in glob.glob(F+'UC-cart-guard-*.jsonl')+glob.glob(F+'U-cart-ref-*.jsonl')+glob.glob(F+'U-ret-cross-*.jsonl'):
    if 'units' in p: continue
    tw=defaultdict(list)
    for l in gzip.open(p[:-6]+'.key.log.gz','rt',errors='replace'):
        if 'STEPDONE' in l and 'What=AutoTower' in l:
            ex=ex or l.strip(); f=dict(x.split('=',1) for x in l.split() if '=' in x); t=f.get('T') or f.get('Time') or f.get('t'); tw[f['Match'],f.get('Team')].append(float(t))
    for l in open(p):
        m=json.loads(l)
        for x in('Blue','Red'):
            if m[x.lower()+'Scenario']=='Spirit-TowerElite':
                r.append((sorted(tw[m['matchKey'],x]),m['durationGameSec'],m['endReason'][:6],m['winner']==x))
print(ex);print(len(r),'판')
for i in(0,1):
    v=[a[0][i] for a in r if len(a[0])>i]; print(i+1,'번째 타워',len(v),'기 시각 사분위',[round(x) for x in st.quantiles(v,n=4)] if len(v)>1 else v,'최대',max(v,default=0))
for cut in(300,360,420,480):
    A=[a for a in r if a[1]>cut]
    for n,q in(('그때 2개',[a for a in A if len(a[0])>1 and a[0][1]<=cut]),('그때 1개 이하',[a for a in A if not(len(a[0])>1 and a[0][1]<=cut)])):
        print(cut,'초까지 간 판',n,len(q),'강제',sum(a[2]=='Forced' for a in q),'승',sum(a[3] for a in q))

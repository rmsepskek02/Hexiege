# 판정기 코드를 쓰지 않는 따로 세기 + 시간 순서 확인
import json,gzip,re,statistics as st
from collections import Counter
F='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/final/'
def load(a,k,n):
    o=[]
    for i in range(1,n+1):
        g=[json.loads(l) for l in open(f'{F}{a}-{k}-{i}.jsonl',encoding='utf-8-sig') if l.strip()]
        u={}
        for l in open(f'{F}{a}-{k}-{i}-units.jsonl',encoding='utf-8-sig'):
            if l.strip(): d=json.loads(l); u[d['matchKey']]=d
        ev={};cur=None
        for l in gzip.open(f'{F}{a}-{k}-{i}.key.log.gz','rt',errors='replace'):
            m=re.match(r'\[Balancing\] Match (\d+)/',l)
            if m: cur=g[int(m[1])-1]['matchKey']
            if cur and l.startswith('[Balancing] '): ev.setdefault(cur,[]).append(l)
        o+=[(m,u[m['matchKey']],ev[m['matchKey']]) for m in g]
    return o
def sd(m,s): return 'Blue' if m['blueScenario']==s else 'Red' if m['redScenario']==s else None
for a in('old','F','FA','FL'):
    X=load(a,'ht',4); w=sum((m[m['winner'].lower()+'Race'] if m['winner']!='Draw' else '')=='Transcendence' for m,_,_ in X)
    R=[(x,sd(x[0],'Trans-RegenHold')) for x in X if sd(x[0],'Trans-RegenHold')]
    z=0; end=Counter(); endnz=Counter(); done_nz=[];first=[];lastunit=[]; gap=[]; saving=0
    for (m,u,e),t in R:
        ts=sorted(q[4] for q in u['units'] if q[1]==t[0]); late=[q for q in ts if q>180]
        se=[l for l in e if 'STEPEND' in l and f'Team={t} ' in l][0]; b=re.search(r'Blocked=(\S+)',se)[1]
        pays=[float(re.search(r'T=(\S+)',l)[1]) for l in e if 'PAY OK' in l and f'Team={t} ' in l and 'MiningPost' not in l]
        last=ts[-1] if ts else 0
        if not late: z+=1; end[b]+=1; gap.append(m['durationGameSec']-last)
        else: endnz[b]+=1; first.append(late[0]); done_nz.append(late[0]-max([p for p in pays if p<late[0]],default=0))
    print(a,'초월승',w,'/',len(X),'RegenHold n',len(R),'생산0',z,'끝날 때 상태(생산0)',dict(end),'(생산있음)',dict(endnz),'| 180초 뒤 첫 유닛 시각 중앙',st.median(first) if first else None,'| 직전 건물 지출 뒤 초 중앙',round(st.median(done_nz),1),'| 생산0판: 마지막 유닛 뒤 공백 중앙',round(st.median(gap)))
    G=[]
    for t0 in(180,240,300,360):
        v=[]; 
        for (m,u,e),t in R:
            s=[q for q in m['samples'] if q['t']==t0]
            if s: v.append(s[0]['gold'+t])
        G.append((t0,st.median(v)))
    print('   골드 중앙',G)
for a in('old','F','FE','FL'):
    X=load(a,'hs',2); print(a,'정령승',sum((m[m['winner'].lower()+'Race'] if m['winner']!='Draw' else '')=='Spirit' for m,_,_ in X),'/',len(X))
# 예시 한 판
for (m,u,e) in load('F','ht',4):
    t=sd(m,'Trans-RegenHold')
    if t and not [q for q in u['units'] if q[1]==t[0] and q[4]>180] and any('StartResearch Blocked=Gold' in l and f'Team={t} ' in l for l in e):
        print(m['matchKey'],m['durationGameSec'],m['winner'],t,[(q[2],q[4]) for q in u['units'] if q[1]==t[0]])
        for l in e:
            if f'Team={t} ' in l: print('  ',l[12:].strip()[:150])
        print([(s['t'],s['gold'+t],s['castleHp'+t]) for s in m['samples']]); break

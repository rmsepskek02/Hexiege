# document-manager 보충 계산(읽기만): 양 팀 6기 이상 시간을 초로 · 처음 5분만, 덜 잃은 쪽 승률의 오차 폭, 유닛 수명, 수입 0 인데 타워 값을 모은 팀, 점검 8판
import sys,glob,random,statistics as st
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; sys.path.insert(0,S+'homerun')
from homescore import one,boot,read,built,tilt,state
from homelib import load,costs
R=S+'homerun/explore'; G={}
for f in sorted(glob.glob(R+'/final/*.done')):
    n=f.split('/')[-1][:-5]; G.setdefault(n[:2],[]).extend(load(R,n))
C=costs('x'); m=st.mean
V={}
for a,gs in G.items():
    V[a]={}; hit=[]
    for g in gs:
        u=g['u'];U={x[0]:x for x in u['units']};D=g['m']['durationGameSec']
        b=[(t,min(sum(U[i][1]==c for i,_ in s) for c in 'BR')>=6) for t,s in u['samples']]
        first=[x for t,x in b if t<=300]
        k={c:sum(C[U[d[1]][2]] for d in u['deaths'] if d[0]<=120 and U[d[1]][1]==c) for c in 'BR'}
        w=g['m']['winner'][0]
        ew=None if D<=120 or k['B']==k['R'] else (k['B']<k['R'])==(w=='B')
        V[a][g['m']['matchKey']]=dict(sec=2*sum(x for _,x in b),first=100*m(first),any=any(x for _,x in b),ew=ew,dur=D)
        # 수입 0
        for kd,d in g['H']:
            if kd=='Skip' and d.get('Reason')=='Gold' and d.get('Income')==0: hit.append((g['m']['matchKey'],d['Team']))
    v=list(V[a].values()); e=[x['ew'] for x in v if x['ew'] is not None]; p=m(e)
    print(a,len(v),f"판 | 6기 이상 초: 평균 {m(x['sec'] for x in v):.0f} 중앙 {st.median(x['sec'] for x in v):.0f} | 처음 5분만 본 비율 평균 {m(x['first'] for x in v):.1f}% | 한 번이라도 {sum(x['any'] for x in v)} | 덜 잃은 쪽 승 {100*p:.0f}% ({sum(e)}/{len(e)}) ±{196*(p*(1-p)/len(e))**.5:.0f}%p | 길이 중앙 {st.median(x['dur'] for x in v):.0f} | 수입 0 으로 모은 팀 {len(set(hit))} 줄 {len(hit)}")
for a,b in(('P0','P1'),('P0','P2'),('P0','P3')):
    for nm,f in(('6기 이상 초',lambda r:m(x['sec'] for x in r)),('처음 5분만 본 비율',lambda r:m(x['first'] for x in r)),('덜 잃은 쪽 승률%p',lambda r:(100*m([x['ew'] for x in r if x['ew'] is not None]) if any(x['ew'] is not None for x in r) else float('nan'))),('길이 중앙(초)',lambda r:st.median(x['dur'] for x in r))):
        d,l,h,n=boot(V[a],V[b],f); print(f'{b}-{a} {nm}: {d:+.1f} [{l:+.1f} ~ {h:+.1f}] {n}짝')
print('== 짝이 맞는 18판만'); K=set(V['P0'])
A=read([R])
for a in V:
    r=[A[a][k] for k in K if k in A[a]]; print(a,len(r),'6기',round(m(x['both6'] for x in r),1),'되찾음',round(100*m([bool(x['back']) for x in r if x['back'] is not None])),'강제',sum(x['forced'] for x in r),'길이 중앙',round(st.median(x['dur'] for x in r)),'5분 미만',sum(x['dur']<300 for x in r))
print('== 점검 8판'); built(read([S+'homerun/check1']))
for f in sorted(glob.glob(S+'homerun/check1/final/*.done')):
    n=f.split('/')[-1][:-5]
    for g in load(S+'homerun/check1',n): print(n,g['m']['matchKey'],g['m']['endReason'],round(g['m']['durationGameSec']))

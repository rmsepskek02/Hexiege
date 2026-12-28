# 언제 왜 처음 기우는가 (탐색 96판). 읽기만 한다. 실행: python3 tilt.py
import sys,statistics as st
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; sys.path.insert(0,S+'framerun')
from framelib import load,maps
from collections import Counter,defaultdict
def cube(i): c,r=i%11,i//11; rr=r-(c-(c&1))//2; return c,rr,-c-rr
C=[cube(i) for i in range(231)]; di=lambda a,b:max(abs(x-y) for x,y in zip(C[a],C[b]))
G={a:[g for l in(1,2,3,4) for g in load(S+'framerun/explore',f'{a}-frame-x-{l}')] for a in 'ABCD'}
med=lambda v: round(st.median(v),1) if v else '-'; mean=lambda v: round(st.mean(v),1) if v else '-'
pct=lambda v: f'{100*sum(v)/len(v):.0f}% ({sum(v)}/{len(v)})' if v else '-'
T={'B':'Blue','R':'Red'}; O={'B':'R','R':'B'}
def state(g):
    return sorted(g['F']['State'],key=lambda d:d['T'])
def tilt(g,ratio=2,diff=4):
    s=state(g)
    for a,b in zip(s,s[1:]):
        for c in 'BR':
            o=O[c]
            f=lambda x: x[T[o]+'Units']>=ratio*max(1,x[T[c]+'Units']) and x[T[o]+'Units']-x[T[c]+'Units']>=diff
            if f(a) and f(b): return a['T'],c   # c = 밀린 쪽
    return None
def at(g,kind,t,c,key):
    v=[d for d in g['F'].get(kind,[]) if d['Team']==T[c] and d['T']<=t+0.5]
    return max(v,key=lambda d:d['T'])[key] if v else None
res={}
for a in 'ABCD':
    R=defaultdict(list); first=Counter()
    for g in G[a]:
        m=g['m']; u=g['u']; w=m['winner'][0]; D=m['durationGameSec']
        tl=tilt(g)
        R['기운 판'].append(tl is not None)
        if not tl: continue
        t,L=tl; W=O[L]; s=state(g); U={x[0]:x for x in u['units']}; cs={'B':u['castles'][0],'R':u['castles'][1]}
        R['기운 때'].append(t); R['기운 때/길이'].append(100*t/D); R['밀린 쪽이 끝내 짐'].append(L!=w); R['기운 뒤 끝까지'].append(D-t)
        # 앞선 신호가 처음 벌어진 때
        ev={}
        for x in s:
            if x['T']<=t and x[T[W]+'Tiles']-x[T[L]+'Tiles']>=6: ev['땅 6칸']=x['T']; break
        S0=dict(u['samples'])
        # 첫 교전 손실: 죽은 수가 2 이상 벌어진 첫 때
        dd={'B':0,'R':0}
        for d in sorted(u['deaths']):
            c=U[d[1]][1]; dd[c]+=1
            if dd[L]-dd[W]>=2 and d[0]<=t: ev['손실 2기 차']=d[0]; break
        # 생산(나온 수) 2기 차
        pr={'B':0,'R':0}
        for x in sorted(u['units'],key=lambda x:x[4]):
            pr[x[1]]+=1
            if pr[W]-pr[L]>=3 and x[4]<=t: ev['생산 3기 차']=x[4]; break
        for q in sorted([d for d in g['F'].get('Alive',[]) if d['T']<=t+59],key=lambda d:d['T']):
            if q['Team']!=T[L]: continue
            o=[d for d in g['F']['Alive'] if d['T']==q['T'] and d['Team']==T[W]]
            if o and o[0]['Mines']>q['Mines'] and q['T']<=t: ev['광산 수 뒤짐(60초 눈금)']=q['T']; break
        if ev: first[min(ev,key=ev.get)]+=1
        for k in ('땅 6칸','손실 2기 차','생산 3기 차','광산 수 뒤짐(60초 눈금)'):
            R['앞서 있었음: '+k].append(k in ev)
            if k in ev: R['때: '+k].append(ev[k])
        for c,n in((L,'짐'),(W,'이김')):
            R['누적 생산@기움 '+n].append(sum(x[1]==c and x[4]<=t for x in u['units']))
            R['누적 손실@기움 '+n].append(sum(U[d[1]][1]==c and d[0]<=t for d in u['deaths']))
            R['땅@기움 '+n].append(at_s if False else [x for x in s if x['T']==t][0][T[c]+'Tiles'])
            R['생존@기움 '+n].append([x for x in s if x['T']==t][0][T[c]+'Units'])
            for dt,lab in((0,'직전'),(60,'+60초')):
                v=at(g,'Alive',t+dt,c,'Mines'); 
                if v is not None: R[f'채굴소 {lab} {n}'].append(v); R[f'생산건물 {lab} {n}'].append(at(g,'Alive',t+dt,c,'Barracks')); R[f'타워 {lab} {n}'].append(at(g,'Alive',t+dt,c,'Towers'))
            v=at(g,'Gold',t,c,'Gold')
            if v is not None: R[f'남은 골드(직전 60초 표본) {n}'].append(v)
            v=at(g,'Gold',t+60,c,'Gold')
            if v is not None: R[f'남은 골드(+60초) {n}'].append(v)
            a1=[d for d in g['F'].get('Income',[]) if d['Team']==T[c] and t<d['T']<=t+60]
            if a1: R[f'기운 뒤 수입/초 {n}'].append(a1[0]['Gold']/a1[0]['Sec'])
        # 적 부대가 성에 닿는 때
        near=lambda tt,r: sum(U[i][1]==W and di(p,cs[L])<=r for i,p in S0.get(int(tt//2*2),[]))
        for dt in(0,30,60):
            if t+dt<D: R[f'밀린 성 6칸 안 적 기움+{dt}'].append(near(t+dt,6))
        hit=[k for k in sorted(S0) if k>=20 and near(k,5)>=3]
        if hit: R['적 3기가 성 5칸 안(첫 때)-기운 때'].append(hit[0]-t)
        hp=[x for x in s if x[T[L]+'Hp']<x['BlueHp' if L=='B' else 'RedHp']+0 ]
        full=s[0][T[L]+'Hp']; h=[x['T'] for x in s if x[T[L]+'Hp']<full]
        if h: R['밀린 성 첫 피해-기운 때'].append(h[0]-t)
        r=m.get('neutralMineCount'); R[('광산',min((r+1)//2,3))].append(t)
        R['시작골드 상관'].append((r,t))
        # 되찾음: 기운 뒤 밀린 쪽이 다시 상대 이상
        R['기운 뒤 유닛 수를 다시 따라잡음'].append(any(x['T']>t and x[T[L]+'Units']>=x[T[W]+'Units'] and x[T[W]+'Units']>0 for x in s))
    print('=====',a,len(G[a]),'판'); print('가장 먼저 벌어진 것:',dict(first))
    for k,v in R.items():
        if k=='시작골드 상관': continue
        if isinstance(k,tuple): print(f'  광산 {k[1]*2-1}~{k[1]*2}개: 기운 때 중앙 {med(v)} ({len(v)}판)')
        elif v and isinstance(v[0],bool): print(' ',k,pct(v))
        else: print(' ',k,'중앙',med(v),'평균',mean(v),f'n={len(v)}')

# 「골드가 남으면 더 짓기」 조건이 A1·A2 기록(채굴 10)에서 언제 켜지나 + 건물 한 채가 쓰는 골드. 실행: python3 -I a.py
import sys,glob,re,statistics as st
from collections import Counter,defaultdict
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; sys.path.insert(0,S+'valuerun')
from valuelib import load,times,costs
med=lambda v:round(st.median(v),1) if v else '-'
T=times(); C=costs('A2')
G=[g for a in('A1','A2') for f in sorted(glob.glob(S+f'valuerun/main/final/{a}-*.done')) for g in load(S+'valuerun/main',f.split('/')[-1][:-5])]
print('판',len(G))
race={}
for n in T:
    r='Human' if n in('Pistoleer','LittleKnight','Assault','SpearMan','Sniper','BattleAxe','CannonCart','Tank') else ('Spirit' if 'Spirit' in n else 'Transcendence'); race[n]=r
for r in('Human','Spirit','Transcendence'):
    v=sorted((round(C[n]/T[n],1),n,C[n],T[n]) for n in C if race.get(n)==r); print(r,'건물 1채가 쓰는 골드/초(유닛별):',[(n,x) for x,n,_,_ in v])
# 실제 뽑은 것 기준: 팀의 Pay(지불) 로 종족별 「만드는 초당 골드」
use=defaultdict(lambda:[0,0])
for g in G:
    for d in g['F'].get('Pay',[]):
        n=d['Type']; 
        if n in T: a=use[race[n]]; a[0]+=d['Count']*C[n]; a[1]+=d['Count']*T[n]
print('뽑은 구성의 평균 골드/건물·초:',{k:round(a/b,1) for k,(a,b) in use.items()})
inc=defaultdict(list)
for g in G:
    m=g['m']['neutralMineCount']; mm=f'{(m+1)//2*2-1}~{(m+1)//2*2}'
    for d in g['F'].get('Income',[]):
        t=d['T']
        if t in(60,240,420): inc[(mm,t)].append(10*d['MineSec'])
# MineSec 누적 → 구간 수입
I=defaultdict(list)
for g in G:
    m=g['m']['neutralMineCount']; mm=f'{(m+1)//2*2-1}~{(m+1)//2*2}'
    for c in('Blue','Red'):
        v={d['T']:d for d in g['F'].get('Income',[]) if d['Team']==c}
        prev=None
        for t in sorted(v):
            d=v[t]; I[(mm,int(t))].append((d['Gold'],d['MineSec'],d['Sec']))
for mm in('1~2','3~4','5~6'):
    print('광산',mm,'분당 표본의 (Gold,MineSec,Sec) 1·4·7분 중앙:',{t:tuple(med([x[i] for x in I[(mm,t)]]) for i in range(3)) for t in(60,240,420)})
def series(g,c,k,f):
    return {int(d['T']):d[f] for d in g['F'].get(k,[]) if d['Team']==c}
for thr in(200,300,400,600):
    for behind in(True,):
        first=[]; teams=0; mins=Counter(); matches=set(); ns=0; tot=0; byt=Counter(); firstM=[]
        for gi,g in enumerate(G):
            st_={int(d['T']):d for d in g['F'].get('State',[])}
            for c,o in(('Blue','Red'),('Red','Blue')):
                teams+=1; gold=series(g,c,'Gold','Gold'); f=None
                # 버티기 구간
                H=[d for k,d in g['H'] if d.get('Team')==c]; on=[]; s=None
                for k,d in g['H']:
                    if d.get('Team')!=c: continue
                    if k=='On': s=d['T']
                    if k in('Release','Close') and s is not None: on.append((s,d['T'])); s=None
                for t in sorted(gold):
                    x=st_.get(t)
                    if not x or gold[t]<thr: continue
                    if any(a<=t<=b for a,b in on): continue
                    if x[o+'Units']-x[c+'Units']>=2: continue
                    f=t;break
                if f: first.append(f); matches.add(gi)
        print(f'골드 ≥ {thr}·버티기 아님·2기 이상 밀리지 않음: 팀 {len(first)}/{teams} 판 {len(matches)}/{len(G)} 첫 때 중앙 {med(first)}초 | 첫 때 분포',dict(sorted(Counter(min(t//60,10) for t in first).items())))
for mm in('1~2','3~4','5~6'):
    for thr in(300,):
        n=k=0
        for g in G:
            m=g['m']['neutralMineCount']
            if f'{(m+1)//2*2-1}~{(m+1)//2*2}'!=mm: continue
            for c in('Blue','Red'):
                n+=1; k+=any(d['Gold']>=thr for d in g['F'].get('Gold',[]) if d['Team']==c)
        print('광산',mm,f'골드 ≥{thr} 인 분 표본이 한 번이라도 있는 팀',k,'/',n)
dur=[g['m']['durationGameSec'] for g in G]; print('길이 중앙',med(dur),{f'>{a}':sum(d>a for d in dur) for a in(240,300,420,600)})
bar=defaultdict(list); mines=defaultdict(list)
for g in G:
    for d in g['F'].get('Alive',[]): bar[int(d['T'])].append(d['Barracks']); mines[int(d['T'])].append(d['Mines'])
print('건물 평균',{t:round(st.mean(v),2) for t,v in sorted(bar.items()) if t in(60,240,420,600)},'채굴소 평균',{t:round(st.mean(v),2) for t,v in sorted(mines.items()) if t in(60,240,420,600)})

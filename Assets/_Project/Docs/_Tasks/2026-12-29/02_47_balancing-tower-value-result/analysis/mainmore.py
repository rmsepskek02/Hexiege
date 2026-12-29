# 본 시험 192판에서 채점기가 내지 않는 것을 센다. python3 -I mainmore.py <valuerun 폴더>
import sys,glob,os,json,statistics as st
from collections import Counter,defaultdict
V=sys.argv[1]; sys.path.insert(0,V)
from valuelib import load
med=lambda v: st.median(v) if v else float('nan'); mean=lambda v: st.mean(v) if v else float('nan'); pct=lambda v: 100*mean([bool(x) for x in v])
O={'Blue':'Red','Red':'Blue'}
G=defaultdict(list)
for f in sorted(glob.glob(V+'/main/final/*.done')):
    n=os.path.basename(f)[:-5]; G[n[:2]]+=load(V+'/main',n)
print('== 1. 채점기와 따로 다시 센 값(10초 표본에서 직접)')
E=[]   # 밀린 첫 때의 행동
for a,L in sorted(G.items()):
    back=[];turn=[]
    for g in L:
        s=sorted(g['F']['State'],key=lambda d:d['T']); hit=None
        for i in range(len(s)-1):
            for t in O:
                if all(x[O[t]+'Units']-x[t+'Units']>=4 and x[O[t]+'Units']>=2*max(x[t+'Units'],1) for x in s[i:i+2]): hit=hit or (i,t)
            if hit: break
        if not hit: continue
        i,t=hit; run=0;b=False
        for x in s[i+1:]:
            run=run+1 if x[t+'Units']>=x[O[t]+'Units']>0 else 0; b|=run>=3
        back.append(b); turn.append(g['m']['winner']==t); g['hit']=(s[i]['T'],t,b)
    d=[g['m']['durationGameSec'] for g in L]
    print(a,len(L),f'되찾음 {pct(back):.1f} [{len(back)}] 끝내 이김 {pct(turn):.1f} 길이 {med(d):.1f} 5분 미만 {pct([x<300 for x in d]):.1f} 강제 {pct([g["m"]["endReason"].startswith("Forced") for g in L]):.1f}')
A=[g for L in G.values() for g in L]
print('== 2. 켜짐마다: 타워를 지었나 / 자리가 없었나 (네 팔 합)')
R=defaultdict(list)
for g in A:
    al={t:Counter({'B':0,'R':0}) for t,_ in g['u']['samples']}; U={x[0]:x[1] for x in g['u']['units']}
    for t,l in g['u']['samples']: al[t].update(U[i] for i,_ in l)
    for t in O:
        on=None; built=False
        for k,d in g['H']:
            if d.get('Team')!=t: continue
            if k=='On': on=d; built=d['To']=='Hold'; first=built
            elif k=='Built' and d['By']=='Action': built=True
            elif k=='Release' and on:
                key='자리 없음' if d['Reason']=='NoTile' else ('이미 타워 있음' if first else '타워 지음') if built else '그 밖(타워 못 지음)'
                s=al.get(2*round((on['T']+120)/2)); R[key].append((on['T'],g['m']['winner']==t,None if s is None else s[t[0]]>=.8*s[O[t][0]],d['Put'],on['Allies'],on['Enemies'],g['m']['durationGameSec']-on['T'],on['CastleHp'])); on=None
for k,v in R.items():
    ok=[x[2] for x in v if x[2] is not None]; print(f'{k}: {len(v)}번 · 켜진 때 {med([x[0] for x in v]):.0f}초 · 나/상대 유닛 {mean([x[4] for x in v]):.1f}/{mean([x[5] for x in v]):.1f} · 120초 뒤 0.8배 이상 {pct(ok):.0f}% [{len(ok)}] · 120초 안에 끝남 {pct([x[2] is None for x in v]):.0f}% · 그 팀이 이김 {pct([x[1] for x in v]):.0f}% · 푼 유닛 {mean([x[3] for x in v]):.1f} · 그때 내 성 체력 {mean([x[7] for x in v]):.0f}')
print('== 3. 생산 건물 · 광산 · 남은 골드(팀 평균, 1분 표본)')
for a,L in sorted(G.items()):
    for T in(60,120,180,240,300,420,600):
        x=[d for g in L for d in g['F']['Alive'] if abs(d['T']-T)<1 and not d.get('Last')]; y=[d['Gold'] for g in L for d in g['F']['Gold'] if abs(d['T']-T)<1 and not d.get('Last')]
        if x: print(f"  {a} {T//60}분 [{len(x)}팀] 생산 건물 {mean([d['Barracks'] for d in x]):.1f}(최대 {max(d['Barracks'] for d in x):.0f}) 광산 {mean([d['Mines'] for d in x]):.1f} 골드 중앙 {med(y):.0f} 300 이상 {pct([v>=300 for v in y]):.0f}%")
print('== 4. 유닛: 1분에 뽑은 수 × 수명')
for a,L in sorted(G.items()):
    n=sum(len(g['u']['units']) for g in L); m=sum(g['m']['durationGameSec'] for g in L)/60; live=0; dd=0
    for g in L:
        de={x[1]:x[0] for x in g['u']['deaths']}; dd+=len(de)
        for x in g['u']['units']: live+=de.get(x[0],g['m']['durationGameSec'])-x[4]
    print(f'  {a} 팀이 1분에 {n/m/2:.1f}기 · 수명 {live/max(1,dd):.0f}초 · 팀 평균 생존 {live/60/m/2:.1f}기')
print('== 5. 5분 안에 끝난 판과 그 밖')
for nm,L in(('5분 미만',[g for g in A if g['m']['durationGameSec']<300]),('5분 이상',[g for g in A if g['m']['durationGameSec']>=300])):
    h=[g['hit'] for g in L if 'hit' in g]
    lose=[(g,'Blue' if g['m']['winner']=='Red' else 'Red') for g in L if g['m']['winner'] in O]
    def first(g,t): return next((d['T'] for k,d in g['H'] if k=='On' and d['Team']==t),None)
    def drop(g,t):
        s=sorted(g['F']['State'],key=lambda d:d['T']); return next((x['T'] for x in s if x[t+'Hp']<.9*24000),None)
    dl=[(g['m']['durationGameSec']-drop(g,t)) for g,t in lose if drop(g,t) is not None]
    print(f'  {nm} {len(L)}판: 기운 때 중앙 {med([x[0] for x in h]):.0f}초 · 되찾음 {pct([x[2] for x in h]):.0f}% · 진 팀이 행동을 켠 판 {pct([first(g,t) is not None for g,t in lose]):.0f}% · 타워 자리 없음을 겪은 진 팀 {pct([any(k=="Release" and d["Team"]==t and d["Reason"]=="NoTile" for k,d in g["H"]) for g,t in lose]):.0f}% · 행동으로 타워를 지은 진 팀 {pct([any(k=="Built" and d["By"]=="Action" and d["Team"]==t for k,d in g["H"]) for g,t in lose]):.0f}% · 진 팀 성이 90% 아래로 간 뒤 끝까지 {med(dl):.0f}초')
for m in((1,2),(3,4),(5,6)):
    L=[g for g in A if g['m']['neutralMineCount'] in m]; d=[g['m']['durationGameSec'] for g in L]; print(f'  광산 {m}: {len(L)}판 길이 중앙 {med(d):.0f} 5분 미만 {pct([x<300 for x in d]):.0f}% 강제 {pct([g["m"]["endReason"].startswith("Forced") for g in L]):.0f}%')

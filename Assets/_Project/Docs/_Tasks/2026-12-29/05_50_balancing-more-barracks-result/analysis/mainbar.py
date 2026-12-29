# 본 시험 240판을 채점기와 따로 다시 세고, 채점기가 내지 않는 것을 센다. python3 -I mainbar.py <barrun 폴더>
import sys,glob,os,statistics as st
from collections import Counter,defaultdict
V=sys.argv[1]; sys.path.insert(0,V)
from barlib import load
med=lambda v: st.median(v) if v else float('nan'); mean=lambda v: st.mean(v) if v else float('nan'); pct=lambda v: 100*mean([bool(x) for x in v])
O={'Blue':'Red','Red':'Blue'}; ARM=('M10','M15','M20','M25','L15'); G=defaultdict(list)
for f in sorted(glob.glob(V+'/main/final/*.done')):
    n=os.path.basename(f)[:-5]; G[n[:3]]+=load(V+'/main',n)
dur=lambda g:g['m']['durationGameSec']
at=lambda g,k,T:{d['Team']:d for d in g['F'][k] if abs(d['T']-T)<1 and not d.get('Last')}
print('== 1. 10초 표본에서 직접 다시 센 값')
for a in ARM:
    L=G[a]; back=[];turn=[];tm=[];six=[]
    for g in L:
        s=sorted(g['F']['State'],key=lambda d:d['T']); hit=None
        six.append(100*mean([x['BlueUnits']>=6 and x['RedUnits']>=6 for x in s]))
        for i in range(len(s)-1):
            for t in O:
                if all(x[O[t]+'Units']-x[t+'Units']>=4 and x[O[t]+'Units']>=2*max(x[t+'Units'],1) for x in s[i:i+2]): hit=hit or (i,t)
            if hit: break
        if not hit: continue
        i,t=hit; run=0;b=False
        for x in s[i+1:]:
            run=run+1 if x[t+'Units']>=x[O[t]+'Units']>0 else 0; b|=run>=3
        back.append(b);turn.append(g['m']['winner']==t);tm.append(s[i]['T'])
    d=[dur(g) for g in L]
    print(f"{a} {len(L)}판 되찾음 {pct(back):.1f} [{len(back)}] 처음 밀린 팀 승 {pct(turn):.1f} 처음 밀린 때 {med(tm):.0f}초 길이 {med(d):.1f} 5분 미만 {pct([x<300 for x in d]):.1f} 강제 {pct([g['m']['endReason'].startswith('Forced') for g in L]):.1f} 무승부 {sum(g['m']['winner'] not in O for g in L)} 둘 다 6기 {mean(six):.1f}")
print('== 2. 1분 표본: 생산 건물 · 광산 · 골드 · 유닛(팀 평균), 앞선 쪽 광산 차이')
for a in ARM:
    for T in(120,180,240,300,360,420):
        r=[]
        for g in G[a]:
            al,go=at(g,'Alive',T),at(g,'Gold',T); s={d['T']:d for d in g['F']['State']}; s=min(s.values(),key=lambda d:abs(d['T']-T))
            for t in al: r.append((al[t]['Barracks'],al[t]['Mines'],go[t]['Gold'],s[t+'Units'],g['m']['winner']==t))
        if r:
            w=[x for x in r if x[4]]; l=[x for x in r if not x[4]]
            print(f"  {a} {T//60}분 [{len(r)}팀] 건물 {mean([x[0] for x in r]):.1f} (이긴 {mean([x[0] for x in w]):.1f}/진 {mean([x[0] for x in l]):.1f}) 광산 {mean([x[1] for x in r]):.2f} (이긴 {mean([x[1] for x in w]):.1f}/진 {mean([x[1] for x in l]):.1f}) 골드 중앙 이긴 {med([x[2] for x in w]):.0f}/진 {med([x[2] for x in l]):.0f} 유닛 이긴 {mean([x[3] for x in w]):.1f}/진 {mean([x[3] for x in l]):.1f}")
print('== 3. 4분에 채굴소가 많은 쪽 승률, 채굴소가 같은 판의 수, 차이 크기')
for a in ARM:
    c=Counter();w=defaultdict(list)
    for g in G[a]:
        al=at(g,'Alive',240)
        if len(al)<2: c['4분 전에 끝']+=1; continue
        d=al['Blue']['Mines']-al['Red']['Mines']
        if d==0: c['같음']+=1; continue
        t='Blue' if d>0 else 'Red'; w[min(abs(d),2)].append(g['m']['winner']==t)
    print(' ',a,dict(c),{k:f'{sum(v)}/{len(v)}' for k,v in sorted(w.items())},'합',f'{sum(map(sum,w.values()))}/{sum(map(len,w.values()))}')
print('== 4. 유닛 흐름: 1분에 뽑은 수 · 수명')
for a in ARM:
    n=sum(len(g['u']['units']) for g in G[a]); m=sum(map(dur,G[a]))/60; live=dd=0
    for g in G[a]:
        de={x[1]:x[0] for x in g['u']['deaths']}; dd+=len(de)
        live+=sum(de.get(x[0],dur(g))-x[4] for x in g['u']['units'])
    print(f'  {a} 팀이 1분에 {n/m/2:.1f}기 · 수명 {live/max(1,dd):.0f}초 · 팀 평균 생존 {live/60/m/2:.1f}기 · 한 판에 뽑은 유닛(양 팀) {n/len(G[a]):.0f}')
print('== 5. 골드: 번 것(시작 600 뺌) 가운데 끝에 남은 몫, 분당 벌이')
for a in ARM:
    inc=sum(d['Gold'] for g in G[a] for d in g['F']['Income']); left=sum(g['m']['finalGoldBlue']+g['m']['finalGoldRed'] for g in G[a]); m=sum(map(dur,G[a]))/60
    print(f"  {a} 팀이 1분에 {inc/m/2:.0f}골드 벌이 · 끝에 남은 골드/번 것 {100*left/inc:.0f}% · 쉰 시간 가운데 골드 때문/모으기/그 밖 "+' / '.join(f"{100*sum(d[k] for g in G[a] for d in g['F']['Idle'])/sum(d['BuildingSec'] for g in G[a] for d in g['F']['Idle']):.1f}" for k in('Gold','Ai','NoLine'))+'%')
print('== 6. 처음 성 체력이 90% 아래로 간 때부터 끝까지(진 팀, 초) · 진 팀 유닛이 0기였던 비율')
for a in ARM:
    x=[]
    for g in G[a]:
        w=g['m']['winner']
        if w not in O or g['m']['endReason']!='CastleDestroyed': continue
        t=O[w]; s=sorted(g['F']['State'],key=lambda d:d['T']); mx=s[0][t+'Hp']; q=next((d['T'] for d in s if d[t+'Hp']<.9*mx),None)
        if q is not None: x.append((q,dur(g)-q))
    print(f'  {a} [{len(x)}] 성이 맞기 시작 {med([i[0] for i in x]):.0f}초 · 거기서 끝까지 {med([i[1] for i in x]):.0f}초')
print('== 7. 채굴소가 가장 많을 때의 팀 수 분포(7분 전 모든 1분 표본)')
for a in ARM: print(' ',a,sorted(Counter(max([d['Mines'] for d in g['F']['Alive'] if d['Team']==t]) for g in G[a] for t in O).items()))
print('== 8. 광산 수 묶음별 5분 미만/되찾음 대신 길이'); 
for a in ARM: print(' ',a,[f"{m}: {med([dur(g) for g in G[a] if g['m']['neutralMineCount'] in m]):.0f}초, 5분 미만 {sum(dur(g)<300 for g in G[a] if g['m']['neutralMineCount'] in m)}/16" for m in((1,2),(3,4),(5,6))])

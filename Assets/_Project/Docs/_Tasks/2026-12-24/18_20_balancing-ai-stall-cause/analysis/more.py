from rebuild import *
def frac(L): return f'{sum(L)}/{len(L)}'
def maps(G,n):
    for key,f in(('맵',lambda g:g.map),('광산수',lambda g:g.nm)):
        d=defaultdict(list)
        for g in G: d[f(g)].append(g)
        print('   ',key,{k:frac([g.by(n).win for g in v]) for k,v in sorted(d.items(),key=str)})
for s,pair,n,idx in(('s2A',HS,'Spirit-Expansion','TidalNexus'),('def',HS,'Spirit-Expansion','TidalNexus'),('s2A',HT,'Trans-RegenHold','PrimalDen'),('s2base',HT,'Trans-RegenHold','PrimalDen'),('def',HT,'Trans-RegenHold','PrimalDen'),('s1A',HT,'Trans-RegenHold','PrimalDen'),('s1base',HT,'Trans-RegenHold','PrimalDen')):
    G=load(s,pair);print(f'\n## {s} {n} n={len(G)} 승 {frac([g.by(n).win for g in G])}');maps(G,n)
    i0=[i for i,q in enumerate(G[0].s['B' if G[0].s['B'].name==n else 'R'].steps) if q[1]==idx][0]
    st_=[g for g in G if g.by(n).last<i0];th=[g for g in G if g.by(n).last>=i0]
    d=defaultdict(list)
    for g in G:d[g.map].append(g.by(n).last<i0)
    print('    정지 비율 맵별',{k:frac(v) for k,v in sorted(d.items())},'광산수별',{m:frac([g.by(n).last<i0 for g in G if g.nm==m]) for m in(2,4)})
    # 정지 판: 골드가 업그레이드값 150 이상인데 못 올린 표본
    mp=defaultdict(list)
    for g in G: mp[g.j['actualMapSeed']].append(g.by(n).win)
    print('    같은 맵 두 판 결과: 같음',sum(len(v)==2 and v[0]==v[1] for v in mp.values()),'다름',sum(len(v)==2 and v[0]!=v[1] for v in mp.values()))
    for lab,Y in(('정지',st_),('통과',th)):
        if not Y: continue
        g1=[max(x['gold'] for t,x in g.by(n).samp.items() if t>=60) for g in Y]
        def gap(g):
            x=g.by(n);ts=[0]+sorted(u['t'] for u in x.units)+[g.T];return max((b-a,a) for a,b in zip(ts,ts[1:]))
        gp=[gap(g) for g in Y]
        fin=[g.j['finalGold'+('Blue' if g.by(n).c=='B' else 'Red')] for g in Y]
        print(f'    {lab} {len(Y)}판 승 {frac([g.by(n).win for g in Y])} 경기중 최대골드 중앙 {st.median(g1)}, 최종골드 중앙 {st.median(fin)}, 최장 무생산 {st.median(a for a,b in gp):.0f}s(시작 {st.median(b for a,b in gp):.0f}s)')
        for a,b in((60,120),(120,180),(180,240),(240,300),(300,360),(360,420)):
            Z=[g for g in Y if g.T>=b]
            if Z: print(f'       {a}-{b}s n={len(Z)} 생산 {mean(sum(a<=u["t"]<b for u in g.by(n).units) for g in Z):.2f} 끝골드 {mean(g.by(n).samp[b]["gold"] for g in Z):.0f}')
    # 계획 지연(기한이 된 건물 값을 모으는 대기)
    for m in pair:
        w=[]
        for g in G:
            x=g.by(m);cum=0;L=[]
            for i,q in enumerate(x.steps):
                cum+=q[2]
                if q[0]=='Place' and i in x.when:L.append((x.when[i],cum))
            t,c=L[-1];w.append((t,t-c))
        print(f'    {m}: 마지막 건물 지불까지 {mean(a for a,b in w):.0f}s 중 계획보다 늦은 시간 {mean(b for a,b in w):.0f}s ({sum(b for a,b in w)/sum(a for a,b in w):.0%})')
print('\n## 모든 빌드오더: 다음 단계가 업그레이드인데 골드가 값+0 이상인 60초 표본이 2번 이상(=값이 아닌 이유로 막힘)')
for s in('s2A','s2base','def'):
    d=defaultdict(list)
    for g in load(s):
        for x in g.s.values():
            stuck=False
            if x.last+1<len(x.steps) and x.steps[x.last+1][0]=='Upgr':
                c=UPCOST[PRE[x.steps[x.last+1][1]]];lw=max((v for v in x.when.values()),default=0)
                stuck=sum(v['gold']>=c for t,v in x.samp.items() if t>lw+30)>=2
            d[x.name].append((stuck,x.win))
    print(s);[print(f'   {k:24s} 막힘 {sum(a for a,b in v)}/{len(v)}  막힌 판 승 {sum(b for a,b in v if a)}  안 막힌 판 승 {sum(b for a,b in v if not a)}/{sum(not a for a,b in v)}') for k,v in sorted(d.items())]

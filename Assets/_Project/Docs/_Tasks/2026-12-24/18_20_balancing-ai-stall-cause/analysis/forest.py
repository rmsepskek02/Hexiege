from rebuild import *
HF=frozenset(('Trans-ForestExpansion','Human-SiegeTech'))
for s in('s2A','s2base','def'):
    G=[g for g in runs(s) if frozenset((g.j['blueScenario'],g.j['redScenario']))==HF];d=0;bt=[];last=Counter();w=defaultdict(list);t=[]
    for g in G:
        if not solve(g): continue
        x=g.by('Trans-ForestExpansion');last[x.steps[x.last][1]]+=1;w[x.steps[x.last][1]].append(x.win)
        for k,(tt,c,q) in enumerate(g.seq):
            if c==x.c and q=='Research':
                hs=g.hits.get(g.base+4+k,[])
                if any(h[3]==0 for h in hs): d+=1;t.append([h[0] for h in hs if h[3]==0][0]-tt);bt.append(hs[-1][1])
    print(s,len(G),'연구소 파괴 확인',d,'지은 뒤',st.median(t) if t else None,Counter(bt),'| 마지막 단계별 승',{k:f'{sum(v)}/{len(v)}' for k,v in w.items()})
    X=[g.by('Trans-ForestExpansion') for g in G];c=Counter(u['type'] for x in X for u in x.units);print('   생산/판',{k:round(v/len(G),1) for k,v in c.items()})

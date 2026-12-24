import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/cause')
from lib import *
for s in ('s2A','def'):
    G=load(s,HS,withev=True)
    c=Counter(); first=defaultdict(list); bins=defaultdict(Counter)
    for g in G:
        x=g.by('Spirit-Expansion'); f={}
        for u in x.units:
            c[u['type']]+=1; pt=u['t']-UPT[u['type']]
            f[u['type']]=min(f.get(u['type'],1e9),pt)
            bins[int(pt//60)][u['type'][:5]]+=1
        for k,v in f.items(): first[k].append(v)
    print(s,len(G),dict(c))
    for k,v in first.items(): print(' first',k,len(v),round(st.median(v)))
    for b in range(6): print(' min',b,dict(bins[b]))
    X=[g for g in G]
    print(' pays', [(p[2],round(p[0])) for p in X[0].by('Spirit-Expansion').pay][:14])

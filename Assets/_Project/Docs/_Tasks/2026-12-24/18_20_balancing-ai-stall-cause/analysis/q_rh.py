import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/cause')
from lib import *
G=load('s2A',HT)
z=[];o=[]
for g in G:
    x=g.by('Trans-RegenHold')
    (z if not any(u['t']-UPT[u['type']]>180 for u in x.units) else o).append((x.win,g.j['samples'][-1],x))
for n,L in(('zero',z),('other',o)):
    print(n,len(L),sum(w for w,_,_ in L), st.median([x.samp[max(x.samp)]['gold'] for _,_,x in L]))

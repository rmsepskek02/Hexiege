import sys; sys.path.insert(0,'tower')
from lib import *
import glob,gzip,json
for arm in('H15','G15'):
  C=defaultdict(Counter); K=Counter()
  for f in sorted(glob.glob(f'siegerun/main/final/{arm}-siege-x-*-units.jsonl')):
    tw=defaultdict(list); hit=set()
    for l in gzip.open(f.replace('-units.jsonl','.key.log.gz'),'rt',errors='replace'):
      if l.startswith('[SIEGE] Tower'):
        d=kv(l); tw[d['Match']].append((float(d['BuiltAt']),float(d['T']),d['Team'][0],int(d['Tile'])))
    for l in open(f,encoding='utf-8-sig'):
      if not l.strip(): continue
      u=json.loads(l); T=tw[u['matchKey']]; de={x[1] for x in u['deaths']}
      pos=defaultdict(list)
      for t,al in u['samples']:
        for i,p in al: pos[i].append((t,p))
      for x in u['units']:
        i,s,n=x[0],x[1],x[2]
        if n not in('BearGuard','Tank','CannonCart','InfernoSpirit','LionKnight','RhinoBreaker'): continue
        c=C[n]; c['수']+=1; P=pos[i]
        foe=[z for z in T if z[2]!=s]
        up=[(t,p) for t,p in P if any(a<=t<=b for a,b,_,_ in foe)]
        if up: c['사는 동안 상대 타워가 있었음']+=1
        m=min((dist(p,tl) for t,p in P for a,b,_,tl in foe if a<=t<=b),default=99)
        for r in(4,2): c[f'타워 {r}칸 안에 듦']+=m<=r
  print(arm)
  for n,c in C.items(): print('  ',n,{k:f'{v} ({100*v/c["수"]:.0f}%)' if k!='수' else v for k,v in c.items()})

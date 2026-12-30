import sys; sys.path.insert(0,'tower')
from lib import *
import glob,gzip,json,re,statistics as st
for arm in('H15','G15'):
  E=Counter(); tk=[]; ot=[]; sh=[]; life=[]; W=Counter(); pr=Counter(); S=Counter(); n=0; near=[]; inr=[]; tshots=Counter(); G=Counter(); tm=Counter(); first=[]; kby=Counter(); dead=0
  for f in sorted(glob.glob(f'siegerun/main/final/{arm}-siege-x-*-units.jsonl')):
    tw=defaultdict(list); B={}
    M={json.loads(l)['matchKey']:json.loads(l) for l in open(f.replace('-units',''),encoding='utf-8-sig') if l.strip()}
    for l in gzip.open(f.replace('-units.jsonl','.key.log.gz'),'rt',errors='replace'):
      if l.startswith('[SIEGE] Tower'):
        d=kv(l); tw[d['Match']].append((float(d['BuiltAt']),float(d['T']),d['Team'][0],int(d['Tile'])))
      elif l.startswith('[SIEGE] Bear'): d=kv(l); B[d['Match'],int(d['Id'])]=d
      elif l.startswith('[SIEGE] In'):
        d=kv(l)
        for x in d['Pairs'].split(';'): tshots[d['Type']]+=int(x.rsplit('x',1)[1])
      elif 'RETDEATH' in l and 'Type=BearGuard Killer' in l:
        d=kv(l); kby[d.get('KillerType','-')+'/'+d.get('Writer','-')]+=1
    for l in open(f,encoding='utf-8-sig'):
      if not l.strip(): continue
      u=json.loads(l); m=M[u['matchKey']]; T=tw[u['matchKey']]; ty={x[0]:x for x in u['units']}; de={x[1]:x[0] for x in u['deaths']}
      for c,s in(('blue','B'),('red','R')):
        if m[c+'Race']=='Transcendence':
          sc=m.get(c+'Scenario') or m.get(c+'ScenarioId') or m.get(c+'Strategy') or '?'; tm[sc]+=1
          if any(x[1]==s and x[2]=='BearGuard' for x in u['units']): G[sc]+=1
      for x in u['units']:
        if x[2]=='BearGuard':
          n+=1; first.append(x[4]); b=B.get((u['matchKey'],x[0]))
          if x[0] in de: life.append(de[x[0]]-x[4]); dead+=1
          E[b['End'] if b else '타워와 안 얽힘']+=1
          if b: tk.append(int(b['Took'])); sh.append(int(b['Shots']))
      for t,al in u['samples']:
        for z in T:
          if not z[0]<=t<=z[1]: continue
          r=[i for i,p in al if ty[i][1]!=z[2] and dist(p,z[3])<=4]
          if any(ty[i][2]=='BearGuard' for i in r): S['곰이 든 표본']+=1; near.append(len(r)-1)
  print(arm,'곰',n,'죽음',dead,'살아 있던 초 중앙',round(st.median(life),1),'나온 때 중앙',round(st.median(first)))
  print('  끝',dict(E)); print('  타워에 맞은 곰',len([x for x in sh if x]),'맞은 발 중앙',st.median([x for x in sh if x] or [0]),'최대',max(sh,default=0),'잃은 체력 중앙',st.median([x for x in tk if x] or [0]))
  print('  죽인 것',kby.most_common(12)); print('  타워 4칸에 곰이 든 표본',S,'그때 함께 든 아군 중앙',st.median(near) if near else '-','혼자',sum(x==0 for x in near))
  print('  타워가 쏜 발 (유닛별)',tshots.most_common(10),'합',sum(tshots.values()))
  print('  전략별 곰 나온 팀',{k:f'{G[k]}/{v}' for k,v in tm.items()})

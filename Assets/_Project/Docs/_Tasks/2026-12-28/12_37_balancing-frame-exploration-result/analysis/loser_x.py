# 진 쪽 성이 처음 2% 이상 깎인 뒤: 이긴 쪽과 진 쪽의 생산 건물 · 채굴소 · 수입 · 바쁜 건물 · 분당 생산
import json,glob,gzip,re,statistics as st
from collections import defaultdict
for arms in('A','B','C','D'):
  R=defaultdict(list); N=0; before=[]; post=[]; last=[]
  for fold in('explore',):
    for f in glob.glob('/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/framerun/'+fold+'/final/*-frame-*.key.log.gz'):
      n=f.split('/')[-1].replace('.key.log.gz','')
      if n[0]!=arms: continue
      J={json.loads(l)['matchKey']:json.loads(l) for l in open(f'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/framerun/{fold}/final/{n}.jsonl')}
      X=defaultdict(lambda:defaultdict(list))
      for l in gzip.open(f,'rt',errors='replace'):
        q=re.search(r'\[FRAME\] (\w+) Match=(\S+)',l)
        if q: X[q[2]][q[1]].append(dict(re.findall(r'(\w+)=(\S+)',l)))
      for k,m in J.items():
        w=m['winner']; L={'Blue':'Red','Red':'Blue'}.get(w)
        if not L or m['durationGameSec']>=719: continue
        s=X[k]['State']; mx=float(s[0][L+'Hp']); T=lambda q:next((float(x['T']) for x in s if float(x[L+'Hp'])<mx*q),m['durationGameSec'])
        i=T(.98); N+=1; before.append(i); post.append(m['durationGameSec']-i); last.append(m['durationGameSec']-T(.5))
        for x in s:
          if float(x['T'])>=i:
            for c,t in((w,'이김'),(L,'짐')): R['유닛',t].append(float(x[c+'Units'])); R['땅',t].append(float(x[c+'Tiles']))
        for kind,fs in(('Alive',('Barracks','Mines','Towers')),('Gold',('Gold',)),('Income',('Gold',)),('Idle',('BuildingSec','Busy'))):
          for x in X[k][kind]:
            if float(x['T'])>=i and x.get('Team') in(w,L):
              for a in fs: R[kind+a,'이김' if x['Team']==w else '짐'].append(float(x[a]))
  print(arms,'판',N,'첫 피해까지(중앙)',st.median(before),'그 뒤 끝까지',round(st.median(post)),'절반부터 끝까지',round(st.median(last)))
  for a in dict.fromkeys(k[0] for k in R): print('  ',a,{t:round(st.mean(R[a,t]),1) for t in('이김','짐') if R[a,t]})

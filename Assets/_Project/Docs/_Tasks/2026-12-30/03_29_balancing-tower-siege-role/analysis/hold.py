import sys,os; sys.path.insert(0,'/tmp/claude-0/s/902346096828/scratchpad/tower')
from lib import *
random.seed(3)
T3=set(sys.argv[1].split(','))
RNG={'Assault':2,'Sniper':5,'Tank':4,'CannonCart':4,'InfernoSpirit':4,'StreamSpirit':3,'TorrentSpirit':3,'FoxMagician':3,'EagleArcher':3,'MushroomBomber':2}
rg=lambda t:RNG.get(t,1)+1
# 타워마다: 때릴 수 있는 거리에 상대가 든 구간. 마지막 이어진 구간(6초 이하 끊김은 이음)의 시작부터 부서질 때까지 = 버틴 시간
R=[]
for run,arms,tag in(('goldrun',('F15','N15'),'gold'),('minerun',('B15','H15'),'mine'),('towerrun',('H15','W15'),'tower')):
  for a in arms:
    for f in sorted(glob.glob(f'{S}{run}/main/final/{a}-{tag}-x-*-units.jsonl')):
      U={json.loads(l)['matchKey']:json.loads(l) for l in open(f,encoding='utf-8-sig') if l.strip()}
      M={json.loads(l)['matchKey']:json.loads(l) for l in open(f.replace('-units',''),encoding='utf-8-sig') if l.strip()}
      B=defaultdict(dict);E=defaultdict(dict)
      for l in gzip.open(f.replace('-units.jsonl','.key.log.gz'),'rt',errors='replace'):
        if l.startswith('[HOMEDEF] '):
          w=l.split(' ',2)[1]
          if w in('Built','Lost','Alive'):
            d=kv(l)
            if 'Id' in d: (B if w=='Built' else E)[d['Match']][d['Id']]=dict(d,w=w)
      for k,bs in B.items():
        u=U[k]; ut={x[0]:(x[1],x[2]) for x in u['units']}; m=M[k]; sm=u['samples']
        for i,b in bs.items():
          e=E[k].get(i)
          if not e: continue
          t0=float(b['T']); t1=t0+float(e['LiveSec']); me=b['Team'][0]; tl=int(b['Tile']); seg=[]
          for t,al in sm:
            if t<t0 or t>t1+1: continue
            en=[ut[x][1] for x,p in al if ut[x][0]!=me and dist(p,tl)<=rg(ut[x][1])]
            if en: seg.append((t,en))
          st_=None
          for t,en in reversed(seg):
            if st_ is None or st_-t<=6: st_=t
            else: break
          s=[en for t,en in seg if st_ is not None and t>=st_]
          R.append(dict(run=run+a,k=k,lost=e['w']=='Lost',t0=t0,life=t1-t0,t1=t1,hold=max(1,t1-st_) if st_ is not None else None,n=avg([len(x) for x in s]) if s else 0,mx=max(map(len,s)) if s else 0,t3=sum(sum(y in T3 for y in x)>0 for x in s)/len(s) if s else 0,types=Counter(y for x in s for y in x),kills=int(e['Kills']),kg=int(e['KillGold']),dmg=int(e['Damage']),race=m[('blue' if me=='B' else 'red')+'Race'],by=b['By'],win=m['winner']==b['Team'],dur=m['durationGameSec']))
pickle.dump(R,open(S+'tower2/fix/r.pkl','wb')); print('타워',len(R),'부서짐',pc([r['lost'] for r in R]))
L=[r for r in R if r['lost']]; print('부서졌는데 표본에 때릴 상대가 없던 것',sum(r['hold'] is None for r in L)); L=[r for r in L if r['hold']]
q=lambda v:'/'.join(f'{x:.0f}' for x in st.quantiles(v,n=4)) if len(v)>3 else '-'
def row(n,v): print(f'  {n}: {len(v)}개 · 공격받고 버틴 초(하위25/중앙/상위25) {q([r["hold"] for r in v])} · 때린 상대 평균 {avg([r["n"] for r in v])} · 전체 수명 중앙 {med([r["life"] for r in v])} · 잡은 수 {avg([r["kills"] for r in v])} · 준 피해 중앙 {med([r["dmg"] for r in v])}')
print('== 부서진 타워'); row('전체',L)
for lo,hi in((0,120),(120,240),(240,420),(420,999)): row(f'부서진 때 {lo}~{hi}초',[r for r in L if lo<=r['t1']<hi])
for lo,hi in((0,3),(3,6),(6,9),(9,13),(13,99)): row(f'동시에 때린 상대 최대 {lo}~{hi-1}',[r for r in L if lo<=r['mx']<hi])
row('3단계 상대 없음',[r for r in L if r['t3']==0]); row('3단계 상대 있음',[r for r in L if r['t3']>0])
for x in('Human','Spirit','Transcendence'): row(x,[r for r in L if r['race']==x])
print('== 때린 유닛(머문 표본 몫)')
for n,v in(('3단계 없음',[r for r in L if r['t3']==0]),('3단계 있음',[r for r in L if r['t3']>0])):
  c=Counter()
  for r in v: c.update(r['types'])
  s=sum(c.values()); print(' ',n,{k:f'{100*x/s:.0f}%' for k,x in c.most_common(9)})

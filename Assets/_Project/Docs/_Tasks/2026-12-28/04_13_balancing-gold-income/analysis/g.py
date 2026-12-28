# 팀별 60초 창의 수입 = 골드 변화 + 유닛 지출(주문) + 건물/연구 지출. 읽기 전용.
import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/sudden')
from base import *
A,U,EV=load(); med=st.median; mean=st.mean
print('지불 종류',Counter(t for v in EV.values() for _,_,t,_ in v if not t.startswith('unit:')).most_common(30))
Z=[]
for m in A:
  ev=EV[m['matchKey']]; ss=[s for s in m['samples'] if s['t']<=dur(m)]
  for c in('Blue','Red'):
    E=[(t,'U' if ty.startswith('unit:') else ('M' if ty=='MiningPost' else 'B'),COST[ty[5:]][0] if ty.startswith('unit:') else k,ty) for t,tm,ty,k in ev if tm==c]
    for a,b in zip(ss,ss[1:]):
      if b['t']-a['t']!=60: continue
      sp={k:sum(x[2] for x in E if x[1]==k and a['t']<x[0]<=b['t']) for k in'UMB'}
      inc=(b['gold'+c]-a['gold'+c]+sum(sp.values()))/60
      Z.append(dict(t=b['t'],inc=inc,g=b['gold'+c],u=sp['U']/60,b=(sp['B']+sp['M'])/60,mp=sum(1 for x in E if x[1]=='M' and x[0]<=b['t']),won=m['winner']==c,race=m[c.lower()+'Race'],sc=m[c.lower()+'Scenario'],nu=b['units'+c],nm=m['neutralMineCount'],n=sum(1 for x in E if x[1]=='U' and a['t']<x[0]<=b['t'])))
print('시각  팀수 수입/초(평균,중앙) =채굴소몇개분 지은채굴소 유닛지출 건물·연구지출 보유골드중앙 <115% 분당유닛')
for t in range(60,721,60):
  z=[x for x in Z if x['t']==t]
  if len(z)<20: continue
  f=lambda k:mean(x[k] for x in z)
  print(t,len(z),round(f('inc'),2),round(med(x['inc'] for x in z),2),round(f('inc')/3.5,2),round(f('mp'),2),round(f('u'),2),round(f('b'),2),med(x['g'] for x in z),round(100*mean(x['g']<115 for x in z)),round(f('n'),2))
z=[x for x in Z if x['t']==480]
def row(n,y):
  if y: print(n,len(y),'수입',round(mean(x['inc'] for x in y),2),'유닛지출',round(mean(x['u'] for x in y),2),'건물',round(mean(x['b'] for x in y),2),'살아있는유닛',round(mean(x['nu'] for x in y),2),'분당유닛',round(mean(x['n'] for x in y),2),'지은채굴소',round(mean(x['mp'] for x in y),2),'승%',round(100*mean(x['won'] for x in y)))
print('--- 480초(직전 60초)')
row('골드<115',[x for x in z if x['g']<115]);row('골드>=115',[x for x in z if x['g']>=115])
for lo,hi in((-9,.5),(.5,2.6),(2.6,4.4),(4.4,7.9),(7.9,99)): 
  y=[x for x in z if lo<=x['inc']<hi]; print(f'수입 {lo}~{hi}/초: {100*len(y)/len(z):.0f}%'); row('  ',y)
row('이긴 팀',[x for x in z if x['won']]);row('진 팀',[x for x in z if not x['won']])
for r in('Human','Spirit','Transcendence'): row(r,[x for x in z if x['race']==r])
for n in sorted({x['nm'] for x in z}): row(f'중립광산{n}',[x for x in z if x['nm']==n])
print('골드<115 중: 직전 60초에 유닛 주문이나 지출이 있던 팀 %',round(100*mean((x['u']+x['b'])>0 for x in z if x['g']<115)), '수입 거의 0인 팀 %',round(100*mean(x['inc']<.5 for x in z if x['g']<115)))

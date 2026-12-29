# 규칙이 실제로 쓰인 판과 안 쓰인 판을 나눠 봄(사후 확인)
exec(open('home.py').read().split("for a in 'BH':\n    nl=")[0])
ks=sorted(k for a,k in D if a=='B'); lost=[k for k in ks if any(d['k']=='Try' for t in('Blue','Red') for d in E['H',k,t])]
tb=[k for k in ks if any(d['k']=='Lost' for t in('Blue','Red') for d in E['B',k,t])]
f=lambda a,K:(len(K),'5분 미만',sum(D[a,k]['durationGameSec']<300 for k in K),'판정',sum('Forced' in D[a,k]['endReason'] for k in K))
print('H 시도한 판',f('H',lost)); no=[k for k in ks if k not in lost]; print('H 시도 없던 판',f('H',no))
print('잃은 뒤 45초도 안 돼 끝난 첫 잃음', {a:sum(1 for (x,k,t),ev in E.items() if x==a and any(d['k']=='Lost' for d in ev) and D[a,k]['durationGameSec']-min(float(d['T']) for d in ev if d['k']=='Lost')<45) for a in 'BH'})
sh={a:[k for k in ks if D[a,k]['durationGameSec']<300] for a in 'BH'}
for a in 'BH':
    l=0;r=0;none=0
    for k in sh[a]:
        lo='Red' if D[a,k]['winner']=='Blue' else 'Blue'; ev=E[a,k,lo]; q=any(d['k']=='Lost' for d in ev); l+=q; r+=any(d['k']=='Built' for d in ev)
    print(a,'5분 미만',len(sh[a]),'진 팀이 시작 채굴소를 잃음',l,'그중 다시 지음',r)
won=[0,0]
for (x,k,t),ev in E.items():
    if x=='H' and any(d['k']=='Built' for d in ev): won[1]+=1; won[0]+=D['H',k]['winner']==t
print('H에서 다시 지은 팀이 이김',won)
won=[0,0]
for (x,k,t),ev in E.items():
    if x=='B' and any(d['k']=='Lost' for d in ev): won[1]+=1; won[0]+=D['B',k]['winner']==t
w2=[0,0]
for (x,k,t),ev in E.items():
    if x=='H' and any(d['k']=='Lost' for d in ev): w2[1]+=1; w2[0]+=D['H',k]['winner']==t
print('시작 채굴소를 잃은 적 있는 팀이 이김 B',won,'H',w2)

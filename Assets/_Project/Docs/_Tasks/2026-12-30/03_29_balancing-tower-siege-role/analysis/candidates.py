import sys; sys.path.insert(0,'/tmp/claude-0/s/902346096828/scratchpad/tower')
from lib import *
import math
T3=set(sys.argv[1].split(',')); R=pickle.load(open(S+'tower2/fix/r.pkl','rb')); random.seed(4)
# 유닛 능력은 하네스가 쓰는 값(문서 표) 기준: 건물에 주는 초당 피해. 전차·포격수레는 이미 건물 2배
DPS=dict(Pistoleer=44/2,Assault=16/.333,Sniper=134/3,LittleKnight=60/3,SpearMan=75/2,BattleAxe=111/3.17,Tank=560/4,CannonCart=2*124/4,EmberSpirit=59/2.67,FlameSpirit=180/3,InfernoSpirit=298/3,DustSpirit=59/3,BoulderSpirit=20,QuakeSpirit=199/5,TideSpirit=23,StreamSpirit=59/1.5,TorrentSpirit=239/4,FoxMagician=108/4,BearGuard=43/1.67,LionKnight=65,RhinoBreaker=36,EagleArcher=43,RabbitTrickster=36,MushroomBomber=24)
L=[r for r in R if r['lost'] and r['hold']]
def hold(r,hp,mul):
    # 실제로 버틴 시간을 기준으로, 3단계가 낸 몫만 mul 배. 유닛 수가 그대로 이어진다고 침
    a=sum(DPS.get(k,25)*v for k,v in r['types'].items()); b=sum(DPS.get(k,25)*v for k,v in r['types'].items() if k in T3); sh=b/a if a else 0
    return r['hold']*hp/(1-sh+sh*mul)
A=[r for r in L if r['t1']<240 and r['t3']==0]; A2=[r for r in L if r['t3']==0]; C=[r for r in L if r['t3']>0]; C2=[r for r in L if r['t3']>.5]
print('체력 배수 · 3단계 피해 배수 → 버틴 초 중앙: 4분 전 3단계 없음 | 3단계 없음 전체 | 3단계 있음 | 3단계가 절반 넘게 있음  (유닛 수가 그대로라고 친 어림)')
for hp,m in((1,1),(1.5,1),(1.5,2),(2,1),(2,2),(2,3),(2.5,2),(2.5,3),(3,3)):
    print(f'  체력 {int(1050*hp)} · 3단계 x{m}: ',*[f'{st.median([hold(r,hp,m) for r in v]):.0f}' for v in(A,A2,C,C2)],' · 5초에 한 발, 버티는 동안 쏘는 수(4분 전) ',f'{1+st.median([hold(r,hp,m) for r in A])//5:.0f}')
print('n',len(A),len(A2),len(C),len(C2))
# 값어치
CST=dict(Human=130,Spirit=195,Transcendence=145)
for n,v in(('4분 전에 지은 타워',[r for r in R if r['t0']<240]),('그중 4분 전에 부서짐',[r for r in R if r['t0']<240 and r['lost'] and r['t1']<240]),('30초 안에 부서짐',[r for r in L if r['life']<30])):
    print(n,len(v),'잡은 유닛 값 평균',avg([r['kg'] for r in v]),'타워 값 평균',avg([CST[r['race']] for r in v]),'값을 한 몫',pc([r['kg']>CST[r['race']] for r in v]),'하나도 못 잡음',pc([r['kills']==0 for r in v]))
F=[r for r in R if r['t0']<240]
print('4분 전에 지은 타워가 60초 안에 부서짐',pc([r['lost'] and r['life']<60 for r in F]),'| 그 팀 이김',pc([r['win'] for r in F if r['lost'] and r['life']<60]),'| 60초 넘김 → 이김',pc([r['win'] for r in F if not(r['lost'] and r['life']<60)]))
G=load(); 

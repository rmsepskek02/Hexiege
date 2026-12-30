#!/usr/bin/env python3
# 「타워 체력 2100 + 타워 잡는 유닛 + 앞에서 맞아 주는 곰」 시험의 채점기. 지표와 통과선은 앞 시험(siegescore.py) 그대로이고, 더한 지표([초반 타워] · [앞에서 맞는 곰] · [후반 타워, 종족별])는 모두 보고만 한다. 첫 경기 전에 지문(ready.md5)으로 고정한다.
#   python3 -I bearscore.py score   <결과 폴더>   지표 + 짝지은 차이(K15-H15. 지난 기록을 넣으면 그 팔의 짝도) + 광산 수별 표 + 막힌 까닭 + 다섯 단계 성적표
#   python3 -I bearscore.py release <결과 폴더>   점검용: 켜짐 → 타워 → 버티기 → 풀기의 분포와 묶음 크기(승패 · 성적은 내지 않음)
#   python3 -I bearscore.py builds  <결과 폴더>   점검용: 판마다 더 지은 시각 · 기준 · 막힌 까닭
#   python3 -I bearscore.py stop    <결과 폴더>   팔별 멈춤 조건. 걸린 팔마다 「멈춤 <팔> …」 한 줄
#   python3 -I bearscore.py exist   <결과 폴더 …> 점검용: K15 에서 배수와 표적 규칙이 모두 실제로 찍혔나(존재 확인)
#   python3 -I bearscore.py early   <이번 main> <지난 siegerun/main>   초반 지표 다섯을 회차마다 · 두 회차를 합쳐서(192짝)
#   python3 -I bearscore.py test                 가짜 자료
# 뜻
#   기움   = 10초 표본(State)에서 상대 유닛이 2배 이상이고 4기 이상 많은 것이 두 번 이어진 첫 때. 밀린 쪽 = 그때 적은 쪽
#   되찾음 = 기운 뒤 밀린 쪽 유닛 수가 상대(0보다 큼) 이상인 것이 10초 표본 3번 이어짐
#   쉰 비율 = 살아 있는 생산 건물의 시간 가운데. 「모으는 시간 제외」는 일부러 모으느라 쉰 시간(Hold)을 분자와 분모에서 모두 뺀 것
#   풀기 뒤 = 주문을 1기 이상 넣은 풀기만. 60 · 120초 뒤까지 간 것만 셈(2초 표본의 살아 있는 유닛 수, 힐러 포함)
#   초반 타워 = 처음 240초 안에 지은 모든 타워(전략 것 포함). 잡은 유닛의 값 > 그 팔의 타워 값
#   후반 타워 = 지은 지 10초가 넘은 뒤 상대 3단계 유닛이 그 타워 4칸 안에 처음 들어온 타워. 3단계 = 앞 시험의 여섯 종(사자 기사를 더한 일곱 종도 따로 적음)
#   큰 싸움 = 420초 뒤 2초 표본마다 「4칸 안에 적이 있는 유닛」의 양 팀 합. 그 판의 최댓값
#   추가 건물 = 「골드가 남으면 생산 건물 더 짓기」가 지은 것([EXTRA] Build). 생산 건물 수는 전략 것까지 합친 살아 있는 수(60초 표본)
#   채굴소를 더 가진 쪽 = 240초 표본에서 채굴소가 많은 팀. 같으면 뺀다. 무승부는 0.5
#   짝지은 차이에서 이름이 4분 · 7분 · 10분으로 시작하는 지표는 「짝의 두 판이 모두 그 시각까지 간 것」만으로도 한 번 더 낸다
#   처음 밀린 팀의 4분 = 기움이 있고 4분까지 간 판에서 밀린 쪽의 240초 표본. 짝지은 차이는 두 팔 모두 그런 짝만 쓴다
#   밀리는 동안 지은 수 = 더 짓기 · 올리기([EXTRA] Build · Upgrade) 가운데 버티는 중이거나 상대 유닛이 2기 이상 많을 때 한 것
#   일찍 푼 풀기 = 까닭이 Gold 인데 빈 줄이 전체 줄보다 적은 것(끈 팔은 늘 0). 기다린 시간 = 풀 때의 ReadySec(골드 >= Full 이고 넣을 칸이 있는 상태가 이어진 게임 시간, 버티기에서만)
#   시작 채굴소 = 경기가 시작될 때 성에서 2칸에 공짜로 놓인 것. 지은 기록 없이 부서진 채굴소의 칸으로 찾는다. 그 칸에 다시 선 것은 이 규칙이 지었든 확장 트랙이 지었든 「다시 지음」으로 센다
#   「처음 잃은 것만」이 채굴소 조사의 「91번 중 2번」과 같은 셈이다. 다시 지었다가 또 잃은 것은 이미 확장 트랙의 목표라 끈 팔에서도 다시 짓는 일이 많다
#   못 번 골드 = 없던 시간 × 채굴소 수입. 땅 · 골드가 됐던 시간은 [HOMEMINE] End 줄에서(지난 기록에는 없음)
#   기운 때 채굴소 = 4분까지 기운 판에서, 기운 때 밀린 팀과 상대의 채굴소 수(시작 채굴소 포함) 비교. 무승부는 뺀다
#   쌓인 골드 = 60초 표본([FRAME] Gold, 끝날 때 줄 포함)에 1,000 이상이 한 번이라도 있던 팀. 무승부는 뺀다. 대괄호 안이 팀 수
#   지을 칸 없음 = 까닭이 NoTile 인 풀기. 처음 켠 수비 = 팀마다 첫 On. 「못 지음」은 그 수비가 타워를 하나도 못 짓고 NoTile 로 풀린 것
#   성 90% 아래 = 진 팀의 10초 표본(State)에서 성 체력이 처음 최대의 90% 아래인 때부터 끝까지. 1초마다 그 팀의 선 타워를 센다(전략 것 포함, 거리 상관없음). 12분 강제 판정과 무승부는 뺀다. 시간 몫은 모든 판의 초를 더해 나눈 것
#   동시에 선 타워 = 성 6칸 안(타워 상한이 세는 범위)에 함께 서 있던 수의 최댓값, 팀마다 하나. 전략이 지은 것도 센다
#   옆 칸 타워 = 생산 건물의 옆 칸에 지은 것([HOMEDEF] Paid 의 Pick=Beside). 붙은 건물이 쉰 시간(건물마다 한 번만 셈)은 다 만들고도 나올 자리가 없던 시간(BesideEnd). 지난 기록에는 없다
#   4분 전에 지은 타워 = 240초 안에 지은 모든 타워(전략 것 포함). 60초 안에 부서짐은 지은 때부터 센다. 경기가 먼저 끝나 60초를 못 채우고 남은 것은 「안 부서짐」이다(지난 조사와 같은 셈)
#   처음 맞고 부서질 때까지 = [SIEGE] Tower 의 First 부터 End 까지. 지난 기록에는 없다
#   준 몫 = 부서진 타워 가운데 그 유닛이 체력을 1이라도 깎은 타워의 비율, 깎은 체력의 합 가운데 그 유닛 것의 비율. 스킬이 깎은 것도 분모에 든다
#   나온 팀의 승률 = 유닛 기록에 그 유닛이 한 번이라도 있는 팀의 승률(무승부 0.5). 그 유닛은 정해진 전략만, 오래 버틴 팀만 뽑으므로 유닛의 힘을 잰 값이 아니다
#   3단계가 나온 판 = 여섯 종 + 사자 기사 + 전차 가운데 하나라도 유닛 기록에 있는 판. 양 팀 어느 쪽이든
#   곰 혼자 부순 타워 = 깎은 체력이 모두 곰 하나의 것인 부서진 타워. 걸린 시간 = 처음 때린 때부터 마지막으로 때린 때까지, 맞은 수 = 그 타워가 그 곰을 맞힌 횟수
#   4분 전에 부서진 비율 = 240초 안에 지은 모든 타워 가운데 240초가 되기 전에 부서진 것
#   타워가 곰을 쏜 판 = [BEAR] Tower 의 AtBear 가 하나라도 있는 판. 곰이 대신 맞은 발 = 원래 규칙(가장 가까운 유닛)이면 다른 유닛을 쐈을 발(Would 의 합). 끈 팔은 늘 0
#   곰과 함께 있던 아군 = 타워 하나가 곰과 곰 아닌 유닛을 함께 쏠 수 있던 시간(WithSec) 동안 그 타워에 맞은 발과 죽은 수. 100초로 맞춰 견준다. 곰 없이 = 곰 아닌 유닛만 있던 시간(AllySec)의 같은 값
#   곰이 산 시간 = [BEAR] Life 의 Born 부터 죽을 때까지. 끝까지 산 곰은 산 시간을 다 못 재므로 「죽은 곰」의 중앙과 「끝까지 산 것도 경기 끝을 죽은 때로 친」 중앙을 따로 적는다
#   타워 앞에 있던 시간 = 적 타워 하나라도 그 곰을 쏠 수 있던 시간(RangeSec). 0초인 곰은 뺀다
#   곰이 나온 뒤 부순 타워 = 그 팀의 첫 곰이 나온 뒤에 부서진 상대 타워. 곰이 나온 팀마다
#   곰 전략 판의 초월 승률 = 곰을 뽑는 두 전략(Trans-MobilityAssassin · RegenHold)이 든 판. 곰이 나왔는지로 고르지 않아 치우치지 않는다. 「곰 나온 팀의 승률」은 오래 버틴 팀만 곰을 뽑으므로 치우친다
#   후반 타워, 종족별 = 「3단계를 만난 앞선 타워」를 공격한 팀의 종족으로 나눈 것
#   멈춤   = 땅 차가 3칸 안에서만 움직이고 두 성 체력이 그대로인 가장 긴 구간
import os,sys,glob,random,statistics as st
from collections import Counter,defaultdict
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from bearlib import load,tcost,tiledist,cap,ARMS,NEW,HOMETOWER,RATE,HP,T3,T3G,SIEGE,BEAR,plist,by,duels,took,would
import scorecard as sc
T={'B':'Blue','R':'Red'}; O={'B':'R','R':'B'}; nan=float('nan')
TS=(240,420,600)
mean=lambda v: st.mean(v) if v else nan; med=lambda v: st.median(v) if v else nan; rate=lambda v: 100*mean([bool(x) for x in v])
state=lambda g: sorted(g['F'].get('State',[]),key=lambda d:d['T'])
def tilt(s,ratio=2,diff=4):
    for a,b in zip(s,s[1:]):
        for c in 'BR':
            f=lambda x: x[T[O[c]]+'Units']>=ratio*max(1,x[T[c]+'Units']) and x[T[O[c]]+'Units']-x[T[c]+'Units']>=diff
            if f(a) and f(b): return a['T'],c
def longest_stall(s):
    best=0; i=0
    for j in range(len(s)):
        while True:
            q=s[i:j+1]; d=[x['BlueTiles']-x['RedTiles'] for x in q]
            if max(d)-min(d)<=3 and q[0]['BlueHp']==q[-1]['BlueHp'] and q[0]['RedHp']==q[-1]['RedHp']: break
            i+=1
        best=max(best,s[j]['T']-s[i]['T'])
    return best
def late_rows(g,kinds):
    """3단계가 오기 전부터 서 있다가 만난 타워 [(부서졌나, 동시에 가장 많이 온 수, 공격한 팀)]"""
    u=g['u']; U={x[0]:x for x in u['units']}; o=[]
    for k,d in g['H']:
        if k not in('Lost','Alive') or d['Dist']>3 and 'Tile' not in d: continue
        me=d['Team'][0]; at=sc.CU[int(d['Tile'])] if 'Tile' in d else sc.CU[u['castles'][0 if me=='B' else 1]]; t0=d['T']-d['LiveSec']; seen=[]
        for t,al in u['samples']:
            if t0<=t<=d['T']+2:
                n=sum(U[i][1]!=me and U[i][2] in kinds and max(abs(a-b) for a,b in zip(at,sc.CU[p]))<=4 for i,p in al)
                if n: seen.append((t,n))
        if seen and seen[0][0]-t0>10: o.append((k=='Lost',max(n for _,n in seen),O[me]))
    return o
late_towers=lambda g,kinds: [x[:2] for x in late_rows(g,kinds)]
def fight(u):
    """420초 뒤 가장 큰 싸움에 든 유닛 수. 유닛을 칸으로 묶어 센다"""
    who={x[0]:x[1] for x in u['units']}; best=0
    for t,al in u['samples']:
        if t<420: continue
        c={'B':Counter(),'R':Counter()}
        for i,p in al: c[who[i]][p]+=1
        if len(al)<=best: continue
        best=max(best,sum(n for k in 'BR' for p,n in c[k].items() if any(tiledist(p,q)<=4 for q in c[O[k]])))
    return best
def one(g,arm):
    """한 판의 값들. 해당이 없으면 None 또는 빈 목록"""
    m=g['m']; s=state(g); u=g['u']; U={x[0]:x for x in u['units']}; dead={x[1]:x[0] for x in u['deaths']}; dur=m['durationGameSec']; H=g.get('H',[]); K=lambda *n:[d for k,d in H if k in n]
    r=dict(forced=m['endReason'].startswith('Forced'),stall=longest_stall(s),dur=dur,mines=m['neutralMineCount'],tilt=None,back=None,turn=None,H=H)
    al={t:Counter(U[i][1] for i,_ in a) for t,a in u['samples']}
    r['both6']=100*mean([min(c['B'],c['R'])>=6 for c in al.values()])
    w=m['winner'][0]; t=tilt(s)
    if t:
        t,L=t; W=O[L]; r['tilt']=(t,T[L]); r['turn']=w==L
        ok=[x['T']>t and x[T[L]+'Units']>=x[T[W]+'Units']>0 for x in s]; r['back']=any(all(ok[k:k+3]) and len(ok[k:k+3])==3 for k in range(len(ok)))
    r['idle']=sc.idle([g],0,720); r['mid']=sc.idle([g])
    rel=K('Release'); r['rel']=rel; r['hold']=sum(d['TowerSec']+d['HoldSec'] for d in K('Release','Close'))
    r['after']=[]      # 풀기마다 (60초 뒤 나, 상대, 120초 뒤 나, 상대, 땅 변화). 그때까지 안 갔으면 None
    tiles={x['T']:x for x in s}
    for d in rel:
        if not d['Put']: continue
        c=d['Team'][0]; f=lambda sec: al.get(2*round((d['T']+sec)/2)) if d['T']+sec<=dur else None; a,b=f(60),f(120); g0,g1=tiles.get(10.*round(d['T']/10)),tiles.get(10.*round((d['T']+120)/10))
        r['after'].append((a and a[c],a and a[O[c]],b and b[c],b and b[O[c]],g1[T[c]+'Tiles']-g0[T[c]+'Tiles'] if b and g0 and g1 else None))
    out=[int(d['Id']) for d in K('Out') if d['Batch'] and int(d['Id']) in U]
    r['young']=[i in dead and dead[i]-U[i][4]<15 for i in out if i in dead or dur-U[i][4]>=15]
    r['a4']=[x['units'+T[c]] for x in m['samples'] if x['t']==240 and dur>=240 for c in 'BR']; r['a7']=[x['units'+T[c]] for x in m['samples'] if x['t']==420 and dur>=420 for c in 'BR']
    r['kinds']=[len(m['producedByType'+T[c]])>=3 for c in 'BR']
    C=tcost(arm); r['early']=[d['KillGold']>C[m[d['Team'].lower()+'Race']] for d in K('Lost','Alive') if d['T']-d['LiveSec']<=240]
    r['late']=late_towers(g,T3); r['lateG']=late_towers(g,T3G)
    r['towers']=sum(max([d['Towers'] for d in g['F'].get('Alive',[]) if d['Team']==T[c]] or [0]) for c in 'BR')
    # ── 이 시험에서 더한 보고 지표
    E=g.get('E',[]); X=lambda k,c=None:[d for x,d in E if x==k and c in(None,d['Team'][0])]; A_=[d for d in g['F'].get('Alive',[]) if d.get('Last')!=1]; Gd=[d for d in g['F'].get('Gold',[]) if d.get('Last')!=1]
    r['bar']={t:[d['Barracks'] for d in A_ if d['T']==t] for t in TS}; r['gold']={t:[d['Gold'] for d in Gd if d['T']==t] for t in TS}; r['unit']={t:[x['units'+T[c]] for x in m['samples'] if x['t']==t and dur>=t for c in 'BR'] for t in TS}
    r['built']=[len(X('Build',c)) for c in 'BR']; r['up']=len(X('Upgrade')); r['builds']=[(d['T'],d['Team'],d) for d in X('Build')]; r['block']=X('Block')
    r['xunits']=sum(d['Units'] for d in X('Lost')+X('Alive')); r['units']=sum(x[6] for x in u['units']); r['fight']=fight(u) if dur>=420 else None
    n=[len(a) for _,a in u['samples']]; r['max']=max(n,default=0); r['over60']=2*sum(x>60 for x in n); r['speed']=dur/m['durationRealSec'] if m.get('durationRealSec') else nan
    r['notile']=sum(d.get('Reason')=='NoTile' for d in rel); q={d['Team'][0]:d.get('Mines',0) for d in A_ if d['T']==240}
    r['more']=None if len(q)<2 or q['B']==q['R'] else .5 if w=='D' else float((q['B']>q['R'])==(w=='B'))
    r['mlost']=len([d for d in K('Mine') if d['What']=='Lost']); r['win']=[(m[T[c].lower()+'Scenario'],1. if w==c else .5 if w=='D' else 0.) for c in 'BR']
    # ── 밀린 쪽 골드 쓰기에서 더한 보고 지표
    L=r['tilt'][1][0] if r['tilt'] else None; q=lambda F_,k: next((d[k] for d in F_ if d['T']==240 and d['Team'][0]==L),None)
    r['lose4']=(q(A_,'Barracks'),q(Gd,'Gold'),next((x['units'+T[L]] for x in m['samples'] if x['t']==240),None)) if L and dur>=240 else None
    if r['lose4'] and None in r['lose4']: r['lose4']=None
    pr=lambda d: d['State']=='Hold' or d['Enemies']-d['Allies']>=2
    r['press']=[(k,d['Enemies']-d['Allies']>=2,d['State']=='Hold',d['Team'][0]==L) for k,d in E if k in('Build','Upgrade') and pr(d)]      # (무엇, 2기 이상 밀림, 버티는 중, 처음 밀린 팀인가)
    lines={(d['Team'],d['Line']) for d in X('Build') if pr(d)}; r['punits']=sum(d['Units'] for d in X('Lost')+X('Alive') if (d['Team'],d['Line']) in lines)
    r['early_rel']=[d['Put'] for d in rel if d['Reason']=='Gold' and d['EmptyLines']<d['Lines']]; r['nrel']=len(rel); r['holdsec']=sum(d['HoldSec'] for d in K('Release','Close')); r['homeidle']=sum(d['IdleSec'] for d in K('Release','Close'))
    r['ready']=[d['ReadySec'] for d in rel if d['From']=='Hold' and 'ReadySec' in d];  r['new']=any('ReadySec' in d for d in rel)
    # ── 시작 채굴소 다시 짓기에서 더한 보고 지표
    home_one(g,arm,r,m,dur,w); tower_one(g,arm,r,m,dur,w,s); siege_one(g,r,m,w); bear_one(g,r,m,w); return r
HUNT=('Tank','BearGuard','InfernoSpirit','Sniper','CannonCart'); KO=dict(Tank='전차',BearGuard='곰',InfernoSpirit='인페르노',Sniper='저격총병',CannonCart='포격수레')
def bear_one(g,r,m,w):
    """타워 체력 2100 + 앞에서 맞아 주는 곰에서 더한 보고 지표. [BEAR] 가 없는 지난 기록에서는 그 기록이 필요한 것만 빈다"""
    Q=g.get('Q',[]); K=lambda n:[d for k,d in Q if k==n]; r['bnew']=bool(Q); X=K('Tower'); L=K('Life'); dur=m['durationGameSec']
    r['fell4']=[k=='Lost' and d['T']<240 for k,d in g.get('H',[]) if k in('Lost','Alive') and d['T']-d['LiveSec']<240]
    r['atbear']=sum(d['AtBear'] for d in X); r['bearin']=sum(d['BearIn'] for d in X); r['swap']=Counter()
    for d in X: r['swap'].update(would(d['Would']))
    r['with']=tuple(sum(d[k] for d in X) for k in('WithSec','WithHits','WithKills','AllySec','AllyHits','AllyKills'))
    r['blife']=[(d['T']-d['Born'],d['End']!='Alive') for d in L]; r['brange']=[(d['RangeSec'],sum(x[0] for k,x in took(d['Took']).items() if k in('Tower','TowerShell'))) for d in L if d['RangeSec']>0]
    first={}
    for d in L: first[d['Team']]=min(first.get(d['Team'],9e9),d['Born'])
    r['bfell']=[sum(d['Team']!=t and d['End']=='Lost' and d['T']>t0 for k,d in g.get('Y',[]) if k=='Tower') for t,t0 in sorted(first.items())]
    s=[m[T[c].lower()+'Scenario'] for c in 'BR']; z=[c for c,x in zip('BR',s) if x in('Trans-MobilityAssassin','Trans-RegenHold')]; r['bplan']=[1. if w==c else .5 if w=='D' else 0. for c in z]
    r['laterace']=[(a,m[T[c].lower()+'Race']) for a,_,c in late_rows(g,T3)]
def siege_one(g,r,m,w):
    """타워 체력 2배 + 종족별 타워 잡는 유닛에서 더한 보고 지표. [SIEGE] 가 없는 지난 기록에서는 기록이 필요한 것만 빈다"""
    H=g.get('H',[]); Y=g.get('Y',[]); K=lambda n:[d for k,d in Y if k==n]; r['snew']=bool(Y)
    r['fast60']=[k=='Lost' and d['LiveSec']<60 for k,d in H if k in('Lost','Alive') and d['T']-d['LiveSec']<240]
    lost=[(d,by(d['By'])) for d in K('Tower') if d['End']=='Lost']; r['fall']=[d['T']-d['First'] for d,_ in lost if d['T']<240]
    r['tlost']=len(lost); r['hunt']={u:(sum(b.get(u,(0,)*5)[3]>0 for _,b in lost),sum(b.get(u,(0,)*5)[3] for _,b in lost),sum(d['Last']==u for d,_ in lost)) for u in HUNT}; r['tdmg']=sum(x[3] for _,b in lost for x in b.values())
    kinds={c:{x[2] for x in g['u']['units'] if x[1]==c} for c in 'BR'}; pt=lambda c: 1. if w==c else .5 if w=='D' else 0.
    r['has']={u:[pt(c) for c in 'BR' if u in kinds[c]] for u in('BearGuard','Tank')}; r['nbear']=sum(x[2]=='BearGuard' for x in g['u']['units'])
    r['t3']=bool((kinds['B']|kinds['R'])&(T3G|{'Tank'})); r['race']={m[T[c].lower()+'Race']:pt(c) for c in 'BR'}
    Z=K('Bear'); r['bear']=(sum(d['Hits']>0 for d in Z),sum(d['Kills'] for d in Z),sum(d['End']=='Tower' for d in Z),sum(d['Shots'] for d in Z))
    r['solo']=[(x[3]-x[2],x[6],x[7],x[4]) for d,b in lost if set(b)=={'BearGuard'} and b['BearGuard'][4]==1 for x in duels(d['Bears']) if x[4]]
    c=Counter()      # 존재 확인: 실제로 찍힌 배수
    for d in K('Out'):
        if d['Type'] in('Tank','BearGuard','InfernoSpirit','Sniper','CannonCart'):
            for b,x,y,n in plist(d['Pairs']): c[d['Type'],b=='AutoTower',y/x]+=n
    for d in K('In'):
        if d['Type']=='BearGuard':
            for _,x,y,n in plist(d['Pairs']): c[d['Writer'],y<x and abs(y/x-.5)<.01]+=n
    for k,d in g.get('Q',[]):      # 이번 시험의 존재 확인: 곰이 받은 피해의 배수와 표적
        if k=='In':
            for _,x,y,n in plist(d['Pairs']): c['In',d['Writer'],y<x]+=n
        if k=='Tower': c['AtBear']+=d['AtBear']; c['Swap']+=sum(would(d['Would']).values())
    r['mult']=c
def tower_one(g,arm,r,m,dur,w,s):
    """밀리면 타워를 제대로 짓기에서 더한 보고 지표. 셈은 지난 조사(tower/lib.py · b.py · f.py · h.py)와 같다"""
    H=g.get('H',[]); K=lambda *n:[d for k,d in H if k in n]; C=tcost(arm); end={(d['Team'],d['Id']):d for d in K('Lost','Alive') if 'Id' in d}
    tw=[(d['Team'],d['T'],d['T']+end.get((d['Team'],d['Id']),dict(LiveSec=0))['LiveSec'],d['Dist']<=6,d['By']=='Action') for d in K('Built')]
    r['nt']=[d['Towers'] for d in K('Release') if d['Reason']=='NoTile']
    r['first']=[]; r['tbuilt']=[]; r['tact']=sum(x[4] for x in tw); r['tgold']=0; r['tmax']=[]
    for t in T.values():
        on=[d for d in K('On') if d.get('Team')==t]; rel=[d for d in K('Release') if d['Team']==t]
        if on: r['first'].append(bool(rel) and rel[0]['From']=='Tower' and rel[0]['Reason']=='NoTile')
        q=[x for x in tw if x[0]==t]; r['tbuilt'].append(len(q)); r['tgold']+=len(q)*C[m[t.lower()+'Race']]
        q=[x for x in q if x[3]]; r['tmax'].append(max((sum(y[1]<=x[1]<y[2] for y in q) for x in q),default=0))
    lo=T[O[w]] if w in O else None; q=[x for x in tw if x[0]==lo]
    r['fast0']=not q if lo and dur<300 else None; r['low']=None
    if lo and not r['forced']:
        t9=next((d['T'] for d in s if d[lo+'Hp']<.9*HP.get(arm,48000)),dur); up=[]; t=t9
        while t<dur: up.append(sum(a<=t<b for _,a,b,*_ in q)); t+=1
        r['low']=(len(up),sum(n==0 for n in up),sum(up),sum(x[1]>=t9 for x in q))      # (초, 타워 0개인 초, 선 타워의 합, 그 뒤 지은 수)
    r['cover0']=[d['Cover']==0 for d in K('Paid') if 'Cover' in d]; P_=[d for d in K('Paid') if 'Pick' in d]; e=K('BesideEnd'); r['tnew']=bool(P_) or bool(K('NoTile')); r['tbeside']=sum(d['Pick']=='Beside' for d in P_); r['traise']=sum(int(d['Towers'].split('->')[1])>2 for d in P_)
    r['ntbeside']=[d['Beside']>0 for d in K('NoTile')]; r['bspace']=(sum(d['SpaceSec'] for d in e),sum(d['LiveSec'] for d in e)); r['space']=r['idle']['Space']
def home_one(g,arm,r,m,dur,w):
    """시작 채굴소의 자리 = 지은 기록 없이 부서진 채굴소의 칸([HOMEMINE] 이 없는 지난 기록에서도 같은 방법으로 센다). 채굴소 수 = 1 + 지음 - 부서짐"""
    L_=sorted((d for k,d in g.get('H',[]) if k=='Mine' and 'Tile' in d),key=lambda d:d['T']); r['home']=[]; r['again']=[]; r['rate']=RATE.get(arm,15)
    for t in T.values():
        q=[d for d in L_ if d['Team']==t]; seen=set(); h=None
        for d in q:
            if d['What']=='Lost' and d['Tile'] not in seen: h=d['Tile']; break
            seen.add(d['Tile'])
        q=[d for d in q if d['Tile']==h]      # 부서짐 → 섬 → 부서짐 … 이 번갈아 온다
        for a,b in zip(q,q[1:]+[None]):
            e=b['T'] if b else dur
            if a['What']=='Lost': r['home'].append(dict(team=t,first=a is q[0],t=a['T'],re=b and b['T']-a['T'],gone=e-a['T'],left=dur-a['T']))
            else: r['again'].append((e-a['T'],b is not None))
    r['home3']=any(h['t']<=180 for h in r['home'])
    E_=[d for k,d in g.get('Z',[]) if k=='End']; r['land']=(sum(d['LandSec'] for d in E_),sum(d['PaySec'] for d in E_)) if E_ else None; r['byhome']=sum(d['ByHome'] for d in E_)
    cnt=lambda t,x: 1+sum((1 if d['What']=='Built' else -1) for d in L_ if d['Team']==t and d['T']<=x)
    lo=T[O[w]] if w in O else None; r['zero']=r['hoard']=r['tm']=None
    if lo:
        at_=[0.]+[d['T'] for d in L_ if d['Team']==lo]+[dur]; r['zero']=sum(b-a for a,b in zip(at_,at_[1:]) if cnt(lo,a)<=0)
        G_=[d for d in g['F'].get('Gold',[]) if d['Gold']>=1000]; r['hoard']=(int(any(d['Team']==lo for d in G_)),int(any(d['Team']!=lo for d in G_)),int(m.get('finalGold'+lo,0)>=1000))
        if r['tilt'] and r['tilt'][0]<=240: x,t=r['tilt']; d=cnt(t,x)-cnt(T[O[t[0]]],x); r['tm']=('적음' if d<0 else '같음' if d==0 else '많음',t!=lo)
some=lambda R,k: [r[k] for r in R if r[k] is not None]; flat=lambda R,k: [x for r in R for x in r[k]]
def share(R,k,f):
    c=Counter()
    for r in R: c.update(r[k])
    return f(c) if c['BuildingSec'] else nan
net=lambda c: max(1e-9,c['BuildingSec']-c['Hold'])
def shorter(R): return rate([r['dur']<300 for r in R])
good=lambda R: [a>=.8*b for _,_,a,b,_ in flat(R,'after') if a is not None]
# (묶음, 지표, 셈, 통과(None = 보고만), 분모)
M=[('역전 기회','30초 이상 되찾음(%)',lambda R:rate(some(R,'back')),lambda x:x>=35,lambda R:len(some(R,'back'))),
   ('역전 기회','처음 밀린 팀이 끝내 이김(%)',lambda R:rate(some(R,'turn')),lambda x:20<=x<=45,lambda R:len(some(R,'turn'))),
   ('생산','골드 부족으로 쉰 비율, 모으는 시간 제외(경기 전체, %)',lambda R:share(R,'idle',lambda c:100*c['Gold']/net(c)),lambda x:x<=10,lambda R:len(R)),
   ('생산','생산이 쉰 비율, 모으는 시간 제외(4 ~ 10분, %)',lambda R:share(R,'mid',lambda c:100*(1-c['Busy']/net(c))),lambda x:x<=25,lambda R:len(R)),
   ('생산','일부러 모은 시간(두 팀 합, 판당 초)',lambda R:mean([r['hold'] for r in R]),None,lambda R:len(R)),
   ('생산','일부러 모으느라 쉰 건물 시간(경기 전체, %)',lambda R:share(R,'idle',lambda c:100*c['Hold']/c['BuildingSec']),None,lambda R:len(R)),
   ('풀기 뒤','120초 뒤 내 생존 ≥ 상대의 0.8배인 풀기(%)',lambda R:rate(good(R)),lambda x:x>=50,lambda R:len(good(R))),
   ('풀기 뒤','60초 뒤 생존: 나(평균)',lambda R:mean([a for a,*_ in flat(R,'after') if a is not None]),None,lambda R:len([1 for a,*_ in flat(R,'after') if a is not None])),
   ('풀기 뒤','60초 뒤 생존: 상대(평균)',lambda R:mean([x[1] for x in flat(R,'after') if x[1] is not None]),None,lambda R:len([1 for a,*_ in flat(R,'after') if a is not None])),
   ('풀기 뒤','120초 뒤 생존: 나(평균)',lambda R:mean([x[2] for x in flat(R,'after') if x[2] is not None]),None,lambda R:len(good(R))),
   ('풀기 뒤','120초 뒤 생존: 상대(평균)',lambda R:mean([x[3] for x in flat(R,'after') if x[3] is not None]),None,lambda R:len(good(R))),
   ('풀기 뒤','풀어낸 유닛이 15초 안에 죽은 몫(%)',lambda R:rate(flat(R,'young')),lambda x:x<=30,lambda R:len(flat(R,'young'))),
   ('많은 유닛','양 팀이 모두 6기 이상인 시간(판 평균, %)',lambda R:mean([r['both6'] for r in R]),lambda x:x>=25,lambda R:len(R)),
   ('많은 유닛','4분 팀 생존',lambda R:mean(flat(R,'a4')),lambda x:x>=10,lambda R:len(flat(R,'a4'))),
   ('많은 유닛','7분 팀 생존',lambda R:mean(flat(R,'a7')),lambda x:x>=13,lambda R:len(flat(R,'a7'))),
   ('많은 유닛','3종 이상 뽑은 팀(%)',lambda R:rate(flat(R,'kinds')),lambda x:x>=70,lambda R:len(flat(R,'kinds'))),
   ('타워 초반','처음 4분에 지은 타워 중 잡은 값 > 쓴 골드(%)',lambda R:rate(flat(R,'early')),lambda x:x>=70,lambda R:len(flat(R,'early'))),
   ('타워 후반','3단계를 만난 앞선 타워가 끝까지 부서진 비율(%)',lambda R:rate([a for a,_ in flat(R,'late')]),lambda x:x>=60,lambda R:len(flat(R,'late'))),
   ('타워 후반','  그중 3단계 2기 이상을 함께 만난 것(%)',lambda R:rate([a for a,n in flat(R,'late') if n>=2]),None,lambda R:len([1 for _,n in flat(R,'late') if n>=2])),
   ('타워 후반','  사자 기사도 3단계로 치면(%)',lambda R:rate([a for a,_ in flat(R,'lateG')]),None,lambda R:len(flat(R,'lateG'))),
   ('길이','경기 길이 중앙(초)',lambda R:med([r['dur'] for r in R]),lambda x:420<=x<=540,lambda R:len(R)),
   ('길이','5분 미만(%)',shorter,lambda x:x<=15,lambda R:len(R)),
   ('길이','12분 강제 판정(%)',lambda R:rate([r['forced'] for r in R]),lambda x:x<=15,lambda R:len(R)),
   ('길이','90초 넘게 전선이 멈춘 판(%)',lambda R:rate([r['stall']>90 for r in R]),None,lambda R:len(R)),
   ('보조','판마다 타워 수(두 팀 합, 60초 표본 최대)',lambda R:mean([r['towers'] for r in R]),None,lambda R:len(R))]
at=lambda R,k,t:[x for r in R for x in r[k][t]]; N=len(M)      # 앞의 N 개가 앞 시험과 같은 지표
for t_,s_ in zip(TS,('4분','7분','10분')):
    M+=[('건물',s_+' 생산 건물 수(팀 평균)',lambda R,t=t_:mean(at(R,'bar',t)),None,lambda R,t=t_:len(at(R,'bar',t))),('골드',s_+' 남은 골드(팀 중앙)',lambda R,t=t_:med(at(R,'gold',t)),None,lambda R,t=t_:len(at(R,'gold',t)))]
M+=[('많은 유닛','10분 팀 생존',lambda R:mean(at(R,'unit',600)),None,lambda R:len(at(R,'unit',600))),
   ('건물','추가 건물을 지은 팀(%)',lambda R:rate(flat(R,'built')),None,lambda R:len(flat(R,'built'))),
   ('건물','추가 건물을 지은 판(%)',lambda R:rate([sum(r['built']) for r in R]),None,lambda R:len(R)),
   ('건물','추가 건물 수(두 팀 합, 판당)',lambda R:mean([sum(r['built']) for r in R]),None,lambda R:len(R)),
   ('건물','추가 건물이 뽑은 유닛(두 팀 합, 판당)',lambda R:mean([r['xunits'] for r in R]),None,lambda R:len(R)),
   ('건물','추가 건물이 뽑은 유닛의 몫(%)',lambda R:100*sum(r['xunits'] for r in R)/max(1,sum(r['units'] for r in R)),None,lambda R:len(R)),
   ('큰 싸움','7분 뒤 가장 큰 싸움에 든 유닛(양 팀 합, 판 중앙)',lambda R:med(some(R,'fight')),None,lambda R:len(some(R,'fight'))),
   ('화면','화면 전체 유닛의 최대(판 평균)',lambda R:mean([r['max'] for r in R]),None,lambda R:len(R)),
   ('화면','화면 전체 유닛의 최대(모든 판 가운데)',lambda R:float(max(r['max'] for r in R)),None,lambda R:len(R)),
   ('화면','양 팀 합 60기를 넘은 시간(판당 초)',lambda R:mean([r['over60'] for r in R]),None,lambda R:len(R)),
   ('화면','양 팀 합 60기를 넘은 적이 있는 판(%)',lambda R:rate([r['over60'] for r in R]),None,lambda R:len(R)),
   ('막힘','인구 상한으로 쉰 건물 시간(경기 전체, %)',lambda R:share(R,'idle',lambda c:100*c['Pop']/c['BuildingSec']),None,lambda R:len(R)),
   ('막힘','나올 자리가 없어 쉰 건물 시간(경기 전체, %)',lambda R:share(R,'idle',lambda c:100*c['Space']/c['BuildingSec']),None,lambda R:len(R)),
   ('막힘','타워 지을 자리가 없어 푼 횟수(두 팀 합, 판당)',lambda R:mean([r['notile'] for r in R]),None,lambda R:len(R)),
   ('광산','4분에 채굴소를 더 가진 쪽이 이김(%)',lambda R:100*mean(some(R,'more')),None,lambda R:len(some(R,'more'))),
   ('배속','실제 배속의 최저(8이 목표)',lambda R:min(r['speed'] for r in R),None,lambda R:len(R))]
OLDN=len(M)      # 여기까지가 앞 시험(barscore.py)과 같은 지표
lose=lambda R,i:[r['lose4'][i] for r in R if r['lose4']]; press=lambda r,w=None,f=lambda x:True: sum((w is None or x[0]==w) and f(x) for x in r['press']); LOSE='처음 밀린 팀의 4분 '
M+=[('밀린 쪽',LOSE+'유닛(평균)',lambda R:mean(lose(R,2)),None,lambda R:len(lose(R,2))),
   ('밀린 쪽',LOSE+'생산 건물(평균)',lambda R:mean(lose(R,0)),None,lambda R:len(lose(R,0))),
   ('밀린 쪽',LOSE+'남은 골드(중앙)',lambda R:med(lose(R,1)),None,lambda R:len(lose(R,1))),
   ('밀린 쪽','밀리는 동안 짓거나 올린 수(두 팀 합, 판당)',lambda R:mean([press(r) for r in R]),None,lambda R:len(R)),
   ('밀린 쪽','  그중 지은 것(판당)',lambda R:mean([press(r,'Build') for r in R]),None,lambda R:len(R)),
   ('밀린 쪽','  그중 처음 밀린 팀의 것(판당)',lambda R:mean([press(r,None,lambda x:x[3]) for r in R]),None,lambda R:len(R)),
   ('밀린 쪽','  그중 버티는 중에 한 것(판당)',lambda R:mean([press(r,None,lambda x:x[2]) for r in R]),None,lambda R:len(R)),
   ('밀린 쪽','밀리는 동안 짓거나 올린 적이 있는 판(%)',lambda R:rate([press(r) for r in R]),None,lambda R:len(R)),
   ('밀린 쪽','밀리는 동안 지은 적이 있는 판(%)',lambda R:rate([press(r,'Build') for r in R]),None,lambda R:len(R)),
   ('밀린 쪽','밀리는 동안 지은 건물이 뽑은 유닛(판당)',lambda R:mean([r['punits'] for r in R]),None,lambda R:len(R)),
   ('밀린 쪽','일찍 푼 풀기(판당)',lambda R:mean([len(r['early_rel']) for r in R]),None,lambda R:len(R)),
   ('밀린 쪽','일찍 푼 풀기에 넣은 유닛 수(평균)',lambda R:mean(flat(R,'early_rel')),None,lambda R:len(flat(R,'early_rel'))),
   ('밀린 쪽','골드가 다 모인 뒤 풀 때까지 기다린 시간(풀기 평균, 초)',lambda R:mean(flat(R,'ready')),None,lambda R:len(flat(R,'ready'))),
   ('밀린 쪽','골드가 다 모인 뒤 기다린 시간(판당 합, 초)',lambda R:mean([sum(r['ready']) for r in R if r['new'] or not r['rel']]) if any(r['new'] for r in R) else nan,None,lambda R:sum(r['new'] for r in R)),
   ('밀린 쪽','풀기 횟수(두 팀 합, 판당)',lambda R:mean([r['nrel'] for r in R]),None,lambda R:len(R)),
   ('밀린 쪽','버티기 상태로 있던 시간(두 팀 합, 판당 초)',lambda R:mean([r['holdsec'] for r in R]),None,lambda R:len(R)),
   ('밀린 쪽','모으는 동안 쉰 건물 시간(두 팀 합, 판당 건물·초)',lambda R:mean([r['homeidle'] for r in R]),None,lambda R:len(R)),
   ('길이','경기 길이 평균(초)',lambda R:mean([r['dur'] for r in R]),None,lambda R:len(R))]
HM=len(M); HOME45='잃고 45초 이상 남은 것 가운데 45초 안에 다시 지은 비율(%)'
# ── 시작 채굴소 다시 짓기에서 더한 보고 지표(선 없음) ──
homes=lambda R: flat(R,'home'); left=lambda R,one_=False: [h for h in homes(R) if h['left']>=45 and (h['first'] or not one_)]; in45=lambda h: h['re'] is not None and h['re']<=45
M+=[('시작 채굴소','시작 채굴소를 잃은 횟수(두 팀 합, 판당)',lambda R:mean([len(r['home']) for r in R]),None,lambda R:len(R)),
   ('시작 채굴소','시작 채굴소를 잃은 적이 있는 판(%)',lambda R:rate([r['home'] for r in R]),None,lambda R:len(R)),
   ('시작 채굴소','시작 채굴소를 3분 안에 잃은 판(%)',lambda R:rate([r['home3'] for r in R]),None,lambda R:len(R)),
   ('시작 채굴소','잃은 것 가운데 다시 지은 비율(%)',lambda R:rate([h['re'] is not None for h in homes(R)]),None,lambda R:len(homes(R))),
   ('시작 채굴소',HOME45,lambda R:rate([in45(h) for h in left(R)]),None,lambda R:len(left(R))),
   ('시작 채굴소','  그중 그 팀이 처음 잃은 것만(%)',lambda R:rate([in45(h) for h in left(R,True)]),None,lambda R:len(left(R,True))),
   ('시작 채굴소','다시 지을 때까지 걸린 시간(중앙, 초)',lambda R:med([h['re'] for h in homes(R) if h['re'] is not None]),None,lambda R:len([1 for h in homes(R) if h['re'] is not None])),
   ('시작 채굴소','시작 채굴소가 없던 시간(두 팀 합, 판당 초)',lambda R:mean([sum(h['gone'] for h in r['home']) for r in R]),None,lambda R:len(R)),
   ('시작 채굴소','그동안 못 번 골드(두 팀 합, 판당)',lambda R:mean([r['rate']*sum(h['gone'] for h in r['home']) for r in R]),None,lambda R:len(R)),
   ('시작 채굴소','그동안 못 번 골드(잃은 것마다, 중앙)',lambda R:med([r['rate']*h['gone'] for r in R for h in r['home']]),None,lambda R:len(homes(R))),
   ('시작 채굴소','  없던 시간 가운데 땅 조건이 맞았던 시간(판당 초)',lambda R:mean([r['land'][0] for r in R if r['land']]),None,lambda R:len(some(R,'land'))),
   ('시작 채굴소','  없던 시간 가운데 땅과 골드가 다 됐는데 안 지은 시간(판당 초)',lambda R:mean([r['land'][1] for r in R if r['land']]),None,lambda R:len(some(R,'land'))),
   ('시작 채굴소','다시 지은 것이 또 부서진 비율(%)',lambda R:rate([b for _,b in flat(R,'again')]),None,lambda R:len(flat(R,'again'))),
   ('시작 채굴소','다시 지은 것이 또 부서지기까지(부서진 것만, 중앙 초)',lambda R:med([s for s,b in flat(R,'again') if b]),None,lambda R:len([1 for _,b in flat(R,'again') if b])),
   ('시작 채굴소','다시 지은 것이 서 있던 시간(경기 끝까지 남은 것 포함, 중앙 초)',lambda R:med([s for s,_ in flat(R,'again')]),None,lambda R:len(flat(R,'again'))),
   ('시작 채굴소','진 팀이 채굴소 0개로 있던 시간(판당 초)',lambda R:mean(some(R,'zero')),None,lambda R:len(some(R,'zero')))]
for k_ in('적음','같음','많음'): M+=[('기운 때 채굴소',f'밀린 팀의 채굴소가 상대보다 {k_} → 끝내 이김(%)',lambda R,k=k_:rate([w for c,w in some(R,'tm') if c==k]),None,lambda R,k=k_:len([1 for c,_ in some(R,'tm') if c==k]))]
M+=[('쌓인 골드','골드를 1,000 이상 쌓은 적이 있는 진 팀(100판당)',lambda R:100*mean([r['hoard'][0] for r in R if r['hoard']]),None,lambda R:sum(r['hoard'][0] for r in R if r['hoard'])),
   ('쌓인 골드','골드를 1,000 이상 쌓은 적이 있는 이긴 팀(100판당)',lambda R:100*mean([r['hoard'][1] for r in R if r['hoard']]),None,lambda R:sum(r['hoard'][1] for r in R if r['hoard'])),
   ('쌓인 골드','끝날 때 골드 1,000 이상 남긴 진 팀(100판당)',lambda R:100*mean([r['hoard'][2] for r in R if r['hoard']]),None,lambda R:sum(r['hoard'][2] for r in R if r['hoard']))]
for n_ in range(1,7): M+=[('중립 광산',f'중립 광산 {n_}개 맵의 5분 미만(%)',lambda R,n=n_:shorter([r for r in R if r['mines']==n]),None,lambda R,n=n_:sum(r['mines']==n for r in R))]
TB=len(M)
# ── 밀리면 타워를 제대로 짓기에서 더한 보고 지표(선 없음) ──
low=lambda R,f_=False: [r['low'] for r in R if r['low'] and (not f_ or r['dur']<300)]; tot=lambda L,i: sum(x[i] for x in L); new_=lambda R: [r for r in R if r['tnew'] or not r['nt'] and not r['tact']]
M+=[('타워 짓기','지을 칸이 없어 푼 횟수(두 팀 합, 판당)',lambda R:mean([len(r['nt']) for r in R]),None,lambda R:len(R)),
   ('타워 짓기','  그때 타워가 0개인 것(판당)',lambda R:mean([sum(x==0 for x in r['nt']) for r in R]),None,lambda R:len(R)),
   ('타워 짓기','  그때 타워가 2개 이상인 것(판당. 상한 2에서는 바로 버티기라 0)',lambda R:mean([sum(x>=2 for x in r['nt']) for r in R]),None,lambda R:len(R)),
   ('타워 짓기','처음 켠 수비에서 지을 칸이 없어 못 지은 팀(%)',lambda R:rate(flat(R,'first')),None,lambda R:len(flat(R,'first'))),
   ('타워 짓기','5분 미만에 진 팀 가운데 타워를 하나도 못 지은 몫(%)',lambda R:rate(some(R,'fast0')),None,lambda R:len(some(R,'fast0')))]
for n_,f_ in(('진 팀',False),('5분 미만에 진 팀',True)):
    M+=[('타워 짓기',n_+'의 성 90% 아래 뒤: 타워가 0개인 시간 몫(%)',lambda R,f=f_:100*tot(low(R,f),1)/tot(low(R,f),0) if tot(low(R,f),0) else nan,None,lambda R,f=f_:len(low(R,f))),
       ('타워 짓기',n_+'의 성 90% 아래 뒤: 서 있던 타워(시간 평균)',lambda R,f=f_:tot(low(R,f),2)/tot(low(R,f),0) if tot(low(R,f),0) else nan,None,lambda R,f=f_:len(low(R,f))),
       ('타워 짓기',n_+'의 성 90% 아래 뒤: 그동안 지은 타워(판 평균)',lambda R,f=f_:mean([x[3] for x in low(R,f)]),None,lambda R,f=f_:len(low(R,f))),
       ('타워 짓기',n_+'의 성 90% 아래 뒤: 끝날 때까지 걸린 시간(중앙, 초)',lambda R,f=f_:med([float(x[0]) for x in low(R,f)]),None,lambda R,f=f_:len(low(R,f)))]
M+=[('타워 짓기','지은 타워 수(두 팀 합, 판당)',lambda R:mean([sum(r['tbuilt']) for r in R]),None,lambda R:len(R)),
   ('타워 짓기','  그중 밀려서 지은 것(판당)',lambda R:mean([r['tact'] for r in R]),None,lambda R:len(R)),
   ('타워 짓기','  그중 생산 건물 옆 칸에 지은 것(판당)',lambda R:mean([r['tbeside'] for r in new_(R)]) if any(r['tnew'] for r in R) else nan,None,lambda R:sum(r['tnew'] for r in R)),
   ('타워 짓기','  그중 3개째나 4개째로 지은 것(판당)',lambda R:mean([r['traise'] for r in new_(R)]) if any(r['tnew'] for r in R) else nan,None,lambda R:sum(r['tnew'] for r in R)),
   ('타워 짓기','타워에 쓴 골드(두 팀 합, 판당)',lambda R:mean([r['tgold'] for r in R]),None,lambda R:len(R))]
for n_ in range(5): M+=[('타워 짓기',f"성 6칸 안에 동시에 선 타워의 최대가 {n_}개{' 이상' if n_==4 else ''}인 팀(%)",lambda R,n=n_:rate([x==n or n==4 and x>4 for x in flat(R,'tmax')]),None,lambda R:len(flat(R,'tmax')))]
M+=[('타워 짓기','나올 자리가 없어 쉰 건물 시간(두 팀 합, 판당 건물·초)',lambda R:mean([r['space'] for r in R]),None,lambda R:len(R)),
   ('타워 짓기','  옆 칸 타워와 붙은 건물이 그렇게 쉰 시간(판당 초)',lambda R:mean([r['bspace'][0] for r in new_(R)]) if any(r['tnew'] for r in R) else nan,None,lambda R:sum(r['tnew'] for r in R)),
   ('타워 짓기','  옆 칸 타워와 함께 선 시간 가운데 그렇게 쉰 몫(%)',lambda R:100*sum(r['bspace'][0] for r in R)/sum(r['bspace'][1] for r in R) if sum(r['bspace'][1] for r in R) else nan,None,lambda R:sum(r['bspace'][1]>0 for r in R)),
   ('타워 짓기','  지을 칸 없음 가운데 옆 칸은 있던 것(%)',lambda R:rate(flat(R,'ntbeside')),None,lambda R:len(flat(R,'ntbeside')))]
M+=[('타워 짓기','밀려서 지은 타워 가운데 성 옆 칸을 하나도 못 덮는 자리에 선 것(%)',lambda R:rate(flat(R,'cover0')),None,lambda R:len(flat(R,'cover0')))]
TS_=len(M)
# ── 타워 체력 2배 + 종족별 타워 잡는 유닛에서 더한 보고 지표(선 없음) ──
new=lambda R: [r for r in R if r['snew']]; nn=lambda R: len(new(R)); G_='타워 잡기'; sm=lambda R,k,i: sum(r[k][i] for r in new(R)); av=lambda R,f: mean([f(r) for r in new(R)])
M+=[(G_,'타워를 4분 전에 지은 것 가운데 60초 안에 부서진 비율(%)',lambda R:rate(flat(R,'fast60')),None,lambda R:len(flat(R,'fast60'))),
   (G_,'타워가 4분 전에 부서진 것: 처음 맞고 부서질 때까지(중앙, 초)',lambda R:med(flat(R,'fall')),None,lambda R:len(flat(R,'fall'))),
   (G_,'부서진 타워 수(두 팀 합, 판당)',lambda R:av(R,lambda r:r['tlost']),None,nn)]
for u_ in HUNT:
    M+=[(G_,f'부서진 타워 가운데 {KO[u_]}가 때린 것(%)'.replace('곰가','곰이').replace('총병가','총병이'),lambda R,u=u_:100*sum(r['hunt'][u][0] for r in R)/sum(r['tlost'] for r in R) if sum(r['tlost'] for r in R) else nan,None,lambda R:sum(r['tlost'] for r in R)),
       (G_,f'  부서진 타워가 잃은 체력 가운데 {KO[u_]}의 몫(%)',lambda R,u=u_:100*sum(r['hunt'][u][1] for r in R)/sum(r['tdmg'] for r in R) if sum(r['tdmg'] for r in R) else nan,None,lambda R:sum(r['tlost'] for r in R)),
       (G_,f'  {KO[u_]}의 마지막 타격으로 부서진 것(판당)',lambda R,u=u_:av(R,lambda r:r['hunt'][u][2]),None,nn)]
for u_ in('BearGuard','Tank'): M+=[(G_,f'{KO[u_]} 나온 팀의 승률(%)',lambda R,u=u_:100*mean([x for r in R for x in r['has'][u]]),None,lambda R,u=u_:sum(len(r['has'][u]) for r in R))]
M+=[(G_,'나온 곰의 수(판당)',lambda R:mean([r['nbear'] for r in R]),None,lambda R:len(R)),
   (G_,'  그중 타워를 때린 곰(판당)',lambda R:av(R,lambda r:r['bear'][0]),None,lambda R:sm(R,'bear',0)),
   (G_,'  곰이 마지막 타격으로 부순 타워(판당)',lambda R:av(R,lambda r:r['bear'][1]),None,lambda R:int(sm(R,'bear',1))),
   (G_,'  타워에 죽은 곰(판당)',lambda R:av(R,lambda r:r['bear'][2]),None,lambda R:sm(R,'bear',2)),
   (G_,'  곰 혼자 부순 타워: 처음 때리고 부술 때까지(중앙, 초)',lambda R:med([x[0] for x in flat(R,'solo')]),None,lambda R:len(flat(R,'solo'))),
   (G_,'  곰 혼자 부순 타워: 그동안 그 타워에 맞은 수(평균)',lambda R:mean([x[1] for x in flat(R,'solo')]),None,lambda R:len(flat(R,'solo'))),
   (G_,'3단계가 나온 판의 비율(%)',lambda R:rate([r['t3'] for r in R]),None,lambda R:len(R)),
   (G_,'  3단계가 나온 판의 12분 강제 판정(%)',lambda R:rate([r['forced'] for r in R if r['t3']]),None,lambda R:sum(r['t3'] for r in R)),
   (G_,'  3단계가 안 나온 판의 12분 강제 판정(%)',lambda R:rate([r['forced'] for r in R if not r['t3']]),None,lambda R:sum(not r['t3'] for r in R))]
for c_ in('Human','Spirit','Transcendence'): M+=[('종족 승률',f'{c_} 의 승률(%)',lambda R,c=c_:100*mean([r['race'][c] for r in R if c in r['race']]),None,lambda R,c=c_:sum(c in r['race'] for r in R))]
for c_ in('Human-MassRush','Human-RangedFire','Human-SiegeTech','Human-TowerEconomy','Spirit-ElementalRush','Spirit-TowerElite','Spirit-AreaAttrition','Spirit-Expansion','Trans-MobilityAssassin','Trans-RegenHold','Trans-RangedHarass','Trans-ForestExpansion'):
    M+=[('전략 승률',f'{c_} 전략의 승률(%)',lambda R,c=c_:100*mean([x for r in R for n,x in r['win'] if n==c]),None,lambda R,c=c_:sum(n==c for r in R for n,_ in r['win']))]
# ── 타워 체력 2100 + 앞에서 맞아 주는 곰에서 더한 보고 지표(선 없음) ──
bn=lambda R: [r for r in R if r['bnew']]; B_='앞에서 맞는 곰'; ws=lambda R,i: sum(r['with'][i] for r in R); per=lambda R,i,j: 100*ws(R,i)/ws(R,j) if ws(R,j) else nan; bk=lambda R: len(bn(R))
M+=[('초반 타워','타워를 4분 전에 지은 것 가운데 4분 전에 부서진 비율(%)',lambda R:rate(flat(R,'fell4')),None,lambda R:len(flat(R,'fell4'))),
   (B_,'타워가 곰을 쏜 판 수',lambda R:float(sum(r['atbear']>0 for r in bn(R))) if bk(R) else nan,None,bk),
   (B_,'타워가 곰을 쏜 발(판당)',lambda R:mean([r['atbear'] for r in bn(R)]),None,lambda R:int(sum(r['atbear'] for r in R))),
   (B_,'곰이 대신 맞은 발(판당)',lambda R:mean([sum(r['swap'].values()) for r in bn(R)]),None,lambda R:sum(sum(r['swap'].values()) for r in R)),
   (B_,'타워 하나가 곰과 다른 유닛을 함께 쏠 수 있던 시간(판당 초)',lambda R:mean([r['with'][0] for r in bn(R)]),None,bk),
   (B_,'  그동안 다른 유닛이 그 타워에 맞은 발(100초당)',lambda R:per(R,1,0),None,lambda R:int(ws(R,1))),
   (B_,'  그동안 다른 유닛이 그 타워에 죽은 수(100초당)',lambda R:per(R,2,0),None,lambda R:int(ws(R,2))),
   (B_,'타워 앞에 곰 없이 다른 유닛만 있던 시간: 맞은 발(100초당)',lambda R:per(R,4,3),None,lambda R:int(ws(R,4))),
   (B_,'타워 앞에 곰 없이 다른 유닛만 있던 시간: 죽은 수(100초당)',lambda R:per(R,5,3),None,lambda R:int(ws(R,5))),
   (B_,'죽은 곰이 산 시간(중앙, 초)',lambda R:med([t for t,x in flat(R,'blife') if x]),None,lambda R:sum(x for _,x in flat(R,'blife'))),
   (B_,'곰이 산 시간(끝까지 산 것은 끝까지로, 중앙, 초)',lambda R:med([t for t,_ in flat(R,'blife')]),None,lambda R:len(flat(R,'blife'))),
   (B_,'타워 앞에 선 곰이 타워 앞에 있던 시간(중앙, 초)',lambda R:med([t for t,_ in flat(R,'brange')]),None,lambda R:len(flat(R,'brange'))),
   (B_,'타워 앞에 선 곰이 타워에 맞은 발(평균)',lambda R:mean([n for _,n in flat(R,'brange')]),None,lambda R:len(flat(R,'brange'))),
   (B_,'곰이 나온 뒤 그 팀이 부순 타워(곰이 나온 팀마다)',lambda R:mean(flat(R,'bfell')),None,lambda R:len(flat(R,'bfell'))),
   (B_,'곰 전략이 든 판의 초월 승률(%)',lambda R:100*mean(flat(R,'bplan')),None,lambda R:len(flat(R,'bplan')))]
for c_ in('Human','Spirit','Transcendence'): M+=[('후반 타워, 종족별',f'3단계를 만난 앞선 타워가 끝까지 부서진 비율: {c_} 가 공격(%)',lambda R,c=c_:rate([a for a,x in flat(R,'laterace') if x==c]),None,lambda R,c=c_:sum(x==c for _,x in flat(R,'laterace')))]
PAIR=(('H15','K15'),('H15','G15'),('H15','W15'),('B15','H15'),('F15','N15'),('M10','M15'),('M15','M20'),('M20','M25'),('M10','M20'),('M10','M25'),('L15','M15'))
f1=lambda v,d=1: '-' if v!=v else f'{v:.{d}f}'
def strat(R):
    q=defaultdict(list)
    for r in R:
        for n,x in r['win']: q[n].append(x)
    return q
def boot(X,Y,f,n=4000):
    """같은 경기끼리 짝지은 차이(Y - X)와 경기를 짝째 다시 뽑았을 때의 95% 폭. X · Y = {경기: 한 판의 값}"""
    K=sorted(set(X)&set(Y)); rnd=random.Random(7); d=[]
    for _ in range(n):
        k=rnd.choices(K,k=len(K)); a,b=f([X[i] for i in k]),f([Y[i] for i in k])
        if a==a and b==b: d.append(b-a)
    d.sort(); a,b=f([X[i] for i in K]),f([Y[i] for i in K])
    return (b-a,d[int(.025*len(d))],d[int(.975*len(d))-1],len(K)) if d else (nan,nan,nan,len(K))
def show(A,out=print):
    """A = {팔: {경기: 한 판의 값}}"""
    P=list(A); R={p:list(A[p].values()) for p in P}; out('판 수 '+' · '.join(f'{p} {len(R[p])}' for p in P)); V={}
    for grp,name,f,ok,n in M:
        c=[]
        for p in P:
            x=V[name,p]=f(R[p]); k=n(R[p]); mark='' if ok is None or x!=x else ' 미룸(30개 미만)' if name.startswith('3단계를') and ':' not in name and k<30 else ' 통과' if ok(x) else ' 어김'
            c.append(f'{p} {f1(x)} [{k}]{mark}')
        out(f'[{grp}] {name} | '+' | '.join(c))
    for s in('Spirit-TowerElite','Human-TowerEconomy'):
        q={p:strat(R[p]).get(s,[]) for p in P}; out(f'[참고] 타워 전략 승률 {s} | '+' | '.join(f"{p} {f1(100*mean(q[p]),0)}% [{len(q[p])}]" for p in P))
    release(A,out); blocks(A,out); mines(A,out)
    for a,b in PAIR:
        if a in A and b in A:
            out(f'── {b} - {a}: 같은 경기끼리의 차이 [우연의 95% 폭]')
            rows=[]
            for grp,name,f,_,_n in M:
                if name.startswith(LOSE):      # 두 팔 모두 처음 밀린 팀이 있고 4분까지 간 짝만
                    ok={k for k in A[a] if k in A[b] and A[a][k]['lose4'] and A[b][k]['lose4']}; rows.append((name,f,{k:A[a][k] for k in ok},{k:A[b][k] for k in ok})); continue
                rows.append((name,f,A[a],A[b])); h=name.split('분 ')[0]
                if h in('4','7','10'): ok={k for k in A[a] if k in A[b] and min(A[a][k]['dur'],A[b][k]['dur'])>=60*int(h)}; rows.append((f'  두 판 모두 {h}분까지 간 짝만',f,{k:A[a][k] for k in ok},{k:A[b][k] for k in ok}))
            for name,f,XA,XB in rows:
                d,lo,hi,n=boot(XA,XB,f) if XA else (nan,nan,nan,0); out(f"   {name}: {d:+.1f} [{lo:+.1f} ~ {hi:+.1f}] {'폭 밖' if lo>0 or hi<0 else '우연과 가를 수 없음'} ({n}짝)" if d==d else f'   {name}: 자료 없음 ({n}짝)')
    for a,b in PAIR:      # 어느 한쪽이라도 시작 채굴소를 3분 안에 잃은 판이 있는 짝만. 결과를 보고 고른 판이라 참고만 한다
        if a in A and b in A:
            ok=sorted(k for k in A[a] if k in A[b] and (A[a][k]['home3'] or A[b][k]['home3'])); XA,XB=({k:A[p][k] for k in ok} for p in(a,b)); out(f'◆ {b} - {a}, 두 판 가운데 하나라도 시작 채굴소를 3분 안에 잃은 짝 {len(ok)}개만(고른 판이라 참고만)')
            for grp,name,f,_,_n in M[:N]+M[HM:] if ok else []:
                d,lo,hi,n=boot(XA,XB,f); x,y=(f(list(z.values())) for z in(XA,XB)); out(f"   {name}: {a} {f1(x)} · {b} {f1(y)} · "+(f"{d:+.1f} [{lo:+.1f} ~ {hi:+.1f}] {'폭 밖' if lo>0 or hi<0 else '우연과 가를 수 없음'}" if d==d else '차이 자료 없음'))
    return V
q3=lambda v,d=0: '-' if not v else f"{f1(sc.pct(v,.25),d)} / {f1(med(v),d)} / {f1(sc.pct(v,.75),d)}"
def release(A,out=print):
    """행동이 말이 되게 움직였나. 승패는 보지 않는다"""
    for p in A:
        R=list(A[p].values()); H=flat(R,'H'); on=[d for k,d in H if k=='On']; hold=[d for k,d in H if k=='Hold']; rel=flat(R,'rel'); T_=[d for d in rel if d['From']=='Tower']; W=[d for d in rel if d['From']=='Hold']
        out(f"[행동] {p}: 켜짐 {len(on)}번(판당 {f1(len(on)/max(1,len(R)))}, 바로 버티기 {sum(d['To']=='Hold' for d in on)}) → 타워 지음 {len(hold)}(지을 때까지 초 {q3([d['TowerSec'] for d in hold])}) → 풀기 {len(rel)} · 켠 채 경기 끝 {sum(k=='Close' for k,_ in H)}")
        out(f"   까닭: 타워 상태에서 {dict(Counter(d['Reason'] for d in T_).most_common())} · 버티기에서 {dict(Counter(d['Reason'] for d in W).most_common())}")
        out(f"   묶음 크기 {dict(sorted(Counter(int(d['Put']) for d in rel).items()))} · 까닭별 평균 "+' '.join(f"{r}:{f1(mean([d['Put'] for d in rel if d['Reason']==r]))}" for r in sorted({d['Reason'] for d in rel}))+f" · 한꺼번에 낸 골드(하위25/중앙/상위25) {q3([d['Spent'] for d in rel])} · 풀기 전 골드 {q3([float(d['Gold'].split('->')[0]) for d in rel])}")
        e=[d for d in W if d['Reason']=='Gold' and d['EmptyLines']<d['Lines']]; z=[d['ReadySec'] for d in W if 'ReadySec' in d]; ref=Counter(x.split(':')[2] for d in rel if d.get('Refused','-')!='-' for x in d['Refused'].split(','))
        if p in NEW: out(f"   Gold 풀기 {sum(d['Reason']=='Gold' for d in W)}번 가운데 일찍 {len(e)}번(넣은 수 {dict(sorted(Counter(int(d['Put']) for d in e).items()))}) · 골드가 다 모인 뒤 풀 때까지 초 {q3(z,2)} 최대 {f1(max(z,default=0),3)} · 거절 {dict(ref)}")
        out(f"   버틴 초 {q3([d['HoldSec'] for d in W],1)} · 풀 때 못 채운 칸이 있던 풀기 {sum(d['Put']<d['Want'] for d in rel)} · 풀 때 생산 건물 {f1(mean([d['Barracks'] for d in rel]))}채 가운데 빈 칸 있는 것 {f1(mean([d['OpenLines'] for d in rel]))}채")
def bundle(A,out=print):
    """고친 뒤의 점검 통과선(첫 경기 전에 고정). 0 ~ 1기 비율은 수입 0 · 생산 건물 0 으로 푼 것을 뺀다"""
    H=[x for g in A.values() for r in g.values() for x in r['H']]; rel=[d for k,d in H if k=='Release']; v=[d['Put'] for d in rel]; s=[d['Put']<=1 for d in rel if d['Reason'] not in('NoIncome','NoBarracks')]
    z=Counter(d['Reason'] for d in rel if d['Put']==0); bad={k:n for k,n in z.items() if k not in('NoIncome','NoBarracks','Enemy3','Time45')}; ok=[med(v)>=3,rate(s)<=25,not bad]
    out(f"묶음 크기 중앙 {f1(med(v))}(3 이상) {'통과' if ok[0] else '어김'} · 0 ~ 1기 풀기 {f1(rate(s),0)}% [{len(s)}](25 이하) {'통과' if ok[1] else '어김'} · 0기 풀기의 까닭 {dict(z)} {'통과' if ok[2] else '어김'}")
    a,b=sum(k=='Spot' for k,_ in H),sum(k=='SpotNone' for k,_ in H); out(f"빈 곳 고르기 {a}/{a+b}(절반 이상이면 충족, 아니어도 막지 않음) {'충족' if a+b and 2*a>=a+b else '못 미침'}"); return all(ok)
BL=dict(Hold='밀려서 모으는 중',Behind='유닛 2기 이상 밀림',Lines='줄이 안 참',Recovery='재건 · 복구',Gap='3초 간격',Cap='상한 8채',Gold='골드 모자람',Tile='자리 없음',Steady='3초 확인 중')
def blocks(A,out=print):
    """더 짓기가 막혀 있던 까닭(살펴본 시간의 %), 위에서부터 먼저 걸린 것 하나에만 셈"""
    for p in A:
        R=list(A[p].values()); z=flat(R,'block'); w=sum(d['Watch'] for d in z)
        if not w: continue
        share_=rate([sum(r['built']) for r in R]); T_=[t for r in R for t,_,_ in r['builds']]; F_=[min(t for t,_,_ in r['builds']) for r in R if r['builds']]
        out(f"[더 짓기] {p}: 지은 판 {share_:.0f}%{' → 효과를 잴 수 없었다(30% 미만)' if share_<30 else ''} · 지음 {sum(sum(r['built']) for r in R)} · 올림 {sum(r['up'] for r in R)} · 지은 시각(하위25/중앙/상위25) {q3(T_)} · 판의 첫 건설 {q3(F_)}")
        out('   막힌 까닭(살펴본 시간의 %): '+' · '.join(f"{n} {100*sum(d[k] for d in z)/w:.1f}" for k,n in BL.items())+f" · 줄이 안 찼지만 골드는 충분했던 시간 {100*sum(d['LinesRich'] for d in z)/w:.1f} · 상한에 걸린 팀 {rate([d['Cap']>0 for d in z]):.0f}%, 팀당 {mean([d['Cap'] for d in z]):.1f}초")
def mines(A,out=print):
    """광산 1~2 · 3~4 · 5~6 개 맵으로 나눈 표"""
    by=lambda R,lo:[r for r in R if lo<=r['mines']<=lo+1]; pick=[('생산 건물 수 4 / 7 / 10분(팀 평균)',lambda R:' / '.join(f1(mean(at(R,'bar',t))) for t in TS)),('유닛 4 / 7분(팀 평균)',lambda R:' / '.join(f1(mean(at(R,'unit',t))) for t in TS[:2])),
        ('남은 골드 4 / 7 / 10분(팀 중앙)',lambda R:' / '.join(f1(med(at(R,'gold',t)),0) for t in TS)),('길이 중앙(초) · 7분까지 간 판',lambda R:f"{f1(med([r['dur'] for r in R]),0)} · {sum(r['dur']>=420 for r in R)}"),('추가 건물 판당',lambda R:f1(mean([sum(r['built']) for r in R]))),
        ('4분에 채굴소를 더 가진 쪽이 이김(%)',lambda R:f"{f1(100*mean(some(R,'more')),0)} [{len(some(R,'more'))}]")]
    for lo in(1,3,5):
        for n,f in pick: out(f'[광산 {lo}~{lo+1}개] {n} | '+' | '.join(f"{p} {f(by(A[p].values(),lo))} ({len(by(A[p].values(),lo))}판)" for p in A))
def builds(A,out=print):
    """점검용: 판마다 더 지은 시각과 그때의 값, 막힌 까닭"""
    for p in A:
        for k,r in A[p].items():
            out(f"{p} {k} 광산 {r['mines']} {r['dur']:.0f}초 배속 {r['speed']:.2f}: 지음 {sum(r['built'])} 올림 {r['up']} 그 유닛 {r['xunits']:.0f}/{r['units']} 화면 최대 {r['max']} 싸움 {r['fight']}")
            for t,c,d in r['builds']: out(f"     {t:.0f}초 {c} {d['Type']} 줄 {d['Line']:.0f}(원본 {d['Source']:.0f}) 골드 {d['Gold']} 기준 {d['Need']:.0f}(건물 {d['Cost']:.0f} 유닛 {d['Unit']:.0f} 전략 {d['Step']:.0f} 채굴소 {d['Mine']:.0f} 남길 묶음 {d.get('Reserve',0):.0f}) {d['State']} 성에서 {d['Dist']:.0f}칸 유닛 {d['Allies']:.0f}:{d['Enemies']:.0f} 건물 {d['Barracks']:.0f}채 채굴소 {d['Mines']:.0f}")
            for d in r['block']: out(f"     막힘 {d['Team']}: "+' '.join(f"{n} {d[x]:.0f}" for x,n in BL.items() if d[x])+f" / {d['Watch']:.0f}초, 줄 안 찼지만 골드 충분 {d['LinesRich']:.0f}")
def read(roots):
    A=defaultdict(dict)
    for r in roots:
        for f in sorted(glob.glob(r+'/final/*.done')):
            n=os.path.basename(f)[:-5]; p=n.split('-')[0]
            for g in load(r,n): assert g['m']['matchKey'] not in A[p]; A[p][g['m']['matchKey']]=one(g,p)
    return {p:A[p] for p in sorted(A,key=lambda p:(ARMS.index(p) if p in ARMS else 9,p))}
def stop(A):
    """팔별 멈춤 조건. ({걸린 팔: 까닭}, 한 줄 글자)"""
    o=[];hit={}
    for p,g in A.items():
        n=len(g)
        if n<24: o.append(f'{p} {n}판(아직)'); continue
        a,b=rate([r['forced'] for r in g.values()]),rate([r['stall']>90 for r in g.values()])
        if a>=50 or b>=25: hit[p]=f'{n}판에서 강제 {a:.0f}% · 90초 멈춤 {b:.0f}%'
        o.append(f'{p} {n}판 '+('걸림' if p in hit else '이상 없음'))
    return hit,' · '.join(o) or '완주한 묶음 없음'
def exist(A,out=print):
    """점검용 존재 확인: 켠 팔(K15)에서 배수와 표적 규칙이 저마다 1번 이상 실제로 찍혔나. 타워 체력은 검사기가 타워마다 본다. 횟수 · 효과에는 선이 없다"""
    c=Counter()
    for p in A:
        if p in BEAR:
            for r in A[p].values(): c+=r['mult']
    u=[('곰이 받은 '+n,('In',w,True)) for n,w in(('즉발 타워 0.7 × 0.5배','Tower'),('타워 포탄 0.7 × 0.5배','TowerShell'),('직접 타격 0.7배','Direct'),('투사체 0.7배','Projectile'))]; more=[('곰이 받은 '+n,('In',w,True)) for n,w in(('휩쓸기','Sweep'),('파도','Wave'),('스플래시','Splash'),('스킬','Skill'),('지속 피해','DoT'))]
    W=[('전차 → 타워 4배',('Tank',True,4.)),('인페르노 → 타워 2배',('InfernoSpirit',True,2.)),('저격총병 → 타워 2배',('Sniper',True,2.)),('곰 → 타워 3배',('BearGuard',True,3.)),('포격수레 → 타워 2배',('CannonCart',True,2.)),('전차 → 다른 건물 2배',('Tank',False,2.)),('인페르노 → 다른 건물 1배',('InfernoSpirit',False,1.)),('저격총병 → 다른 건물 1배',('Sniper',False,1.)),('곰 → 다른 건물 1배',('BearGuard',False,1.)),*u,('타워가 곰을 쏨','AtBear'),('곰이 대신 맞음','Swap')]
    ok=all(c[k] for _,k in W); out('존재 확인: '+' · '.join(f'{n} {c[k]:g}번' for n,k in W)+(' → 확인됨' if ok else ' → 안 나온 것: '+', '.join(n for n,k in W if not c[k]))); out('   막지 않는 것(경로마다 0.7배): '+' · '.join(f'{n} {c[k]:g}번' for n,k in more)); return ok
EARLY5=('처음 밀린 팀이 끝내 이김(%)','30초 이상 되찾음(%)','5분 미만(%)','타워를 4분 전에 지은 것 가운데 60초 안에 부서진 비율(%)','타워를 4분 전에 지은 것 가운데 4분 전에 부서진 비율(%)')
def early(N_,O_,out=print,n=4000):
    """초반 지표 다섯을 회차마다, 그리고 합쳐서. N_ · O_ = read() 의 결과(이번 H15 · K15, 지난 H15 · G15).
    두 회차의 판을 섞지 않는다: 차이는 늘 같은 회차의 같은 경기끼리 내고, 합친 값은 두 회차의 차이를 짝의 수로 무게 매겨 평균한 것이다. 폭도 회차 안에서만 짝째 다시 뽑아 같은 식으로 합친다"""
    D={}; Z=[('이번(K15 - H15)',N_['H15'],N_['K15']),('지난(G15 - H15)',O_['H15'],O_['G15'])]; Z=[(t,[(A[k],B[k]) for k in sorted(set(A)&set(B))]) for t,A,B in Z]; W=sum(len(P) for _,P in Z)
    for name in EARLY5:
        f=next(m[2] for m in M if m[1]==name); rnd=random.Random(11); dif=lambda P: f([b for _,b in P])-f([a for a,_ in P]); one_=[[] for _ in Z]; all_=[]
        for _ in range(n):
            d=[dif(rnd.choices(P,k=len(P))) for _,P in Z]
            for q,x in zip(one_,d): x==x and q.append(x)
            if all(x==x for x in d): all_.append(sum(x*len(P) for x,(_,P) in zip(d,Z))/W)
        ci=lambda q: (sorted(q)[int(.025*len(q))],sorted(q)[int(.975*len(q))-1]) if q else (nan,nan); say=lambda t,d,q,k: out(f"   {t}: {d:+.1f} [{ci(q)[0]:+.1f} ~ {ci(q)[1]:+.1f}] {'폭 밖' if ci(q)[0]>0 or ci(q)[1]<0 else '우연과 가를 수 없음'} ({k}짝)")
        out(f'[초반, 회차별과 합침] {name}'); d=[dif(P) for _,P in Z]
        for (t,P),x,q in zip(Z,d,one_): say(f"{t} {f1(f([a for a,_ in P]))} → {f1(f([b for _,b in P]))}",x,q,len(P))
        D[name]=sum(x*len(P) for x,(_,P) in zip(d,Z))/W; say('합침',D[name],all_,W)
    return D
def test():
    L_=dict(Team='Blue'); st_=lambda rows:[dict(T=float(t),BlueUnits=b,RedUnits=r,BlueTiles=x,RedTiles=10,BlueHp=h,RedHp=9) for t,b,r,x,h in rows]
    def fake(k,rows,w,units,deaths,samples,end='CastleDestroyed',H=(),idle=()):
        return dict(m=dict(matchKey=k,winner=w,endReason=end,durationGameSec=float(rows[-1][0]),neutralMineCount=2,blueScenario='Human-TowerEconomy',redScenario='Spirit-TowerElite',blueRace='Human',redRace='Spirit',producedByTypeBlue=dict(a=1,b=1,c=1),producedByTypeRed=dict(a=1),samples=[dict(t=240,unitsBlue=9,unitsRed=11)],durationRealSec=float(rows[-1][0])/8),
            u=dict(units=units,deaths=deaths,samples=samples,castles=[0,300]),F=dict(State=st_(rows),Gold=[dict(T=240.,Team=c,Gold=v) for c,v in(('Blue',100.),('Red',300.))],Alive=[dict(T=240.,Team='Blue',Towers=1,Barracks=4.,Mines=3.),dict(T=240.,Team='Red',Towers=0,Barracks=2.,Mines=2.),dict(T=250.,Last=1.,Team='Red',Towers=0,Barracks=9.,Mines=9.)],Idle=list(idle)),S=[],H=list(H))
    un=[[i,'B' if i<7 else 'R','Sniper' if i==13 else 'X',0,30.,0,1] for i in range(14)]
    I=dict(T=300.,Sec=60.,BuildingSec=100.,Busy=50.,Hold=20.,Gold=8.,Pop=0.,Space=2.,Ai=20.,NoLine=0.,PopCap=0.)
    rel=dict(Team='Blue',T=40.,From='Hold',Reason='Gold',Batch=1.,Put=2.,Want=2.,Spent=80.,Gold='90->10',TowerSec=5.,HoldSec=10.,Barracks=1.,OpenLines=1.,Lines=1.,EmptyLines=1.,IdleSec=3.,ReadySec=.2,Refused='-')
    a=fake('a',[(t,2 if t<80 else 5 if t<100 else 9,8,10+(t//10)%2*9,9) for t in range(20,250,10)],'Blue',un,[[40.,0,1],[150.,1,1]],[[t,[[i,0 if i<13 else 3] for i in range(14)]] for t in range(0,250,2)],
        H=[('On',dict(Team='Blue',To='Tower')),('Hold',dict(TowerSec=5.)),('Release',rel),('Out',dict(Id=0.,Batch=1.)),('Out',dict(Id=1.,Batch=1.)),('Out',dict(Id=2.,Batch=0.)),('Lost',dict(Team='Blue',T=200.,LiveSec=230.,Dist=1.,Tile=0.,KillGold=131.)),('Alive',dict(Team='Blue',T=240.,LiveSec=235.,Dist=1.,Tile=600.,KillGold=130.)),('Mine',dict(What='Lost'))],idle=[I])
    x=one(a,'A2'); assert x['tilt']==(20.,'Blue') and x['back'] and x['turn'] and x['both6']==100 and x['young']==[True,False] and x['early']==[True,False] and x['late']==[(True,1)] and x['mlost']==1 and x['hold']==15 and x['after'][0][:4]==(7,7,7,7) and x['kinds']==[True,False] and x['a4']==[9,11],x
    assert one(a,'A1')['early']==[False,False]
    b=fake('b',[(t,5,5,10,9) for t in range(0,110,10)],'Draw',un,[],[[0,[]]],'ForcedTiles',idle=[I]); y=one(b,'A2'); assert y['tilt'] is None and y['stall']==100 and y['forced'] and y['both6']==0,y
    v=lambda n,R: next(f(R) for _,m,f,*_ in M if n in m); assert abs(v('골드 부족',[x,y])-10)<1e-9 and abs(v('(4 ~ 10분',[x])-37.5)<1e-9 and abs(v('쉰 건물 시간',[x])-20)<1e-9 and v('0.8배',[x])==100 and v('15초 안에',[x])==50
    A={p:{'a':x,'b':y} for p in ARMS}; Z=[]; show(A,Z.append); assert sum(l.startswith('── ') for l in Z)==len(PAIR) and any('되찾음' in l and '100.0' in l for l in Z) and boot(A['M10'],A['M15'],M[0][2])[:3]==(0,0,0)
    c={str(i):dict(x,both6=x['both6']+20+i%3) for i in range(30)}; F=next(m[2] for m in M if '6기' in m[1]); d=boot({str(i):x for i in range(30)},c,F); assert abs(d[0]-21)<1e-9 and 20<d[1]<d[0]<d[2]<22
    ok={str(i):x for i in range(24)}; no={str(i):y if i<6 else x for i in range(24)}; assert not stop({'A1':ok,'A2':ok})[0] and list(stop({'A1':ok,'A2':no})[0])==['A2'] and not stop({'A2':dict(list(no.items())[:23])})[0]
    f=dict(y,stall=0); assert not stop({'A1':{str(i):f if i<11 else x for i in range(24)}})[0] and stop({'A1':{str(i):f if i<12 else x for i in range(24)}})[0]
    # 더한 지표: 건물 4 · 2채, 골드 100 · 300, 채굴소 많은 Blue 가 이김, 배속 8
    assert v('4분 생산 건물 수',[x])==3 and v('4분 남은 골드',[x])==200 and v('더 가진 쪽',[x])==100 and v('더 가진 쪽',[dict(x,more=0.),x])==50 and v('배속의 최저',[x])==8 and x['max']==14 and x['fight'] is None
    e=[('Build',dict(Team='Blue',T=130.,Line=100.,State='Normal',Enemies=9.,Allies=7.)),('Upgrade',dict(Team='Blue',T=150.,Line=100.,State='Normal',Enemies=8.,Allies=7.)),('Lost',dict(Team='Blue',Line=100.,Units=2.)),('Alive',dict(Team='Blue',Line=101.,Units=1.))]+[('Block',dict(dict.fromkeys(BL,0.),Team=c,Watch=100.,Cap=n,LinesRich=0.)) for c,n in(('Blue',30.),('Red',0.))]
    u2=[[i,'B' if i<40 else 'R','X',0,30.,0,1] for i in range(70)]; far=[[i,0 if i<40 else (4 if i<50 else 300)] for i in range(70)]      # 칸 0 의 40기, 4칸 떨어진 10기, 먼 20기 → 싸움 50
    c=dict(fake('c',[(t,5,5,10,9) for t in range(0,440,10)],'Red',u2,[],[[418,[[i,0] for i in range(70)]],[420,far],[422,far[:10]+far[40:]]],idle=[I]),E=e); z=one(c,'M20')
    assert z['fight']==50 and z['max']==70 and z['over60']==4 and z['built']==[1,0] and z['up']==1 and z['xunits']==3 and z['units']==70 and z['more']==0.,z
    assert v('추가 건물을 지은 팀',[z])==50 and v('지은 판',[z,x])==50 and abs(v('유닛의 몫',[z])-300/70)<1e-9 and v('60기를 넘은 시간',[z,x])==2 and v('큰 싸움',[z,x])==50 and v('모든 판',[z,x])==70
    # 밀린 쪽 지표: 처음 밀린 Blue 의 4분 = 건물 4 · 골드 100 · 유닛 9, c 판의 밀리는 동안 지은 것 1(2기 차이), 그 건물의 유닛 2기, 올린 것은 1기 차이라 안 셈
    assert x['lose4']==(4.,100.,9) and v(LOSE+'유닛',[x,z])==9 and v(LOSE+'생산',[x])==4 and v(LOSE+'남은',[x])==100 and z['lose4'] is None
    assert z['press']==[('Build',True,False,False)] and z['punits']==2 and v('짓거나 올린 적',[z,x])==50 and v('뽑은 유닛(판당)',[z])==2 and v('일찍 푼 풀기(판당)',[x])==0 and v('풀기 평균',[x])==.2 and v('버티기 상태로',[x])==10 and v('모으는 동안 쉰',[x])==3
    a['H'][2]=('Release',dict(rel,EmptyLines=0.)); y2=one(a,'N15'); assert y2['early_rel']==[2.] and v('넣은 유닛 수',[y2])==2 
    Z=[]; show({'F15':{'a':x,'c':z},'N15':{'a':x,'c':z}},Z.append); assert any(LOSE+'유닛' in l and '(1짝)' in l for l in Z),Z[-30:]
    Z=[]; blocks({'M20':{'c':z}},Z.append); assert '상한 8채 15.0' in Z[1] and '상한에 걸린 팀 50%' in Z[1],Z
    # 시작 채굴소: Blue 가 100초에 잃고(칸 5) 120초에 다시 지어 150초에 또 잃고 끝까지 없음, Red 는 확장(칸 9)만 짓고 잃음. 120초에 Blue 가 기움(채굴소 수 1 : 2 → 적음)
    mi=lambda T,t,w,i: ('Mine',dict(T=float(T),Team=t,What=w,Tile=float(i))); H_=[mi(50,'Red','Built',9),mi(100,'Blue','Lost',5),mi(120,'Blue','Built',5),mi(150,'Blue','Lost',5),mi(200,'Red','Lost',9)]
    h=fake('h',[(t,2 if t>=120 else 9,9,10,9) for t in range(0,310,10)],'Red',un,[],[[0,[]]],H=H_,idle=[I]); h['Z']=[('End',dict(Team='Blue',ByHome=1.,LandSec=30.,PaySec=12.)),('End',dict(Team='Red',ByHome=0.,LandSec=0.,PaySec=0.))]; h['F']['Gold'].append(dict(T=300.,Team='Blue',Gold=1000.,Last=1.)); h['m'].update(finalGoldBlue=1000,finalGoldRed=5)
    k=one(h,'H15'); assert [(d['re'],d['gone'],d['left']) for d in k['home']]==[(20.,20.,200.),(None,150.,150.)] and k['again']==[(30.,True)] and k['home3'] and k['zero']==170 and k['hoard']==(1,0,1) and k['tm']==('적음',False) and k['land']==(30.,12.),k['home']
    assert v('잃은 횟수',[k,x])==1 and v('다시 지은 비율(%)',[k])==50 and v('45초 안에',[k])==50 and v('걸린 시간',[k])==20 and v('없던 시간(',[k,x])==85 and v('못 번 골드(두',[k])==170*15 and v('못 번 골드(잃은',[k])==85*15 and v('안 지은 시간',[k,x])==12 and v('또 부서지기까지',[k])==30 and v('0개로 있던',[k])==170 and v('적음 →',[k])==0 and v('쌓은 적이 있는 진',[k])==100 and v('2개 맵의',[k,x])==50
    assert x['home']==[] and not x['home3']
    Z=[]; show({'B15':{'a':x,'h':x},'H15':{'a':x,'h':k}},Z.append); assert any(l.startswith('◆ H15 - B15') and '짝 1개만' in l for l in Z),Z[-60:]
    # 타워 짓기: 진 Blue 가 두 번 켬(첫 번째는 지을 칸 없음). 타워 1(100초, 100초 동안) · 2(150초, 끝까지) · 3(160초, 끝까지, 옆 칸) · 전략 타워(170초, 성에서 9칸). 성은 180초부터 90% 아래, 끝 300초
    H_=[('On',dict(Team='Blue',T=50.,To='Tower')),('NoTile',dict(Team='Blue',T=50.,Beside=2.)),('Release',dict(rel,T=50.,From='Tower',Reason='NoTile',Towers=0.,Put=0.)),('On',dict(Team='Blue',T=100.,To='Tower')),('Release',dict(rel,T=290.,From='Tower',Reason='NoTile',Towers=2.,Put=0.)),('NoTile',dict(Team='Blue',T=290.,Beside=0.))]
    H_+=[('Built',dict(Team='Blue',Id=float(i),T=t,Dist=e_,By=b_)) for i,t,e_,b_ in((1,100.,1.,'Action'),(2,150.,2.,'Action'),(3,160.,1.,'Action'),(4,170.,9.,'Strategy'))]+[('Paid',dict(Team='Blue',Pick=a_,Towers=b_)) for a_,b_ in(('Normal','0->1'),('Normal','1->2'),('Beside','2->3'))]
    H_+=[('Lost',dict(Team='Blue',Id=1.,T=200.,LiveSec=100.,Dist=9.,KillGold=0.))]+[('Alive',dict(Team='Blue',Id=float(i),T=300.,LiveSec=300.-t,Dist=9.,KillGold=0.)) for i,t in((2,150.),(3,160.),(4,170.))]+[('BesideEnd',dict(Ids='T3',LiveSec=140.,SpaceSec=7.))]
    g_=fake('t',[(t,9,9,10,48000 if t<180 else 9) for t in range(0,310,10)],'Red',un,[],[[0,[]]],H=H_,idle=[I]); w_=one(g_,'W15')
    assert w_['nt']==[0.,2.] and w_['first']==[True] and w_['tbuilt']==[4,0] and w_['tact']==3 and w_['tgold']==4*130 and w_['tmax']==[3,0] and w_['fast0'] is None and w_['low']==(120,0,20*4+100*3,0) and w_['tbeside']==1 and w_['traise']==1 and w_['bspace']==(7.,140.) and w_['space']==2,(w_['low'],w_['tmax'],w_['first'],w_['tgold'])
    g_['m']['durationGameSec']=280.; g_['H']=[a_ for a_ in H_ if a_[0] not in('Built','Paid','BesideEnd')]; v_=one(g_,'W15'); assert v_['fast0'] is True and v_['low']==(100,100,0,0) and v_['tmax']==[0,0]
    assert v('5분 미만에 진 팀 가운데',[w_,v_])==100 and abs(v('진 팀의 성 90% 아래 뒤: 타워가 0개',[w_,v_])-100*100/220)<1e-9 and v('처음 켠 수비',[w_])==100 and v('  그때 타워가 0개',[w_])==1 and v('옆 칸에 지은',[w_])==1 and v('최대가 3개',[w_])==50 and v('그렇게 쉰 몫',[w_])==5 and v('옆 칸은 있던',[w_])==50 and v('옆 칸에 지은',[x])!=v('옆 칸에 지은',[x])
    Y_=lambda b,k,s: [('Out',dict(Team='Red',Type='Tank',Pairs=f'AutoTower:280>{280*b}x2;Castle:280>560x1')),('Out',dict(Team='Blue',Type='BearGuard',Pairs=f'AutoTower:42>{42*k}x17;Barracks:42>42x1')),('In',dict(Team='Blue',Type='BearGuard',Writer='Tower',Pairs=f'189>{95 if s else 189}x3',Hp=1.)),('In',dict(Team='Blue',Type='BearGuard',Writer='Shell',Pairs=f'210>{105 if s else 210}x1',Hp=1.)),
        ('Tower',dict(Team='Red',End='Lost',First=100.,T=130.,Last='BearGuard',By='BearGuard:17:714:2142:2100:1',Bears='1:105:101.5:130:17:2100:5:500')),('Tower',dict(Team='Blue',End='Lost',First=200.,T=250.,Last='Tank',By='Tank:2:560:2240:1700:1,Skill:1:400:400:400:0',Bears='-')),('Tower',dict(Team='Blue',End='Alive',First='-',T=300.,Last='-',By='-',Bears='-')),
        ('Bear',dict(Team='Blue',Hits=17.,Kills=1.,Shots=5.,End='Tower')),('Bear',dict(Team='Blue',Hits=0.,Kills=0.,Shots=1.,End='Other'))]
    gs=lambda *z,Q=(): one(dict(g_,Y=Y_(*z),Q=list(Q),u=dict(g_['u'],units=[[1,'B','BearGuard',0,9.,0,1],[2,'R','Tank',0,9.,0,1]])),'G15'); s1=gs(4,3,1)
    # [BEAR]: 정령 타워가 곰을 4발(그중 2발은 원래 여우) 쏨. 곰 둘 가운데 하나는 100초에 나와 160초에 죽고, 하나는 120초에 나와 끝(280초)까지 삶
    q_=[('In',dict(Team='Blue',Writer=w_n,Pairs=f'100>{y_}x2')) for w_n,y_ in(('Tower',35),('TowerShell',35),('Direct',70),('Projectile',70))]+[('Tower',dict(Team='Red',Id=1.,End='Lost',Shots=9.,AtBear=4.,BearIn=4.,Would='FoxMagician:2',WithSec=50.,WithHits=1.,WithKills=0.,AllySec=20.,AllyHits=3.,AllyKills=1.)),
        ('Life',dict(Team='Blue',Id=1.,Born=100.,T=160.,End='Direct',RangeSec=30.,Took='Direct:2:200:140:0:140:0,Tower:4:400:140:0:140:0')),('Life',dict(Team='Blue',Id=2.,Born=120.,T=280.,End='Alive',RangeSec=0.,Took='-'))]
    y_all=[('Out',dict(Team='Blue',Type=t_,Pairs=f'AutoTower:10>{10*k_}x1;Castle:10>{10*c_}x1')) for t_,k_,c_ in(('InfernoSpirit',2,1),('Sniper',2,1),('CannonCart',2,2))]
    gq=lambda *z,Q=q_: (lambda g: one(dict(g_,Y=Y_(*z)+y_all,Q=list(Q),u=dict(g_['u'],units=[[1,'B','BearGuard',0,9.,0,1]])),g))('K15'); b1=gq(4,3,0); assert exist({'K15':{'a':b1}},lambda *_:0) and not exist({'H15':{'a':b1}},lambda *_:0) and not exist({'K15':{'a':gq(2,3,0)}},lambda *_:0) and not exist({'K15':{'a':gq(4,1,0)}},lambda *_:0) and not any(exist({'K15':{'a':gq(4,3,0,Q=q_[:i_]+q_[i_+1:])}},lambda *_:0) for i_ in range(5))
    assert v('타워가 곰을 쏜 판 수',[b1,b1])==2 and v('곰을 쏜 발',[b1])==4 and v('대신 맞은 발',[b1])==2 and v('함께 쏠 수 있던',[b1])==50 and v('그동안 다른 유닛이 그 타워에 맞은',[b1])==2 and v('만 있던 시간: 맞은',[b1])==15 and v('만 있던 시간: 죽은',[b1])==5 and v('죽은 곰이 산',[b1])==60 and v('곰이 산 시간(끝',[b1])==110 and v('곰이 타워 앞에 있던',[b1])==30 and v('선 곰이 타워에 맞은',[b1])==4 and v('곰이 나온 뒤',[b1])==1 and v('4분 전에 부서진 비율',[w_])==25
    # 회차별과 합침: 이번 3짝은 모두 켠 쪽만 5분 미만(+100), 지난 1짝은 차이 0 → 짝의 수로 무게 매겨 +75
    lg,sh_=dict(x,dur=400.),dict(x,dur=200.); D_=early({'H15':{str(i):lg for i in range(3)},'K15':{str(i):sh_ for i in range(3)}},{'H15':{'z':lg},'G15':{'z':lg}},lambda *_:0,50); assert abs(D_['5분 미만(%)']-75)<1e-9
    assert v('처음 맞고',[s1])==30 and v('부서진 타워 수',[s1])==2 and v('전차가 때린',[s1])==50 and v('가운데 곰의 몫',[s1])==50 and abs(v('가운데 전차의 몫',[s1])-100*1700/4200)<1e-9 and v('곰 나온 팀',[s1])==0 and v('전차 나온 팀',[s1])==100 and v('타워를 때린 곰',[s1])==1 and v('곰이 마지막',[s1])==1 and v('타워에 죽은 곰',[s1])==1 and v('부술 때까지',[s1])==28.5 and v('그 타워에 맞은',[s1])==5
    assert v('안에 부서진 비율',[w_])==0 and s1['t3'] and w_['t3'] and not one(dict(g_,u=dict(g_['u'],units=[])),'G15')['t3'] and v('안 나온 판의',[dict(w_,t3=False,forced=True),s1])==100 and v('3단계가 나온 판의 12분',[dict(w_,t3=False,forced=True),s1])==0 and v('Spirit 의 승률',[w_,x])==50 and v('Human 의 승률',[y])==50 and v('Human-TowerEconomy 전략',[w_,x])==50 and v('처음 맞고',[w_])!=v('처음 맞고',[w_])
    Z=[]; show({'H15':{'a':x,'t':v_},'K15':{'a':x,'t':b1}},Z.append); assert any(l.startswith('── K15 - H15') for l in Z) and sum('성 90% 아래 뒤' in l for l in Z)==16,sum('성 90% 아래 뒤' in l for l in Z)
    # 광산으로 나누기와 「그 시각까지 간 짝」
    Z=[]; show({'M10':{'a':x,'c':z},'M15':{'a':x,'c':dict(z,dur=700.)}},Z.append); assert any(l.startswith('[광산 1~2개]') and '(2판)' in l for l in Z) and any('두 판 모두 7분까지' in l and '(1짝)' in l for l in Z) and any('두 판 모두 10분까지' in l and '(0짝)' in l for l in Z)
    print('가짜 자료 확인 모두 맞음')
if __name__=='__main__':
    c=sys.argv[1]; r=[os.path.abspath(x) for x in sys.argv[2:]]
    if c=='test': test()
    elif c=='exist': sys.exit(not exist(read(r)))
    elif c=='stop':
        h,t=stop(read(r)); print(t); [print('멈춤',p,w) for p,w in h.items()]
    elif c=='release': A=read(r); release(A); blocks(A)
    elif c=='builds': builds(read(r))
    elif c=='score': show(read(r)); print('\n===== 다섯 단계 성적표'); sc.show(sc.read(r))
    elif c=='early': assert len(r)==2; early(read(r[:1]),read(r[1:]))
    elif c=='bundle': sys.exit(not bundle(read(r)))
    else: sys.exit('score · early · release · builds · stop · exist · test')

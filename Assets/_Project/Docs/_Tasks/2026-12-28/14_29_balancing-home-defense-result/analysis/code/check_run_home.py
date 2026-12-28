#!/usr/bin/env python3
# 한 묶음이 끝날 때의 검사: 팔의 값이 게임 안에서 그대로 읽혔는가, 수입 · 지불 · 생산 시간이 맞는가, 수비 타워 행동이 정한 규칙대로인가, 새 오류가 없는가.
#   python3 -I check_run_frame.py <결과 폴더> <팔> <목록>      0 = 이상 없음, 1 = 이상. 마지막 줄이 요약
import os,re,sys,statistics as stats
sys.path[:0]=[os.path.dirname(os.path.abspath(__file__)),'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun']
from homelib import *
from retcommon import play_errors
ARMS=('P0','P1','P2','P3'); RATE=dict.fromkeys(ARMS,10); HP=dict.fromkeys(ARMS,72000)   # 네 팔 모두 탐색 C 와 같다
TOWER=dict(P0=1050,P1=1050,P2=2100,P3=3150); TCOST=dict(Human=200,Spirit=300,Transcendence=225)
# 드문 긴 프레임: 게임은 프레임 단위로만 나아가므로 어떤 시각이든 최대 「프레임 한 번」 늦게 적힐 수 있다.
# 프레임 한 번의 상한 = ProjectSettings/TimeManager.asset 의 Maximum Allowed Timestep(0.33333334초). 보통 프레임은 0.01초 안팎이다.
FRAME=.3334
def prod_bad(late):
    """생산이 설정보다 늦은 초의 목록 → 이상 글자들. 한 표본은 프레임 한 번까지 봐주되 전체로는 늦지 않아야 한다"""
    o=[]; far=[x for x in late if x>.15]
    if [x for x in late if x<-.02]: o.append(f'생산이 설정보다 빨리 끝남 {min(late):.4f}')
    if [x for x in late if x>FRAME]: o.append(f'생산이 프레임 한 번보다 더 늦음 {max(late):.4f}')
    if late and stats.median(late)>.05: o.append(f'생산이 늦은 정도의 중앙값 {stats.median(late):.4f}')
    if len(far)>max(1,.05*len(late)): o.append(f'0.15초 넘게 늦은 생산이 {len(far)}/{len(late)}')
    return o
def inc_bad(e):
    """수입 줄의 [(들어온 골드 - 기대, 봐줄 폭(보통), 팔의 값, 기대)] → 이상 글자들. 채굴소가 생기거나 부서진 순간이 긴 프레임이면 그 프레임만큼 어긋날 수 있다"""
    o=[]; far=[x for x in e if abs(x[0])>x[1]]
    if [x for x in e if abs(x[0])>1+x[2]*FRAME and abs(x[0])>x[1]]: o.append(f'수입이 프레임 한 번보다 더 어긋남 {max((x[0] for x in e),key=abs):.2f}')
    if len(far)>max(1,.05*len(e)): o.append(f'수입이 어긋난 줄 {len(far)}/{len(e)}')
    if e and abs(sum(x[0] for x in e))>max(3,.002*sum(x[3] for x in e)): o.append(f'수입의 합이 {sum(x[0] for x in e):.1f} 어긋남')
    return o
def home_bad(arm,m,H,R,hs):
    """[HOMEDEF] 기록 → 이상 글자들. H = 이 경기의 기록, R = 지출까지 섞인 순서(homelib.raw). hs 에 합을 더한다"""
    o=[]; K=lambda k,t=None: [d for x,d in H if x==k and (t is None or d['Team']==t)]
    race=lambda t: m[t.lower()+'Race']; built=K('Built'); act=[d for d in built if d['By']=='Action']; paid=K('Paid')
    hs['on']+=len(K('On')); hs['act']+=len(act); hs['strat']+=len(built)-len(act)
    if len(K('End'))!=1: o.append(f"End 줄 {len(K('End'))}")
    if sum(1 for k,_ in R if k=='PAY')!=len(built): o.append(f"타워 {len(built)}개 가운데 값 낸 기록 {sum(1 for k,_ in R if k=='PAY')}")
    if len(built)!=len(K('Lost'))+len(K('Alive')): o.append('지은 타워 수 ≠ 잃은 수 + 남은 수')
    if arm=='P0':
        if K('On')+K('Off')+K('Skip')+paid+act: o.append('P0 에 행동 기록이 있음')
        return o
    if len(act)!=len(paid): o.append(f'행동 타워 {len(act)} ≠ 지불 {len(paid)}')
    for d in K('On'):
        if not(d['Enemies']>=3 and d['Enemies']>d['Allies']): o.append(f"켜는 조건이 아님 T={d['T']}")
    for d in K('Off'):
        hs['save']+=d['SaveSec']; hs['idle']+=d['IdleSec']
        if d['RallyByAction']!=0: o.append(f"행동이 랠리를 바꿈 T={d['T']}")
        if d['HoldAfter']!=0: o.append(f"끈 뒤에도 돈이 묶임 T={d['T']}")
        if d['Reason'] not in('Clear','MatchEnd') or (d['Reason']=='Clear' and not 10<=d['ClearSec']<=10+.25+2*FRAME): o.append(f"끄는 조건이 이상함 T={d['T']} {d['Reason']} {d['ClearSec']}")
    for d in paid:
        a,b=map(int,str(d['Gold']).split('->')); c=TCOST[race(d['Team'])]
        if d['Ok']!=1 or a-b!=c or d['Cost']!=c: o.append(f"타워 값 T={d['T']} {d['Gold']} (값 {c})")
        if d['Dist'] not in(1,2): o.append(f"자리 T={d['T']} 성에서 {d['Dist']:g}칸")
    for t in('Blue','Red'):
        on=False; hold=False; need=False; alive=set()
        for k,d in R:
            if d.get('Team')!=t: continue
            if k=='On':
                if on: o.append('켜진 채 다시 켜짐')
                on=True
            elif k=='Off':
                if not on: o.append('꺼진 채 꺼짐')
                on=hold=False
            elif k=='Skip':
                hold=d['Reason']=='Gold'
                if hold and d['Gold']>=d['Cost']: o.append(f"돈이 있는데 돈 부족 T={d['T']}")
                if hold and need: hs['noline']+=1; need=False      # 뽑을 생산 건물이 없을 때만 유닛 없이 다음으로 간다(수만 센다)
            elif k=='Built':
                if d['Dist']<=6: alive.add(d['Id'])
                if d['By']=='Action' and (len(alive)>2 or not on): o.append(f"행동 타워가 3개째거나 꺼진 때 지음 T={d['T']}")
            elif k=='Lost': alive.discard(d['Id'])
            elif k=='Paid':
                if need: hs['noline']+=1
                hold=False; need=True
            elif k=='UNITENQ' or (k=='STEPDONE' and d['Kind'] not in('Mine','HomeTower')):
                if k=='UNITENQ': need=False
                if hold: o.append(f"타워 값을 모으는 중에 {k} {d.get('Type',d.get('What'))} T={d['T']}")
        if on: o.append(f'{t} 가 켜진 채 닫히지 않음')
    return o
def pairs(t): return {k:float(v) for k,v in(x.split(':') for x in t.split(','))}
def check(root,arm,lst):
    bad=[]; note=[]; G=load(root,f'{arm}-{lst}'); MP=maps(); TS=float(open(D+'timescale').read()); C=costs(arm); T=times(); acc=[]; late=[]; ie=[]; n=dict(inc=0,pay=0,prod=0,sud=0,area=0); hs=dict(on=0,act=0,strat=0,save=0.,idle=0.,noline=0); RAW=raw(root,f'{arm}-{lst}')
    B=lambda g,x: bad.append(f"{g['m']['matchKey']}: {x}")
    for g in G:
        m,F,dur=g['m'],g['F'],g['m']['durationGameSec']
        V=F.get('Values',[])
        if len(V)!=1: B(g,f'Values 줄 {len(V)}'); continue
        v=V[0]; mines=MP[m['mapSeed']][1]; hp=f'{HP[arm]}/{HP[arm]}'
        want=dict(Arm=arm,Mining=RATE[arm],BaseIncome=0,Mines=mines,MapGold=800-100*mines,StartGold=800-100*mines,CastleBlue=hp,CastleRed=hp,Sudden='off',MulNow=1,Checkpoint=600,Forced=720,TimeScale=TS,Cart=124,SpiritTower='210:5',HomeDef='off' if arm=='P0' else 'on',Towers=','.join(f'{x}:{TOWER[arm]}/210/5/4/{TCOST[x]}' for x in TCOST))
        for k,w in want.items():
            if v.get(k)!=w: B(g,f'{k} = {v.get(k)} (기대 {w})')
        c,t=pairs(v['Costs']),pairs(v['Times'])
        for u in C:
            if c.get(u)!=C[u]: B(g,f'{u} 값 {c.get(u)} (기대 {C[u]})')
            if t.get(u)!=T[u]: B(g,f'{u} 생산 시간 {t.get(u)} (기대 {T[u]})')
        s0=m['samples'][0]
        # 첫 프레임들이 길면 처음부터 있는 채굴소의 수입이 조금 들어와 있다(앞 시험들의 최대는 403 = 0.86초 치). 2초 치까지 봐준다.
        # 시작 골드 자체는 위에서 StartGold 로 정확히 확인했고, 맵마다 100 씩 다르므로 이 폭으로 잘못된 시작 골드를 놓치지 않는다. 두 팀은 늘 같아야 한다
        if s0['goldBlue']!=s0['goldRed'] or not 0<=s0['goldBlue']-(800-100*mines)<=2*RATE[arm]: B(g,f"0초 골드 {s0['goldBlue']} · {s0['goldRed']}")
        # 수입: 들어온 골드 = 살아 있는 채굴소 × 시간 × 팔의 값(소수점 아래는 다음 토막으로 넘어가므로 줄마다 ±1, 짓고 부서지는 순간의 한 프레임)
        for team in('Blue','Red'):
            for d in F.get('Income',[]):
                if d['Team']!=team: continue
                n['inc']+=1; e=d['Gold']-d['MineSec']*RATE[arm]
                ie.append((e,1.5+.02*RATE[arm]*max(1,d['MineSec']/max(1e-9,d['Sec'])),RATE[arm],d['MineSec']*RATE[arm]))
        for d in F.get('Pay',[]):
            n['pay']+=d['Count']
            if not d['Min']==d['Max']==C[d['Type']]: B(g,f"낸 값 {d['Type']} {d['Min']:g} ~ {d['Max']:g} (기대 {C[d['Type']]})")
        for d in F.get('Prod',[]):
            n['prod']+=1; late.append(d['Took']-d['Set']/d['Mul'])
            if d['Set']!=T[d['Type']]: B(g,f"생산 시간 설정 {d['Type']} {d['Set']:g}")
            if d['Sudden']==1: n['sud']+=1
        if g['S']: B(g,'서든데스 줄이 있음')
        for x in home_bad(arm,m,g['H'],RAW.get(m['matchKey'],[]),hs): B(g,x)
        w=int(dur//60)*2+2; st=int(dur//10)+2
        for k,x in(('Income',w),('Alive',w),('Idle',w),('Gold',w),('State',st)):
            if abs(len(F.get(k,[]))-x)>(2 if k!='State' else 1): B(g,f'{k} 줄 {len(F.get(k,[]))} (기대 {x})')
        for d in F.get('Idle',[]):
            if abs(sum(d[k] for k in('Busy','Gold','Pop','Space','Ai','NoLine'))-d['BuildingSec'])>.05: B(g,f"쉰 시간의 합이 안 맞음 T={d['T']:g}")
        n['area']+=len(F.get('Area',[]))
        if not g['u'] or g['u'].get('rngChanged')!=0: B(g,f"유닛 기록 없음 또는 난수 바뀜 {g['u'] and g['u'].get('rngChanged')}")
        if m['winner'] not in('Blue','Red','Draw') or m['endReason'] in('Timeout','Error','None') or m['error']: B(g,'끝나지 않은 판')
        sp=dur/m['durationRealSec']; acc.append(sp)
        if sp<TS*7.9/8: B(g,f'실제 배속 {sp:.2f}')
    bad+=prod_bad(late)+inc_bad(ie)
    e=play_errors(f'{root}/arm/{arm}-{lst}.log.gz')
    if e!=(0,0): bad.append(f'첫 경기 시작 뒤 새 예외 {e[0]} · 새 [ERROR] 줄 {e[1]}')
    return bad,f"배속 최저 {min(acc,default=0):.2f} · 수입 줄 {n['inc']} · 유닛 지불 {n['pay']:g} · 생산 표본 {n['prod']}(늦음 중앙 {stats.median(late) if late else 0:.3f} 최대 {max(late,default=0):.3f}) · 범위 줄 {n['area']} · 행동 켜짐 {hs['on']} · 타워(행동/전략) {hs['act']}/{hs['strat']} · 모은 초 {hs['save']:.0f} · 유닛 없이 다음 타워로 간 때 {hs['noline']}"
def test():
    """봐주는 것과 잡는 것을 가짜 숫자로 확인"""
    ok=[.005]*52; i=(.3,1.7,10,600)
    assert not prod_bad(ok+[.2133]) and not prod_bad([.005]*6+[.3]) and not inc_bad([i]*2+[(-.4,1.7,10,600)]*2+[(3.2,1.7,10,600)]+[(-.8,1.7,10,600)]*5)
    for x in(ok+[.35],ok+[.2]*4,[.06]*30,[.15]*30,ok+[-.03]): assert prod_bad(x),x
    for x in([i]*20+[(5,1.7,10,600)],[(2.5,1.7,10,600),(-2.5,1.7,10,600)]*10,[(1.6,1.7,10,600)]*40): assert inc_bad(x),x
    m=dict(blueRace='Human',redRace='Spirit'); d=lambda **k: dict(dict(Match='m',T=1.),**k); z=lambda: dict(on=0,act=0,strat=0,save=0.,idle=0.,noline=0)
    good=[('On',d(Team='Blue',Enemies=3.,Allies=1.)),('Skip',d(Team='Blue',Reason='Gold',Gold=50.,Cost=200.)),('Built',d(Team='Blue',Id=5.,By='Action',Dist=1.)),('PAY',d(Team='Blue')),('Paid',d(Team='Blue',Id=5.,Cost=200.,Gold='201->1',Ok=1.,Dist=1.)),
          ('Skip',d(Team='Blue',Reason='UnitFirst',Gold=1.,Cost=200.)),('UNITENQ',d(Team='Blue',Type='Pistoleer')),('Skip',d(Team='Blue',Reason='Gold',Gold=9.,Cost=200.)),('STEPDONE',d(Team='Blue',Kind='Mine',What='MiningPost')),('Off',d(Team='Blue',Reason='Clear',ClearSec=10.1,SaveSec=5.,IdleSec=2.,RallyByAction=0.,HoldAfter=0.))]
    tail=[('Alive',d(Team='Blue',Id=5.)),('End',d())]; H=lambda R:[x for x in R if x[0] not in('PAY','UNITENQ','STEPDONE')]+tail
    go=lambda R,arm='P1': home_bad(arm,m,H(R),R,z())
    assert not go(good),go(good); assert not home_bad('P0',m,[('End',d())],[],z()); assert go(good,'P0')
    ch=lambda i,**k: [(a,dict(b,**k)) if j==i else (a,b) for j,(a,b) in enumerate(good)]
    for bad in(ch(0,Enemies=2.),ch(0,Allies=3.),ch(4,Gold='201->51'),ch(4,Dist=3.),ch(9,RallyByAction=1.),ch(9,HoldAfter=1.),ch(9,ClearSec=8.),ch(8,Kind='Place'),good[:2]+[good[6]]+good[2:],good[:9],good[:3]+good[4:],ch(1,Gold=250.)): assert go(bad),bad
    print('검사의 폭 확인 맞음')
if __name__=='__main__':
    if sys.argv[1:]==['test']: test(); sys.exit()
    b,s=check(*sys.argv[1:4]); print('\n'.join(b)); print(('이상 '+str(len(b))+' · '+b[0] if b else '맞음')+' · '+s); sys.exit(bool(b))

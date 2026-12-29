#!/usr/bin/env python3
# 한 묶음이 끝날 때의 검사: 팔의 값이 게임 안에서 그대로 읽혔는가, 수입 · 지불 · 생산 시간이 맞는가, 수비 타워 행동이 정한 규칙대로인가, 새 오류가 없는가.
#   python3 -I check_run_frame.py <결과 폴더> <팔> <목록>      0 = 이상 없음, 1 = 이상. 마지막 줄이 요약
import os,re,sys,statistics as stats
sys.path[:0]=[os.path.dirname(os.path.abspath(__file__)),'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun']
from valuelib import *
from retcommon import play_errors
ARMS=('A1','A2','A3','A4'); RATE=dict(A1=10,A2=10,A3=12,A4=12); HP=24000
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
def last_gap(d,alive):
    """기록 도구는 경기가 끝나는 마지막 프레임을 채굴 시간(MineSec)에 넣지 못한다. 게임은 그 프레임의 수입을 이미 주었다.
    마지막 줄(Last=1)에서만: 빠진 초 = 1분 경계부터 끝까지의 시간 - 적힌 시간. 프레임 한 번(0.3334초 + 경계 오차 0.02초)을 넘으면 그만큼만 인정한다. 돌려주는 값 = 빠진 초 × 끝날 때 채굴소 수"""
    if d.get('Last')!=1: return 0.
    m=[x['Mines'] for x in alive if x['Team']==d['Team'] and x.get('Last')==1]
    return min(max(0.,d['T']%60-d['Sec']),FRAME+.02)*(m[0] if m else 0)
def inc_bad(e):
    """수입 줄의 [(들어온 골드 - 기대, 봐줄 폭(보통), 팔의 값, 기대)] → 이상 글자들. 채굴소가 생기거나 부서진 순간이 긴 프레임이면 그 프레임만큼 어긋날 수 있다"""
    o=[]; far=[x for x in e if abs(x[0])>x[1]]
    if [x for x in e if abs(x[0])>1+x[2]*FRAME and abs(x[0])>x[1]]: o.append(f'수입이 프레임 한 번보다 더 어긋남 {max((x[0] for x in e),key=abs):.2f}')
    if len(far)>max(1,.05*len(e)): o.append(f'수입이 어긋난 줄 {len(far)}/{len(e)}')
    if e and abs(sum(x[0] for x in e))>max(3,.002*sum(x[3] for x in e)): o.append(f'수입의 합이 {sum(x[0] for x in e):.1f} 어긋남')
    return o
T3G_CHECK=set(re.findall(r'UnitType\.(\w+) \}',open(D+'src-value/Assets/_Project/Scripts/Domain/Building/ProductionLineUnits.cs').read().split('_unitsByFirstStage =')[1].split('};')[0]))-{'Tank','BloomFairy'}
assert T3G_CHECK==T3G,'3단계 유닛 표가 게임과 다름'
WAIT=.25+2*FRAME      # 살펴보는 간격 0.25초 + 프레임 두 번까지 늦을 수 있다
def home_bad(arm,m,H,R,u,hs):
    """[HOMEDEF] 기록 → 이상 글자들. H = 이 경기의 기록, R = 지출까지 섞인 순서(valuelib.raw), u = 유닛 기록. hs 에 수를 더한다"""
    o=[]; K=lambda k: [d for x,d in H if x==k]; race=lambda t: m[t.lower()+'Race']; C=costs(arm); TC=tcost(arm)
    built,act,paid=K('Built'),[d for d in K('Built') if d['By']=='Action'],K('Paid')
    hs['on']+=len(K('On')); hs['act']+=len(act); hs['strat']+=len(built)-len(act); hs['spot']+=len(K('Spot')); hs['check']+=len(K('RallyCheck')); hs['walk']+=sum(d['Units'] for d in K('RallyCheck'))
    if len(K('End'))!=1: o.append(f"End 줄 {len(K('End'))}")
    if sum(1 for k,_ in R if k=='PAY')!=len(built): o.append(f"타워 {len(built)}개 가운데 값 낸 기록 {sum(1 for k,_ in R if k=='PAY')}")
    if len(built)!=len(K('Lost'))+len(K('Alive')): o.append('지은 타워 수 ≠ 잃은 수 + 남은 수')
    if len(act)!=len(paid): o.append(f'행동 타워 {len(act)} ≠ 지불 {len(paid)}')
    if arm!='A4' and K('Spot')+K('SpotNone')+K('SpotEnd')+K('RallyCheck'): o.append('빈 곳 공략을 끈 팔에 그 기록이 있음')
    if len(K('Spot'))!=len(K('SpotEnd')): o.append('빈 곳 공략의 시작과 끝 수가 다름')
    if len(K('RallyCheck'))!=len(K('Spot'))+len([d for d in K('SpotEnd') if d['Reason']!='MatchEnd']): o.append('랠리 확인 줄 수가 맞지 않음')
    for d in K('RallyCheck'):
        if d['Changed']!=0 or d['Units']!=d['Before']: o.append(f"이미 나간 유닛의 랠리가 바뀜 T={d['T']} {d['Changed']:g}/{d['Units']:g}")
    for d in paid:
        a,b=map(int,d['Gold'].split('->')); c=TC[race(d['Team'])]
        if d['Ok']!=1 or a-b!=c or d['Cost']!=c: o.append(f"타워 값 T={d['T']} {d['Gold']} (값 {c})")
        if d['Dist'] not in(1,2): o.append(f"자리 T={d['T']} 성에서 {d['Dist']:g}칸")
    dead={x[1]:x[0] for x in u['deaths']} if u else {}
    for t in('Blue','Red'):
        st=None; last=-99; enq=[]; alive=set(); spot=None; put={}; first=None
        for k,d in R:
            if d.get('Team')!=t: continue
            T=d.get('T',0); w=f"{t} T={T:g}"
            if k=='On':
                if st: o.append(f'{w} 켜진 채 다시 켜짐')
                st=d['To']; enq=[]
                if not(d['Enemies']-d['Allies']>=2 and d['Near']>=1 and d['Barracks']>=1): o.append(f'{w} 켜는 조건이 아님')
                if T-last<30-.02: o.append(f'{w} 푼 지 {T-last:.1f}초 만에 다시 켜짐')
                if (st=='Hold')!=(d['Towers']>=2): o.append(f"{w} 타워 {d['Towers']:g}개인데 {st}")
                if u and [x for x in u['units'] if x[1]!=t[0] and x[2] in T3G and x[4]<T-1 and dead.get(x[0],1e9)>T+1]: o.append(f'{w} 상대 3단계 유닛이 있는데 켜짐')
            elif k=='Paid':
                if st!='Tower': o.append(f'{w} 타워 상태가 아닌데 지음')
            elif k=='Hold':
                if st!='Tower': o.append(f'{w} 타워 상태가 아닌데 버티기로')
                st='Hold'
            elif k=='Built':
                if d['Dist']<=6: alive.add(d['Id'])
                if d['By']=='Action' and (len(alive)>2 or st!='Tower'): o.append(f'{w} 행동 타워가 3개째거나 때가 아님')
                if d['By']!='Action' and st: o.append(f'{w} 모으는 중에 전략 타워')
            elif k=='Lost': alive.discard(d['Id'])
            elif k=='UNITENQ' or (k=='STEPDONE' and d['Kind'] not in('Mine','HomeTower')):
                if st: enq.append((k,T,d.get('Type',d.get('What'))))
            elif k in('Release','Close'):
                if st!=d['From']: o.append(f"{w} {st} 인데 {d['From']} 에서 풀림")
                for s,x in(('TowerSec',25),('HoldSec',45)):
                    if d[s]>x+WAIT: o.append(f'{w} {s} {d[s]:g}')
                if k=='Close':
                    if enq: o.append(f'{w} 모으는 중에 지출 {enq[:2]}')
                    st=None; continue
                hs['rel'][d['Reason']]=hs['rel'].get(d['Reason'],0)+1; hs['put'].append(int(d['Put'])); a,b=map(int,d['Gold'].split('->')); n=[x.split(':') for x in d['Units'].split(',')] if d['Units']!='-' else []
                # 묶음 주문은 Release 줄 바로 앞에 적힌다(UNITENQ 의 시각은 0.1초로 반올림된 값). 그 밖의 지출이 모으는 동안 있었으면 잘못이다
                own=enq[len(enq)-len(n):] if n else []; rest=enq[:len(enq)-len(n)]
                if rest or [x[2] for x in own]!=[y for _,y in n] or any(abs(x[1]-T)>.06 for x in own): o.append(f'{w} 모으는 중에 지출 {rest[:2]} 또는 묶음 주문이 기록과 다름')
                if not len(n)==d['Put']<=d['Want'] or a-b!=d['Spent'] or sum(C[y] for _,y in n)!=d['Spent'] or b<0: o.append(f'{w} 묶음의 수나 값이 안 맞음')
                if any([x for x,_ in n].count(x)>2 for x,_ in n): o.append(f'{w} 한 건물에 3기 이상')
                if d['Put']<d['Want'] and d['Value']<=a: hs['short']+=1      # 돈은 있는데 덜 넣음(인구가 찼을 때만 있을 수 있다)
                r=d['Reason']; ok=dict(Gold=a>=d['Full'] and d['EmptyLines']==d['Lines']>0 and d['Put']==2*d['Lines'] and st=='Hold',Time45=45<=d['HoldSec']<=45+WAIT,Tower25=st=='Tower' and 25<=d['TowerSec']<=25+WAIT,Clear=10<=d['ClearSec']<=10+WAIT and d['Near']==0,CastleNear=st=='Hold' and d['Danger']>=1 and d['Towers']==0,
                    CastleHp=d['CastleLoss']>=.1*HP,NoIncome=True,Enemy3=True,NoBarracks=d['Barracks']==0,TowerLost=d['Towers']==0,NoTile=st=='Tower').get(r)
                if not ok: o.append(f'{w} 푸는 조건이 이상함 {r}')
                if r in('CastleNear','CastleHp','TowerLost') and (a<d['Min'] or d['OpenLines']!=d['Lines'] or d['Put']<d['Lines']): o.append(f'{w} 급한 풀기인데 최소 묶음이 아님 {r}')
                put[d['Batch']]=d['Put']; st=None; last=T; enq=[]; hs['hold'].append(d['TowerSec']+d['HoldSec'])
            elif k=='Out':
                if d['Batch']:
                    put[d['Batch']]=put.get(d['Batch'],0)-1; hs['out']+=1
                    if put[d['Batch']]<0: o.append(f"{w} 묶음 {d['Batch']:g} 의 유닛이 주문보다 많음")
                if d['Spot']==1 and (not spot or d['Rally']!=spot['Tile']): o.append(f"{w} 빈 곳 랠리가 아닌 유닛 {d['Rally']}")
                if d['Spot']==1 and spot: spot['n']+=1
            elif k=='Spot':
                if spot: o.append(f'{w} 빈 곳이 겹침')
                spot=dict(d,n=0)
                if d['Wrong']!=0 or d['Rally']!=d['Tile'] or d['Away']<=2 or d['Origin']==d['Tile']: o.append(f'{w} 빈 곳 랠리가 안 걸림')
            elif k=='SpotEnd':
                if not spot: o.append(f'{w} 시작 없이 끝남'); continue
                if d['Wrong']!=0 or d['Out']!=spot['n']: o.append(f'{w} 원래 랠리로 안 돌아갔거나 수가 다름')
                if (d['Reason']=='Count')!=(d['Out']==spot['Units']) and d['Reason']!='MatchEnd' or d['Sec']>40+2*FRAME: o.append(f"{w} 빈 곳 끝 {d['Reason']} {d['Out']:g}/{spot['Units']:g} {d['Sec']:g}초")
                spot=None
        if st: o.append(f'{t} 가 켜진 채 닫히지 않음')
    return o
zero=lambda: dict(on=0,act=0,strat=0,spot=0,check=0,walk=0,out=0,short=0,rel={},put=[],hold=[])
def pairs(t): return {k:float(v) for k,v in(x.split(':') for x in t.split(','))}
def check(root,arm,lst):
    bad=[]; note=[]; G=load(root,f'{arm}-{lst}'); MP=maps(); TS=float(open(D+'timescale').read()); C=costs(arm); T=times(); acc=[]; late=[]; ie=[]; n=dict(inc=0,pay=0,prod=0,sud=0,area=0); hs=zero(); RAW=raw(root,f'{arm}-{lst}')
    B=lambda g,x: bad.append(f"{g['m']['matchKey']}: {x}")
    for g in G:
        m,F,dur=g['m'],g['F'],g['m']['durationGameSec']
        V=F.get('Values',[])
        if len(V)!=1: B(g,f'Values 줄 {len(V)}'); continue
        v=V[0]; mines=MP[m['mapSeed']][1]; hp=f'{HP}/{HP}'; TC=tcost(arm)
        want=dict(Arm=arm,Mining=RATE[arm],BaseIncome=0,Mines=mines,MapGold=800-100*mines,StartGold=800-100*mines,CastleBlue=hp,CastleRed=hp,Sudden='480:1.25',MulNow=1,Checkpoint=480,Forced=720,TimeScale=TS,Cart=124,SpiritTower='210:5',HomeDef='on',EmptySpot='on' if arm=='A4' else 'off',Towers=','.join(f'{x}:1050/210/5/4/{TC[x]}' for x in TC))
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
                n['inc']+=1; lost=last_gap(d,F.get('Alive',[])); e=d['Gold']-(d['MineSec']+lost)*RATE[arm]
                ie.append((e,1.5+.02*RATE[arm]*max(1,d['MineSec']/max(1e-9,d['Sec'])),RATE[arm],d['MineSec']*RATE[arm]))
        for d in F.get('Pay',[]):
            n['pay']+=d['Count']
            if not d['Min']==d['Max']==C[d['Type']]: B(g,f"낸 값 {d['Type']} {d['Min']:g} ~ {d['Max']:g} (기대 {C[d['Type']]})")
        for d in F.get('Prod',[]):
            n['prod']+=1; late.append(d['Took']-d['Set']/d['Mul'])
            if d['Set']!=T[d['Type']]: B(g,f"생산 시간 설정 {d['Type']} {d['Set']:g}")
            if d['Sudden']==1: n['sud']+=1
        on=[d for k,d in g['S'] if k=='On']
        if dur>480+FRAME: ok=len(on)==1 and 480<=on[0]['T']<=480+FRAME and on[0]['Mul']==1.25; hs['sud']=hs.get('sud',0)+1
        else: ok=not on or (dur>=480 and len(on)==1)
        if not ok: B(g,f'서든데스 줄이 맞지 않음 {on[:2]} 길이 {dur:.1f}')
        for x in home_bad(arm,m,g['H'],RAW.get(m['matchKey'],[]),g['u'],hs): B(g,x)
        w=int(dur//60)*2+2; st=int(dur//10)+2
        for k,x in(('Income',w),('Alive',w),('Idle',w),('Gold',w),('State',st)):
            if abs(len(F.get(k,[]))-x)>(2 if k!='State' else 1): B(g,f'{k} 줄 {len(F.get(k,[]))} (기대 {x})')
        for d in F.get('Idle',[]):
            if abs(sum(d[k] for k in('Busy','Hold','Gold','Pop','Space','Ai','NoLine'))-d['BuildingSec'])>.05: B(g,f"쉰 시간의 합이 안 맞음 T={d['T']:g}")
        n['area']+=len(F.get('Area',[]))
        if not g['u'] or g['u'].get('rngChanged')!=0: B(g,f"유닛 기록 없음 또는 난수 바뀜 {g['u'] and g['u'].get('rngChanged')}")
        if m['winner'] not in('Blue','Red','Draw') or m['endReason'] in('Timeout','Error','None') or m['error']: B(g,'끝나지 않은 판')
        sp=dur/m['durationRealSec']; acc.append(sp)
        if sp<TS*7.9/8: B(g,f'실제 배속 {sp:.2f}')
    bad+=prod_bad(late)+inc_bad(ie)
    e=play_errors(f'{root}/arm/{arm}-{lst}.log.gz')
    if e!=(0,0): bad.append(f'첫 경기 시작 뒤 새 예외 {e[0]} · 새 [ERROR] 줄 {e[1]}')
    return bad,f"배속 최저 {min(acc,default=0):.2f} · 수입 줄 {n['inc']} · 유닛 지불 {n['pay']:g} · 생산 표본 {n['prod']}(늦음 중앙 {stats.median(late) if late else 0:.3f} 최대 {max(late,default=0):.3f}) · 범위 줄 {n['area']} · 8분을 넘긴 판 {hs.get('sud',0)}(가속 뒤 생산 {n['sud']}) · 켜짐 {hs['on']} · 타워(행동/전략) {hs['act']}/{hs['strat']} · 풀기 {hs['rel']} 묶음 {hs['put']} · 묶음 유닛 나옴 {hs['out']} · 돈은 있는데 덜 넣음 {hs['short']} · 빈 곳 {hs['spot']}(랠리 확인 {hs['check']}번, 그때 나가 있던 유닛 {hs['walk']:g})"
def test():
    """봐주는 것과 잡는 것을 가짜 숫자로 확인"""
    ok=[.005]*52; i=(.3,1.7,10,600)
    assert not prod_bad(ok+[.2133]) and not prod_bad([.005]*6+[.3]) and not inc_bad([i]*2+[(-.4,1.7,10,600)]*2+[(3.2,1.7,10,600)]+[(-.8,1.7,10,600)]*5)
    for x in(ok+[.35],ok+[.2]*4,[.06]*30,[.15]*30,ok+[-.03]): assert prod_bad(x),x
    al=[dict(Team='Blue',Mines=3.,Last=1.),dict(Team='Blue',Mines=2.)]; dl=dict(Team='Blue',T=221.4382,Sec=41.095,Last=1.)
    assert abs(last_gap(dl,al)-3*.3432)<1e-6 and last_gap(dict(dl,Last=0.),al)==0 and abs(last_gap(dict(dl,Sec=30.),al)-3*(FRAME+.02))<1e-6
    for x in([i]*20+[(5,1.7,10,600)],[(2.5,1.7,10,600),(-2.5,1.7,10,600)]*10,[(1.6,1.7,10,600)]*40): assert inc_bad(x),x
    m=dict(blueRace='Human',redRace='Spirit'); d=lambda T=1.,**k: dict(dict(Match='m',T=T,Team='Blue'),**k); C=costs('A2'); p=C['Pistoleer']; U=dict(units=[],deaths=[])
    rel=lambda T,**k: ('Release',dict(d(T,From='Hold',Reason='Gold',Batch=1.,Gold=f'{2*p}->0',Value=2.*p,Full=2.*p,Min=1.*p,Lines=1.,EmptyLines=1.,Want=2.,Put=2.,Spent=2.*p,Barracks=1.,OpenLines=1.,TowerSec=1.,HoldSec=5.,IdleSec=1.,ClearSec=0.,CastleLoss=0.,Enemies=4.,Allies=1.,Near=1.,Danger=0.,Towers=1.,Units='9:Pistoleer,9:Pistoleer'),**k))
    good=[('On',d(1.,To='Tower',Enemies=4.,Allies=2.,Near=1.,Barracks=1.,Towers=0.)),('Skip',d(1.,Reason='Gold')),('STEPDONE',d(1.5,Kind='Mine',What='MiningPost')),('PAY',d(2.)),('Built',d(2.,Id=5.,By='Action',Dist=1.)),('Paid',d(2.,Id=5.,Cost=130.,Gold='131->1',Ok=1.,Dist=1.)),('Hold',d(2.)),
          ('UNITENQ',d(7.,Type='Pistoleer')),('UNITENQ',d(7.,Type='Pistoleer')),rel(7.),('Spot',d(7.,Tile=30.,Rally=30.,Wrong=0.,Origin=12.,Away=9.,Units=2.)),('RallyCheck',d(7.,Units=3.,Before=3.,Changed=0.)),
          ('Out',d(9.,Batch=0.,Spot=1.,Rally=30.)),('Out',d(12.,Batch=1.,Spot=1.,Rally=30.)),('SpotEnd',d(12.,Reason='Count',Out=2.,Wrong=0.,Sec=5.)),('RallyCheck',d(12.,Units=4.,Before=4.,Changed=0.)),('Out',d(20.,Batch=1.,Spot=0.,Rally='-'))]
    tail=[('Alive',d(Id=5.)),('End',d())]; H=lambda R:[x for x in R if x[0] not in('PAY','UNITENQ','STEPDONE')]+tail
    go=lambda R,arm='A4',u=U: home_bad(arm,m,H(R),R,u,zero())
    assert not go(good),go(good); assert not home_bad('A1',m,[('End',d())],[],U,zero()); assert go(good,'A2') and go(good,'A1')
    ch=lambda i,**k: [(a,dict(b,**k)) if j==i else (a,b) for j,(a,b) in enumerate(good)]
    for bad in(ch(0,Enemies=3.),ch(0,Near=0.),ch(0,Towers=2.),ch(5,Gold='131->51'),ch(5,Dist=3.),ch(2,Kind='Place'),good[:7]+good[8:],good[:2]+[good[7]]+good[2:],ch(9,Spent=1.),ch(9,Reason='Time45'),ch(9,Reason='Clear'),ch(9,HoldSec=47.),ch(9,Put=1.),
                ch(10,Rally=31.),ch(10,Away=2.),ch(10,Origin=30.),ch(9,EmptyLines=0.),ch(9,Full=999.),ch(9,Reason='TowerLost',Towers=1.),ch(9,Reason='CastleHp',CastleLoss=2400.,Min=999.),ch(9,Reason='CastleHp',CastleLoss=2400.,OpenLines=0.),ch(11,Changed=1.),ch(12,Rally='-'),ch(14,Wrong=1.),ch(14,Reason='Time40'),good[:14]+good[16:],good[:9],good+[good[0]],good+[('On',dict(good[0][1],T=30.))]): assert go(bad),bad
    assert go(good,u=dict(units=[[1,'R','LionKnight',0,-5.,0,1]],deaths=[])) and not go(good,u=dict(units=[[1,'R','LionKnight',0,-5.,0,1]],deaths=[[-1.,1,0]]))
    e=lambda x: ch(9,**x)
    for x in(dict(Reason='Time45',HoldSec=45.1),dict(Reason='CastleHp',CastleLoss=2400.),dict(Reason='CastleNear',Danger=1.,Towers=0.),dict(Reason='Clear',ClearSec=10.2,Near=0.),dict(Reason='TowerLost',Towers=0.)): assert not go(e(x)),go(e(x))
    print('검사의 폭 확인 맞음')
if __name__=='__main__':
    if sys.argv[1:]==['test']: test(); sys.exit()
    b,s=check(*sys.argv[1:4]); print('\n'.join(b)); print(('이상 '+str(len(b))+' · '+b[0] if b else '맞음')+' · '+s); sys.exit(bool(b))

#!/usr/bin/env python3
# 한 묶음이 끝날 때의 검사: 팔의 값이 게임 안에서 그대로 읽혔는가, 수입 · 지불 · 생산 시간이 맞는가, 수비 타워 행동이 정한 규칙대로인가, 새 오류가 없는가.
#   python3 -I check_run_bar.py <결과 폴더> <팔> <목록>      0 = 이상 없음, 1 = 이상. 마지막 줄이 요약
import os,re,sys,statistics as stats
sys.path[:0]=[os.path.dirname(os.path.abspath(__file__)),'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun']
from collections import Counter
from barlib import *
from retcommon import play_errors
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
def last_gap(d,alive,income):
    """기록 도구는 경기가 끝나는 마지막 프레임을 채굴 시간(MineSec)에 넣지 못한다. 게임은 그 프레임의 수입을 이미 주었다.
    마지막 줄(Last=1)에서만: 빠진 초 = 끝난 시각 - 그 팀의 모든 수입 줄에 적힌 시간(Sec)의 합. 1분 표본은 정각이 아니라 정각을 넘긴 첫 프레임에 끊기므로(예: 480.17초) 「60초로 나눈 나머지」로 세면 안 된다.
    프레임 한 번(0.3334초 + 0.02초)을 넘으면 그만큼만 인정한다. 돌려주는 값 = 빠진 초 × 끝날 때 채굴소 수"""
    if d.get('Last')!=1: return 0.
    m=[x['Mines'] for x in alive if x['Team']==d['Team'] and x.get('Last')==1]; wrote=sum(x['Sec'] for x in income if x['Team']==d['Team'])
    return min(max(0.,d['T']-wrote),FRAME+.02)*(m[0] if m else 0)
def inc_bad(e):
    """수입 줄의 [(들어온 골드 - 기대, 봐줄 폭(보통), 팔의 값, 기대)] → 이상 글자들. 채굴소가 생기거나 부서진 순간이 긴 프레임이면 그 프레임만큼 어긋날 수 있다"""
    o=[]; far=[x for x in e if abs(x[0])>x[1]]
    if [x for x in e if abs(x[0])>1+x[2]*FRAME and abs(x[0])>x[1]]: o.append(f'수입이 프레임 한 번보다 더 어긋남 {max((x[0] for x in e),key=abs):.2f}')
    if len(far)>max(1,.05*len(e)): o.append(f'수입이 어긋난 줄 {len(far)}/{len(e)}')
    if e and abs(sum(x[0] for x in e))>max(3,.002*sum(x[3] for x in e)): o.append(f'수입의 합이 {sum(x[0] for x in e):.1f} 어긋남')
    return o
T3G_CHECK=set(re.findall(r'UnitType\.(\w+) \}',open(D+'src-bar/Assets/_Project/Scripts/Domain/Building/ProductionLineUnits.cs').read().split('_unitsByFirstStage =')[1].split('};')[0]))-{'Tank','BloomFairy'}
assert T3G_CHECK==T3G,'3단계 유닛 표가 게임과 다름'
SPOT_ON=False        # 이번 시험은 다섯 팔 모두 빈 곳 공략을 끈다(가짜 자료 확인에서만 켠다)
WAIT=.25+2*FRAME      # 살펴보는 간격 0.25초 + 프레임 두 번까지 늦을 수 있다
def home_bad(arm,m,H,R,u,hs):
    """[HOMEDEF] 기록 → 이상 글자들. H = 이 경기의 기록, R = 지출까지 섞인 순서(barlib.raw), u = 유닛 기록. hs 에 수를 더한다"""
    o=[]; K=lambda k: [d for x,d in H if x==k]; race=lambda t: m[t.lower()+'Race']; C=costs(arm); TC=tcost(arm)
    built,act,paid=K('Built'),[d for d in K('Built') if d['By']=='Action'],K('Paid')
    hs['on']+=len(K('On')); hs['act']+=len(act); hs['strat']+=len(built)-len(act); hs['spot']+=len(K('Spot')); hs['check']+=len(K('RallyCheck')); hs['walk']+=sum(d['Units'] for d in K('RallyCheck'))
    if len(K('End'))!=1: o.append(f"End 줄 {len(K('End'))}")
    if sum(1 for k,_ in R if k=='PAY')!=len(built): o.append(f"타워 {len(built)}개 가운데 값 낸 기록 {sum(1 for k,_ in R if k=='PAY')}")
    if len(built)!=len(K('Lost'))+len(K('Alive')): o.append('지은 타워 수 ≠ 잃은 수 + 남은 수')
    if len(act)!=len(paid): o.append(f'행동 타워 {len(act)} ≠ 지불 {len(paid)}')
    if not SPOT_ON and K('Spot')+K('SpotNone')+K('SpotEnd')+K('RallyCheck'): o.append('빈 곳 공략을 끈 팔에 그 기록이 있음')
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
                    CastleHp=d['CastleLoss']>=.1*HP[arm],NoIncome=True,Enemy3=True,NoBarracks=d['Barracks']==0,TowerLost=d['Towers']==0,NoTile=st=='Tower').get(r)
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
    bad=[]; note=[]; G=load(root,f'{arm}-{lst}'); MP=maps(); TS=float(open(D+'timescale').read()); C=costs(arm); T=times(); acc=[]; late=[]; ie=[]; n=dict(inc=0,pay=0,prod=0,sud=0,area=0); hs=zero(); xs=xzero(); RAW=raw(root,f'{arm}-{lst}')
    B=lambda g,x: bad.append(f"{g['m']['matchKey']}: {x}")
    for g in G:
        m,F,dur=g['m'],g['F'],g['m']['durationGameSec']
        V=F.get('Values',[])
        if len(V)!=1: B(g,f'Values 줄 {len(V)}'); continue
        v=V[0]; mines=MP[m['mapSeed']][1]; hp=f'{HP[arm]}/{HP[arm]}'; TC=tcost(arm)
        want=dict(Arm=arm,Mining=RATE[arm],BaseIncome=0,Mines=mines,MapGold=800-100*mines,StartGold=800-100*mines,CastleBlue=hp,CastleRed=hp,Sudden='480:1.25',MulNow=1,Checkpoint=480,Forced=720,TimeScale=TS,Cart=124,SpiritTower='210:5',HomeDef='on',EmptySpot='off',MoreBarracks='on' if arm in MORE else 'off',ExtraCap=CAP,ExtraGap=GAP,ExtraSteady=STEADY,Towers=','.join(f'{x}:1050/210/5/4/{TC[x]}' for x in TC))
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
                n['inc']+=1; lost=last_gap(d,F.get('Alive',[]),F.get('Income',[])); e=d['Gold']-(d['MineSec']+lost)*RATE[arm]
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
        for x in extra_bad(arm,m,g['E'],RAW.get(m['matchKey'],[]),g['u'],xs): B(g,x)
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
    return bad,f"배속 최저 {min(acc,default=0):.2f} · 수입 줄 {n['inc']} · 유닛 지불 {n['pay']:g} · 생산 표본 {n['prod']}(늦음 중앙 {stats.median(late) if late else 0:.3f} 최대 {max(late,default=0):.3f}) · 범위 줄 {n['area']} · 8분을 넘긴 판 {hs.get('sud',0)}(가속 뒤 생산 {n['sud']}) · 켜짐 {hs['on']} · 타워(행동/전략) {hs['act']}/{hs['strat']} · 풀기 {hs['rel']} 묶음 {hs['put']} · 묶음 유닛 나옴 {hs['out']} · 돈은 있는데 덜 넣음 {hs['short']} · 더 지음 {xs['build']}(첫 주문 실패 {xs['nofirst']}) · 올림 {xs['up']} · 그 건물이 뽑은 유닛 {xs['units']}(하나도 못 뽑은 건물 {xs['none']}, 나올 자리를 기다린 건물 {xs['space']})"
def extra_bad(arm,m,E,R,u,xs):
    """[EXTRA] 기록 → 이상 글자들(design.md 5-1 의 언제나 참이어야 하는 것). E = 이 경기의 기록, R = 모으는 때 · 지출까지 섞인 순서, u = 유닛 기록. xs 에 수를 더한다"""
    o=[]; K=lambda k,t=None: [d for x,d in E if x==k and t in(None,d['Team'])]
    if arm not in MORE:
        return [f'끈 팔에 [EXTRA] 줄 {len(E)}'] if E else []
    C=costs(arm); BC=bcosts(); TM=times(); made=Counter(x[7] for x in u['units'] if x[6]) if u else {}
    for t in('Blue','Red'):
        race=m[t.lower()+'Race']; st=None; last=None; ids={}; B=K('Build',t); U=K('Upgrade',t); castle=u['castles'][t=='Red'] if u else None
        for k,d in R:
            if d.get('Team')!=t: continue
            if k=='On': st=d['To']
            elif k=='Hold': st='Hold'
            elif k in('Release','Close'): st=None
            elif k in('XBuild','XUpgrade'):
                T=d['T']; w=f'{t} T={T:g} {k[1:]}'; a,b=map(int,d['Gold'].split('->'))
                if st or d['State']!='Normal': o.append(f"{w} 골드를 모으는 중에 함({st or d['State']})")
                if d['Enemies']-d['Allies']>=2: o.append(f"{w} 밀리는데 함 {d['Allies']:g}:{d['Enemies']:g}")
                if a<d['Need'] or d['Need']!=d['Cost']+d['Unit']+d['Step']+d['Mine'] or a-b!=d['Cost'] or b<d['Unit']+d['Step']+d['Mine']: o.append(f"{w} 골드 {d['Gold']} 기준 {d['Need']:g}")
                if last is not None and T-last<GAP-.02 or d['Gap']!='-' and d['Gap']<GAP-.001 or (d['Gap']=='-')!=(last is None): o.append(f"{w} 앞 지출과 {'-' if last is None else round(T-last,2)}초(적힌 값 {d['Gap']})")
                if d['Steady']<STEADY-.001: o.append(f"{w} 조건이 {d['Steady']}초만 이어짐")
                if d['Mine'] not in(0,BC['MiningPost'][race]): o.append(f"{w} 채굴소 값 {d['Mine']:g}")
                if d['Barracks']>CAP: o.append(f"{w} 생산 건물 {d['Barracks']:g}채")
                last=T
                if k=='XBuild':
                    if d['Cost']!=BC[d['Type']][race] or d['Cost']<=0 or d['Unit']!=C[d['FirstType']]: o.append(f'{w} 값이 설정과 다름')
                    if d['Dist']<3 or castle is not None and tiledist(d['Tile'],castle)!=d['Dist']: o.append(f"{w} 성에서 {d['Dist']:g}칸")
                    if d['First']!=1 and d['Room']!=0: o.append(f'{w} 인구가 있는데 첫 유닛 주문 실패')
                    if d['Line']<100 or d['Source']>=100 or d['Line'] in ids: o.append(f'{w} 줄 번호가 이상함')
                    ids[d['Line']]=[d['Id']]; 
                    if d['First']!=1: xs['nofirst']+=1
                else:
                    if d['Unit']!=0 or d['Stage']>d['SourceStage'] or ids.get(d['Line'],[None])[-1]!=d['Old']: o.append(f'{w} 원본보다 높은 단계이거나 모르는 건물')
                    if d['Cost'] not in {v['Up'] for v in BC.values()}-{0}: o.append(f'{w} 올리는 값 {d["Cost"]:g}')
                    if d['Line'] in ids: ids[d['Line']].append(d['Id'])
        gone=K('Lost',t)+K('Alive',t); first={d['Line']:d for d in K('First',t)}
        if sorted(d['Line'] for d in gone)!=sorted(ids): o.append(f'{t} 지은 줄 {sorted(ids)} ≠ 부서지거나 남은 줄')
        if len(first)!=len(K('First',t)): o.append(f'{t} 첫 유닛 줄이 겹침')
        for d in gone:
            l=d['Line']; n=sum(made.get(i,0) for i in ids.get(l,[])); f=first.get(l); w=f'{t} 줄 {l:g}'
            if u and n!=d['Units']: o.append(f"{w} 뽑은 수 {d['Units']:g} ≠ 유닛 기록 {n}")
            if (f is not None)!=(d['Units']>0): o.append(f'{w} 첫 유닛 기록과 뽑은 수가 안 맞음')
            x=f or d; xs['units']+=int(d['Units']); xs['space']+=x['SpaceSec']>0
            if x['Making']!='-' and x['Set']!=TM[x['Making']]: o.append(f"{w} 생산 시간 설정 {x['Set']:g}")
            if x['MakeSec']-x['SpaceSec']>x['Set']+2*FRAME: o.append(f"{w} 첫 유닛이 안 나옴 {x['Making']} 설정 {x['Set']:g}초인데 {x['MakeSec']-x['SpaceSec']:.1f}초(자리 기다림 {x['SpaceSec']:g} 뺌)")
            if f is None: xs['none']+=1
        z=K('Block',t)
        if len(z)!=1: o.append(f'{t} 막힌 까닭 줄 {len(z)}'); continue
        z=z[0]; s=sum(z[k] for k in BLOCK)
        if z['Builds']!=len(B) or z['Upgrades']!=len(U): o.append(f'{t} 지은 수 · 올린 수가 안 맞음')
        # 지은(올린) 순간의 1초는 어느 까닭에도 안 들어간다. 1초마다 보므로 한 번에 최대 1초 + 프레임 한 번
        if not -.01*max(1,z['Watch'])<=z['Watch']-s<=(len(B)+len(U))*(1+FRAME)+.01*max(1,z['Watch']) or abs(z['Watch']-m['durationGameSec'])>2+FRAME: o.append(f"{t} 살펴본 {z['Watch']:g}초, 까닭의 합 {s:.1f}초, 경기 {m['durationGameSec']:.1f}초")
        xs['build']+=len(B); xs['up']+=len(U)
    return o
BLOCK=('Hold','Behind','Lines','Recovery','Gap','Cap','Gold','Tile','Steady')
xzero=lambda: Counter()
def test():
    """봐주는 것과 잡는 것을 가짜 숫자로 확인"""
    ok=[.005]*52; i=(.3,1.7,10,600)
    assert not prod_bad(ok+[.2133]) and not prod_bad([.005]*6+[.3]) and not inc_bad([i]*2+[(-.4,1.7,10,600)]*2+[(3.2,1.7,10,600)]+[(-.8,1.7,10,600)]*5)
    for x in(ok+[.35],ok+[.2]*4,[.06]*30,[.15]*30,ok+[-.03]): assert prod_bad(x),x
    al=[dict(Team='Blue',Mines=3.,Last=1.),dict(Team='Blue',Mines=2.)]; dl=dict(Team='Blue',T=221.4382,Sec=41.095,Last=1.)
    W=lambda d,s0=180.: [dict(Team='Blue',Sec=s0),dict(Team='Red',Sec=999.),d]      # 앞 줄들에 적힌 시간의 합 s0
    assert abs(last_gap(dl,al,W(dl))-3*.3432)<1e-6 and last_gap(dict(dl,Last=0.),al,W(dl))==0 and abs(last_gap(dict(dl,Sec=30.),al,W(dict(dl,Sec=30.)))-3*(FRAME+.02))<1e-6
    assert abs(last_gap(dl,al,W(dl,180.3))-3*.0432)<1e-6 and last_gap(dl,al,W(dl,180.4))==0      # 앞 표본이 정각을 넘겨 끊긴 판(M20-bar-x-4)
    for x in([i]*20+[(5,1.7,10,600)],[(2.5,1.7,10,600),(-2.5,1.7,10,600)]*10,[(1.6,1.7,10,600)]*40): assert inc_bad(x),x
    # 수입 25: 채굴소 셋이면 마지막 프레임 하나가 25골드까지 된다. 보정을 넣으면 맞고, 안 넣거나 한 프레임을 넘게 비면 잡아야 한다
    inc=lambda d,gold,al: [(gold-(d['MineSec']+last_gap(d,al,W(d)))*25,1.5+.02*25*max(1,d['MineSec']/d['Sec']),25,d['MineSec']*25)]; o25=[(.5,3.,25,4500.)]*20
    d3=dict(Team='Blue',T=221.0982,Sec=40.765,MineSec=122.295,Last=1.); g3=122.295*25+3*.3332*25      # 끝난 시각 221.0982, 적힌 시간 40.765 → 빠진 0.3332초
    assert abs(last_gap(d3,al,W(d3))-3*.3332)<1e-6 and not inc_bad(o25+inc(d3,g3,al)) and inc_bad(o25+inc(dict(d3,Last=0.),g3,al)) and inc_bad(o25+inc(dict(d3,Sec=40.),g3+3*.765*25+30,al)) and inc_bad(o25+inc(d3,g3+25,al)) and inc_bad([(10.,3.,25,4500.)])
    m=dict(blueRace='Human',redRace='Spirit'); d=lambda T=1.,**k: dict(dict(Match='m',T=T,Team='Blue'),**k); C=costs('M10'); p=C['Pistoleer']; U=dict(units=[],deaths=[])
    rel=lambda T,**k: ('Release',dict(d(T,From='Hold',Reason='Gold',Batch=1.,Gold=f'{2*p}->0',Value=2.*p,Full=2.*p,Min=1.*p,Lines=1.,EmptyLines=1.,Want=2.,Put=2.,Spent=2.*p,Barracks=1.,OpenLines=1.,TowerSec=1.,HoldSec=5.,IdleSec=1.,ClearSec=0.,CastleLoss=0.,Enemies=4.,Allies=1.,Near=1.,Danger=0.,Towers=1.,Units='9:Pistoleer,9:Pistoleer'),**k))
    good=[('On',d(1.,To='Tower',Enemies=4.,Allies=2.,Near=1.,Barracks=1.,Towers=0.)),('Skip',d(1.,Reason='Gold')),('STEPDONE',d(1.5,Kind='Mine',What='MiningPost')),('PAY',d(2.)),('Built',d(2.,Id=5.,By='Action',Dist=1.)),('Paid',d(2.,Id=5.,Cost=130.,Gold='131->1',Ok=1.,Dist=1.)),('Hold',d(2.)),
          ('UNITENQ',d(7.,Type='Pistoleer')),('UNITENQ',d(7.,Type='Pistoleer')),rel(7.),('Spot',d(7.,Tile=30.,Rally=30.,Wrong=0.,Origin=12.,Away=9.,Units=2.)),('RallyCheck',d(7.,Units=3.,Before=3.,Changed=0.)),
          ('Out',d(9.,Batch=0.,Spot=1.,Rally=30.)),('Out',d(12.,Batch=1.,Spot=1.,Rally=30.)),('SpotEnd',d(12.,Reason='Count',Out=2.,Wrong=0.,Sec=5.)),('RallyCheck',d(12.,Units=4.,Before=4.,Changed=0.)),('Out',d(20.,Batch=1.,Spot=0.,Rally='-'))]
    tail=[('Alive',d(Id=5.)),('End',d())]; H=lambda R:[x for x in R if x[0] not in('PAY','UNITENQ','STEPDONE')]+tail
    go=lambda R,arm='L15',u=U: home_bad(arm,m,H(R),R,u,zero())
    global SPOT_ON; assert go(good) and go(good,'M25'); SPOT_ON=True; assert not go(good),go(good); assert not home_bad('L15',m,[('End',d())],[],U,zero())
    ch=lambda i,**k: [(a,dict(b,**k)) if j==i else (a,b) for j,(a,b) in enumerate(good)]
    for bad in(ch(0,Enemies=3.),ch(0,Near=0.),ch(0,Towers=2.),ch(5,Gold='131->51'),ch(5,Dist=3.),ch(2,Kind='Place'),good[:7]+good[8:],good[:2]+[good[7]]+good[2:],ch(9,Spent=1.),ch(9,Reason='Time45'),ch(9,Reason='Clear'),ch(9,HoldSec=47.),ch(9,Put=1.),
                ch(10,Rally=31.),ch(10,Away=2.),ch(10,Origin=30.),ch(9,EmptyLines=0.),ch(9,Full=999.),ch(9,Reason='TowerLost',Towers=1.),ch(9,Reason='CastleHp',CastleLoss=2400.,Min=999.),ch(9,Reason='CastleHp',CastleLoss=2400.,OpenLines=0.),ch(11,Changed=1.),ch(12,Rally='-'),ch(14,Wrong=1.),ch(14,Reason='Time40'),good[:14]+good[16:],good[:9],good+[good[0]],good+[('On',dict(good[0][1],T=30.))]): assert go(bad),bad
    assert go(good,u=dict(units=[[1,'R','LionKnight',0,-5.,0,1]],deaths=[])) and not go(good,u=dict(units=[[1,'R','LionKnight',0,-5.,0,1]],deaths=[[-1.,1,0]]))
    e=lambda x: ch(9,**x)
    for x in(dict(Reason='Time45',HoldSec=45.1),dict(Reason='CastleHp',CastleLoss=2400.),dict(Reason='CastleNear',Danger=1.,Towers=0.),dict(Reason='Clear',ClearSec=10.2,Near=0.),dict(Reason='TowerLost',Towers=0.)): assert not go(e(x)),go(e(x))
    SPOT_ON=False; low=ch(9,Reason='CastleHp',CastleLoss=2400.); low=[x for x in low if x[0] not in('Spot','SpotEnd','RallyCheck') and not(x[0]=='Out' and x[1]['Spot'])]
    assert not go(low,'L15') and all(go(low,a) for a in('M10','M15','M20','M25'))      # 성 체력 48,000 인 팔에서는 10% 가 4,800
    m2=dict(m,durationGameSec=300.); us=[[i,'B','Pistoleer',0,130.+i,0,1,20. if i<2 else 21.] for i in range(3)]; UX=dict(units=us+[[9,'B','X',0,1.,0,1,3.],[10,'B','X',0,1.,0,0,-1.]],deaths=[],castles=[5,300]); tm=times(); g=BC=bcosts()['Gunsmith']['Human']
    sp=lambda T,cost,unit,**k: dict(dict(d(T,Gold=f'{cost+unit+250}->{unit+250}',Cost=float(cost),Unit=float(unit),Step=200.,Mine=50.,Need=cost+unit+250.,Allies=5.,Enemies=6.,State='Normal',Gap='-',Steady=3.02,Barracks=3.,Line=100.,Source=0.)),**k)
    ln=lambda T,Id,line=100.,**k: dict(dict(d(T,Id=Id,Line=line,LiveSec=90.,Units=3.,Making='Pistoleer',Set=tm['Pistoleer'],MakeSec=tm['Pistoleer']+.1,SpaceSec=0.)),**k)
    blk=lambda t,**k: ('Block',dict(dict(d(300.),Team=t,Watch=300.,Builds=0.,Upgrades=0.,**dict(dict.fromkeys(BLOCK,0.),Lines=300.)),**k))
    ev=[('Build',sp(120.,g,p,Id=20.,Type='Gunsmith',Tile=5.+11*4,Dist=4.,First=1.,FirstType='Pistoleer',Room=1.)),('First',ln(130.,20.,Units=1.)),('Upgrade',sp(150.,150,0,Old=20.,Id=21.,Stage=2.,SourceStage=2.,Gap=30.)),('Lost',ln(210.,21.)),blk('Blue',Builds=1.,Upgrades=1.,Lines=298.),blk('Red')]
    X=lambda E,arm='M15',pre=(),u=UX: extra_bad(arm,m2,E,list(pre)+[('X'+k,v) for k,v in E],u,xzero())
    cx=lambda i,**k: [(a,dict(b,**k)) if j==i else (a,b) for j,(a,b) in enumerate(ev)]
    assert not X(ev),X(ev); assert not X(cx(0,Barracks=8.)) and X([]); MORE.discard('M15'); assert X(ev) and not X([]); MORE.add('M15'); assert X(ev,'M10')==[] and not X([blk('Blue'),blk('Red')])
    for pre in([('On',d(110.,To='Tower'))],[('On',d(110.,To='Tower')),('Hold',d(111.))]): assert X(ev,pre=pre)
    assert not X(ev,pre=[('On',d(80.,To='Tower')),('Release',d(110.))])
    need=g+p+250
    for q in(cx(0,Enemies=7.),cx(0,Gold=f'{need-1}->{need-1-g}'),cx(0,Gold=f'{need}->{need}'),cx(0,Need=need-1.),cx(0,Need=need-50.,Mine=0.,Gold=f'{need}->{need-g-1}'),cx(0,Mine=60.,Need=need+10.,Gold=f'{need+10}->{need+10-g}'),cx(0,State='Hold'),cx(0,Steady=2.9),cx(0,Barracks=9.),cx(0,Dist=2.),cx(0,Dist=5.),cx(0,First=0.),
        cx(0,Unit=p+1.,Need=need+1.,Gold=f'{need+1}->{need+1-g}'),cx(0,Line=2.),cx(2,T=122.),cx(2,Gap=2.9),cx(2,Gap='-'),cx(2,Stage=3.),cx(2,Old=7.),cx(2,Enemies=9.),cx(2,State='Tower'),cx(3,Units=4.),cx(1,MakeSec=tm['Pistoleer']+3),cx(4,Builds=2.),cx(4,Lines=200.),cx(4,Watch=200.,Lines=198.),ev[:3]+ev[4:],ev[:1]+ev[2:],ev[:4]+ev[5:],ev[1:],ev[:5]): assert X(q),q
    assert not X(cx(0,Steady=3.)) and not X(cx(2,Gap=3.)) and not X(cx(0,First=0.,Room=0.)) and not X(cx(1,MakeSec=tm['Pistoleer']+9,SpaceSec=8.9))
    none=[ev[0],('Alive',ln(300.,20.,Units=0.,MakeSec=2.)),blk('Blue',Builds=1.,Lines=299.),blk('Red')]; u0=dict(UX,units=[]); assert not X(none,u=u0) and X([none[0],('Alive',ln(300.,20.,Units=0.,MakeSec=99.))]+none[2:],u=u0)
    print('검사의 폭 확인 맞음')
if __name__=='__main__':
    if sys.argv[1:]==['test']: test(); sys.exit()
    b,s=check(*sys.argv[1:4]); print('\n'.join(b)); print(('이상 '+str(len(b))+' · '+b[0] if b else '맞음')+' · '+s); sys.exit(bool(b))

#!/usr/bin/env python3
# 한 묶음이 끝날 때의 검사: 팔의 값이 게임 안에서 그대로 읽혔는가, 수입 · 지불 · 생산 시간이 맞는가, 수비 타워 행동이 정한 규칙대로인가, 새 오류가 없는가.
#   python3 -I check_run_bear.py <결과 폴더> <팔> <목록>      0 = 이상 없음, 1 = 이상. 마지막 줄이 요약
#   python3 -I check_run_bear.py test                      가짜 자료로 봐주는 것과 잡는 것을 확인
# 앞 시험의 check_run_siege.py 에서 만듦. 팔마다 다른 기준은 bearlib 의 EARLY(일찍 풀기) · BUILD(밀려도 짓기) · HOMEMINE(시작 채굴소 다시 짓기) · HOMETOWER(타워를 옆 칸에도 · 상한 4) · SIEGE(지난 시험의 타워 체력 2배 + 타워 잡는 유닛) · BEAR(이번 시험의 타워 체력 2100 + 타워 잡는 유닛 + 앞에서 맞아 주는 곰) · NEW(새 기록 칸이 있는 팔)로 가른다.
# 기준은 모두 「코드가 맞으면 언제나 참」인 것만 쓴다. 식마다 「가정:」 한 줄에 무엇을 믿고 있는지 적는다. 어긋나면 폭을 넓히지 말고 원인부터 찾는다.
import os,re,sys,statistics as stats
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from collections import Counter
from bearlib import *
from retcommon import play_errors
import framelog
from framelog import NONE,Frames
# 드문 긴 프레임: 게임은 프레임 단위로만 나아가므로 어떤 시각이든 최대 「프레임 한 번」 늦게 적힐 수 있다. 보통 프레임은 게임 시간 0.02 ~ 0.03초다.
# FRAME = 묻지 않고 봐주는 프레임 한 번의 폭. TimeManager.asset 의 Maximum Allowed Timestep(0.33333334초)에서 왔다.
# [2026-12-29 고침] 처음에는 이 값을 「게임 시간으로 프레임 하나의 상한」이라 믿었는데 틀렸다. 8배속 전체 로그에서 번호가 이어진(Frame 25005 → 25006) 프레임 하나가 0.6917초였다.
#   그렇다고 폭을 넓히면 진짜 오류를 놓친다. 그래서 FRAME 을 넘은 것은 「전체 로그에서 그 순간 실제로 잰 프레임(framelog.py)이 그만큼 길었을 때만」 맞다고 한다.
#   잰 프레임이 없거나(그 사이에 기록이 없었거나 여러 프레임일 수 있음) 모자라면 이상으로 남긴다. 아래에서 fm = 그 경기의 잰 프레임들.
FRAME=.3334
FEPS=.002             # 넷째 자리 반올림과 소수 더하기의 오차
fmax=lambda f: max(FRAME,f)
def two(fm,a,b):
    """[a, b] 사이의 프레임 두 번이 차지할 수 있는 가장 긴 시간. 재서 확인된 긴 프레임이 없으면 FRAME 두 번"""
    L=(fm.within(a,b)+[0.,0.])[:2]; return fmax(L[0])+fmax(L[1])
def late_ok(x,T,fm):
    """살펴보는 일이 정한 때보다 x 초 늦은 것이 맞는가: 살핌 간격 0.25초 + 프레임 두 번까지. T = 그 일이 적힌 시각(그 프레임의 끝)"""
    return x<=WAIT or x<=.25+two(fm,T-x,T-FEPS)+FEPS
def prod_bad(late,fr=()):
    """생산이 설정보다 늦은 초의 목록 → 이상 글자들. 한 표본은 프레임 한 번까지 봐주되 전체로는 늦지 않아야 한다. fr = 표본마다 「그 생산이 끝난 바로 그 프레임」의 잰 길이(확인 못 하면 0)"""
    # 가정: 생산은 프레임 단위로 끝나 최대 한 프레임 늦게 적히고, 대부분의 프레임은 0.05초보다 짧다
    o=[]; far=[x for x in late if x>.15]
    if [x for x in late if x<-.02]: o.append(f'생산이 설정보다 빨리 끝남 {min(late):.4f}')
    if y:=[(x,f) for x,f in zip(late,list(fr) or [0.]*len(late)) if x>FRAME and x>f+FEPS]: o.append(f'생산이 프레임 한 번보다 더 늦음 {max(y)[0]:.4f}(그 프레임을 잰 길이 '+(f'{max(y)[1]:.4f})' if max(y)[1] else '확인 안 됨)'))
    if late and stats.median(late)>.05: o.append(f'생산이 늦은 정도의 중앙값 {stats.median(late):.4f}')
    if len(far)>max(1,.05*len(late)): o.append(f'0.15초 넘게 늦은 생산이 {len(far)}/{len(late)}')
    return o
def prod_frames(S,scale):
    """생산 표본 [(경기, Prod 줄, 늦은 초, 잰 프레임들)] → (표본마다 그 늦음을 설명하는 프레임 길이, 따로 남길 글자들)
    [2026-12-29 고침] Prod 줄은 유닛이 「나온」 때(T) 적힌다. 나올 자리를 기다렸으면(Wait>0) 다 만들어진 것은 그 전이다. 늦음은 다 만들어진 프레임에서 생기므로 T 가 아니라 T-Wait 에 끝난 프레임을 본다.
    그 프레임이 번호로 확인되지 않은 틈(앞 시계 → 다 만들어진 시계)이면 아래를 모두 지킬 때만 틈을 프레임 하나로 보고, 반드시 이름을 적어 남긴다. 봐주는 폭(FRAME)은 그대로다"""
    # 가정: 게임은 그 프레임에 흐른 시간을 더한 바로 그 자리에서 다 됐는지 본다(TickProduction). 그래서 맞게 돌면 늦음은 다 만들어진 프레임보다 길 수 없다
    fr=[fm.at(d['T']-d['Wait']) for _,d,_,fm in S]; note=[]; known=[(x,f) for (_,_,x,_),f in zip(S,fr) if f]; broke=[x for x,f in known if x>f+FEPS]
    for i,((k,d,x,fm),f) in enumerate(zip(S,fr)):
        if f or x<=FRAME: continue
        P=d['T']-d['Wait']; g=fm.gap(P)
        if not g: continue
        a,size,most,ran=g; hidden=ran*scale
        # ① 앞 시계에서는 아직 다 안 됐어야 한다: 늦음 ≤ 틈   ② 번호와 시계 수로 세어 틈에 프레임이 최대 2개
        # ③ 2개일 수 있으면, 숨은 첫 프레임은 앞 시계의 프레임이 실제로 돈 시간 × 배속보다 짧을 수 없다. 그만큼 흐르면 이미 다 됐어야 하는데 거기서 안 됐으니 숨은 프레임은 없었다
        # ④ 그 말의 바탕(다 된 프레임에서 바로 알아챈다)이 이 묶음의 프레임을 잰 표본에서 하나도 어긋나지 않았다(잰 표본이 있어야 한다. 한 묶음에 몇 개뿐이라 57묶음을 모아 보니 75개 가운데 0개 어긋남)
        if not(x<=size+FEPS and most<=2 and (most==1 or hidden>size-x+FEPS) and known and not broke): continue
        fr[i]=size; note.append(f"[늦은 생산] {k} {d['Team']} {d['Type']} 다 만들어진 때 {P:.4f}(나온 때 {d['T']:.4f}) 늦음 {x:.4f} · 앞 시계 {a:.4f} 부터의 틈 {size:.4f} · 번호로는 프레임 최대 {most}개 · 숨은 프레임이 있었다면 {hidden:.3f}초 이상인데 {size-x:.4f}초면 다 됐어야 함 · 프레임을 잰 표본 {len(known)}개 가운데 어긋난 것 0")
    return fr,note
def last_gap(d,alive,income,f=0.):
    """기록 도구는 경기가 끝나는 마지막 프레임을 채굴 시간(MineSec)에 넣지 못한다. 게임은 그 프레임의 수입을 이미 주었다.
    마지막 줄(Last=1)에서만: 빠진 초 = 끝난 시각 - 그 팀의 모든 수입 줄에 적힌 시간(Sec)의 합. 1분 표본은 정각이 아니라 정각을 넘긴 첫 프레임에 끊기므로(예: 480.17초) 「60초로 나눈 나머지」로 세면 안 된다.
    프레임 한 번(0.3334초, 끝난 프레임을 재서 더 길었으면 그 길이 f. + 0.02초)을 넘으면 그만큼만 인정한다. 돌려주는 값 = 빠진 초 × 끝날 때 채굴소 수"""
    # 가정: 수입 줄들의 Sec 를 모두 더하면 경기 시간에서 마지막 한 프레임을 뺀 것이다
    if d.get('Last')!=1: return 0.
    m=[x['Mines'] for x in alive if x['Team']==d['Team'] and x.get('Last')==1]; wrote=sum(x['Sec'] for x in income if x['Team']==d['Team'])
    return min(max(0.,d['T']-wrote),fmax(f)+.02)*(m[0] if m else 0)
def inc_bad(e):
    """수입 줄의 [(들어온 골드 - 기대, 봐줄 폭(보통), 팔의 값, 기대, 그 줄의 채굴소가 생기거나 부서진 프레임들의 잰 길이 합(없으면 생략))] → 이상 글자들. 채굴소가 생기거나 부서진 순간이 긴 프레임이면 그 프레임만큼 어긋날 수 있다"""
    # 가정: 채굴소마다 수입은 초당 값 × 산 시간이고, 짓고 부서지는 순간만 한 프레임 어긋난다
    o=[]; far=[x for x in e if abs(x[0])>x[1]]
    if [x for x in e if abs(x[0])>1+x[2]*max(FRAME,*x[4:5],0.) and abs(x[0])>x[1]]: o.append(f'수입이 프레임 한 번보다 더 어긋남 {max((x[0] for x in e),key=abs):.2f}')
    if len(far)>max(1,.05*len(e)): o.append(f'수입이 어긋난 줄 {len(far)}/{len(e)}')
    if e and abs(sum(x[0] for x in e))>max(3,.002*sum(x[3] for x in e)): o.append(f'수입의 합이 {sum(x[0] for x in e):.1f} 어긋남')
    return o
T3G_CHECK=set(re.findall(r'UnitType\.(\w+) \}',open(D+'src-bear/Assets/_Project/Scripts/Domain/Building/ProductionLineUnits.cs').read().split('_unitsByFirstStage =')[1].split('};')[0]))-{'Tank','BloomFairy'}
assert T3G_CHECK==T3G,'3단계 유닛 표가 게임과 다름'
SPOT_ON=False        # 이번 시험은 두 팔 모두 빈 곳 공략을 끈다(가짜 자료 확인에서만 켠다)
WAIT=.25+2*FRAME      # 살펴보는 간격 0.25초 + 프레임 두 번까지 늦을 수 있다
POLL=.25              # 버티기를 살펴보는 간격(HomePollSec)
def ready_bad(d,fm=NONE):
    """켠 팔의 버티기 풀기: 「골드 ≥ Full 이고 빈 칸 있음」이 된 뒤 다음 살핌에서 풀렸는가(어떤 까닭으로든)
    가정: 살핌은 「지난 살핌 뒤 0.25초를 처음 넘긴 프레임」에 온다. 그래서 기다린 시간은 0.25초 + 그 마지막 프레임을 넘을 수 없다.
    0.5초 이하면 맞음. 0.5초를 넘으면 그 몫이 기록된 가장 긴 프레임 하나로 모두 설명되고(0.25 + ReadyFrame), 그 프레임이 0.3334초 안이거나 전체 로그에서 그 사이에 실제로 그 길이의 프레임을 쟀을 때만 맞음"""
    return d['ReadySec']>.5 and (d['ReadySec']>POLL+d['ReadyFrame']+FEPS or d['ReadyFrame']>FRAME+.001 and max(fm.within(d['T']-d['ReadySec']-FEPS,d['T']-FEPS),default=0)<d['ReadyFrame']-FEPS)
def home_bad(arm,m,H,R,u,hs,fm=NONE,tl=False):
    """[HOMEDEF] 기록 → 이상 글자들. H = 이 경기의 기록, R = 지출까지 섞인 순서(barlib.raw), u = 유닛 기록. hs 에 수를 더한다. tl = 타워 짓기의 새 기록이 있는 시험인가"""
    top=cap(arm); on=arm in BUILD; early_=arm in EARLY; new=arm in NEW; o=[]; K=lambda k: [d for x,d in H if x==k]; race=lambda t: m[t.lower()+'Race']; C=costs(arm); TC=tcost(arm)
    built,act,paid=K('Built'),[d for d in K('Built') if d['By']=='Action'],K('Paid')
    hs['on']+=len(K('On')); hs['act']+=len(act); hs['strat']+=len(built)-len(act); hs['spot']+=len(K('Spot')); hs['check']+=len(K('RallyCheck')); hs['walk']+=sum(d['Units'] for d in K('RallyCheck'))
    # 가정: 지은 타워마다 지음 · 지불 · 잃음(또는 남음)이 한 번씩 적힌다
    if len(K('End'))!=1: o.append(f"End 줄 {len(K('End'))}")
    if sum(1 for k,_ in R if k=='PAY')!=len(built): o.append(f"타워 {len(built)}개 가운데 값 낸 기록 {sum(1 for k,_ in R if k=='PAY')}")
    if len(built)!=len(K('Lost'))+len(K('Alive')): o.append('지은 타워 수 ≠ 잃은 수 + 남은 수')
    if len(act)!=len(paid): o.append(f'행동 타워 {len(act)} ≠ 지불 {len(paid)}')
    if not SPOT_ON and K('Spot')+K('SpotNone')+K('SpotEnd')+K('RallyCheck'): o.append('빈 곳 공략을 끈 팔에 그 기록이 있음')
    if len(K('Spot'))!=len(K('SpotEnd')): o.append('빈 곳 공략의 시작과 끝 수가 다름')
    if len(K('RallyCheck'))!=len(K('Spot'))+len([d for d in K('SpotEnd') if d['Reason']!='MatchEnd']): o.append('랠리 확인 줄 수가 맞지 않음')
    for d in K('RallyCheck'):
        if d['Changed']!=0 or d['Units']!=d['Before']: o.append(f"이미 나간 유닛의 랠리가 바뀜 T={d['T']} {d['Changed']:g}/{d['Units']:g}")
    # 가정: 타워는 놓은 뒤 값을 정확히 한 번 내고, 행동 타워의 자리는 성에서 1 ~ 2칸뿐이다
    for d in paid:
        a,b=map(int,d['Gold'].split('->')); c=TC[race(d['Team'])]
        if d['Ok']!=1 or a-b!=c or d['Cost']!=c: o.append(f"타워 값 T={d['T']} {d['Gold']} (값 {c})")
        if d['Dist'] not in(1,2): o.append(f"자리 T={d['T']} 성에서 {d['Dist']:g}칸")
    if not tl and K('NoTile')+K('BesideEnd')+[d for d in paid if 'Pick' in d]: o.append('기록이 없어야 할 시험에 새 타워 기록이 있음')
    if tl: o+=tower_bad(arm,K,hs)
    dead={x[1]:x[0] for x in u['deaths']} if u else {}
    for t in('Blue','Red'):
        st=None; last=-99; enq=[]; alive=set(); none=None; spot=None; put={}; first=None
        for k,d in R:
            if d.get('Team')!=t: continue
            T=d.get('T',0); w=f"{t} T={T:g}"
            # 가정(켜기): 상대가 2기 이상 많고 8칸 안에 적이 있고 생산 건물이 있고, 앞의 풀기에서 30초가 지났고, 상대 3단계 유닛이 없다
            if k=='On':
                if st: o.append(f'{w} 켜진 채 다시 켜짐')
                st=d['To']; enq=[]
                if not(d['Enemies']-d['Allies']>=2 and d['Near']>=1 and d['Barracks']>=1): o.append(f'{w} 켜는 조건이 아님')
                if T-last<30-.02: o.append(f'{w} 푼 지 {T-last:.1f}초 만에 다시 켜짐')
                # 가정: 타워가 상한(끈 팔 2, 켠 팔 4)만큼 있으면 바로 버티기, 아니면 타워 상태다. 적힌 타워 수는 지음 · 부서짐 기록으로 센 성 6칸 안의 타워 수와 같다
                if (st=='Hold')!=(d['Towers']>=top): o.append(f"{w} 타워 {d['Towers']:g}개인데 {st}")
                if tl and d['Towers']!=len(alive): o.append(f"{w} 켤 때의 타워 수 {d['Towers']:g} ≠ 기록으로 센 것 {len(alive)}")
                hs['ontw'][int(d['Towers'])]+=1
                if u and [x for x in u['units'] if x[1]!=t[0] and x[2] in T3G and x[4]<T-1 and dead.get(x[0],1e9)>T+1]: o.append(f'{w} 상대 3단계 유닛이 있는데 켜짐')
            elif k=='Paid':
                if st!='Tower': o.append(f'{w} 타워 상태가 아닌데 지음')
                if tl and d['Towers']!=f'{len(alive)-1}->{len(alive)}': o.append(f"{w} 지을 때의 타워 수 {d['Towers']} ≠ 기록으로 센 것 {len(alive)-1}->{len(alive)}")
                hs['pdtw'][len(alive)]+=1
            elif k=='NoTile':
                if st!='Tower' or d['Towers']!=len(alive): o.append(f"{w} 지을 칸 없음이 타워 상태가 아니거나 타워 수가 다름 {d['Towers']:g}/{len(alive)}")
                none=T
            elif k=='Hold':
                if st!='Tower': o.append(f'{w} 타워 상태가 아닌데 버티기로')
                st='Hold'
            elif k=='Built':
                if d['Dist']<=6: alive.add(d['Id'])
                if d['By']=='Action' and (len(alive)>top or st!='Tower'): o.append(f'{w} 행동 타워가 상한 {top}개를 넘거나 때가 아님')
                if d['By']!='Action' and st: o.append(f'{w} 모으는 중에 전략 타워')
            elif k=='Lost': alive.discard(d['Id'])
            # 가정(모으기): 타워 상태와 버티기 동안 타워 · 채굴소 말고는 돈을 쓰지 않는다. 켠 팔은 버티기에서 더 짓기 · 올리기와 그 첫 주문만 예외
            elif k=='UNITENQ' or (k=='STEPDONE' and d['Kind'] not in('Mine','HomeTower')):
                if st: enq.append((k,T,d.get('Type',d.get('What')),d.get('Kind')))
            elif k in('XBuild','XUpgrade'):
                # 켠 팔의 버티기에서 허용된 지출을 목록에서 지운다. 가정: 지출 줄 → 그 건물의 첫 주문(있으면) → [EXTRA] 줄 차례로 한 프레임에 적힌다
                if on and st=='Hold':
                    i=len(enq)-1
                    if i>=0 and enq[i][0]=='UNITENQ' and (k=='XUpgrade' or enq[i][2]==d['FirstType']) and (k=='XUpgrade' or d['First']==1): i-=1
                    if i>=0 and enq[i][0]=='STEPDONE' and enq[i][3]==dict(XBuild='ExtraPlace',XUpgrade='ExtraUpgrade')[k] and enq[i][2]==d['Type'] and all(abs(e[1]-T)<=.06 for e in enq[i:]): del enq[i:]
                    else: o.append(f'{w} 버티는 중의 {k[1:]} 에 맞는 지출 기록이 없음 {enq[-2:]}')
            elif k in('Release','Close'):
                if st!=d['From']: o.append(f"{w} {st} 인데 {d['From']} 에서 풀림")
                # 가정: 타워 상태는 25초, 버티기는 45초에 끝나고, 0.25초마다 살피므로 그만큼 + 프레임 두 번까지 늦는다
                for s,x in(('TowerSec',25),('HoldSec',45)):
                    if not late_ok(d[s]-x,T,fm): o.append(f'{w} {s} {d[s]:g}')
                # 가정: 지을 칸이 없으면 같은 프레임에 칸 수를 적고 바로 푼다
                if tl and (none==T)!=(d['Reason']=='NoTile'): o.append(f"{w} 지을 칸 없음 기록과 푼 까닭이 안 맞음 {d['Reason']}")
                if k=='Close':
                    if enq: o.append(f'{w} 모으는 중에 지출 {enq[:2]}')
                    st=None; continue
                hs['rel'][d['Reason']]=hs['rel'].get(d['Reason'],0)+1; hs['put'].append(int(d['Put'])); a,b=map(int,d['Gold'].split('->')); n=[x.split(':') for x in d['Units'].split(',')] if d['Units']!='-' else []
                early=d['EmptyLines']<d['Lines']; hs['early']+=r_gold(d) and early; hs['late']+=r_gold(d) and not early
                # 묶음 주문은 Release 줄 바로 앞에 적힌다(UNITENQ 의 시각은 0.1초로 반올림된 값). 그 밖의 지출이 모으는 동안 있었으면 잘못이다
                own=enq[len(enq)-len(n):] if n else []; rest=enq[:len(enq)-len(n)]
                if rest or [x[2] for x in own]!=[y for _,y in n] or any(abs(x[1]-T)>.06 for x in own): o.append(f'{w} 모으는 중에 지출 {rest[:2]} 또는 묶음 주문이 기록과 다름')
                if not len(n)==d['Put']<=d['Want'] or a-b!=d['Spent'] or sum(C[y] for _,y in n)!=d['Spent'] or b<0: o.append(f'{w} 묶음의 수나 값이 안 맞음')
                # 가정: 묶음은 건물마다 「만드는 것 1 + 대기 1」까지만 채운다
                if any([x for x,_ in n].count(x)>2 for x,_ in n): o.append(f'{w} 한 건물에 3기 이상')
                if d['Put']<d['Want'] and d['Value']<=a: hs['short']+=1      # 돈은 있는데 덜 넣음(인구가 찼을 때만 있을 수 있다)
                if new:
                    ref=[x.split(':')[2] for x in d['Refused'].split(',')] if d['Refused']!='-' else []; hs['pop']+=ref.count('Pop'); hs['queue']+=ref.count('Queue')
                    # 가정: 거절된 건물은 그 자리에서 빠지므로, 못 넣은 수는 거절 수 이상 그 두 배 이하이고, 거절이 없으면 0이다
                    if not len(ref)<=d['Want']-d['Put']<=2*len(ref): o.append(f"{w} 못 넣은 {d['Want']-d['Put']:g}기에 거절 {len(ref)}건")
                    # 가정: 값은 싼 것부터가 아니라 차례대로 내지만, 가진 골드가 모두의 값(Value) 이상이면 골드 때문에 거절될 수 없다
                    if 'Gold' in ref and d['Value']<=a: o.append(f'{w} 골드가 충분한데 골드 부족으로 거절')
                    if d['From']=='Hold': hs['ready'].append(d['ReadySec'])
                    elif d['ReadySec']!=0: o.append(f"{w} 타워 상태에서 풀었는데 ReadySec {d['ReadySec']:g}")
                    if early_ and d['From']=='Hold' and ready_bad(d,fm): o.append(f"{w} 준비된 뒤 {d['ReadySec']:g}초나 기다림(가장 긴 프레임 {d['ReadyFrame']:g})")
                # Gold 의 가정. 일찍 풀지 않는 팔: 모든 줄이 비었을 때만 풀므로 건물마다 정확히 2기를 넣으려 하고, 인구 · 큐로 거절된 건물만 덜 들어간다. 일찍 푸는 팔: 빈 칸이 있으면 풀고, 골드 ≥ Full ≥ 빈 칸의 값이라 인구 · 큐 거절 말고는 모두 들어가며, 그때 쓴 골드는 빈 칸의 값과 같다
                full=d['OpenLines']>=1 and d['Value']<=d['Full'] and (d['Put']==d['Want'] and d['Spent']==d['Value'] or d['Put']<d['Want'] and d['Refused']!='-' and ':Gold' not in d['Refused']) if early_ else d['EmptyLines']==d['Lines'] and d['Want']==2*d['Lines'] and (d['Put']==d['Want'] or new and d['Refused']!='-' and ':Gold' not in d['Refused'])
                # 나머지 까닭의 가정: 이름에 적힌 조건이 그 순간 참이다
                r=d['Reason']; ok=dict(Gold=a>=d['Full'] and d['Lines']>0 and full and st=='Hold',Time45=45<=d['HoldSec'] and late_ok(d['HoldSec']-45,T,fm),Tower25=st=='Tower' and 25<=d['TowerSec'] and late_ok(d['TowerSec']-25,T,fm),Clear=10<=d['ClearSec'] and late_ok(d['ClearSec']-10,T,fm) and d['Near']==0,CastleNear=st=='Hold' and d['Danger']>=1 and d['Towers']==0,
                    CastleHp=d['CastleLoss']>=.1*HP[arm],NoIncome=True,Enemy3=True,NoBarracks=d['Barracks']==0,TowerLost=d['Towers']==0,NoTile=st=='Tower').get(r)
                if not ok: o.append(f'{w} 푸는 조건이 이상함 {r}')
                # 가정: 급해도 「건물마다 1기」를 넣을 돈과 칸이 될 때까지는 풀지 않는다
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
                if (d['Reason']=='Count')!=(d['Out']==spot['Units']) and d['Reason']!='MatchEnd' or d['Sec']>40+two(fm,T-1,T-FEPS): o.append(f"{w} 빈 곳 끝 {d['Reason']} {d['Out']:g}/{spot['Units']:g} {d['Sec']:g}초")
                spot=None
        if st: o.append(f'{t} 가 켜진 채 닫히지 않음')
    return o
def siege_bad(arm,m,Y,H,u,hs,sl,P=()):
    """[SIEGE] 기록 → 이상 글자들. Y = 이 경기의 기록, H = 타워의 기록([HOMEDEF]), u = 유닛 기록, sl = 이 기록이 있어야 하는 시험인가, P = 건물 보호막의 기록([SKILL-SHIELD]). hs 에 배수마다 찍힌 횟수를 더한다"""
    if not sl: return ['기록이 없어야 할 시험에 [SIEGE] 줄이 있음'] if Y else []
    o=[]; K=lambda k: [d for x,d in Y if x==k]; h=lambda k: {(d['Team'],d['Id']):d for x,d in H if x==k}; hp=towerhp(arm); foe=dict(Blue='Red',Red='Blue'); E=K('End'); T_=K('Tower'); see=hs['siege']
    if len(E)!=1: return [f'[SIEGE] End 줄 {len(E)}']
    built,lost,alive=h('Built'),h('Lost'),h('Alive'); mine={k_:{(d['Team'],d['Id']):d for d in T_ if d['End']==k_} for k_ in('Lost','Alive')}
    # 가정: 두 기록기는 같은 타워를 같은 끝으로 적는다
    if set(mine['Lost'])!=set(lost) or set(mine['Alive'])!=set(alive) or len(T_)!=len(built) or (E[0]['Built'],E[0]['Lost'],E[0]['Alive'])!=(len(built),len(lost),len(alive)): o.append(f"두 타워 기록이 다름: 부서짐 {len(mine['Lost'])}/{len(lost)} 남음 {len(mine['Alive'])}/{len(alive)} 지음 {len(T_)}/{len(built)}")
    # 가정: 타워는 놓일 때부터 이 팔의 체력을 갖는다
    for d in built.values():
        if d['Hp']!=hp: o.append(f"놓인 타워 {d['Id']:g} 의 체력 {d['Hp']:g} (기대 {hp})")
    hit=Counter(); raw=Counter(); fin=Counter(); bh=Counter(); bk=Counter()      # (때린 팀, 종류)마다 타워에 준 것
    A=absorbed(P); big=Counter()      # 건물마다 보호막이 대신 받은 피해의 (아래, 위) · (때린 팀, 종류)마다 타워에 준 가장 큰 한 번
    for d in K('Out'):
        for b,x,y,_ in plist(d['Pairs']):
            if b=='AutoTower': big[d['Team'],d['Type']]=max(big[d['Team'],d['Type']],y)
    # 가정: 건물 보호막은 묶음마다 끝 줄(합계)이 하나씩 있다. 남은 보호막은 경기가 끝날 때 모두 닫힌다
    e_=Counter((d['TargetTeam'],d['Seq']) for k_,d in P if k_=='Ended')
    for z in sorted({(d['TargetTeam'],d['Seq']) for _,d in P}):
        if e_[z]!=1: o.append(f'{z[0]} 건물 보호막 {z[1]:g} 의 끝 줄 {e_[z]}')
    for d in T_:
        w=f"{d['Team']} 타워 {d['Id']:g}"; B_=by(d['By']); f=sum(x[2] for x in B_.values()); p=sum(x[3] for x in B_.values()); see['tower']+=1; q=foe[d['Team']]
        # 가정: 남은 체력 = 최대 체력 - 줄어든 체력의 합 + 회복. 부서진 타워는 0, 남은 타워는 0보다 크다
        if d['Max']!=hp or d['Hp']!=hp-p+d['Healed'] or (d['Hp']==0)!=(d['End']=='Lost'): o.append(f"{w} 체력 {d['Max']:g} - {p} + {d['Healed']:g} ≠ {d['Hp']:g} ({d['End']})")
        if (d['First']=='-')!=(not B_) or (d['Last']=='-')!=(not B_) or B_ and not (d['BuiltAt']<=d['First']<=d['T'] and d['Last'] in B_): o.append(f"{w} 처음 맞은 때 {d['First']} · 마지막 {d['Last']}")
        # 가정: 배수 뒤 피해는 그대로 체력에서 빠진다. 모자라는 것은 둘뿐이다: 부순 마지막 한 번(남은 체력보다 큰 피해), 그리고 건물 보호막이 대신 받은 양(초월 AI 의 「신목의 각성」).
        # 보호막의 양은 게임이 그 경기에 적은 기록에서 이 타워의 것만 더한다(lo ~ hi, 정확히 알면 둘이 같다). 보호막이 없던 타워는 0 이라 예전과 똑같이 한 치도 봐주지 않는다
        lo,hi=absorbed_by(A,d['Team'],d['Id']); early_=sum(x[2]-x[3] for k_,x in B_.items() if k_!=d['Last'])      # early_ = 마지막에 때린 종류가 아닌 것에서 모자란 피해. 보호막 말고는 까닭이 없다
        for k_,(n,r_,f_,p_,un) in B_.items():
            z=('None' if k_=='Skill' else q,k_); hit[z]+=n; raw[z]+=r_; fin[z]+=f_      # 스킬은 어느 팀의 것인지 적지 않는다
            if f_!=r_*mult_out(arm,k_,'AutoTower'): o.append(f"{w} {k_} 의 피해 {r_} → {f_} (기대 {mult_out(arm,k_,'AutoTower')}배)")
            if p_>f_ or p_!=f_ and k_!=d['Last'] and hi==0 or un>n or (un==0)!=(k_=='Skill'): o.append(f"{w} {k_} 의 피해 {f_} · 줄어든 체력 {p_} · 유닛 {un}/{n}")
        sh=f' (보호막이 받은 양 {lo}~{hi})' if hi or lo else ''
        if d['End']=='Alive' and not lo<=f-p<=hi: o.append(f'{w} 남았는데 피해 {f} 와 줄어든 체력 {p} 이 다름{sh}')
        # 부서진 타워: 모자란 피해 = 보호막 + 마지막 한 번의 초과분(0 이상, 그 종류의 가장 큰 한 번보다 작다). 보호막이 있던 타워만 본다
        if d['End']=='Lost' and (hi or lo) and (early_>hi or f-p<lo or f-p-hi>=big['None' if d['Last']=='Skill' else q,d['Last']]): o.append(f'{w} 부서졌는데 피해 {f} 와 줄어든 체력 {p} 의 차이가 보호막과 마지막 한 번으로 설명되지 않음{sh}')
        if hi or lo: hs['shield'].append((d['End'],f-p,lo,hi))
        # 곰의 싸움은 By 의 곰 칸과 같아야 한다
        D_=duels(d['Bears']); b=B_.get('BearGuard',(0,0,0,0,0))
        if (sum(x[4] for x in D_),sum(x[5] for x in D_),sum(x[4]>0 for x in D_))!=(b[0],b[3],b[4]): o.append(f"{w} 곰의 싸움 합이 안 맞음")
        for x in D_: bh[q,x[0]]+=x[4]
        if d['End']=='Lost': see['last '+d['Last']]+=1; bk[q]+=d['Last']=='BearGuard'
    # 가정: 한 번 한 번의 배수가 정확히 이 팔의 규칙이다. 타워 것은 타워마다 적은 합과 같다
    oh=Counter(); or_=Counter(); of=Counter()
    for d in K('Out'):
        for b,x,y,n in plist(d['Pairs']):
            k_=mult_out(arm,d['Type'],b)
            if y!=x*k_ or x<=0: o.append(f"{d['Team']} {d['Type']} → {b} 피해 {x} → {y} {n}번 (기대 {k_}배)")
            if x>0: see[f"{d['Type'] if d['Type'] in('Tank','InfernoSpirit','Sniper','BearGuard','CannonCart') else '그 밖'} → {'타워' if b=='AutoTower' else '다른 건물'} x{y/x:g}"]+=n
            if b=='AutoTower': k2=(d['Team'],d['Type']); oh[k2]+=n; or_[k2]+=x*n; of[k2]+=y*n
    if (+oh,+or_,+of)!=(+hit,+raw,+fin): o.append(f'타워에 준 피해: 타워마다의 합과 종류마다의 합이 다름')
    ih=Counter(); ib=Counter(); ia=Counter(); hp_=0
    for d in K('In'):
        # 가정: 인간 타워는 포탄, 정령 · 초월 타워는 즉발이다
        if (d['Writer']=='Shell')!=(m[foe[d['Team']].lower()+'Race']=='Human'): o.append(f"{d['Team']} 가 맞은 타워 종류 {d['Writer']}")
        hp_+=d['Hp']; f=0
        for _,x,y,n in plist(d['Pairs']):
            f+=y*n
            if not 0<x<=210 or y!=tower_hit(arm,d['Type'],x): o.append(f"타워 → {d['Team']} {d['Type']} 피해 {x} → {y} {n}번 (기대 {tower_hit(arm,d['Type'],x)})")
            see[f"타워({'포탄' if d['Writer']=='Shell' else '즉발'}) → {'곰' if d['Type']=='BearGuard' else '그 밖'} x{'1' if y==x else '0.35' if arm in BEAR else '0.5'}"]+=n
            if d['Type']=='BearGuard': ih[d['Team']]+=n; ib[d['Team']]+=x*n; ia[d['Team']]+=y*n
        if not 0<=d['Hp']<=f: o.append(f"타워 → {d['Team']} {d['Type']} 잃은 체력 {d['Hp']:g} > 피해 {f}")
    # 가정: 타워의 기록([HOMEDEF] Damage)의 합 + 이미 부서진 타워의 포탄 = 유닛이 잃은 체력의 합
    q=sum(d['Damage'] for d in [*lost.values(),*alive.values()])
    if q+E[0]['Orphan']!=hp_: o.append(f"타워가 준 피해 {q:g} + {E[0]['Orphan']:g} ≠ 유닛이 잃은 체력 {hp_:g}")
    U={x[0]:x for x in u['units']} if u else {}; dead={x[1] for x in u['deaths']} if u else set(); Z=K('Bear')
    for d in Z:
        w=f"{d['Team']} 곰 {d['Id']:g}"; x=U.get(int(d['Id']))
        # 가정: 곰은 유닛 기록에도 곰이고, 죽은 것과 남은 것이 같다
        if u and (not x or x[2]!='BearGuard' or x[1]!=d['Team'][0] or (int(d['Id']) in dead)!=(d['End']!='Alive')): o.append(f'{w} 유닛 기록과 다름')
        if d['Hits']!=bh.pop((d['Team'],int(d['Id'])),0) or d['Took']>d['After'] or d['After']>d['Before']: o.append(f'{w} 의 합이 안 맞음')
        see['곰']+=1; see['타워를 때린 곰']+=d['Hits']>0; see['타워에 죽은 곰']+=d['End']=='Tower'
    if +bh: o.append('곰의 줄이 빠짐')
    for t in('Blue','Red'):
        z=[d for d in Z if d['Team']==t]
        if tuple(sum(d[k_] for d in z) for k_ in('Shots','Before','After','Kills'))!=(ih[t],ib[t],ia[t],bk[t]): o.append(f'{t} 곰의 줄을 더한 것이 맞은 피해 · 부순 타워 기록과 다름')
    return o
def bear_bad(arm,m,Q,Y,u,hs,bl,fm=NONE):
    """[BEAR] 기록 → 이상 글자들. Q = 이 경기의 기록, Y = [SIEGE] 의 기록, u = 유닛 기록, bl = 이 기록이 있어야 하는 시험인가. hs 에 찍힌 횟수를 더한다. 「가정:」마다 확인한 코드를 적는다(이름은 src-bear 의 파일과 메서드)"""
    if not bl: return ['기록이 없어야 할 시험에 [BEAR] 줄이 있음'] if Q else []
    o=[]; on=arm in BEAR; K=lambda k: [d for x,d in Q if x==k]; Z=lambda k: [d for x,d in Y if x==k]; foe=dict(Blue='Red',Red='Blue'); see=hs['bear']; E=K('End'); TW=('Tower','TowerShell')
    if len(E)!=1: return [f'[BEAR] End 줄 {len(E)}']
    T_={(d['Team'],d['Id']):d for d in K('Tower')}; S_={(d['Team'],d['Id']):d for d in Z('Tower')}
    # 가정: 두 기록기([SIEGE] · [BEAR])는 같은 알림(OnBuildingPlaced · OnBuildingDied)을 듣고 같은 타워를 같은 끝으로 적는다(BalancingSiegeLog.cs · BalancingBearLog.cs 의 OnPlaced · OnBuildingDied)
    if len(T_)!=len(K('Tower')) or {k:d['End'] for k,d in T_.items()}!={k:d['End'] for k,d in S_.items()}: return [f'[BEAR] 타워 {len(T_)} 와 [SIEGE] 타워 {len(S_)} 가 다름']
    shots=Counter(); atb=Counter(); inb=Counter()
    for k,d in T_.items():
        w=f'{k[0]} 타워 {k[1]:g}'; W=would(d['Would']); swap=sum(W.values()); f=foe[k[0]]; t0=S_[k]['BuiltAt']; live=d['T']-t0; slack=fmax(fm.at(t0))+fmax(fm.at(d['T']))+FEPS
        shots[f]+=d['Shots']; atb[f]+=d['AtBear']; inb[f]+=d['BearIn']
        # 가정: 후보는 게임의 표적 고르기(TowerCombatUseCase.FindNearestEnemyUnit)가 「적 · 살아 있음 · 사거리 안 · 인간이면 정면 120도 안」을 모두 거른 뒤 알려 준 것이고, 가장 가까운 유닛과 곰은 기록기가 따로 골랐다(OnScanNote. 거리가 같으면 게임처럼 먼저 본 쪽).
        #   쏜 표적은 발사가 정말 된 뒤에 알린다(Tick 의 ExecuteTowerAttack 이 true 인 자리). 그래서 표적 규칙에는 프레임 · 반올림의 폭이 없다: 한 발도 어긋나면 안 된다
        if d['Shots']!=d['Nearest']+swap or 'None' in W: o.append(f"{w} 쏜 수 {d['Shots']:g} ≠ 가장 가까운 유닛 {d['Nearest']:g} + 다른 표적 {swap}")
        if not on and swap: o.append(f'{w} 끈 팔인데 가장 가까운 유닛이 아닌 것을 {swap}번 쏨')
        if on:
            # 가정: 켠 팔은 쏠 수 있는 곰이 있으면 늘 가장 가까운 곰을(BearTankTrial.PickTarget), 없으면 늘 가장 가까운 유닛을 쏜다
            if not d['AtNearBear']==d['AtBear']==d['BearIn']: o.append(f"{w} 쏠 수 있는 곰이 있던 {d['BearIn']:g}발 가운데 가장 가까운 곰을 쏜 것 {d['AtNearBear']:g} · 곰을 쏜 것 {d['AtBear']:g}")
            if d['Plain']!=d['Shots']-d['BearIn']: o.append(f"{w} 곰이 없던 {d['Shots']-d['BearIn']:g}발 가운데 가장 가까운 유닛을 쏜 것 {d['Plain']:g}")
            if 'BearGuard' in W: o.append(f'{w} 원래 규칙이면 다른 곰을 쐈을 발이 있음 {W}')
        elif d['AtNearBear']!=d['AtBear'] or d['AtBear']>d['BearIn'] or d['Plain']!=d['Shots']-d['BearIn']: o.append(f'{w} 끈 팔의 표적 수가 안 맞음')
        # 가정: 쿨다운은 쏜 직후 5초로 되돌고(Values 의 Towers=…/5/… 로 확인) 프레임 시간만큼만 준다. 그래서 산 시간에 쏠 수 있는 수에는 위가 있다
        if d['Shots']>(live+slack)/5+1: o.append(f"{w} 산 {live:.2f}초에 {d['Shots']:g}발")
        # 가정: 세 시간은 매 프레임 한 번씩, 그 프레임의 길이만큼 더한다(BalancingBearLog.Tick). BearSec 와 AllySec 는 겹치지 않는다. 지은 프레임과 끝난 프레임만 넘칠 수 있다
        if not -FEPS<=d['WithSec']<=d['BearSec']+FEPS or d['BearSec']+d['AllySec']>live+slack: o.append(f"{w} 산 {live:.2f}초에 곰 {d['BearSec']:g} · 함께 {d['WithSec']:g} · 곰 없이 {d['AllySec']:g}초")
        if d['WithKills']>d['WithHits'] or d['AllyKills']>d['AllyHits']: o.append(f'{w} 죽은 수가 맞은 수보다 많음')
        for x,y in(('쏨',d['Shots']),('쏠 수 있는 곰이 있던 발',d['BearIn']),('곰을 쏨',d['AtBear']),('곰이 있는데 다른 유닛을 쏨',d['BearIn']-d['AtBear']),('곰이 대신 맞음',swap)): see[x]+=int(y)
    # 가정: 타워가 준 피해는 모두 HomeDefenseTrial.TowerHit 을 한 번 지난다(ExecuteTowerAttack 즉발 · ApplyTowerProjectileImpact 착탄). 맞은 것 = 곰이 있을 때 아군 + 곰이 없을 때 아군 + 곰(선 타워의 것) + 이미 부서진 타워의 포탄
    hits=sum(n for d in Z('In') for _,_,_,n in plist(d['Pairs'])); bs=sum(x[6] for d in Z('Tower') for x in duels(d['Bears'])); q=sum(d['WithHits']+d['AllyHits'] for d in T_.values())
    if q+bs+E[0]['Orphan']!=hits: o.append(f"타워에 맞은 {hits}번 ≠ 곰이 아닌 유닛 {q:g} + 곰 {bs} + 부서진 타워의 포탄 {E[0]['Orphan']:g}")
    # 가정: 곰의 기록 [SIEGE] In 과 [BEAR] In 은 같은 피해를 서로 다른 자리에서 적었다(TowerSiegeTrial.DamageFromTower · IncomingDamage.Apply 의 끝)
    I={(d['Team'],d['Writer']):plist(d['Pairs']) for d in K('In')}; nm=dict(Tower='Tower',Shell='TowerShell')
    if {k:sorted(v) for k,v in I.items() if k[1] in TW}!={(d['Team'],nm[d['Writer']]):sorted(plist(d['Pairs'])) for d in Z('In') if d['Type']=='BearGuard'}: o.append('곰이 타워에게 받은 피해가 두 기록에서 다름')
    for (t,wr),v in I.items():
        # 가정: 배수 전 = 방어 연구 감쇄와 대지의 갑주까지 끝난 값, 배수 뒤 = 보호막 앞의 값(IncomingDamage.Apply). 서버의 피해 여섯 자리가 모두 이 메서드를 지난다. 곱하기는 정수로만 하므로 폭이 없다
        for _,x,y,n in v:
            if x<=0 or y!=bear_hit(arm,wr,x): o.append(f'{t} 곰 {wr} 피해 {x} → {y} {n}번 (기대 {bear_hit(arm,wr,x)})')
            see[f"곰이 받은 {wr} x{'1' if y==x else '0.35' if wr in TW else '0.7'}"]+=n
        if wr in TW:
            # 가정: 타워의 포탄과 즉발은 고른 표적에게만 들어간다(ProjectileDelivery 는 발사 때의 unitTarget 으로 부른다). 연막 · 이미 죽은 표적 때문에 맞은 수는 쏜 수보다 적을 수 있지만 많을 수는 없다
            if sum(x[3] for x in v)>atb[t]: o.append(f'{t} 곰이 타워에 맞은 수 {sum(x[3] for x in v)} > 타워가 곰을 쏜 수 {atb[t]}')
    L=K('Life'); ids={(d['Team'][0],int(d['Id'])):d for d in L}; sb={(d['Team'],d['Id']):d for d in Z('Bear')}; tot=Counter()
    # 가정: 곰은 모두 OnUnitSpawned 로 태어난다(UnitSpawnUseCase 의 두 자리). 유닛 기록은 표본 · 생산 알림 · 죽음에서 본 유닛이라 같은 곰들이어야 한다
    if len(ids)!=len(L) or E[0]['Born']!=len(L): o.append(f"곰의 줄 {len(L)} · 태어난 수 {E[0]['Born']:g}")
    if u:
        ub={(x[1],x[0]) for x in u['units'] if x[2]=='BearGuard'}; dead={x[1] for x in u['deaths']}
        if ub!=set(ids): o.append(f'유닛 기록의 곰과 다름: 유닛 기록에만 {sorted(ub-set(ids))[:3]} · 여기에만 {sorted(set(ids)-ub)[:3]}')
        for k,d in ids.items():
            if (k[1] in dead)!=(d['End']!='Alive'): o.append(f"곰 {k[1]} 의 죽음이 유닛 기록과 다름({d['End']})")
    for k,d in ids.items():
        w=f"{d['Team']} 곰 {k[1]}"; P=took(d['Took']); live=d['T']-d['Born']; lost=sum(x[4] for x in P.values()); fin={x if x!='TowerShell' else 'Tower' for x in P}; see['곰']+=1; see['남은 곰' if d['End']=='Alive' else '죽은 곰 '+d['End']]+=1
        # 가정: 곰의 체력을 줄이는 것은 UnitData.TakeDamage 뿐이고 서버에서는 헬퍼(IncomingDamage.Apply)만 부른다. 헬퍼 밖에서 준 체력(Unseen)이 1이라도 있으면 덮지 못한 경로가 있다는 뜻이다
        if d['Unseen']!=0: o.append(f"{w} 헬퍼를 지나지 않고 준 체력 {d['Unseen']:g}")
        # 가정: 태어날 때 체력은 최대이고 최대는 바뀌지 않는다(UnitData 의 MaxHp 는 get 전용). 남은 체력 = 최대 - 줄어든 체력 + 회복. 회복은 최대에서, 피해는 0에서 잘린 뒤의 체력 차이로 잰다
        if d['Hp']!=d['Max']-lost+d['Healed'] or d['Healed']<0 or (d['Hp']==0)!=(d['End']!='Alive'): o.append(f"{w} 체력 {d['Max']:g} - {lost} + {d['Healed']:g} ≠ {d['Hp']:g} ({d['End']})")
        if d['End']!='Alive' and d['End'] not in fin: o.append(f"{w} 맞지 않은 경로 {d['End']} 에 죽음")
        for wr,(n,x,y,sh,ls,ov) in P.items():
            tot[d['Team'],wr,'n']+=n; tot[d['Team'],wr,'x']+=x; tot[d['Team'],wr,'y']+=y; see['곰의 보호막이 받음']+=sh
            # 가정: 배수 뒤 = 보호막이 받은 것 + 줄어든 체력 + 초과분. 보호막은 들어온 피해까지만 받고(AbsorbShield), 초과분은 죽인 마지막 한 번에서만 생긴다(TakeDamage 가 0 에서 자름)
            if y!=sh+ls+ov or min(sh,ls,ov)<0 or ov and not(d['End']!='Alive' and (wr if wr!='TowerShell' else 'Tower')==d['End']): o.append(f'{w} {wr} 피해 {y} = 보호막 {sh} + 체력 {ls} + 초과 {ov} ({d["End"]})')
        b=sb.pop((d['Team'],d['Id']),None); t=[sum(P[x][i] for x in TW if x in P) for i in range(6)]
        # 가정: [SIEGE] Bear 줄은 타워와 싸운 곰에게만 있고, 타워에 맞은 횟수 · 배수 전후 · 잃은 체력 · 타워에 죽었나가 같다
        if (t[0],t[1],t[2],t[4],d['End']=='Tower')!=((b['Shots'],b['Before'],b['After'],b['Took'],b['End']=='Tower') if b else (0,0,0,0,False)): o.append(f'{w} 타워에게 받은 것이 두 기록에서 다름')
        # 가정: RangeSec 도 프레임마다 더한다. 처음 들어간 때는 태어난 뒤다
        if d['RangeSec']>live+fmax(fm.at(d['Born']))+fmax(fm.at(d['T']))+FEPS or d['RangeHits']>t[0] or (d['FirstRange']==-1)!=(d['RangeSec']==0) or d['FirstRange']!=-1 and not d['Born']<=d['FirstRange']<=d['T']+FEPS: o.append(f"{w} 산 {live:.2f}초 · 타워 앞 {d['RangeSec']:g}초 · 처음 {d['FirstRange']:g}")
        see['곰이 타워 앞에 있던 초']+=float(d['RangeSec']); see['곰이 타워에 맞은 발']+=t[0]
    if sb: o.append('[SIEGE] 에만 있는 곰')
    q=Counter()
    for (t,wr),v in I.items(): q[t,wr,'n']+=sum(x[3] for x in v); q[t,wr,'x']+=sum(x[1]*x[3] for x in v); q[t,wr,'y']+=sum(x[2]*x[3] for x in v)
    if +q!=+tot: o.append('곰이 받은 피해: 곰마다의 합과 경로마다의 합이 다름')
    return o
def tower_bad(arm,K,hs):
    """타워 짓기의 새 기록 → 이상 글자들. K(줄 이름) = 그 줄들. 어느 칸을 골랐고, 그때 칸이 몇이었고, 옆 생산 건물에 나올 칸이 몇 남았나"""
    o=[]; on=arm in HOMETOWER; top=cap(arm); pairs_=0; ids={}
    def cells(w,d):
        # 가정: 적힌 옆 칸 수 = 적힌 「남을 나올 칸」의 개수, 그중 2칸 이상인 것이 쓸 수 있는 옆 칸이다
        q=[int(x) for x in str(d['MinExits']).replace('.0','').split(',')] if d['MinExits']!='-' else []
        if len(q)!=d['Beside'] or sum(x>=EXITS for x in q)!=d['BesideOk'] or d['Max']!=top: o.append(f"{w} 칸 수가 안 맞음 {d['Beside']:g}/{d['BesideOk']:g} [{d['MinExits']}] 상한 {d['Max']:g}")
    for d in K('Paid'):
        w=f"{d['Team']} T={d['T']:g} 타워 {d['Id']:g}"
        if 'Pick' not in d: o.append(f'{w} 고른 까닭이 안 적힘'); continue
        cells(w,d); a,b=map(int,d['Towers'].split('->')); left=[int(x.split(':')[1]) for x in d['Exits'].split(',')] if d['Exits']!='-' else []; pairs_+=len(left); ids[d['Id']]=len(left)
        # 가정: 한 번에 하나씩 짓고, 지은 뒤에도 상한 이하다
        if b!=a+1 or b>top: o.append(f"{w} 타워 수 {d['Towers']}(상한 {top})")
        if d['Pick']=='Beside':
            hs['beside']+=1
            # 가정: 옆 칸은 켠 팔에서, 보통 칸이 0일 때만 고르고, 붙은 생산 건물마다 나올 칸이 2칸 이상 남는다
            if not on: o.append(f'{w} 끈 팔인데 생산 건물 옆 칸에 지음')
            if d['Normal']!=0 or d['BesideOk']<1: o.append(f"{w} 보통 칸이 {d['Normal']:g}칸인데 옆 칸에 지음")
            if not left or min(left)<EXITS: o.append(f"{w} 옆 생산 건물에 남은 나올 칸 {d['Exits']}")
        # 가정: 보통 칸은 생산 건물과 붙어 있지 않다
        elif d['Pick']!='Normal' or d['Normal']<1 or left: o.append(f"{w} 보통 칸인데 {d['Pick']} · 보통 칸 {d['Normal']:g} · 붙은 건물 {d['Exits']}")
    for d in K('NoTile'):
        w=f"{d['Team']} T={d['T']:g} 지을 칸 없음"; cells(w,d); hs['notile']+=1; hs['nt0']+=d['Towers']==0; hs['ntb']+=d['Beside']>0; hs['ntok']+=d['BesideOk']>0
        # 가정: 끈 팔은 보통 칸이 0일 때, 켠 팔은 쓸 수 있는 옆 칸까지 0일 때만 포기한다
        if d['Normal']!=0 or on and d['BesideOk']!=0 or d['Towers']>=top: o.append(f"{w} 인데 보통 칸 {d['Normal']:g} · 쓸 수 있는 옆 칸 {d['BesideOk']:g} · 타워 {d['Towers']:g}")
    end=K('BesideEnd'); live={d['Id']:d['LiveSec'] for d in K('Lost')+K('Alive')}
    # 가정: 옆 칸 타워가 붙은 생산 건물의 자리마다 끝에 한 줄이고, 타워는 붙은 건물 수만큼의 줄에 나온다. 함께 서 있던 시간은 그 타워들이 산 시간의 합을 넘지 않는다(프레임 하나의 오차)
    nm=Counter(float(x[1:]) for d in end for x in d['Ids'].split(','))
    if nm!=Counter({i:n for i,n in ids.items() if n}) or len({(d['Team'],d['Tile']) for d in end})!=len(end): o.append(f'옆 칸 타워와 붙은 건물 {pairs_}짝이 끝 줄과 안 맞음')
    for d in end:
        hs['bspace']+=d['SpaceSec']; hs['blive']+=d['LiveSec']
        q=sum(live.get(float(x[1:]),-999) for x in d['Ids'].split(','))
        if d['SpaceSec']>d['LiveSec']+.01 or d['LiveSec']>q+1: o.append(f"옆 칸 타워 {d['Ids']} 의 시간 {d['LiveSec']:g} · 쉼 {d['SpaceSec']:g} · 타워가 산 시간의 합 {q:g}")
    return o
r_gold=lambda d: d['Reason']=='Gold'
zero=lambda: dict(early=0,late=0,pop=0,queue=0,ready=[],on=0,act=0,strat=0,spot=0,check=0,walk=0,out=0,short=0,rel={},put=[],hold=[],beside=0,notile=0,nt0=0,ntb=0,ntok=0,bspace=0,blive=0,ontw=Counter(),pdtw=Counter(),siege=Counter(),shield=[],bear=Counter())
def pairs(t): return {k:float(v) for k,v in(x.split(':') for x in t.split(','))}
def check(root,arm,lst):
    tl=towerlog(lst) or arm in HOMETOWER; bad=[]; note=[]; G=load(root,f'{arm}-{lst}'); MP=maps(); TS=float(open(D+'timescale').read()); C=costs(arm); T=times(); acc=[]; late=[]; ie=[]; n=dict(inc=0,pay=0,prod=0,sud=0,area=0); hs=zero(); xs=xzero(); ms=Counter(); RAW=raw(root,f'{arm}-{lst}'); PS=[]; firsts=[]
    lg=f'{root}/arm/{arm}-{lst}.log.gz'; FM=framelog.read(lg,{g['m']['matchKey']:g['m']['durationGameSec'] for g in G},TS) if arm in NEW or os.path.exists(lg) else {}      # 경기마다 잰 프레임
    B=lambda g,x: bad.append(f"{g['m']['matchKey']}: {x}")
    for g in G:
        m,F,dur=g['m'],g['F'],g['m']['durationGameSec']
        V=F.get('Values',[]); fm=FM.get(m['matchKey'],NONE)
        if len(V)!=1: B(g,f'Values 줄 {len(V)}'); continue
        v=V[0]; mines=MP[m['mapSeed']][1]; hp=f'{HP[arm]}/{HP[arm]}'; TC=tcost(arm)
        want=dict(Arm=arm,Mining=RATE[arm],BaseIncome=0,Mines=mines,MapGold=800-100*mines,StartGold=800-100*mines,CastleBlue=hp,CastleRed=hp,Sudden='480:1.25',MulNow=1,Checkpoint=480,Forced=720,TimeScale=TS,Cart=124,SpiritTower='210:5',HomeDef='on',EmptySpot='off',MoreBarracks='on' if arm in MORE else 'off',ExtraCap=CAP,ExtraGap=GAP,ExtraSteady=STEADY,Towers=','.join(f'{x}:{towerhp(arm)}/210/5/4/{TC[x]}' for x in TC))
        if arm in NEW: want['LoserGold']='on' if arm in EARLY else 'build' if arm in BUILD else 'off'
        if arm in MINELOG: want['HomeMine']='on' if arm in HOMEMINE else 'off'
        if tl: want.update(HomeTower='on' if arm in HOMETOWER else 'off',HomeMaxTowers=cap(arm))
        if siegelog(lst): want['TowerSiege']='on' if arm in SIEGE else 'off'
        if bearlog(lst): want['BearTank']='on' if arm in BEAR else 'off'
        # 가정: 팔의 값과 스위치는 경기마다 게임이 실제로 읽는 자리에서 적는다(Values 줄)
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
        moved=[x for k,x in g['H'] if k=='Mine']      # 채굴소가 생기거나(Built) 부서진(Lost) 순간
        for team in('Blue','Red'):
            for d in F.get('Income',[]):
                if d['Team']!=team: continue
                n['inc']+=1; lost=last_gap(d,F.get('Alive',[]),F.get('Income',[]),fm.at(d['T'])); e=d['Gold']-(d['MineSec']+lost)*RATE[arm]
                ie.append((e,1.5+.02*RATE[arm]*max(1,d['MineSec']/max(1e-9,d['Sec'])),RATE[arm],d['MineSec']*RATE[arm],sum(fm.at(x['T']) for x in moved if x['Team']==team and d['T']-d['Sec']-.4<=x['T']<=d['T']+FEPS)))
        # 가정: 유닛 값은 경기 내내 하나다
        for d in F.get('Pay',[]):
            n['pay']+=d['Count']
            if not d['Min']==d['Max']==C[d['Type']]: B(g,f"낸 값 {d['Type']} {d['Min']:g} ~ {d['Max']:g} (기대 {C[d['Type']]})")
        for d in F.get('Prod',[]):
            n['prod']+=1; late.append(d['Took']-d['Set']/d['Mul']); PS.append((m['matchKey'],d,late[-1],fm))
            if d['Set']!=T[d['Type']]: B(g,f"생산 시간 설정 {d['Type']} {d['Set']:g}")
            if d['Sudden']==1: n['sud']+=1
        on=[d for k,d in g['S'] if k=='On']
        # 가정: 서든데스는 480초를 처음 넘긴 프레임에 한 번 켜진다
        if dur>480+fmax(fm.at(dur)): ok=len(on)==1 and 480<=on[0]['T']<=480+fmax(fm.at(on[0]['T'])) and on[0]['Mul']==1.25; hs['sud']=hs.get('sud',0)+1
        else: ok=not on or (dur>=480 and len(on)==1)
        if not ok: B(g,f'서든데스 줄이 맞지 않음 {on[:2]} 길이 {dur:.1f}')
        for x in home_bad(arm,m,g['H'],RAW.get(m['matchKey'],[]),g['u'],hs,fm,tl): B(g,x)
        for x in siege_bad(arm,m,g['Y'],g['H'],g['u'],hs,siegelog(lst),g['P']): B(g,x)
        for x in bear_bad(arm,m,g['Q'],g['Y'],g['u'],hs,bearlog(lst),fm): B(g,x)
        for x in extra_bad(arm,m,g['E'],RAW.get(m['matchKey'],[]),g['u'],xs,fm): B(g,x)
        why=[]
        for x in mine_bad(arm,m,RAW.get(m['matchKey'],[]),g['u'],ms,fm,TS,why): B(g,x)
        firsts+=[(l,f"[이른 첫 시도] {m['matchKey']} {x}") for l,x in why]
        # 가정: 60초 표본은 팀마다 한 줄 + 끝날 때 한 줄, 10초 표본(State)은 시작과 끝을 더한 수
        w=int(dur//60)*2+2; st=int(dur//10)+2
        for k,x in(('Income',w),('Alive',w),('Idle',w),('Gold',w),('State',st)):
            if abs(len(F.get(k,[]))-x)>(2 if k!='State' else 1): B(g,f'{k} 줄 {len(F.get(k,[]))} (기대 {x})')
        for d in F.get('Idle',[]):
            # 가정: 건물의 시간은 일함과 쉰 까닭 여섯으로 남김없이 나뉜다
            if abs(sum(d[k] for k in('Busy','Hold','Gold','Pop','Space','Ai','NoLine'))-d['BuildingSec'])>.05: B(g,f"쉰 시간의 합이 안 맞음 T={d['T']:g}")
        n['area']+=len(F.get('Area',[]))
        if not g['u'] or g['u'].get('rngChanged')!=0: B(g,f"유닛 기록 없음 또는 난수 바뀜 {g['u'] and g['u'].get('rngChanged')}")
        if m['winner'] not in('Blue','Red','Draw') or m['endReason'] in('Timeout','Error','None') or m['error']: B(g,'끝나지 않은 판')
        sp=dur/m['durationRealSec']; acc.append(sp)
        # 가정: 컴퓨터가 버거우면 배속이 떨어진다. 목표의 98.75% 아래면 프레임이 밀린 것이다
        if sp<TS*7.9/8: B(g,f'실제 배속 {sp:.2f}')
    fr,odd=prod_frames(PS,TS); note+=odd
    bad+=prod_bad(late,fr)+inc_bad(ie)
    # 전체 로그는 저장소에 올리지 않으므로 지난 기록을 다시 볼 때는 없다. 이번 시험의 팔은 반드시 있어야 한다
    e=play_errors(lg) if arm in NEW or os.path.exists(lg) else (0,0)
    if e!=(0,0): bad.append(f'첫 경기 시작 뒤 새 예외 {e[0]} · 새 [ERROR] 줄 {e[1]}')
    note+=[framelog.text(k,FM[k]) for k in FM]+[x for k in FM for x in framelog.proofs(k,FM[k])]
    note+=[x for _,x in firsts]
    if arm in MINELOG: note.append(f'이른 첫 시도(시작 채굴소)를 틈으로 설명한 것 {len(firsts)} · 가장 긴 프레임 {max([l for l,_ in firsts],default=0):.4f}초')
    if siegelog(lst): z=hs['shield']; y=[(c-b) for _,_,b,c in z if c>b]; note.append(f"건물 보호막이 피해를 대신 받은 타워 {len(z)}(남음 {sum(x[0]=='Alive' for x in z)} · 부서짐 {sum(x[0]=='Lost' for x in z)}) · 정확히 아는 것 {len(z)-len(y)} · 폭으로 본 것 {len(y)} · 폭의 최대 {max(y,default=0)} · 모자란 피해의 합 {sum(x[1] for x in z)}")
    if siegelog(lst): note.append('타워 잡는 유닛: '+' · '.join(f'{k} {v}' for k,v in sorted(hs['siege'].items())))
    if bearlog(lst): note.append('타워의 표적과 곰: '+' · '.join(f'{k} {v:.4g}' if isinstance(v,float) else f'{k} {v}' for k,v in sorted(hs['bear'].items())))
    return bad,(f'확인 안 된 틈으로 설명한 늦은 생산 {len(odd)} · ' if odd else '')+f"배속 최저 {min(acc,default=0):.2f} · 수입 줄 {n['inc']} · 유닛 지불 {n['pay']:g} · 생산 표본 {n['prod']}(늦음 중앙 {stats.median(late) if late else 0:.3f} 최대 {max(late,default=0):.3f}) · 범위 줄 {n['area']} · 8분을 넘긴 판 {hs.get('sud',0)}(가속 뒤 생산 {n['sud']}) · 켜짐 {hs['on']} · 타워(행동/전략) {hs['act']}/{hs['strat']} · 풀기 {hs['rel']} 묶음 {hs['put']} · 묶음 유닛 나옴 {hs['out']} · 돈은 있는데 덜 넣음 {hs['short']} · 더 지음 {xs['build']}(첫 주문 실패 {xs['nofirst']}) · 올림 {xs['up']} · 그 건물이 뽑은 유닛 {xs['units']}(하나도 못 뽑은 건물 {xs['none']}, 나올 자리를 기다린 건물 {xs['space']})"+(f" · Gold 풀기 일찍/모두 빈 뒤 {hs['early']}/{hs['late']} · 준비된 뒤 푼 데까지 최대 {max(hs['ready'],default=0):.3f}초 · 거절 인구/큐 {hs['pop']}/{hs['queue']} · 밀림(2기 이상)에서 지음/올림 {xs['pushb']}/{xs['pushu']} · 버티기에서 지음/올림 {xs['holdb']}/{xs['holdu']}" if arm in NEW else '')+(f" · 시작 채굴소 잃음 {ms['lost']} 다시 섬(이 규칙/확장) {ms['Home']}/{ms['Track']} · 시도 {ms['try']}(지음 {ms['Built']} 땅 없음 {ms['NoTile']} 골드 없음 {ms['NoGold']} 상대 채굴소 {ms['EnemyPost']}) · 없던 초 {ms['GoneSec']:.0f} 그중 땅 됨 {ms['LandSec']:.0f} 골드까지 됨 {ms['PaySec']:.0f} 상대 채굴소 {ms['EnemySec']:.0f}"+(f" · 옆 칸 타워 {hs['beside']}(붙은 건물과 함께 선 {hs['blive']:.0f}초 가운데 나올 자리 없어 쉼 {hs['bspace']:.1f}) · 지을 칸 없음 {hs['notile']}(타워 0개일 때 {hs['nt0']}, 옆 칸은 있던 것 {hs['ntb']}, 그중 쓸 수 있는 옆 칸도 있던 것 {hs['ntok']}) · 켤 때 타워 수 {dict(sorted(hs['ontw'].items()))} · 지어서 된 타워 수 {dict(sorted(hs['pdtw'].items()))}" if tl else '') if arm in MINELOG else ''),note
def extra_bad(arm,m,E,R,u,xs,fm=NONE):
    """[EXTRA] 기록 → 이상 글자들(design.md 5-1 의 언제나 참이어야 하는 것). E = 이 경기의 기록, R = 모으는 때 · 지출까지 섞인 순서, u = 유닛 기록. xs 에 수를 더한다"""
    o=[]; K=lambda k,t=None: [d for x,d in E if x==k and t in(None,d['Team'])]
    if arm not in MORE:
        return [f'끈 팔에 [EXTRA] 줄 {len(E)}'] if E else []
    on=arm in BUILD; new=arm in NEW; C=costs(arm); BC=bcosts(); TM=times(); made=Counter(x[7] for x in u['units'] if x[6]) if u else {}
    for t in('Blue','Red'):
        race=m[t.lower()+'Race']; st=None; last=None; ids={}; B=K('Build',t); U=K('Upgrade',t); castle=u['castles'][t=='Red'] if u else None
        for k,d in R:
            if d.get('Team')!=t: continue
            if k=='On': st=d['To']
            elif k=='Hold': st='Hold'
            elif k in('Release','Close'): st=None
            elif k in('XBuild','XUpgrade'):
                T=d['T']; w=f'{t} T={T:g} {k[1:]}'; a,b=map(int,d['Gold'].split('->'))
                push=d['Enemies']-d['Allies']>=2; hold=d['State']=='Hold'; u_='b' if k=='XBuild' else 'u'; xs['push'+u_]+=push; xs['hold'+u_]+=hold
                # 가정: [HOMEDEF] 줄로 따라간 상태와 AI 가 적은 상태는 같은 프레임의 것이라 늘 같다
                if d['State']!=(st or 'Normal'): o.append(f"{w} 상태가 다름: 기록 {d['State']} · 따라간 것 {st or 'Normal'}")
                # 가정: 끈 팔은 모으는 중이면 짓지 않는다. 켠 팔은 타워 값을 모으는 중에만 막힌다
                if (st or d['State']!='Normal') if not on else (st=='Tower' or d['State']=='Tower'): o.append(f"{w} 골드를 모으는 중에 함({st or d['State']})")
                # 가정: 끈 팔은 상대가 2기 이상 많으면 짓지 않는다. 켠 팔에는 이 기준이 없다
                if push and not on: o.append(f"{w} 밀리는데 함 {d['Allies']:g}:{d['Enemies']:g}")
                res=d['Reserve'] if new else 0
                if new:
                    # 가정: 「모든 생산 건물에 만드는 것 1 + 대기 1」이 짓는 조건이라, 돈을 쓰기 직전에 빈 줄도 빈 칸도 없다
                    if d['EmptyLines']!=0 or d['OpenLines']!=0: o.append(f"{w} 줄이 안 찼는데 함(빈 줄 {d['EmptyLines']:g} · 칸 있는 줄 {d['OpenLines']:g})")
                    # 가정: 남길 묶음 값은 버티는 중에만 있고, 그때는 같은 프레임에 다시 센 Full 과 같다(0보다 크다)
                    if res!=(d['Full'] if on and hold else 0) or d['Full']<=0: o.append(f"{w} 남긴 묶음 값 {res:g} (Full {d['Full']:g}, 상태 {d['State']})")
                # 가정: 기준은 다섯 값의 합이고, 쓴 뒤에도 이번 값을 뺀 나머지는 남는다
                if a<d['Need'] or d['Need']!=d['Cost']+d['Unit']+d['Step']+d['Mine']+res or a-b!=d['Cost'] or b<d['Need']-d['Cost']: o.append(f"{w} 골드 {d['Gold']} 기준 {d['Need']:g}")
                # 가정: 1초마다 보고, 앞 지출에서 3초가 지나고 조건이 3초 이어져야 쓴다
                if last is not None and T-last<GAP-.02 or d['Gap']!='-' and d['Gap']<GAP-.001 or (d['Gap']=='-')!=(last is None): o.append(f"{w} 앞 지출과 {'-' if last is None else round(T-last,2)}초(적힌 값 {d['Gap']})")
                if d['Steady']<STEADY-.001: o.append(f"{w} 조건이 {d['Steady']}초만 이어짐")
                if d['Mine'] not in(0,BC['MiningPost'][race]): o.append(f"{w} 채굴소 값 {d['Mine']:g}")
                if d['Barracks']>CAP: o.append(f"{w} 생산 건물 {d['Barracks']:g}채")
                last=T
                if k=='XBuild':
                    if d['Cost']!=BC[d['Type']][race] or d['Cost']<=0 or d['Unit']!=C[d['FirstType']]: o.append(f'{w} 값이 설정과 다름')
                    # 가정: 성에서 3칸부터 짓는다. 켠 팔이 밀리거나 버티는 중에는 4칸부터(3칸으로 봐주지 않음)
                    if d['Dist']<(4 if on and (push or hold) else 3) or castle is not None and tiledist(d['Tile'],castle)!=d['Dist']: o.append(f"{w} 성에서 {d['Dist']:g}칸")
                    # 가정: 지은 뒤 첫 유닛 값이 남아 있으므로 첫 주문은 인구가 찼을 때만 실패한다
                    if d['First']!=1 and d['Room']!=0: o.append(f'{w} 인구가 있는데 첫 유닛 주문 실패')
                    if d['Line']<100 or d['Source']>=100 or d['Line'] in ids: o.append(f'{w} 줄 번호가 이상함')
                    ids[d['Line']]=[d['Id']]; 
                    if d['First']!=1: xs['nofirst']+=1
                else:
                    if d['Unit']!=0 or d['Stage']>d['SourceStage'] or ids.get(d['Line'],[None])[-1]!=d['Old']: o.append(f'{w} 원본보다 높은 단계이거나 모르는 건물')
                    if d['Cost'] not in {v['Up'] for v in BC.values()}-{0}: o.append(f'{w} 올리는 값 {d["Cost"]:g}')
                    if d['Line'] in ids: ids[d['Line']].append(d['Id'])
        # 가정: 더 지은 건물마다 끝에 부서짐이나 남음이 한 줄, 첫 유닛이 나왔으면 첫 유닛이 한 줄이다
        gone=K('Lost',t)+K('Alive',t); first={d['Line']:d for d in K('First',t)}
        if sorted(d['Line'] for d in gone)!=sorted(ids): o.append(f'{t} 지은 줄 {sorted(ids)} ≠ 부서지거나 남은 줄')
        if len(first)!=len(K('First',t)): o.append(f'{t} 첫 유닛 줄이 겹침')
        for d in gone:
            l=d['Line']; n=sum(made.get(i,0) for i in ids.get(l,[])); f=first.get(l); w=f'{t} 줄 {l:g}'
            if u and n!=d['Units']: o.append(f"{w} 뽑은 수 {d['Units']:g} ≠ 유닛 기록 {n}")
            if (f is not None)!=(d['Units']>0): o.append(f'{w} 첫 유닛 기록과 뽑은 수가 안 맞음')
            x=f or d; xs['units']+=int(d['Units']); xs['space']+=x['SpaceSec']>0
            if x['Making']!='-' and x['Set']!=TM[x['Making']]: o.append(f"{w} 생산 시간 설정 {x['Set']:g}")
            # 가정: 첫 유닛은 생산 시간 뒤, 끝난 프레임 하나와 시작한 프레임 하나만큼까지 늦는다. 이 줄은 유닛이 「나온」 때 적히므로, 나올 자리를 기다렸으면 다 만들어진 때(T - SpaceSec)의 프레임을 본다
            #   [2026-12-29 고침] 전에는 기다린 경우에도 나온 때의 프레임을 보았다. SpaceSec 은 둘째 자리까지만 적히므로 그 반올림만큼(0.005초) 떨어진 시계까지 같은 프레임으로 찾는다. 봐주는 폭은 그대로다
            done=fm.at(x['T']-x['SpaceSec'],.0075) if x['SpaceSec']>0 else fm.at(x['T'])
            if x['MakeSec']-x['SpaceSec']>x['Set']+fmax(done)+fmax(max(fm.within(x['T']-x['MakeSec']-.01,x['T']-x['MakeSec']+.01),default=0)): o.append(f"{w} 첫 유닛이 안 나옴 {x['Making']} 설정 {x['Set']:g}초인데 {x['MakeSec']-x['SpaceSec']:.1f}초(자리 기다림 {x['SpaceSec']:g} 뺌)")
            if f is None: xs['none']+=1
        z=K('Block',t)
        if len(z)!=1: o.append(f'{t} 막힌 까닭 줄 {len(z)}'); continue
        z=z[0]; s=sum(z[k] for k in BLOCK)
        # 가정: 켠 팔은 「밀림」으로 막지 않으므로 그 시간이 0이다
        if on and z['Behind']!=0: o.append(f"{t} 켠 팔인데 밀림으로 막힌 {z['Behind']:g}초")
        if z['Builds']!=len(B) or z['Upgrades']!=len(U): o.append(f'{t} 지은 수 · 올린 수가 안 맞음')
        # 지은(올린) 순간의 1초는 어느 까닭에도 안 들어간다. 1초마다 보므로 한 번에 최대 1초 + 프레임 한 번(그 순간을 재서 더 길었으면 그 길이)
        if not -.01*max(1,z['Watch'])<=z['Watch']-s<=sum(1+fmax(fm.at(x['T'])) for x in B+U)+.01*max(1,z['Watch']) or abs(z['Watch']-m['durationGameSec'])>2+fmax(fm.at(m['durationGameSec'])): o.append(f"{t} 살펴본 {z['Watch']:g}초, 까닭의 합 {s:.1f}초, 경기 {m['durationGameSec']:.1f}초")
        xs['build']+=len(B); xs['up']+=len(U)
    return o
def first_try(x,T,ref,built,fm,scale):
    """부서진 뒤 첫 시도가 아래 한계보다 이를 때, 「부서진 프레임이 길었다」가 기록으로 증명되는가 → (그 프레임의 길이, 까닭 글자). 증명 못 하면 None(이상으로 남는다)
    x = 부서진 때 ref 부터 시도한 때 T 까지의 초. built = 그 시도로 바로 선 줄(ZBuilt, By=Home)들, scale = 배속"""
    # 가정: 게임(AIOpponentController.HomeMine)은 부서진 바로 그 프레임의 시간부터 두 시계(시도 시계 · GoneSec)에 똑같이 더하고, 시도 시계가 20초를 채운 프레임에 시도한다. 그래서 x 가 20초보다 모자란 만큼은 부서진 프레임이 메운다
    g=fm.gap(ref)
    if not g: return None      # 그때 끝난 틈이 없음(기록이 없거나, 프레임이 이미 확인되어 한계에 들어 있음)
    _,size,most,ran=g
    if built:
        # 바로 지었으면 GoneSec 가 첫 시도까지의 시도 시계 그 자체다: 20초를 채웠고, GoneSec - x = 부서진 프레임의 길이가 잰 틈과 같아야 한다(그러면 틈은 프레임 하나였다)
        q=built[0]['GoneSec']
        return (size,f'GoneSec {q:g} - {x:.3f} = {q-x:.4f}') if len(built)==1 and q>=EVERY and abs(q-x-size)<=FEPS else None
    # 못 지었으면 GoneSec 가 안 적힌다. prod_frames 와 같은 증명만 쓴다: 틈에 프레임이 최대 2개이고, 2개였다면 숨은 첫 프레임이 앞 시계의 프레임이 실제로 돈 시간 × 배속 이상이라, 남은 부서진 프레임이 너무 짧아 20초를 못 채운다
    need=EVERY-x
    return (size,f'번호로는 프레임 최대 {most}개 · 숨은 프레임이 있었다면 {ran*scale:.3f}초 이상') if need<=size+FEPS and most<=2 and (most==1 or ran*scale>size-need+FEPS) else None
def mine_bad(arm,m,R,u,ms,fm=NONE,scale=8,why=None):
    """시작 채굴소와 채굴소 지출 → 이상 글자들. R = 여러 기록이 일어난 순서대로 섞인 것(bearlib.raw). Z… = [HOMEMINE], Mine = 채굴소가 서거나 부서짐, PAYMINE = 채굴소 값을 냄. ms 에 수를 더한다
    why = 이른 첫 시도를 틈으로 설명한 것을 (길이, 글자)로 남길 목록, scale = 배속
    채굴소 값은 모든 팔에서, 나머지는 [HOMEMINE] 기록이 있는 팔(MINELOG)에서만 본다"""
    o=[]; on=arm in HOMEMINE; cost_=bcosts()['MiningPost']
    if arm not in MINELOG and [1 for k,_ in R if k[0]=='Z']: return ['기록이 없어야 할 팔에 [HOMEMINE] 줄이 있음']
    for t in('Blue','Red'):
        E=[(k,d) for k,d in R if d.get('Team')==t]; cost=cost_[m[t.lower()+'Race']]; K=lambda k:[d for x,d in E if x==k]
        built=[d for d in K('Mine') if d['What']=='Built']; pay=K('PAYMINE'); step=[d for d in K('STEPDONE') if d['Kind']=='Mine']
        # 가정: 지은 채굴소마다(시작 때 공짜로 놓인 것은 기록에 없다) 값을 정확히 한 번 낸다
        if not len(built)==len(pay)==len(step): o.append(f'{t} 지은 채굴소 {len(built)} · 값 낸 기록 {len(pay)} · 지출 줄 {len(step)}')
        for d in pay:
            a,b=map(int,d['Gold'].split('->'))
            if d['Cost']!=cost or a-b!=cost or b<0: o.append(f"{t} T={d['T']} 채굴소 값 {d['Gold']}(값 {cost})")
        if arm not in MINELOG: continue
        end=K('ZEnd')
        if len(end)!=1 or end[0]['Known']!=1: o.append(f'{t} 시작 채굴소의 합계 줄 {len(end)} 또는 자리를 못 찾음'); continue
        end=end[0]; h=end['Tile']; gone=None; ref=None; n=Counter(); S=Counter(); closing=None; brk=0.      # brk = 이번에 부서진 프레임의 길이(증명된 것만, 모르면 0)
        if end['Every']!=EVERY: o.append(f"{t} 시도 간격 설정 {end['Every']:g}")
        for k,d in E:
            if k[0]!='Z' and not(k=='Mine' and d['Tile']==h) and k!='XBuild': continue
            T=d['T']; w=f'{t} T={T:g}'
            if k[0]=='Z' and d['Tile']!=h: o.append(f'{w} 시작 자리가 바뀜')
            if k=='Mine':
                # 가정: 시작 자리에서 채굴소가 부서지거나 서면 같은 프레임에 [HOMEMINE] 줄이 적힌다. 부서지지 않은 자리에 다시 설 수는 없다
                n['m'+d['What']]+=1
                if d['What']=='Built' and n['mBuilt']>n['mLost']: o.append(f'{w} 부서지지 않은 시작 자리에 채굴소가 또 섬')
            elif k=='ZLost':
                if gone is not None: o.append(f'{w} 없는 채굴소를 또 잃음')
                if not any(x['What']=='Lost' and x['Tile']==h and abs(x['T']-T)<.0015 for x in K('Mine')): o.append(f'{w} 부서진 기록과 때가 다름')
                n['lost']+=1; gone=ref=T; first=True; brk=fm.at(T)
                if d['No']!=n['lost']: o.append(f'{w} 잃은 번호가 다름')
            elif k=='ZTry':
                n['try']+=1; n[d['Result']]+=1; a,b=map(int,d['Gold'].split('->'))
                if not on: o.append(f'{w} 끈 팔인데 짓기를 시도함'); continue
                if gone is None: o.append(f'{w} 부서지지 않았는데 시도함'); continue
                # 가정(간격): 시계는 부서진 프레임이나 그다음 프레임부터 흐르고, 20초를 처음 넘긴 프레임에 시도한다. 그래서 첫 시도만 부서진 프레임 하나만큼 이를 수 있고, 모두 시도한 프레임 하나만큼 늦을 수 있다
                x=T-ref; lo=EVERY-(fmax(brk) if first else 0)-.01; hi=EVERY+fmax(fm.at(T))+.01
                e=first_try(x,T,ref,[b for b in K('ZBuilt') if b['T']==T and b['By']=='Home'],fm,scale) if first and x<lo else None
                if e:      # 봐주는 폭은 그대로 두고, 이 한 번만 증명된 프레임의 길이로 설명한다
                    brk,lo=e[0],x
                    if why is not None: why.append((brk,f"{w} 부서진 때 {ref:g} 뒤 {x:.3f}초에 시도({d['Result']}) · 부서진 프레임 {brk:.4f}초 · {e[1]}"))
                if not lo<=x<=hi: o.append(f'{w} 시도 간격 {x:.3f}초')
                ref=T; first=False
                # 가정(결과): 네 결과는 그 프레임의 세 사실(상대 채굴소 · 땅 · 골드)로 정해진다. 조건이 되면 반드시 짓는다
                r='EnemyPost' if d['Enemy']==1 else 'NoTile' if d['Land']!=1 else 'NoGold' if a<cost else 'Built'
                if d['Result']!=r or d['Cost']!=cost or a-b!=(cost if r=='Built' else 0): o.append(f"{w} 시도 결과 {d['Result']}(기대 {r}) 골드 {d['Gold']}")
                if d['Result']=='Built': closing=T
            elif k=='ZBuilt':
                n['built']+=1; n[d['By']]+=1
                if gone is None: o.append(f'{w} 부서지지 않았는데 다시 섬'); continue
                x=T-gone; f=fmax(brk)+fmax(fm.at(T))+.01
                if (d['By']=='Home')!=(closing==T): o.append(f"{w} 다시 선 까닭 {d['By']} 이 시도 기록과 다름")
                if d['By']=='Home' and not on: o.append(f'{w} 끈 팔인데 이 규칙이 지음')
                if not any(b['Tile']==h and abs(b['T']-T)<=fmax(fm.at(T)) for b in built): o.append(f'{w} 채굴소가 선 기록이 없음')
                if on and T-ref>EVERY+fmax(fm.at(T))+.01: o.append(f'{w} {T-ref:.2f}초 동안 시도가 없음')
                if abs(d['GoneSec']-x)>f or d['LandSec']>d['GoneSec']+.01 or d['PaySec']>d['LandSec']+.01 or d['LandSec']+d['EnemySec']>d['GoneSec']+.01: o.append(f"{w} 없던 시간 {d['GoneSec']:g}(기대 {x:.3f}) · 땅 {d['LandSec']:g} · 골드까지 {d['PaySec']:g}")
                for q in('GoneSec','LandSec','PaySec','EnemySec'): S[q]+=d[q]
                gone=ref=closing=None
            elif k=='XBuild' and on and gone is not None and d['Mine']!=cost: o.append(f"{w} 시작 채굴소를 지으려는 중인데 남길 채굴소 값이 {d['Mine']:g}")      # 가정: 확장을 시도할 때와 같은 규칙
        T=end['T']; late=two(fm,T-1,T)+.01
        if on and gone is not None and T-ref>EVERY+late: o.append(f'{t} 끝까지 {T-ref:.2f}초 동안 시도가 없음')
        if closing is not None: o.append(f'{t} 지었는데 다시 선 줄이 없음')
        if (n['mLost'],n['mBuilt'])!=(n['lost'],n['built']): o.append(f"{t} 시작 자리에서 부서짐 {n['mLost']} · 섬 {n['mBuilt']} ≠ 기록 {n['lost']} · {n['built']}")
        if (end['Losses'],end['Rebuilds'],end['ByHome'],end['Tries'],end['Gone'])!=(n['lost'],n['built'],n['Home'],n['try'],gone is not None): o.append(f'{t} 합계 줄이 낱낱의 기록과 다름')
        open_=T-gone if gone is not None else 0
        if abs(end['GoneSec']-S['GoneSec']-open_)>(fmax(brk)+late if gone is not None else .01) or any(end[q]-S[q]<-.01 or gone is None and abs(end[q]-S[q])>.01 for q in('LandSec','PaySec','EnemySec')): o.append(f"{t} 없던 시간의 합 {end['GoneSec']:g}")
        for q in('lost','Home','Track','try','Built','NoTile','NoGold','EnemyPost'): ms[q]+=n[q]
        for q in('GoneSec','LandSec','PaySec','EnemySec'): ms[q]+=end[q]
    return o
BLOCK=('Hold','Behind','Lines','Recovery','Gap','Cap','Gold','Tile','Steady')
xzero=lambda: Counter()
def test():
    """봐주는 것과 잡는 것을 가짜 숫자로 확인"""
    ok=[.005]*52; i=(.3,1.7,10,600)
    assert not prod_bad(ok+[.2133]) and not prod_bad([.005]*6+[.3]) and not inc_bad([i]*2+[(-.4,1.7,10,600)]*2+[(3.2,1.7,10,600)]+[(-.8,1.7,10,600)]*5)
    for x in(ok+[.35],ok+[.2]*4,[.06]*30,[.15]*30,ok+[-.03]): assert prod_bad(x),x
    # ── 긴 프레임: 재서 확인된 프레임이 설명할 때만 맞다 ──
    def FMK(ts,nums,gaps=()):      # ts = 시계(경기 시각), nums = 그 프레임의 번호, gaps = 번호를 안 적은 자리
        ev=[('N',50.),('T',0.),('N',50.)]
        for x,n in zip(ts,nums): ev+=[('N',50.+x)]+([] if n in gaps else [('F',n),('N',50.+x)])+[('T',x),('N',50.+x)]
        return Frames(ev,ts[-1])
    one=FMK([100.,100.02,100.7117,100.73],[10,11,12,13]); many=FMK([100.,100.02,100.7117,100.73],[10,11,15,16]); hid=FMK([100.,100.02,100.7117,100.73],[10,11,12,13],(12,13))
    assert abs(one.at(100.7117)-.6917)<1e-6 and many.at(100.7117)==0 and hid.at(100.7117)==0 and one.at(100.5)==0 and NONE.at(100.)==0 and one.err is None,(one.t,one.one,one.err)
    assert one.stat()['n334']==1 and many.stat()['n334']==0 and many.stat()['unkn']==2 and one.within(100.1,100.2)[0]>.69 and FMK([1.,2.],[5,4]).err
    assert not prod_bad(ok+[.4505],[0.]*52+[one.at(100.7117)])                                                 # 바로 그 프레임이 0.6917초 → 맞음
    for f in(many.at(100.7117),hid.at(100.7117),one.at(100.73),.44): assert prod_bad(ok+[.4505],[0.]*52+[f]),f      # 여러 프레임 · 번호를 못 봄 · 다른 순간 · 모자람 → 이상
    assert prod_bad(ok+[.70],[0.]*52+[one.at(100.7117)]) and prod_bad(ok+[.2]*4,[0.]*52+[.7]*4) and prod_bad([.06]*30,[.7]*30)      # 다른 선(0.15초 비율 · 중앙값)은 그대로
    assert late_ok(.9,100.7117,NONE) and late_ok(1.2,100.7117,one) and not late_ok(1.2,100.7117,many) and not late_ok(1.3,100.7117,one) and not late_ok(1.2,103.,one)
    assert not inc_bad([i]*20+[(8.,1.7,15,600,.6917)]) and inc_bad([i]*20+[(8.,1.7,15,600,0.)]) and inc_bad([i]*20+[(12.,1.7,15,600,.6917)])
    rb=lambda s,f,fm,T=100.7117: ready_bad(dict(T=T,ReadySec=s,ReadyFrame=f),fm)
    assert not rb(.8,.6917,one) and rb(.8,.6917,many) and rb(.8,.6917,NONE) and rb(.8,.6917,one,103.) and rb(.95,.6917,one) and rb(.8,.8,one) and not rb(.5,.6917,NONE)
    # 자리를 기다린 생산(Wait>0): T 가 아니라 다 만들어진 때(T-Wait)의 프레임을 본다
    pd=lambda T,W_=0.,**k: dict(dict(Team='Blue',Type='X',T=T,Wait=W_),**k); pf=lambda T,W_,x,fm,n=12: (lambda S_: (prod_bad([.005]*40+[q[2] for q in S_],[0.]*40+prod_frames(S_,8)[0]),prod_frames(S_,8)[1]))([('m',pd(100.02),.01,GOOD)]*n+[('m',pd(T,W_),x,fm)])
    GOOD=FMK([100.,100.02,100.04],[10,11,12]); two7=FMK([100.,100.02,100.7117,100.73,108.,108.02],[10,11,12,13,20,21])
    assert pf(108.02,7.3083,.6,two7)==([],[]) and pf(100.7117,0.,.6,two7)==([],[]) and pf(100.73,0.,.6,two7)[0]      # 다 만들어진 때의 긴 프레임이 설명함
    onlyT=FMK([100.,100.02,100.04,107.,107.6917,107.71],[10,11,12,20,21,22]); assert pf(107.6917,7.6517,.6,onlyT)[0] and not pf(107.6917,0.,.6,onlyT)[0]      # 나온 때에만 긴 프레임 → 잡음
    def GP(n_after,t1=100.5315,ran=.037,bn=10):      # 번호 10 을 본 시계 100(실제로 ran 초 돎) → 번호 없는 시계 100.5315 → 100.55, 여기서 번호 n_after
        ev=[('N',50.),('T',0.),('N',50.),('N',150.),('F',bn),('N',150.),('R',1000.),('T',100.),('N',150.),('R',1000.+ran),('N',50.+t1),('R',1001.),('T',t1),('N',50.+t1),('N',150.55),('F',n_after),('N',150.55),('T',100.55),('N',150.55)]
        return Frames(ev,100.55)
    assert GP(13).gap(100.5315)[2]==2 and GP(12).gap(100.5315)[2]==1 and GP(14).gap(100.5315)[2]==3 and GP(13).at(100.5315)==0,(GP(13).t,GP(13).most)
    r_=pf(107.,6.4685,.5089,GP(13)); assert not r_[0] and len(r_[1])==1 and '늦음 0.5089' in r_[1][0],r_
    assert not pf(107.,6.4685,.5089,GP(12))[0]
    for a_ in((107.,6.4685,.5089,GP(14)),(107.,6.4685,.56,GP(13)),(107.,6.4685,.5089,GP(13,ran=.002)),(107.,6.4685,.4,GP(13,ran=.01)),(107.,0.,.5089,GP(13)),(107.,6.4685,.5089,NONE)): assert pf(*a_)[0] and not pf(*a_)[1],a_[:3]      # 3개 가능 · 앞 시계에서 이미 다 됐어야 함 · 숨은 프레임을 못 배제함(둘) · 다른 때 · 기록 없음
    assert pf(107.,6.4685,.5089,GP(13),0)[0]      # 견줄 표본이 없음
    S_=[('m',pd(100.02),.01,GOOD)]*12+[('m',pd(100.02),.03,GOOD),('m',pd(107.,6.4685),.5089,GP(13))]; assert not prod_frames(S_,8)[1]      # 잰 표본이 하나라도 어긋나면 설명하지 않음
    # 도장 증명(framelog.stamp): K15-bear-x-10 에서 멈춘 꼴 그대로. 시계 99.556 (번호 22) → 100 → 100.6259(번호 없는 Prod 줄) → 101.2752(번호 27). 번호 줄의 도장은 23 = 12.594, 24 = 12.660, 27 = 12.680
    def ST(f2=24,r2=12.660,r3=12.680,scale=8,old=12.487,b=100.6259,n1=23):
        ev=[('N',50.),('T',0.),('N',50.),('N',149.556),('R',old),('F',22),('G',(22,old)),('F',n1),('G',(n1,12.594)),('T',100.),('F',f2),('G',(f2,r2)),('T',b),('F',27),('G',(27,r3)),('N',151.2752),('R',r3),('F',28),('N',151.3),('R',12.69),('T',101.3),('N',151.3)]
        return Frames(ev,101.3,scale)
    k_=ST(); assert k_.one[k_.t.index(100.6259)] and abs(k_.at(100.6259)-.6259)<1e-6 and k_.by[k_.t.index(100.6259)] and k_.spare>=0 and pf(100.6259,0.,.5,k_)==([],[]) and len(framelog.proofs('m',k_))>=1,(k_.t,k_.one,k_.spare)
    assert pf(100.6259,0.,.64,k_)[0]      # 늦음이 틈보다 큼
    # 번호가 하나 건너뜀(25) · 앞 시계의 번호를 모름(22 까지만) · 도장이 넉넉해 숨은 프레임이 있을 수 있음 · 배속을 안 줌 · 나중 시계의 도장이 늦어 가를 수 없음
    for a_ in(dict(f2=25),dict(n1=22),dict(r2=12.590),dict(scale=None),dict(r3=12.76)): z_=ST(**a_); assert z_.at(100.6259)==0 and pf(100.6259,0.,.5,z_)[0],a_
    # 도장이 전제와 안 맞음(앞 시계의 도장이 뒤 시계가 시작한 때보다 늦음) → 그 경기에서는 도장을 안 쓴다
    z_=ST(old=12.592); assert z_.spare<0 and z_.at(100.6259)==0 and pf(100.6259,0.,.5,z_)[0] and '안 씀' in framelog.proofs('m',z_)[-1],z_.spare
    # 전체 로그 읽기(framelog.read): 정리 때의 Now=0 과, 나중에 몰아 적는 옛 번호(UAS-PC-RECOVERY)가 시계와 번호를 망치지 않아야 한다. 진짜로 되돌아간 번호는 그대로 「못 잼」
    import gzip,tempfile
    def RD(tag):
        q=lambda t,x: f'[08:00:{t:06.3f}] [INFO] [Combat/UnitView] {x}'
        L_=['[FRAME] Prod Match=m T=0 Team=Blue',q(10.001,'[A] Now=50'),q(10.002,'[UAS-SOLO-PURSUIT] x | Frame=10'),q(10.003,'[A] Now=50'),q(10.126,'[A] Now=51'),'[FRAME] Prod Match=m T=1 Team=Blue',q(10.127,'[UAS-SOLO-PURSUIT] x | Frame=11'),q(10.128,f'[{tag}] | history, frame=10, time=50'),q(10.2,'[BLOOM-HEAL] LocalNow=0, Frame=0, Now=0')]
        with tempfile.NamedTemporaryFile(suffix='.gz') as f_: f_.write(gzip.compress('\n'.join(L_).encode())); f_.flush(); return framelog.read(f_.name,{'m':1.},8)['m']
    z_=RD('UAS-PC-RECOVERY'); assert z_.err is None and abs(z_.at(1.)-1)<.002,(z_.err,z_.t); assert '되돌아감' in RD('UAS-SOLO-PURSUIT').err
    al=[dict(Team='Blue',Mines=3.,Last=1.),dict(Team='Blue',Mines=2.)]; dl=dict(Team='Blue',T=221.4382,Sec=41.095,Last=1.)
    W=lambda d,s0=180.: [dict(Team='Blue',Sec=s0),dict(Team='Red',Sec=999.),d]      # 앞 줄들에 적힌 시간의 합 s0
    assert abs(last_gap(dl,al,W(dl))-3*.3432)<1e-6 and last_gap(dict(dl,Last=0.),al,W(dl))==0 and abs(last_gap(dict(dl,Sec=30.),al,W(dict(dl,Sec=30.)))-3*(FRAME+.02))<1e-6
    assert abs(last_gap(dl,al,W(dl,180.3))-3*.0432)<1e-6 and last_gap(dl,al,W(dl,180.4))==0      # 앞 표본이 정각을 넘겨 끊긴 판(M20-bar-x-4)
    assert abs(last_gap(dict(dl,Sec=40.9),al,W(dict(dl,Sec=40.9)),.6917)-3*.5382)<1e-6 and abs(last_gap(dict(dl,Sec=40.9),al,W(dict(dl,Sec=40.9)))-3*(FRAME+.02))<1e-6      # 끝난 프레임을 재서 길었을 때만 더 인정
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
    # ── 이번 시험의 팔(F15 = 끔, N15 = 켬) ── 규칙을 지킨 자료는 통과하고, 어긴 자료는 잡아야 한다
    q=lambda Id,ty,n: [('UNITENQ',d(7.,Type='Pistoleer'))]*n
    def seq(n=2,mid=(),**k):      # 켜짐 → 타워 → 버티기 → (mid) → 묶음 n기 → 풀기
        z=dict(dict(ReadySec=.2,ReadyFrame=.02,Refused='-'),**k); return [x for x in good[:7]]+list(mid)+q(9,'P',n)+[('Release',dict(rel(7.)[1],**z))]
    HN=lambda R: [x for x in R if x[0] not in('PAY','UNITENQ','STEPDONE','XBuild','XUpgrade')]+tail
    gn=lambda R,arm: home_bad(arm,m,HN(R),R,U,zero())
    assert not gn(seq(),'F15') and not gn(seq(),'N15'),(gn(seq(),'F15'),gn(seq(),'N15'))
    e1=dict(Lines=2.,EmptyLines=0.,OpenLines=1.,Full=4.*p,Want=1.,Put=1.,Value=1.*p,Spent=1.*p,Gold=f'{4*p}->{3*p}',Units='9:Pistoleer')      # 줄 하나는 꽉 찼고 하나는 1기 만드는 중: 한 칸만 채운다
    assert not gn(seq(1,**e1),'N15') and gn(seq(1,**e1),'F15')      # 일찍 푸는 것은 켠 팔에서만 맞음
    pop=dict(e1,Want=2.,Value=2.*p,EmptyLines=1.,Refused='9:Pistoleer:Pop'); assert not gn(seq(1,**pop),'N15'),gn(seq(1,**pop),'N15')
    for x in(dict(e1,Full=4.*p+1),dict(e1,OpenLines=0.),dict(e1,Want=2.),dict(pop,Refused='9:Pistoleer:Gold'),dict(pop,Refused='-'),dict(e1,Refused='9:Pistoleer:Pop'),dict(e1,Spent=1.),dict(e1,Value=2.*p),dict(e1,ReadySec=.6),dict(e1,ReadySec=.51,ReadyFrame=.2),dict(e1,ReadySec=.9,ReadyFrame=.33),dict(e1,ReadySec=.6,ReadyFrame=.4),dict(e1,ReadySec=5.)): assert gn(seq(1,**x),'N15'),x
    for x in(dict(ReadySec=.5),dict(ReadySec=.58,ReadyFrame=.3334),dict(ReadySec=.51,ReadyFrame=.27)): assert not gn(seq(1,**dict(e1,**x)),'N15'),x      # 긴 프레임 하나로 설명되는 0.5초 넘김
    assert not gn(seq(ReadySec=12.),'F15')      # 끈 팔의 기다림은 정상(재기만 한다)
    late=dict(e1,Reason='Time45',HoldSec=45.1); assert not gn(seq(1,**late),'N15') and gn(seq(1,**dict(late,ReadySec=3.)),'N15')      # 다른 까닭으로 풀어도 준비된 채 기다리면 안 된다
    mid=[('STEPDONE',d(5.,Kind='ExtraPlace',What='Gunsmith')),('UNITENQ',d(5.,Type='Pistoleer')),('XBuild',d(5.,Type='Gunsmith',First=1.,FirstType='Pistoleer'))]; up=[('STEPDONE',d(5.,Kind='ExtraUpgrade',What='Armory')),('UNITENQ',d(5.,Type='Assault')),('XUpgrade',d(5.,Type='Armory'))]
    for x in(mid,up,up[:1]+up[2:],mid[:1]+[('XBuild',dict(mid[2][1],First=0.))]): assert not gn(seq(mid=x),'N15') and gn(seq(mid=x),'F15'),(x,gn(seq(mid=x),'N15'))      # 버티는 중의 더 짓기는 켠 팔에서만
    for x in(mid[1:],mid+mid[1:2],mid[:2],up[1:],mid[:1]+[('XBuild',mid[2][1])][:0]): assert gn(seq(mid=x),'N15'),x      # 지출 기록 없는 건설, 남는 주문, 건설 줄 없는 지출
    s7=seq(); assert gn(s7[:2]+mid+s7[2:],'N15')      # 타워 값을 모으는 중의 건설은 두 팔 모두 어김
    hold=dict(Reason='Time45',HoldSec=45+1.2); L7=FMK([6.,6.3083,7.,7.02],[10,11,12,13]); L7m=FMK([6.,6.3083,7.,7.02],[10,11,14,15])      # 7초의 풀기 바로 앞 프레임이 0.6917초
    gf=lambda x,fm: home_bad('N15',m,HN(seq(**x)),seq(**x),U,zero(),fm)
    assert not gf(hold,L7) and gf(hold,L7m) and gf(hold,NONE) and gf(dict(hold,HoldSec=46.4),L7),(gf(hold,L7),gf(hold,NONE))
    assert not gf(dict(ReadySec=.8,ReadyFrame=.6917),L7) and gf(dict(ReadySec=.8,ReadyFrame=.6917),L7m)
    # 더 짓기: 새 칸을 붙인 같은 기록
    full=2*p*3; nw=lambda x,**k: (x[0],dict(x[1],**dict(dict(Reserve=0.,EmptyLines=0.,OpenLines=0.,Full=float(full)),**k)) if x[0] in('Build','Upgrade') else x[1]); en=[nw(x) for x in ev]
    cn=lambda i,**k: [(a,dict(b,**k)) if j==i else (a,b) for j,(a,b) in enumerate(en)]
    assert not X(en,'F15') and not X(en,'N15'),(X(en,'F15'),X(en,'N15'))
    assert not X(cn(0,Enemies=9.),'N15') and X(cn(0,Enemies=9.),'F15')                      # 밀려도 짓기는 켠 팔에서만
    near=dict(Tile=5.+11*3,Dist=3.); assert not X(cn(0,**near),'N15') and X(cn(0,**near,Enemies=9.),'N15') and not X(cn(0,**near),'F15')      # 밀릴 때는 3칸 안 됨
    ho=dict(State='Hold',Reserve=float(full),Need=need+float(full),Gold=f'{need+full}->{need+full-g}'); pre=[('On',d(100.,To='Tower')),('Hold',d(101.))]
    hu=dict(State='Hold',Reserve=float(full),Need=400.+full,Gold=f'{400+full}->{250+full}'); hn=lambda **k: [(a,dict(b,**hu)) if j==2 else (a,b) for j,(a,b) in enumerate(cn(0,**dict(ho,**k)))]      # 짓기도 올리기도 버티는 중에
    assert not X(hn(),'N15',pre) and X(hn(),'F15',pre) and X(hn(),'N15') and X(en,'N15',pre),X(hn(),'N15',pre)      # 버티는 중: Reserve = Full. 상태가 따라간 것과 다르면 어김
    for x in(dict(Reserve=full-1.,Need=need+full-1.),dict(Reserve=0.,Need=float(need)),dict(Gold=f'{need+full-1}->{need+full-1-g}'),near,dict(State='Tower')): assert X(hn(**x),'N15',pre),x
    assert X(cn(0,State='Tower'),'N15',pre[:1]) and X(cn(0,**ho),'N15',pre[:1])      # 타워 상태의 건설 0
    for x in(dict(EmptyLines=1.),dict(OpenLines=1.),dict(Reserve=float(full),Need=need+float(full),Gold=f'{need+full}->{need+full-g}'),dict(Full=0.),dict(Barracks=9.),dict(Steady=2.9)): assert X(cn(0,**x),'N15') and X(cn(0,**x),'F15'),x
    assert X(cn(4,Behind=5.,Lines=293.),'N15') and not X(cn(4,Behind=5.,Lines=293.),'F15')      # 켠 팔은 「밀림」으로 막힌 시간이 0
    # ── 시작 채굴소 다시 짓기의 팔(B15 = 끔, H15 = 켬. 둘 다 일찍 풀기는 끄고 밀려도 짓기는 켬) ──
    for a in('B15','H15'):
        assert not gn(seq(),a) and gn(seq(1,**e1),a) and not gn(seq(ReadySec=12.),a),a      # 일찍 푸는 것은 어김, 기다리는 것은 정상
        assert not gn(seq(1,Put=1.,Spent=1.*p,Gold=f'{2*p}->{p}',Units='9:Pistoleer',Refused='9:Pistoleer:Pop'),a) and gn(seq(1,Put=1.,Spent=1.*p,Gold=f'{2*p}->{p}',Units='9:Pistoleer'),a)      # 인구로 거절된 것만 덜 넣을 수 있다
        assert not gn(seq(mid=mid),a) and not X(cn(0,Enemies=9.),a) and X(cn(0,**near,Enemies=9.),a) and not X(hn(),a,pre) and X(hn(Reserve=0.,Need=float(need)),a,pre) and X(cn(4,Behind=5.,Lines=293.),a),a
    z=lambda k,T,**x: (k,dict(dict(Match='m',T=T,Team='Blue',Tile=30.),**x)); sp3=lambda T,g=0.,l=0.,p_=0.,e=0.: dict(GoneSec=g,LandSec=l,PaySec=p_,EnemySec=e)
    bl=lambda T,g0=80,tile=30.: [z('Mine',T,What='Built',Tile=tile),z('PAYMINE',round(T,1),Type='MiningPost',Cost=50.,Gold=f'{g0}->{g0-50}'),z('STEPDONE',round(T,1),Kind='Mine')]
    ls=lambda T,n_: [z('Mine',T,What='Lost'),z('ZLost',T,No=n_,Gold=9.)]
    tr=lambda T,r,a,b,l=1.,e=0.: z('ZTry',T,No=1.,Result=r,Land=l,Enemy=e,Cost=50.,Gold=f'{a}->{b}')
    en_=lambda T,L,B,H_,N,G_,s: z('ZEnd',T,Known=1.,Losses=L,Rebuilds=B,ByHome=H_,Tries=N,Gone=G_,Every=20.,**s)
    red=[('ZEnd',dict(Match='m',T=300.,Team='Red',Tile=99.,Known=1.,Losses=0.,Rebuilds=0.,ByHome=0.,Tries=0.,Gone=0.,Every=20.,**sp3(0)))]
    g1=ls(100.,1.)+[tr(120.01,'NoTile',80,80,0.),tr(140.02,'NoGold',30,30),tr(160.03,'EnemyPost',90,90,0.,1.)]+bl(180.04)+[tr(180.04,'Built',80,30),z('ZBuilt',180.04,No=1.,By='Home',Gold='80->30',**sp3(0,80.05,40.,20.,10.))]
    g2=ls(200.,2.)+bl(212.)+[z('ZBuilt',212.,No=2.,By='Track',Gold='9->9',**sp3(0,12.,5.,1.))]
    on_=g1+g2+[en_(300.,2.,2.,1.,4.,0.,sp3(0,92.05,45.,21.,10.))]+red
    off=ls(100.,1.)+[en_(300.,1.,0.,0.,0.,1.,sp3(0,200.,150.,140.))]+red
    Z_=lambda R,a='H15',f=NONE: mine_bad(a,m,R,U,Counter(),f)
    assert not Z_(on_),Z_(on_); assert not Z_(off,'B15'),Z_(off,'B15'); assert Z_(on_,'B15') and Z_(off) and Z_(on_,'F15') and not Z_(bl(50.,tile=7.),'N15') and Z_(bl(50.)[:2],'N15') and Z_(bl(50.)[::2],'N15')
    zz=lambda i,**k: [(a,dict(b,**k)) if j==i else (a,b) for j,(a,b) in enumerate(on_)]
    I_=lambda k,j=0: [i for i,x in enumerate(on_) if x[0]==k][j]; B_,T0,E_=I_('ZBuilt'),I_('ZTry'),I_('ZEnd')
    for q_ in(zz(T0,T=119.6),zz(T0,T=120.4),zz(T0,T=141.),zz(T0+1,T=139.99),zz(T0,Result='NoGold'),zz(T0,Land=1.),zz(T0+1,Gold='50->50'),zz(T0+1,Gold='30->-20'),zz(T0+2,Enemy=0.),zz(I_('ZTry',3),Gold='80->-20'),zz(I_('ZTry',3),Cost=60.),zz(B_,By='Track'),zz(B_,GoneSec=70.),zz(B_,PaySec=50.),
        zz(E_,Tries=3.),zz(E_,Losses=1.),zz(E_,Gone=1.),zz(E_,Every=10.),zz(E_,GoneSec=80.),zz(E_,Known=0.),zz(I_('PAYMINE'),Gold='80->-20'),on_[:T0]+on_[T0+1:],on_[:B_]+on_[B_+1:],on_[:E_]+on_[E_+1:],[x for i,x in enumerate(on_) if i!=I_('PAYMINE')],on_+[tr(299.,'NoTile',9,9,0.)],on_[2:]): assert Z_(q_),q_
    assert not Z_(zz(T0,T=119.7)) and Z_(zz(T0+1,T=139.7))      # 부서진 프레임 하나만큼 이른 것은 첫 시도만
    Lz=FMK([119.4,119.91,120.6017,120.62],[10,11,12,13])      # 120.6017초에 끝난 프레임이 0.6917초
    lt=ls(100.,1.)+[tr(120.6017,'NoTile',80,80,0.),en_(121.,1.,0.,0.,1.,1.,sp3(0,21.,0.,0.))]+red; assert not Z_(lt,f=Lz) and Z_(lt),(Z_(lt,f=Lz))      # 재서 확인된 긴 프레임이 설명할 때만 늦을 수 있다
    # ── 이른 첫 시도: 부서진 프레임이 번호로 확인 안 된 틈일 때 ── 부서진 때 100.5315, 틈 0.5315(번호로는 최대 2개, 앞 프레임은 실제로 0.037초 = 0.296초 이상)
    def ft(gs,fm,T=120.03,r='Built',ref=100.5315):
        R=ls(ref,1.)
        if r=='Built': R+=bl(T)+[tr(T,r,80,30),z('ZBuilt',T,No=1.,By='Home',Gold='80->30',**sp3(0,gs)),en_(300.,1.,1.,1.,1.,0.,sp3(0,gs))]
        else: R+=[tr(T,r,80,80,0.),en_(T+10,1.,0.,0.,1.,1.,sp3(0,T+10-ref+.53))]
        why=[]; return mine_bad('H15',m,R+red,U,Counter(),fm,8,why),why
    q_=ft(20.03,GP(13)); assert not q_[0] and len(q_[1])==1 and abs(q_[1][0][0]-.5315)<.001,q_      # x = 19.4985, GoneSec - x = 0.5315 = 틈
    assert not ft(20.0315,GP(13))[0] and not ft(20.03,GP(13,ran=.002))[0]      # GoneSec 의 증명은 실제 도장을 쓰지 않는다
    for a_ in((19.999,GP(13),119.999),(20.04,GP(13)),(20.02,GP(13)),(20.03,NONE),(20.03,GP(13),120.03,'Built',100.8)):
        q_=ft(*a_); assert any('시도 간격' in x for x in q_[0]) and not q_[1],a_[:1]      # 20초를 못 채움 · 틈과 0.01 다름(둘) · 틈이 없음(기록이 없음 · 다른 때)
    q_=ft(0,GP(13),r='NoTile'); assert not q_[0] and len(q_[1])==1,q_      # 못 지은 첫 시도: 숨은 프레임이 0.296초 이상이면 남는 0.2355초로는 모자란 0.5015초를 못 메운다
    for a_ in(GP(13,ran=.002),GP(14),NONE): q_=ft(0,a_,r='NoTile'); assert any('시도 간격' in x for x in q_[0]) and not q_[1]      # 숨은 프레임을 못 배제함 · 3개 가능 · 틈이 없음
    assert ft(0,GP(13),119.95,'NoTile')[0]      # 틈보다 더 이름
    assert not ft(20.33,GP(13),120.33)[1]      # 원래 폭 안이면 설명을 쓰지 않는다
    xb=ls(100.,1.)+[z('XBuild',105.,Tile=7.,Mine=50.),en_(110.,1.,0.,0.,0.,1.,sp3(0,10.))]+red; assert not Z_(xb) and Z_([(a,dict(b,Mine=0.)) if a=='XBuild' else (a,b) for a,b in xb]) and not Z_([(a,dict(b,Mine=0.)) if a=='XBuild' else (a,b) for a,b in xb],'B15')
    # ── 추가 건물의 첫 유닛이 나올 자리를 기다린 경우: 나온 때가 아니라 다 만들어진 때(T - SpaceSec)의 프레임을 본다 ──
    W_=lambda T,late_,sp_,fm: extra_bad('M15',m2,[(a,dict(b,T=T,MakeSec=tm['Pistoleer']+late_+sp_,SpaceSec=sp_)) if a=='First' else (a,b) for a,b in ev],[('X'+k,v) for k,v in ev],UX,xzero(),fm)
    done7=FMK([125.,125.02,125.7117,125.73,130.,130.02],[10,11,12,13,20,21]); out7=FMK([125.,125.02,125.04,129.33,130.0217,130.04],[10,11,12,20,21,22])      # 0.6917초 프레임이 done7 은 다 만들어진 125.7117초에, out7 은 나온 130.0217초에 끝남
    assert not W_(130.02,1.0,4.31,done7) and W_(130.02,1.0,4.31,NONE) and W_(130.02,1.1,4.31,done7)      # 4.31초 기다림: 다 만들어진 프레임이 설명함 · 기록이 없으면 이상 · 그 프레임으로도 모자라면 이상
    assert W_(130.0217,1.0,4.98,out7) and not W_(130.0217,1.0,0.,out7)      # 나온 때의 긴 프레임은 기다린 유닛의 늦음을 설명하지 못한다. 안 기다렸으면 설명한다
    assert not W_(130.02,.6,4.31,NONE) and W_(130.02,1.0,4.33,done7)      # 보통 폭(프레임 두 번)은 그대로 · 다른 프레임을 가리키면 이상
    # ── 밀리면 타워를 제대로 짓기의 팔(H15 = 끔, W15 = 켬) ──
    t0=dict(Normal=3.,Beside=2.,BesideOk=1.,MinExits='1,2'); PD=lambda Id,n,**k: dict(dict(t0,Id=Id,Cost=130.,Gold='131->1',Ok=1.,Dist=1.,Pick='Normal',Exits='-',Towers=f'{n}->{n+1}',Max=4.),**k)
    BS=dict(Pick='Beside',Normal=0.,Exits='9:2,8:3')
    def tw(arm,n=0,paid=None,lead=None,rel_=None,end=(),pre=0):
        """n = 켤 때 이미 서 있던 전략 타워 수. paid = Paid 줄에서 바꿀 값, lead = NoTile 줄에서 바꿀 값(주면 짓지 않고 포기한다)"""
        top={'Max':float(cap(arm))}; R=[('PAY',d(.1)) for _ in range(n)]; R=[x for i in range(n) for x in(('PAY',d(.1)),('Built',d(.1,Id=50.+i,By='Strategy',Dist=3.)))]
        R+=[('On',dict(good[0][1],T=1.,Towers=float(n),To='Hold' if n>=cap(arm) else 'Tower'))]
        if lead is not None: R+=[('NoTile',d(1.,**dict(dict(t0,Normal=0.,BesideOk=0.,MinExits='1,0',Towers=float(n)),**dict(top,**lead)))),('Release',dict(rel(1.)[1],From='Tower',Reason='NoTile',Put=0.,Spent=0.,Gold='50->50',Units='-',Refused='9:Pistoleer:Gold',Want=2.,Value=2.*p,HoldSec=0.,ReadySec=0.,ReadyFrame=0.))]
        elif n<cap(arm): R+=[('PAY',d(2.)),('Built',d(2.,Id=5.,By='Action',Dist=1.)),('Paid',d(2.,**dict(PD(5.,n),**dict(top,**(paid or {}))))),('Hold',d(2.))]
        if lead is None: R+=q(9,'P',2)+[('Release',dict(rel(7.)[1],ReadySec=.2,ReadyFrame=.02,Refused='-'))]
        fin=[('Alive',d(300.,Id=50.+i,LiveSec=299.)) for i in range(n)]+([('Alive',d(300.,Id=5.,LiveSec=298.))] if lead is None and n<cap(arm) else [])+[('BesideEnd',d(300.,Ids='T5',Tile=30.+i,LiveSec=l,SpaceSec=s_)) for i,(l,s_) in enumerate(end)]+[('End',d())]
        return home_bad(arm,m,[x for x in R if x[0] not in('PAY','UNITENQ')]+fin,R,U,zero(),NONE,True)
    two_=[(200.,3.),(298.,0.)]
    assert not tw('H15'),tw('H15'); assert not tw('W15') and not tw('H15',1) and not tw('H15',2) and not tw('W15',2) and not tw('W15',3) and not tw('W15',4),(tw('H15',2),tw('W15',3),tw('W15',4))
    assert not tw('W15',0,BS,end=two_),tw('W15',0,BS,end=two_); assert tw('H15',0,BS,end=two_)      # 옆 칸 타워는 켠 팔에서만
    for k_ in(dict(Normal=1.),dict(Exits='9:1,8:3'),dict(Exits='-'),dict(BesideOk=0.,MinExits='1,1'),dict(MinExits='1'),dict(Towers='1->2'),dict(Max=2.)): assert tw('W15',0,dict(BS,**k_),end=two_),k_
    for e_ in((),two_[:1],[(200.,3.),(299.5,0.)],[(200.,201.),(298.,0.)]): assert tw('W15',0,BS,end=e_),e_      # 붙은 건물마다 한 줄 · 타워보다 오래 살 수 없음 · 쉰 시간이 더 길 수 없음
    assert tw('W15',0,dict(Exits='9:4'),end=two_[:1]) and tw('W15',0,dict(Normal=0.)) and tw('H15',2,None) == [] and tw('W15',3,dict(Towers='4->5'))
    assert not tw('H15',0,lead={}) and not tw('W15',0,lead={}) and not tw('H15',1,lead=dict(BesideOk=1.,MinExits='1,2')) and tw('W15',1,lead=dict(BesideOk=1.,MinExits='1,2')) and tw('H15',0,lead=dict(Normal=1.)) and tw('H15',0,lead=dict(Towers=1.)),tw('H15',0,lead={})
    assert [x for x in home_bad('H15',m,[('NoTile',d(1.))]+tail[1:],[],U,zero()) if '새 타워 기록' in x]      # 지난 시험에는 새 줄이 없어야 한다
    # ── 타워 체력 2배 + 종족별 타워 잡는 유닛 ── 인간(Blue) 타워 5 를 곰 둘과 여우가 부수고, 곰 하나는 포탄에 죽는다. 초월(Red) 타워 6 은 전차에게 맞고 남는다
    def sg(arm,ed_=lambda Y,H,u:None,sl=True,P=()):
        hp=towerhp(arm); b=mult_out(arm,'BearGuard','AutoTower'); tk=mult_out(arm,'Tank','AutoTower'); k=lambda x: tower_hit(arm,'BearGuard',x); n=(hp-105)//(42*b); left=hp-105-n*42*b; n1=n+1; f=n1*42*b      # 마지막 한 번은 남은 체력만큼만 줄인다
        Y=[('Tower',dict(Team='Blue',Id=5.,Tile=1.,BuiltAt=10.,First=20.,End='Lost',T=60.,Max=float(hp),Hp=0.,Healed=0.,Last='BearGuard',By=f'BearGuard:{n1}:{n1*42}:{f}:{f-(42*b-left)}:2,FoxMagician:1:105:105:105:1',Bears=f'70:21:22:59:{n1-3}:{f-(42*b-left)-126*b}:2:{k(210)+k(189)},71:-1:23:25:3:{126*b}:0:0')),
           ('Tower',dict(Team='Red',Id=6.,Tile=2.,BuiltAt=10.,First=30.,End='Alive',T=90.,Max=float(hp),Hp=float(hp-280*tk),Healed=0.,Last='Tank',By=f'Tank:1:280:{280*tk}:{280*tk}:1',Bears='-')),
           ('Bear',dict(Team='Red',Id=70.,Towers=1.,Hits=n1-3.,Dealt=0.,Kills=1.,Shots=2.,Before=399.,After=float(k(210)+k(189)),Took=float(k(210)+k(189)),End='Tower')),('Bear',dict(Team='Red',Id=71.,Towers=1.,Hits=3.,Dealt=0.,Kills=0.,Shots=0.,Before=0.,After=0.,Took=0.,End='Alive')),
           ('Out',dict(Team='Red',Type='BearGuard',Pairs=f'AutoTower:42>{42*b}x{n1};Castle:42>42x3')),('Out',dict(Team='Red',Type='FoxMagician',Pairs='AutoTower:105>105x1')),('Out',dict(Team='Blue',Type='Tank',Pairs=f'AutoTower:280>{280*tk}x1;Castle:280>560x2')),
           ('In',dict(Team='Red',Type='BearGuard',Writer='Shell',Pairs=f'210>{k(210)}x1;189>{k(189)}x1',Hp=float(k(210)+k(189)))),('In',dict(Team='Blue',Type='Tank',Writer='Tower',Pairs='210>210x2',Hp=420.)),('End',dict(Built=2.,Lost=1.,Alive=1.,Orphan=210.))]
        H=[('Built',dict(Team='Blue',Id=5.,Hp=float(hp))),('Built',dict(Team='Red',Id=6.,Hp=float(hp))),('Lost',dict(Team='Blue',Id=5.,Damage=float(k(210)+k(189)))),('Alive',dict(Team='Red',Id=6.,Damage=210.))]
        u_=dict(units=[[70,'R','BearGuard',0,9.,0,1],[71,'R','BearGuard',0,9.,0,1]],deaths=[[50.,70,0]]); ed_(Y,H,u_); return siege_bad(arm,dict(blueRace='Human',redRace='Transcendence'),Y,H,u_,zero(),sl,P)
    for a_ in('H15','G15','K15'): assert not sg(a_),sg(a_)
    assert sg('H15',sl=False) and not siege_bad('H15',{},[],[],None,zero(),False) and siege_bad('G15',{},[],[],None,zero(),True)
    P_=lambda i,x,y: lambda Y,H,u: Y[i][1].update({x:y}); rp=lambda i,x,a_,b_: lambda Y,H,u: Y[i][1].update({x:Y[i][1][x].replace(a_,b_)})
    for n_,x in enumerate((P_(0,'Max',1050.),P_(0,'Hp',5.),P_(0,'Last','Tank'),P_(0,'First','-'),P_(1,'Healed',9.),P_(1,'Hp',2100.),P_(1,'End','Lost'),rp(0,'By','105:105:105','105:210:105'),rp(0,'Bears','71:','72:'),rp(4,'Pairs','>126','>42'),rp(4,'Pairs','Castle:42>42','Castle:42>126'),rp(6,'Pairs','>1120','>560'),rp(6,'Pairs','280>560','280>1120'),
        rp(7,'Pairs','189>95','189>94'),rp(7,'Pairs','210>105','210>210'),rp(8,'Pairs','210>210','210>105'),P_(7,'Writer','Tower'),P_(7,'Hp',999.),P_(9,'Orphan',0.),P_(2,'Kills',0.),P_(2,'Shots',3.),P_(2,'End','Alive'),lambda Y,H,u: Y.pop(3),lambda Y,H,u: H.pop(),lambda Y,H,u: H[0][1].update(Hp=1050.),lambda Y,H,u: u['units'][0].__setitem__(2,'Tank'))): assert sg('G15',x),n_
    assert tower_hit('G15','BearGuard',189)==95 and tower_hit('G15','BearGuard',1)==1 and tower_hit('G15','Tank',189)==189 and tower_hit('H15','BearGuard',210)==210
    # 이번 팔의 배수: 곰은 0.7 을 반올림한 뒤 다시 0.5(한꺼번에 0.35 를 곱한 것과 다르다: 189 → 132 → 66, 210 → 147 → 74)
    assert [bear_hit('K15','TowerShell',x) for x in(210,189,1,3)]==[74,66,1,1] and [bear_hit('K15',w,x) for w,x in(('Direct',210),('DoT',5),('Skill',120),('Splash',0))]==[147,4,84,0] and bear_hit('H15','Tower',210)==210 and bear_hit('K15','Direct',53)==37 and tower_hit('K15','Tank',210)==210
    assert [mult_out('K15',x,'AutoTower') for x in('Tank','InfernoSpirit','Sniper','BearGuard','CannonCart','FoxMagician','Skill')]==[4,2,2,3,2,1,1] and [mult_out('K15',x,'Castle') for x in('Tank','InfernoSpirit','Sniper','BearGuard','CannonCart')]==[2,1,1,1,2] and [mult_out('H15',x,'AutoTower') for x in('Tank','InfernoSpirit','Sniper','BearGuard','CannonCart')]==[2,1,1,1,2]
    # ── 타워의 표적과 앞에서 맞아 주는 곰 ── 인간(Blue) 타워 5 가 곰 70 을 두 번 맞힘. 켠 팔은 그 두 발이 원래 여우의 것이었고, 끈 팔은 곰이 가장 가까웠다. 곰 70 은 직접 타격에 죽고(보호막 20, 초과분 있음) 곰 71 은 회복하며 남음
    def bb(arm,ed_=lambda Q,Y,u:None,bl=True):
        h=lambda w,x: bear_hit(arm,w,x); a,b,c=h('TowerShell',210),h('TowerShell',189),h('Direct',250); on=arm=='K15'; ls=1250-a-b; n=(ls+20)//c+1; ov=n*c-20-ls
        Q=[('Tower',dict(Team='Blue',Id=5.,End='Lost',T=60.,Shots=5.,Nearest=3. if on else 5.,BearIn=2.,AtBear=2.,AtNearBear=2.,Plain=3.,Would='FoxMagician:2' if on else '-',BearSec=12.,WithSec=11.,AllySec=20.,WithHits=0.,WithKills=0.,AllyHits=3.,AllyKills=1.)),
           ('Life',dict(Team='Red',Id=70.,Born=20.,T=50.,End='Direct',Max=1250.,Hp=0.,Healed=0.,Unseen=0.,Took=f'Direct:{n}:{250*n}:{c*n}:20:{ls}:{ov},TowerShell:2:399:{a+b}:0:{a+b}:0',RangeSec=12.,FirstRange=30.,RangeHits=2.)),
           ('Life',dict(Team='Red',Id=71.,Born=25.,T=90.,End='Alive',Max=1250.,Hp=1200.,Healed=float(h('DoT',100)-50),Unseen=0.,Took=f"DoT:1:100:{h('DoT',100)}:0:{h('DoT',100)}:0",RangeSec=0.,FirstRange=-1.,RangeHits=0.)),
           ('In',dict(Team='Red',Writer='TowerShell',Pairs=f'210>{a}x1;189>{b}x1')),('In',dict(Team='Red',Writer='Direct',Pairs=f'250>{c}x{n}')),('In',dict(Team='Red',Writer='DoT',Pairs=f"100>{h('DoT',100)}x1")),('End',dict(Born=2.,Orphan=0.))]
        Y=[('Tower',dict(Team='Blue',Id=5.,BuiltAt=10.,End='Lost',Bears=f'70:31:-1:-1:0:0:2:{a+b}')),('Bear',dict(Team='Red',Id=70.,Shots=2.,Before=399.,After=float(a+b),Took=float(a+b),End='Other')),('In',dict(Team='Red',Type='BearGuard',Writer='Shell',Pairs=f'210>{a}x1;189>{b}x1',Hp=float(a+b))),('In',dict(Team='Red',Type='FoxMagician',Writer='Shell',Pairs='210>210x3',Hp=630.))]
        u=dict(units=[[70,'R','BearGuard',0,20.,0,1],[71,'R','BearGuard',0,25.,0,1],[80,'R','FoxMagician',0,9.,0,1]],deaths=[[50.,70,0]]); ed_(Q,Y,u); return bear_bad(arm,dict(blueRace='Human',redRace='Transcendence'),Q,Y,u,zero(),bl)
    for a_ in('H15','K15'): assert not bb(a_),bb(a_)
    assert bb('H15',bl=False) and not bear_bad('H15',{},[],[],None,zero(),False) and bear_bad('K15',{},[],[],None,zero(),True)
    q_=lambda i,**z: lambda Q,Y,u: Q[i][1].update(z); y_=lambda i,**z: lambda Q,Y,u: Y[i][1].update(z); sw=lambda i,x,a,b: lambda Q,Y,u: Q[i][1].update({x:Q[i][1][x].replace(a,b)})
    # 표적: 곰이 있는데 다른 유닛을 한 발 · 가장 가깝지 않은 곰 · 곰이 없는데 가장 가깝지 않은 유닛 · 쏜 수가 안 맞음 · 원래도 곰
    for n_,x in enumerate((q_(0,AtBear=1.,AtNearBear=1.),q_(0,AtNearBear=1.),q_(0,Plain=2.),q_(0,Shots=6.),q_(0,Would='BearGuard:2'),q_(0,Would='None:2'),q_(0,Would='FoxMagician:1'),q_(0,Shots=13.,Nearest=11.,Plain=11.),q_(0,WithSec=13.),q_(0,AllySec=60.),q_(0,WithHits=1.),q_(0,AllyKills=4.),q_(0,End='Alive'),q_(6,Orphan=1.),
        sw(3,'Pairs','>74','>73'),sw(3,'Pairs','>66','>67'),sw(4,'Pairs','>175','>250'),sw(5,'Pairs','>70','>35'),q_(1,Unseen=1.),q_(1,Hp=1.),q_(1,End='Skill'),q_(1,End='Alive'),q_(2,Healed=19.),q_(2,Hp=1199.),q_(1,RangeSec=31.),q_(1,RangeHits=3.),q_(1,FirstRange=-1.),q_(2,FirstRange=30.),sw(1,'Took',':20:',':19:'),q_(6,Born=3.),
        y_(1,After=1.),y_(1,Shots=1.),y_(1,End='Tower'),y_(1,Id=72.),y_(2,Pairs='210>74x2'),lambda Q,Y,u: Q.pop(2),lambda Q,Y,u: u['units'].pop(0),lambda Q,Y,u: u['deaths'].pop(),lambda Q,Y,u: Q.pop(5))): assert bb('K15',x),n_
    for n_,x in enumerate((q_(0,Nearest=4.,Would='FoxMagician:1'),q_(0,AtNearBear=1.),q_(0,AtBear=3.),sw(3,'Pairs','>210','>74'),sw(4,'Pairs','>250','>175'))): assert bb('H15',x),n_
    assert not bb('H15',q_(0,BearIn=4.,Plain=1.))      # 끈 팔은 곰이 사거리 안에 있어도 더 가까운 다른 유닛을 쏜다
    # ── 건물 보호막(신목의 각성) ── 기록으로 설명되면 통과하고, 1만 어긋나도 이상이다. 초월(Red) 타워 6 은 남고 인간(Blue) 타워 5 는 부서진다
    end_=lambda t,s,tot,drop=0,am=500.: ('Ended',dict(TargetTeam=t,Seq=float(s),Amount=am,AbsorbedTotal=float(tot),SamplesDropped=float(drop)))
    hit_=lambda t,s,i,x,mo='First': ('AbsorbSample',dict(TargetTeam=t,Seq=float(s),Id=float(i),Moment=mo,Absorbed=float(x)))
    exp_=lambda t,s,i,left: ('Expired',dict(TargetTeam=t,Seq=float(s),Id=float(i),Amount=500.,Discarded=float(left)))
    brk_=lambda t,s,i,x: ('Broken',dict(TargetTeam=t,Seq=float(s),Id=float(i),Absorbed=float(x)))
    def al(k):      # 남은 타워 6: 스킬 480 가운데 k 를 보호막이 받음
        def e(Y,H,u): d=Y[1][1]; d.update(By=d['By']+f',Skill:4:480:480:{480-k}:0',Hp=d['Hp']-(480-k)); Y.append(('Out',dict(Team='None',Type='Skill',Pairs='AutoTower:120>120x4')))
        return e
    two_=[hit_('Red',24,20,8),hit_('Red',24,6,120),brk_('Red',24,20,38),end_('Red',24,620),hit_('Red',41,6,120),hit_('Red',41,9,120),end_('Red',41,240)]
    for a_ in('H15','G15'):
        assert not sg(a_,al(240),P=two_),sg(a_,al(240),P=two_)      # 실제로 있던 꼴: 두 묶음에서 120 씩, 다른 건물의 몫을 빼면 정확히 240
        for k in(239,241,0): assert sg(a_,al(k),P=two_),k           # 1만 어긋나도, 보호막이 있는데 안 줄었어도 이상
        assert sg(a_,al(240)) and sg(a_,P=two_)                      # 보호막 기록이 없거나, 모자란 피해가 없는데 보호막 기록이 있음
        for k,P in((300,[hit_('Red',1,6,120),exp_('Red',1,6,200),end_('Red',1,999)]),(480,[hit_('Red',1,6,120),exp_('Red',1,6,20),end_('Red',1,480)])):
            assert not sg(a_,al(k),P=P) and all(sg(a_,al(k+j),P=P) for j in(-1,1) if k+j<=480)      # 만료 줄 = 정확히 Amount - Discarded
        # 처음 맞은 줄만 있음: 120 ~ min(500, 합 400 - 다른 건물 100 = 300)
        P=[hit_('Red',1,6,120),hit_('Red',1,9,100),end_('Red',1,400)]
        assert [bool(sg(a_,al(k),P=P)) for k in(119,120,200,300,301)]==[True,False,False,False,True]
        # 표본이 잘린 묶음에 이 타워의 줄이 없음: 0 ~ 합 200 - 100. 잘리지 않았으면 0
        for dr,w in((3,[False,False,False,True]),(0,[False,True,True,True])): assert [bool(sg(a_,al(k),P=[hit_('Red',1,9,100),end_('Red',1,200,dr)])) for k in(0,1,100,101)]==w
        # 다른 팀 · 다른 건물 · 끝 줄 없는 묶음은 근거가 되지 않는다
        for P in([hit_('Blue',1,6,240),end_('Blue',1,240)],[hit_('Red',1,7,240),end_('Red',1,240)],[hit_('Red',1,6,240)],[hit_('Red',1,6,240),end_('Red',1,240),end_('Red',1,240)]): assert sg(a_,al(240),P=P)
        # 부서진 타워 5: 여우의 105 가운데 40 을 보호막이 받고 곰이 그만큼 더 때림. 곰의 모자란 피해는 마지막 한 번의 초과분
        def lo(k):
            def e(Y,H,u): Y[0][1].update(By=Y[0][1]['By'].replace('105:105:105:1',f'105:105:{105-k}:1'),Healed=Y[0][1]['Healed']-k)
            return e
        Pk=lambda x: [hit_('Blue',1,5,x),exp_('Blue',1,5,500-x),end_('Blue',1,x)]
        assert not sg(a_,lo(40),P=Pk(40)) and sg(a_,lo(40)) and sg(a_,lo(41),P=Pk(40)) and sg(a_,lo(0),P=Pk(400))
    assert absorbed(two_)[('Red',20)]==(500,500) and absorbed(two_)[('Red',6)]==(240,240)
    print('검사의 폭 확인 맞음')
if __name__=='__main__':
    if sys.argv[1:]==['test']: test(); sys.exit()
    b,s,note=check(*sys.argv[1:4]); print('\n'.join(b+note)); print(('이상 '+str(len(b))+' · '+b[0] if b else '맞음')+' · '+s); sys.exit(bool(b))

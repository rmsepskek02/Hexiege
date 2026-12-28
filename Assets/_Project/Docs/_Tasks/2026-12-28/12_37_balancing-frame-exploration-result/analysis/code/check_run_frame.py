#!/usr/bin/env python3
# 한 묶음이 끝날 때의 검사: 팔의 값이 게임 안에서 그대로 읽혔는가, 수입 · 지불 · 생산 시간 · 서든데스가 맞는가, 새 오류가 없는가.
#   python3 -I check_run_frame.py <결과 폴더> <팔> <목록>      0 = 이상 없음, 1 = 이상. 마지막 줄이 요약
import os,re,sys,statistics as stats
sys.path[:0]=[os.path.dirname(os.path.abspath(__file__)),'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun']
from framelib import *
from retcommon import play_errors
RATE=dict(A=3.5,B=10,C=10,D=10); HP=dict(A=24000,B=24000,C=72000,D=72000)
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
def pairs(t): return {k:float(v) for k,v in(x.split(':') for x in t.split(','))}
def check(root,arm,lst):
    bad=[]; note=[]; G=load(root,f'{arm}-{lst}'); MP=maps(); TS=float(open(D+'timescale').read()); C=costs(arm); T=times(); acc=[]; late=[]; ie=[]; n=dict(inc=0,pay=0,prod=0,sud=0,area=0)
    B=lambda g,x: bad.append(f"{g['m']['matchKey']}: {x}")
    for g in G:
        m,F,dur=g['m'],g['F'],g['m']['durationGameSec']
        V=F.get('Values',[])
        if len(V)!=1: B(g,f'Values 줄 {len(V)}'); continue
        v=V[0]; mines=MP[m['mapSeed']][1]; hp=f'{HP[arm]}/{HP[arm]}'
        want=dict(Arm=arm,Mining=RATE[arm],BaseIncome=0,Mines=mines,MapGold=800-100*mines,StartGold=800-100*mines,CastleBlue=hp,CastleRed=hp,Sudden='480:1.25' if arm=='D' else 'off',MulNow=1,Checkpoint=480 if arm=='D' else 600,Forced=720,TimeScale=TS,Cart=124,SpiritTower='210:5')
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
        on=[d for k,d in g['S'] if k=='On']
        if arm=='D' and dur>480+FRAME: ok=len(on)==1 and 480<=on[0]['T']<=480+FRAME and on[0]['Mul']==1.25
        else: ok=not on or (arm=='D' and dur>=480 and len(on)==1)
        if not ok or (arm!='D' and g['S']): B(g,f'서든데스 줄이 맞지 않음 {on[:2]} 길이 {dur:.1f}')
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
    return bad,f"배속 최저 {min(acc,default=0):.2f} · 수입 줄 {n['inc']} · 유닛 지불 {n['pay']:g} · 생산 표본 {n['prod']}(가속 뒤 {n['sud']}, 늦음 중앙 {stats.median(late) if late else 0:.3f} 최대 {max(late,default=0):.3f}) · 범위 줄 {n['area']}"
def test():
    """봐주는 것과 잡는 것을 가짜 숫자로 확인"""
    ok=[.005]*52; i=(.3,1.7,10,600)
    assert not prod_bad(ok+[.2133]) and not prod_bad([.005]*6+[.3]) and not inc_bad([i]*2+[(-.4,1.7,10,600)]*2+[(3.2,1.7,10,600)]+[(-.8,1.7,10,600)]*5)
    for x in(ok+[.35],ok+[.2]*4,[.06]*30,[.15]*30,ok+[-.03]): assert prod_bad(x),x
    for x in([i]*20+[(5,1.7,10,600)],[(2.5,1.7,10,600),(-2.5,1.7,10,600)]*10,[(1.6,1.7,10,600)]*40): assert inc_bad(x),x
    print('검사의 폭 확인 맞음')
if __name__=='__main__':
    if sys.argv[1:]==['test']: test(); sys.exit()
    b,s=check(*sys.argv[1:4]); print('\n'.join(b)); print(('이상 '+str(len(b))+' · '+b[0] if b else '맞음')+' · '+s); sys.exit(bool(b))

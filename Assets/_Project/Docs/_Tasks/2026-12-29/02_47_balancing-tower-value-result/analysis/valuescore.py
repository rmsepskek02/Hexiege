#!/usr/bin/env python3
# 「타워 가성비」 시험의 채점기. 지표와 통과선은 design.md 8절 그대로이고 여기서 바꾸지 않는다. 첫 경기 전에 지문(ready.md5)으로 고정한다.
#   python3 -I valuescore.py score   <결과 폴더>   8절 지표 + 짝지은 차이(A2-A1 · A3-A2 · A4-A3) + 다섯 단계 성적표
#   python3 -I valuescore.py release <결과 폴더>   점검용: 켜짐 → 타워 → 버티기 → 풀기의 분포와 묶음 크기(승패 · 성적은 내지 않음)
#   python3 -I valuescore.py stop    <결과 폴더>   팔별 멈춤 조건. 걸린 팔마다 「멈춤 <팔> …」 한 줄
#   python3 -I valuescore.py ref                  앞 시험(homerun 탐색)으로 원고의 숫자가 다시 나오는지
#   python3 -I valuescore.py test                 가짜 자료
# 뜻
#   기움   = 10초 표본(State)에서 상대 유닛이 2배 이상이고 4기 이상 많은 것이 두 번 이어진 첫 때. 밀린 쪽 = 그때 적은 쪽
#   되찾음 = 기운 뒤 밀린 쪽 유닛 수가 상대(0보다 큼) 이상인 것이 10초 표본 3번 이어짐
#   쉰 비율 = 살아 있는 생산 건물의 시간 가운데. 「모으는 시간 제외」는 일부러 모으느라 쉰 시간(Hold)을 분자와 분모에서 모두 뺀 것
#   풀기 뒤 = 주문을 1기 이상 넣은 풀기만. 60 · 120초 뒤까지 간 것만 셈(2초 표본의 살아 있는 유닛 수, 힐러 포함)
#   초반 타워 = 처음 240초 안에 지은 모든 타워(전략 것 포함). 잡은 유닛의 값 > 그 팔의 타워 값
#   후반 타워 = 지은 지 10초가 넘은 뒤 상대 3단계 유닛이 그 타워 4칸 안에 처음 들어온 타워. 3단계 = 앞 시험의 여섯 종(사자 기사를 더한 일곱 종도 따로 적음)
#   멈춤   = 땅 차가 3칸 안에서만 움직이고 두 성 체력이 그대로인 가장 긴 구간
import os,sys,glob,random,statistics as st
from collections import Counter,defaultdict
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from valuelib import S,load,tcost,T3,T3G
import scorecard as sc
T={'B':'Blue','R':'Red'}; O={'B':'R','R':'B'}; nan=float('nan')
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
def late_towers(g,kinds):
    """3단계가 오기 전부터 서 있다가 만난 타워 [(부서졌나, 동시에 가장 많이 온 수)]"""
    u=g['u']; U={x[0]:x for x in u['units']}; o=[]
    for k,d in g['H']:
        if k not in('Lost','Alive') or d['Dist']>3 and 'Tile' not in d: continue
        me=d['Team'][0]; at=sc.CU[int(d['Tile'])] if 'Tile' in d else sc.CU[u['castles'][0 if me=='B' else 1]]; t0=d['T']-d['LiveSec']; seen=[]
        for t,al in u['samples']:
            if t0<=t<=d['T']+2:
                n=sum(U[i][1]!=me and U[i][2] in kinds and max(abs(a-b) for a,b in zip(at,sc.CU[p]))<=4 for i,p in al)
                if n: seen.append((t,n))
        if seen and seen[0][0]-t0>10: o.append((k=='Lost',max(n for _,n in seen)))
    return o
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
    r['mlost']=len([d for d in K('Mine') if d['What']=='Lost']); r['win']=[(m[T[c].lower()+'Scenario'],1. if w==c else .5 if w=='D' else 0.) for c in 'BR']
    return r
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
   ('빈 곳','부서진 채굴소(두 팀 합, 판당)',lambda R:mean([r['mlost'] for r in R]),None,lambda R:len(R)),
   ('빈 곳','풀기 뒤 120초 동안 푼 팀의 땅 변화(칸, 평균)',lambda R:mean([x[4] for x in flat(R,'after') if x[4] is not None]),None,lambda R:len([1 for x in flat(R,'after') if x[4] is not None])),
   ('보조','판마다 타워 수(두 팀 합, 60초 표본 최대)',lambda R:mean([r['towers'] for r in R]),None,lambda R:len(R))]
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
            x=V[name,p]=f(R[p]); k=n(R[p]); mark='' if ok is None or x!=x else ' 미룸(30개 미만)' if name.startswith('3단계를') and k<30 else ' 통과' if ok(x) else ' 어김'
            c.append(f'{p} {f1(x)} [{k}]{mark}')
        out(f'[{grp}] {name} | '+' | '.join(c))
    for s in('Spirit-TowerElite','Human-TowerEconomy'):
        q={p:strat(R[p]).get(s,[]) for p in P}; out(f'[참고] 타워 전략 승률 {s} | '+' | '.join(f"{p} {f1(100*mean(q[p]),0)}% [{len(q[p])}]" for p in P))
    release(A,out); spots(A,out)
    for a,b in(('A1','A2'),('A2','A3'),('A3','A4')):
        if a in A and b in A:
            out(f'── {b} - {a}: 같은 경기끼리의 차이 [우연의 95% 폭]')
            for grp,name,f,_,_n in M:
                d,lo,hi,n=boot(A[a],A[b],f); out(f"   {name}: {d:+.1f} [{lo:+.1f} ~ {hi:+.1f}] {'폭 밖' if lo>0 or hi<0 else '우연과 가를 수 없음'} ({n}짝)" if d==d else f'   {name}: 자료 없음 ({n}짝)')
    return V
q3=lambda v,d=0: '-' if not v else f"{f1(sc.pct(v,.25),d)} / {f1(med(v),d)} / {f1(sc.pct(v,.75),d)}"
def release(A,out=print):
    """행동이 말이 되게 움직였나. 승패는 보지 않는다"""
    for p in A:
        R=list(A[p].values()); H=flat(R,'H'); on=[d for k,d in H if k=='On']; hold=[d for k,d in H if k=='Hold']; rel=flat(R,'rel'); T_=[d for d in rel if d['From']=='Tower']; W=[d for d in rel if d['From']=='Hold']
        out(f"[행동] {p}: 켜짐 {len(on)}번(판당 {f1(len(on)/max(1,len(R)))}, 바로 버티기 {sum(d['To']=='Hold' for d in on)}) → 타워 지음 {len(hold)}(지을 때까지 초 {q3([d['TowerSec'] for d in hold])}) → 풀기 {len(rel)} · 켠 채 경기 끝 {sum(k=='Close' for k,_ in H)}")
        out(f"   까닭: 타워 상태에서 {dict(Counter(d['Reason'] for d in T_).most_common())} · 버티기에서 {dict(Counter(d['Reason'] for d in W).most_common())}")
        out(f"   묶음 크기 {dict(sorted(Counter(int(d['Put']) for d in rel).items()))} · 까닭별 평균 "+' '.join(f"{r}:{f1(mean([d['Put'] for d in rel if d['Reason']==r]))}" for r in sorted({d['Reason'] for d in rel}))+f" · 한꺼번에 낸 골드(하위25/중앙/상위25) {q3([d['Spent'] for d in rel])} · 풀기 전 골드 {q3([float(d['Gold'].split('->')[0]) for d in rel])}")
        out(f"   버틴 초 {q3([d['HoldSec'] for d in W],1)} · 풀 때 못 채운 칸이 있던 풀기 {sum(d['Put']<d['Want'] for d in rel)} · 풀 때 생산 건물 {f1(mean([d['Barracks'] for d in rel]))}채 가운데 빈 칸 있는 것 {f1(mean([d['OpenLines'] for d in rel]))}채")
def bundle(A,out=print):
    """고친 뒤의 점검 통과선(첫 경기 전에 고정). 0 ~ 1기 비율은 수입 0 · 생산 건물 0 으로 푼 것을 뺀다"""
    H=[x for g in A.values() for r in g.values() for x in r['H']]; rel=[d for k,d in H if k=='Release']; v=[d['Put'] for d in rel]; s=[d['Put']<=1 for d in rel if d['Reason'] not in('NoIncome','NoBarracks')]
    z=Counter(d['Reason'] for d in rel if d['Put']==0); bad={k:n for k,n in z.items() if k not in('NoIncome','NoBarracks','Enemy3','Time45')}; ok=[med(v)>=3,rate(s)<=25,not bad]
    out(f"묶음 크기 중앙 {f1(med(v))}(3 이상) {'통과' if ok[0] else '어김'} · 0 ~ 1기 풀기 {f1(rate(s),0)}% [{len(s)}](25 이하) {'통과' if ok[1] else '어김'} · 0기 풀기의 까닭 {dict(z)} {'통과' if ok[2] else '어김'}")
    a,b=sum(k=='Spot' for k,_ in H),sum(k=='SpotNone' for k,_ in H); out(f"빈 곳 고르기 {a}/{a+b}(절반 이상이면 충족, 아니어도 막지 않음) {'충족' if a+b and 2*a>=a+b else '못 미침'}"); return all(ok)
def spots(A,out=print):
    for p in A:
        H=flat(list(A[p].values()),'H'); s=[d for k,d in H if k=='Spot']; e=[d for k,d in H if k=='SpotEnd']
        if s or p=='A4': out(f"[빈 곳] {p}: 시작 {len(s)}({dict(Counter(d['Kind'] for d in s))}) · 후보 없음 {sum(k=='SpotNone' for k,_ in H)} · 상대 유닛까지 칸 {q3([d['Away'] for d in s])} · 끝난 까닭 {dict(Counter(d['Reason'] for d in e))} · 보낸 유닛 {sum(d['Out'] for d in e):.0f} · 끝날 때 그 칸의 채굴소 {dict(Counter(d['PostNow'] for d in e))} · 채굴소 짓기 {dict(Counter(d['MineTry'] for d in e))}")
def read(roots):
    A=defaultdict(dict)
    for r in roots:
        for f in sorted(glob.glob(r+'/final/*.done')):
            n=os.path.basename(f)[:-5]; p=n.split('-')[0]
            for g in load(r,n): assert g['m']['matchKey'] not in A[p]; A[p][g['m']['matchKey']]=one(g,p)
    return dict(sorted(A.items()))
def stop(A):
    """팔별 멈춤 조건. ({걸린 팔: 까닭}, 한 줄 글자)"""
    o=[];hit={}
    for p,g in A.items():
        n=len(g)
        if n<24: o.append(f'{p} {n}판(아직)'); continue
        a,b=rate([r['forced'] for r in g.values()]),rate([r['stall']>90 for r in g.values()])
        if a>=40 or b>=25: hit[p]=f'{n}판에서 강제 {a:.0f}% · 90초 멈춤 {b:.0f}%'
        o.append(f'{p} {n}판 '+('걸림' if p in hit else '이상 없음'))
    return hit,' · '.join(o) or '완주한 묶음 없음'
def ref():
    """앞 시험(homerun 탐색)의 기록으로 원고 1절 · 8절의 숫자를 다시 낸다"""
    A={}; bad=0
    for p in('P0','P1','P2','P3'): A[p]=[one(g,'A1') for f in sorted(glob.glob(S+f'homerun/explore/final/{p}-*.done')) for g in load(S+'homerun/explore',os.path.basename(f)[:-5])]
    X=A['P1']+A['P2']+A['P3']; cs=[('되찾음 '+p,rate(some(A[p],'back')),w) for p,w in zip(A,(28,50,57,50))]+[('끝내 이김 '+p,rate(some(A[p],'turn')),w) for p,w in zip(A,(17,25,35,17))]
    cs+=[('초반 타워 본전',rate(flat(X,'early')),75),('3단계를 만난 앞선 타워 수',len(flat(X,'late')),93),('그 부서짐',rate([a for a,_ in flat(X,'late')]),12),('강제 P1',rate([r['forced'] for r in A['P1']]),42)]
    for n,v,w in cs: ok=round(v)==w; bad+=not ok; print(n,round(v,2),'원고',w,'맞음' if ok else '다름')
    return bad
def test():
    L_=dict(Team='Blue'); st_=lambda rows:[dict(T=float(t),BlueUnits=b,RedUnits=r,BlueTiles=x,RedTiles=10,BlueHp=h,RedHp=9) for t,b,r,x,h in rows]
    def fake(k,rows,w,units,deaths,samples,end='CastleDestroyed',H=(),idle=()):
        return dict(m=dict(matchKey=k,winner=w,endReason=end,durationGameSec=float(rows[-1][0]),neutralMineCount=2,blueScenario='Human-TowerEconomy',redScenario='Spirit-TowerElite',blueRace='Human',redRace='Spirit',producedByTypeBlue=dict(a=1,b=1,c=1),producedByTypeRed=dict(a=1),samples=[dict(t=240,unitsBlue=9,unitsRed=11)]),
            u=dict(units=units,deaths=deaths,samples=samples,castles=[0,300]),F=dict(State=st_(rows),Alive=[dict(Team='Blue',Towers=1)],Idle=list(idle)),S=[],H=list(H))
    un=[[i,'B' if i<7 else 'R','Sniper' if i==13 else 'X',0,30.,0,1] for i in range(14)]
    I=dict(T=300.,Sec=60.,BuildingSec=100.,Busy=50.,Hold=20.,Gold=8.,Pop=0.,Space=2.,Ai=20.,NoLine=0.,PopCap=0.)
    rel=dict(Team='Blue',T=40.,From='Hold',Reason='Gold',Batch=1.,Put=2.,Want=2.,Spent=80.,Gold='90->10',TowerSec=5.,HoldSec=10.,Barracks=1.,OpenLines=1.)
    a=fake('a',[(t,2 if t<80 else 5 if t<100 else 9,8,10+(t//10)%2*9,9) for t in range(20,250,10)],'Blue',un,[[40.,0,1],[150.,1,1]],[[t,[[i,0 if i<13 else 3] for i in range(14)]] for t in range(0,250,2)],
        H=[('On',dict(Team='Blue',To='Tower')),('Hold',dict(TowerSec=5.)),('Release',rel),('Out',dict(Id=0.,Batch=1.)),('Out',dict(Id=1.,Batch=1.)),('Out',dict(Id=2.,Batch=0.)),('Lost',dict(Team='Blue',T=200.,LiveSec=230.,Dist=1.,Tile=0.,KillGold=131.)),('Alive',dict(Team='Blue',T=240.,LiveSec=235.,Dist=1.,Tile=600.,KillGold=130.)),('Mine',dict(What='Lost'))],idle=[I])
    x=one(a,'A2'); assert x['tilt']==(20.,'Blue') and x['back'] and x['turn'] and x['both6']==100 and x['young']==[True,False] and x['early']==[True,False] and x['late']==[(True,1)] and x['mlost']==1 and x['hold']==15 and x['after'][0][:4]==(7,7,7,7) and x['kinds']==[True,False] and x['a4']==[9,11],x
    assert one(a,'A1')['early']==[False,False]
    b=fake('b',[(t,5,5,10,9) for t in range(0,110,10)],'Draw',un,[],[[0,[]]],'ForcedTiles',idle=[I]); y=one(b,'A2'); assert y['tilt'] is None and y['stall']==100 and y['forced'] and y['both6']==0,y
    v=lambda n,R: next(f(R) for _,m,f,*_ in M if n in m); assert abs(v('골드 부족',[x,y])-10)<1e-9 and abs(v('(4 ~ 10분',[x])-37.5)<1e-9 and abs(v('쉰 건물 시간',[x])-20)<1e-9 and v('0.8배',[x])==100 and v('15초 안에',[x])==50
    A={p:{'a':x,'b':y} for p in('A1','A2','A3','A4')}; Z=[]; show(A,Z.append); assert any('되찾음' in l and '100.0' in l for l in Z) and boot(A['A1'],A['A2'],M[0][2])[:3]==(0,0,0)
    c={str(i):dict(x,both6=x['both6']+20+i%3) for i in range(30)}; F=next(m[2] for m in M if '6기' in m[1]); d=boot({str(i):x for i in range(30)},c,F); assert abs(d[0]-21)<1e-9 and 20<d[1]<d[0]<d[2]<22
    ok={str(i):x for i in range(24)}; no={str(i):y if i<6 else x for i in range(24)}; assert not stop({'A1':ok,'A2':ok})[0] and list(stop({'A1':ok,'A2':no})[0])==['A2'] and not stop({'A2':dict(list(no.items())[:23])})[0]
    f=dict(y,stall=0); assert not stop({'A1':{str(i):f if i<9 else x for i in range(24)}})[0] and stop({'A1':{str(i):f if i<10 else x for i in range(24)}})[0]
    print('가짜 자료 확인 모두 맞음')
if __name__=='__main__':
    c=sys.argv[1]; r=[os.path.abspath(x) for x in sys.argv[2:]]
    if c=='test': test()
    elif c=='ref': sys.exit(bool(ref()))
    elif c=='stop':
        h,t=stop(read(r)); print(t); [print('멈춤',p,w) for p,w in h.items()]
    elif c=='release': A=read(r); release(A); spots(A)
    elif c=='score': show(read(r)); print('\n===== 다섯 단계 성적표'); sc.show(sc.read(r))
    elif c=='bundle': sys.exit(not bundle(read(r)))
    else: sys.exit('score · release · stop · ref · test')

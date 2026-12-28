#!/usr/bin/env python3
# 「수비 타워」 시험의 채점기. 지표와 통과선은 Plan 3절 그대로이고 여기서 바꾸지 않는다. 첫 경기 전에 지문(ready.md5)으로 고정한다.
#   python3 -I homescore.py score <결과 폴더> [<결과 폴더> …]  수비 지표 + 짝지은 차이 + 다섯 단계 성적표
#   python3 -I homescore.py built <결과 폴더> [<결과 폴더> …]  점검용: 기운 팀 가운데 타워를 지은 팀(승패 · 성적은 내지 않음)
#   python3 -I homescore.py stop  <결과 폴더>                  멈춤 조건만(24판이 모인 팔). 걸리면 1
#   python3 -I homescore.py ref                                앞 탐색 B · C · D 로 문서의 「지금」 숫자가 다시 나오는지
#   python3 -I homescore.py test                               가짜 자료
# 뜻(12_43 analysis 의 tilt.py · metric.py · both6.py, 12_37 analysis 의 snow.py 와 같은 셈)
#   기움   = 10초 표본(State)에서 상대 유닛이 2배 이상이고 4기 이상 많은 것이 두 번 이어진 첫 때. 밀린 쪽 = 그때 적은 쪽
#   되찾음 = 기운 뒤 밀린 쪽 유닛 수가 상대(0보다 큼) 이상인 것이 10초 표본 3번 이어짐
#   15초   = 끝내 진 쪽이 120초 뒤에 뽑아 죽은 유닛 가운데 나온 지 15초가 안 돼 죽은 몫(유닛을 모두 모아 셈)
#   멈춤   = 땅 차가 3칸 안에서만 움직이고 두 성 체력이 그대로인 가장 긴 구간
import os,sys,glob,random,statistics as st
from collections import Counter,defaultdict
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from homelib import S,load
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
def one(g):
    """한 판의 값들. 해당이 없으면 None"""
    m=g['m']; s=state(g); r=dict(forced=m['endReason'].startswith('Forced'),stall=longest_stall(s),dur=m['durationGameSec'],mines=m['neutralMineCount'])
    r['towers']=sum(max([d['Towers'] for d in g['F'].get('Alive',[]) if d['Team']==T[c]] or [0]) for c in 'BR'); u=g['u']; U={x[0]:x for x in u['units']}
    r['both6']=100*mean([min(sum(U[i][1]==c for i,_ in al) for c in 'BR')>=6 for _,al in u['samples']])
    w=m['winner'][0]; r['win']=[(m[T[c].lower()+'Scenario'],1. if w==c else .5 if w=='D' else 0.) for c in 'BR']
    r['young']=None
    if w in 'BR':
        dead={x[1]:x[0] for x in u['deaths']}; v=[dead[i]-x[4]<15 for i,x in U.items() if x[1]==O[w] and x[4]>=120 and i in dead]; r['young']=(sum(v),len(v))
    r.update(tilt=None,held=None,back=None,alive60=None)
    t=tilt(s)
    if t:
        t,L=t; W=O[L]; r['tilt']=(t,T[L])
        if L!=w: r['held']=m['durationGameSec']-t
        ok=[x['T']>t and x[T[L]+'Units']>=x[T[W]+'Units']>0 for x in s]; r['back']=any(all(ok[k:k+3]) and len(ok[k:k+3])==3 for k in range(len(ok)))
        v=[x for x in s if x['T']==t+60]; r['alive60']=v[0][T[L]+'Units'] if v else None
    H=g.get('H',[]); r['H']=H
    if t:
        b=[d for k,d in H if k=='Built' and d['Team']==T[L]]; r['act']=any(d['By']=='Action' for d in b); r['any']=bool(b); r['on']=any(k=='On' and d['Team']==T[L] for k,d in H)
        r['why']=[d['Reason'] for k,d in H if k=='Skip' and d['Team']==T[L]]
    return r
some=lambda R,k: [r[k] for r in R if r[k] is not None]
def young(R): v=some(R,'young'); return 100*sum(a for a,_ in v)/sum(b for _,b in v) if sum(b for _,b in v) else nan
# (묶음, 지표, 셈, 통과(True/False), 분모 글자)
M=[('첫째','양 팀이 모두 6기 이상인 시간(판 평균, %)',lambda R:mean(some(R,'both6')),lambda x:x>=25,lambda R:len(R)),
   ('첫째','30초 이상 유닛 수를 되찾은 비율(%)',lambda R:rate(some(R,'back')),lambda x:x>=35,lambda R:len(some(R,'back'))),
   ('첫째','기운 뒤 60초에 진 쪽이 살려 둔 유닛(중앙)',lambda R:med(some(R,'alive60')),lambda x:x>=4,lambda R:len(some(R,'alive60'))),
   ('보조','끝내 진 판에서 기운 뒤 버틴 시간(중앙, 초)',lambda R:med(some(R,'held')),None,lambda R:len(some(R,'held'))),
   ('보조','진 쪽의 죽은 유닛 중 나온 지 15초 안에 죽은 몫(%)',young,lambda x:x<=30,lambda R:sum(b for _,b in some(R,'young'))),
   ('보조','판마다 타워 수(두 팀 합, 60초 표본 최대)',lambda R:mean(some(R,'towers')),lambda x:1<=x<=4,lambda R:len(R)),
   ('어김','90초 넘게 전선이 멈춘 판(%)',lambda R:rate([r['stall']>90 for r in R]),lambda x:x<=10,lambda R:len(R)),
   ('어김','12분 강제 판정(%)',lambda R:rate(some(R,'forced')),lambda x:x<=25,lambda R:len(R))]
f1=lambda v,d=1: '-' if v!=v else f'{v:.{d}f}'
def strat(R):
    q=defaultdict(list)
    for r in R:
        for n,x in r['win']: q[n].append(x)
    return q
def towers(R):
    """타워가 한 일: 부서졌거나 끝까지 남은 타워마다"""
    o=[]
    for by in('Action','Strategy'):
        v=[d for r in R for k,d in r['H'] if k in('Lost','Alive') and d['By']==by]; lost=[d['LiveSec'] for r in R for k,d in r['H'] if k=='Lost' and d['By']==by]
        o.append(f"{'행동' if by=='Action' else '전략'} {len(v)}개(부서짐 {len(lost)}, 버틴 초 중앙 {f1(med(lost),0)}) 타워당 잡은 수 {f1(mean([d['Kills'] for d in v]),2)} · 값 {f1(mean([d['KillGold'] for d in v]),0)}골드 · 피해 {f1(mean([d['Damage'] for d in v]),0)}")
    off=[d for r in R for k,d in r['H'] if k=='Off']; sk=Counter(d['Reason'] for r in R for k,d in r['H'] if k=='Skip')
    return o+[f"켜짐 {len(off)}번(켜진 초 중앙 {f1(med([d['OnSec'] for d in off]),0)}) · 모은 초 합 {sum(d['SaveSec'] for d in off):.0f} · 그동안 쉰 건물 초 합 {sum(d['IdleSec'] for d in off):.0f} · 못 지은 까닭 {dict(sk)}"]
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
            x=V[name,p]=f(R[p]); extra=''
            if name.startswith('12분'): extra=' 유지(12 이하)' if x<=12 else ' 12 넘음'
            c.append(f"{p} {f1(x)} [{n(R[p])}]"+('' if ok is None else ' 통과' if ok(x) else ' 어김')+extra)
        out(f'[{grp}] {name} | '+' | '.join(c))
    for s in('Spirit-TowerElite','Human-TowerEconomy'):
        q={p:strat(R[p]).get(s,[]) for p in P}; out(f'[어김] 타워 전략 승률 {s}(25 ~ 75% 밖이면 표시) | '+' | '.join(f"{p} {f1(100*mean(q[p]),0)}% [{len(q[p])}]"+(' 표시' if q[p] and not .25<=mean(q[p])<=.75 else '') for p in P))
    for p in P: out(f"[타워] {p}: "+' / '.join(towers(R[p])))
    built(A,out)
    for a,b in(('P0','P1'),('P1','P2'),('P1','P3'),('P2','P3'),('P0','P2'),('P0','P3')):
        if a in A and b in A:
            out(f'── {b} - {a}: 같은 경기끼리의 차이 [우연의 95% 폭]')
            for grp,name,f,_,_n in M:
                d,lo,hi,n=boot(A[a],A[b],f); out(f"   {name}: {d:+.1f} [{lo:+.1f} ~ {hi:+.1f}] {'폭 밖' if lo>0 or hi<0 else '우연과 가를 수 없음'} ({n}짝)")
    return V
def built(A,out=print):
    """기운 팀이 정말 타워를 지었나. 승패와 성적은 내지 않는다"""
    w={}
    for p in A:
        R=[r for r in A[p].values() if r['tilt']]; n=len(R)
        w[p]=(sum(r['act'] for r in R),n)
        out(f"[기운 팀] {p}: 기운 판 {n}/{len(A[p])} · 행동이 켜진 팀 {sum(r['on'] for r in R)} · 행동으로 타워를 지은 팀 {w[p][0]}"+(f" ({100*w[p][0]/n:.0f}%)" if n else '')+f" · 전략까지 치면 {sum(r['any'] for r in R)}"+(f" · 안 지은 팀의 까닭 {[(k[:60],r['tilt'],r['why']) for k,r in A[p].items() if r['tilt'] and not r['act']]}" if p!='P0' and any(not r['act'] for r in R) and len(A[p])<=12 else ''))
    return w
def read(roots):
    A=defaultdict(dict)
    for r in roots:
        for f in sorted(glob.glob(r+'/final/*.done')):
            n=os.path.basename(f)[:-5]; p=n.split('-')[0]
            for g in load(r,n): assert g['m']['matchKey'] not in A[p]; A[p][g['m']['matchKey']]=one(g)
    return dict(sorted(A.items()))
def stop(A):
    """멈춤 조건. (걸렸나, 글자)"""
    o=[];hit=False
    for p,g in A.items():
        n=len(g)
        if n<24: o.append(f'{p} {n}판(아직)'); continue
        a,b=rate([r['forced'] for r in g.values()]),rate([r['stall']>90 for r in g.values()]); x=a>=40 or b>=25; hit|=x; o.append(f'{p} {n}판 '+(f'걸림: 강제 {a:.0f}% · 90초 멈춤 {b:.0f}%' if x else '이상 없음'))
    return hit,' · '.join(o) or '완주한 묶음 없음'
def ref():
    want=dict(B=(16.5,23,2,115,50,.6,0,0),C=(12.8,17,1.5,224,42,.7,0,12),D=(15.8,43,3,255,36,.8,0,8)); dec=(1,0,1,0,0,1,0,0); bad=0
    for a,w in want.items():
        G=[g for l in(1,2,3,4) for g in load(S+'framerun/explore',f'{a}-frame-x-{l}')]; R=[one(g) for g in G]
        for (grp,name,f,*_),x,d in zip(M,w,dec):
            v=f(R); ok=abs(round(v,1)-x)<=.5*10**-d+1e-9; bad+=not ok; print(a,name,round(v,2),'문서',x,'맞음' if ok else '다름')
        q=strat(R); s=[100*mean(q[k]) for k in('Spirit-TowerElite','Human-TowerEconomy')]; ok=s==[75,50]; bad+=not ok; print(a,'타워 전략 승률',s,'문서 75 · 50','맞음' if ok else '다름')
    print('다른 것',bad); return bad
def test():
    def fake(k,rows,w,units,deaths,samples,end='CastleDestroyed',H=(),tw=1,sc=('Human-TowerEconomy','Spirit-TowerElite')):
        return dict(m=dict(matchKey=k,winner=w,endReason=end,durationGameSec=float(rows[-1][0]),neutralMineCount=2,blueScenario=sc[0],redScenario=sc[1]),u=dict(units=units,deaths=deaths,samples=samples),
            F=dict(State=[dict(T=float(t),BlueUnits=b,RedUnits=r,BlueTiles=x,RedTiles=10,BlueHp=h,RedHp=9) for t,b,r,x,h in rows],Alive=[dict(Team='Blue',Towers=tw),dict(Team='Blue',Towers=0),dict(Team='Red',Towers=1)]),S=[],H=list(H))
    un=[[i,'B' if i<7 else 'R','X',0,130.,0,1] for i in range(14)]
    # a: 20초에 Blue 가 기울고(2 대 8) 60초 뒤 5기, 100 ~ 120초에 되찾음, Red 승. 땅은 늘 바뀜
    a=fake('a',[(t,2 if t<80 else 5 if t<100 else 9,8,10+(t//10)%2*9,9) for t in range(20,140,10)],'Red',un,[[140.,0,1],[150.,1,1]],[[0,[]],[2,[[i,0] for i in range(14)]]],H=[('On',dict(Team='Blue',T=1.)),('Built',dict(Team='Blue',By='Action',Id=1.)),('Lost',dict(Team='Blue',By='Action',LiveSec=30.,Kills=2.,KillGold=100.,Damage=420.)),('Off',dict(OnSec=9.,SaveSec=3.,IdleSec=4.))])
    # b: 기울지 않고 100초 멈춰 있다가 강제 판정
    b=fake('b',[(t,5,5,10,9) for t in range(0,110,10)],'Draw',un,[],[[0,[]]],'ForcedTiles')
    x,y=one(a),one(b); assert x['tilt']==(20.,'Blue') and x['back'] and x['alive60']==5 and x['held']==110 and x['young']==(1,2) and x['both6']==50 and x['towers']==2 and x['stall']==0 and x['act'] and x['on'],x
    assert y['tilt'] is None and y['stall']==100 and y['forced'] and y['young'] is None and y['both6']==0,y
    A={p:{'a':x,'b':y} for p in('P0','P1','P2','P3')}; L=[]; show(A,L.append); assert any('되찾은' in l and '100.0' in l for l in L) and boot(A['P0'],A['P1'],M[0][2])[:3]==(0,0,0)
    c={str(i):dict(x,both6=x['both6']+20+i%3) for i in range(30)}; d=boot({str(i):x for i in range(30)},c,M[0][2]); assert abs(d[0]-21)<1e-9 and 20<d[1]<d[0]<d[2]<22
    ok={str(i):x for i in range(24)}; no={str(i):y if i<6 else x for i in range(24)}; assert stop({'P0':ok,'P1':ok})[0] is False and stop({'P0':ok,'P1':no})[0] and not stop({'P1':dict(list(no.items())[:23])})[0]
    f=dict(y,stall=0); assert not stop({'P1':{str(i):f if i<9 else x for i in range(24)}})[0] and stop({'P1':{str(i):f if i<10 else x for i in range(24)}})[0]
    print('가짜 자료 확인 모두 맞음')
if __name__=='__main__':
    c=sys.argv[1]; r=[os.path.abspath(x) for x in sys.argv[2:]]
    if c=='test': test()
    elif c=='ref': sys.exit(bool(ref()))
    elif c=='stop': h,t=stop(read(r)); print(('멈춤: ' if h else '')+t); sys.exit(h)
    elif c=='built': built(read(r))
    elif c=='score':
        show(read(r)); print('\n===== 다섯 단계 성적표'); import scorecard; scorecard.show(scorecard.read(r))
    else: sys.exit('score · built · stop · ref · test')

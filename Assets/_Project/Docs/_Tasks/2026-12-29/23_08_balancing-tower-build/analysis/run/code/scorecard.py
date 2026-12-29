#!/usr/bin/env python3
# 다섯 단계 성적표. 통과선은 Plan 2절 그대로이고 여기서 바꾸지 않는다.
#   python3 -I scorecard.py <결과 폴더> [<결과 폴더> …]   팔별 성적표(완주한 묶음 *.done 만)
#   python3 -I scorecard.py test                       가짜 자료로 계산을 확인
# 뜻(지금 값을 낼 때 쓴 셈과 같다. 2026-12-28 analysis 의 scale.py · scale2.py · now.py):
#   생존 유닛 = 그 시각까지 간 판의 두 팀 표본 평균 · 성장 = 7분 평균 ÷ 1분 평균(두 시각 모두 7분까지 간 판)
#   싸움 = 거리 3 이내로 이어진 유닛 덩어리 가운데 양 팀이 다 있는 것. 420초부터 10초마다 가장 큰 것의 총 유닛 수를 모아 중앙 / 상위 10%
#   쉰 비율 = 240 ~ 600초에 살아 있던 생산 건물의 시간 가운데 유닛을 만들고 있지 않던 몫(나올 자리를 기다린 시간도 쉰 것)
#   결과가 안 뒤집힌 시간 = 승자가 땅은 더 많고 성 체력도 낮지 않은 상태가 끝까지 이어진 길이(State 10초 표본)
import os,sys,glob,statistics as st
from collections import Counter,defaultdict
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from towerlib import load
ALL12=[f'{r}-{s}' for r,v in dict(Human='MassRush RangedFire SiegeTech TowerEconomy',Spirit='ElementalRush TowerElite AreaAttrition Expansion',Trans='MobilityAssassin RegenHold RangedHarass ForestExpansion').items() for s in v.split()]
T3={'Sniper','BattleAxe','InfernoSpirit','QuakeSpirit','TorrentSpirit','BearGuard'}
nan=float('nan'); mean=lambda v: st.mean(v) if v else nan; med=lambda v: st.median(v) if v else nan
def pct(v,p): v=sorted(v); return v[int(p*(len(v)-1))] if v else nan
rate=lambda v: 100*mean([bool(x) for x in v])
dur=lambda g: g['m']['durationGameSec']; mines=lambda g: g['m']['neutralMineCount']
def cube(i): c,r=i%11,i//11; q=c; rr=r-(c-(c&1))//2; return q,rr,-q-rr
CU=[cube(i) for i in range(11*60)]
def near(a,b): x,y=CU[a],CU[b]; return abs(x[0]-y[0])<=3 and abs(x[1]-y[1])<=3 and abs(x[2]-y[2])<=3
def biggest(team,al):
    """한 순간의 가장 큰 싸움의 (총 유닛, Blue 수, Red 수). 없으면 None. 같은 칸의 유닛은 묶어서 센다(빠르게)"""
    cell=defaultdict(Counter)
    for i,t in al: cell[t][team[i]]+=1
    left=set(cell); best=None
    while left:
        s=[left.pop()]; c=Counter()
        while s:
            k=s.pop(); c+=cell[k]; n=[j for j in left if near(k,j)]; left.difference_update(n); s+=n
        if c['B'] and c['R'] and (best is None or c['B']+c['R']>best[0]): best=(c['B']+c['R'],c['B'],c['R'])
    return best
def alive(G,t,f=lambda g:True,until=None):
    """t초의 팀별 생존 유닛 표본. until 을 주면 그 시각까지 간 판만"""
    return [s['units'+c] for g in G if f(g) and dur(g)>=max(t,until or 0) for s in g['m']['samples'] if s['t']==t for c in('Blue','Red')]
def fixed(g):
    """승자가 앞선 채 끝까지 이어진 시간(초). 무승부는 None"""
    w=g['m']['winner']
    if w not in('Blue','Red'): return None
    l='Red' if w=='Blue' else 'Blue'; d=start=dur(g)
    for s in reversed([s for s in g['F'].get('State',[]) if s['T']<=d and s.get('Last')!=1]):
        if not(s[w+'Tiles']>s[l+'Tiles'] and s[w+'Hp']>=s[l+'Hp']): break
        start=s['T']
    return d-start
def idle(G,a=240,b=600,f=lambda g:True):
    c=Counter()
    for g in G:
        if f(g):
            for d in g['F'].get('Idle',[]):
                if a<d['T']<=b+59 and d['T']-d['Sec']>=a-1 and d['T']-d['Sec']<b-1: c.update({k:d.get(k,0) for k in('BuildingSec','Busy','Hold','Gold','Pop','Space','Ai','NoLine','PopCap','Sec')})
    return c
def score(G):
    """[(단계, 지표, 값 글자, 통과(True/False/None=참고), 표본 글자, 표본이 작아 방향만인가)]"""
    R=[]; add=lambda *a: R.append(a); f1=lambda v,d=1: '-' if v!=v else f'{v:.{d}f}'; few=lambda n,k: n<k
    n=len(G); teams=[(g,c) for g in G for c in('Blue','Red')]
    v=[min(x[4] for x in g['u']['units'] if x[1]==c[0]) for g,c in teams if any(x[1]==c[0] for x in g['u']['units'])]
    add('①','팀의 첫 유닛까지(중앙, 초)',f1(med(v)),med(v)<=20,f'{len(v)}팀',0)
    i=idle(G); bs=i['BuildingSec']; r=100*(1-i['Busy']/bs) if bs else nan
    add('①','생산이 쉰 비율(4 ~ 10분, %)',f1(r),r<=40,f'건물 {bs/60:.0f}분',0)
    p=lambda k: 100*i[k]/bs if bs else nan
    add('①','  까닭: 골드 / 인구 / 나올 자리 / AI가 주문 안 함 / 줄 없음 / 일부러 모음(%)',' / '.join(f1(p(k)) for k in('Gold','Pop','Space','Ai','NoLine','Hold')),None,'',0)
    a4,a7=alive(G,240),alive(G,420)
    add('①','팀 생존 유닛 4분',f1(mean(a4)),mean(a4)>=10,f'{len(a4)}팀',few(len(a4),20)); add('①','팀 생존 유닛 7분',f1(mean(a7)),mean(a7)>=13,f'{len(a7)}팀',few(len(a7),20))
    a1=alive(G,60,until=420); gr=mean(a7)/mean(a1) if a1 and mean(a1) else nan
    add('①','성장: 7분 ÷ 1분',f1(gr),gr>=3,f'{len(a1)}팀',few(len(a1),20))
    fs=[];bal=[]
    for g in G:
        team={x[0]:x[1] for x in g['u']['units']}
        for t,al in g['u']['samples']:
            if t>=420 and t<=dur(g) and t%10==0:
                b=biggest(team,al)
                if b: fs.append(b[0]); bal.append(min(b[1:]))
    x,y=med(fs),pct(fs,.9); add('①','7분 뒤 가장 큰 싸움의 총 유닛(중앙 / 상위 10%)',f'{f1(x,0)} / {f1(y,0)}',x>=12 and y>=20,f'{len(fs)}순간',few(len(a7),20))
    hi,lo=alive(G,420,lambda g:mines(g)>=5),alive(G,420,lambda g:mines(g)<=2); q=mean(hi)/mean(lo) if lo and mean(lo) else nan
    add('②','7분 생존: 광산 5 ~ 6개 ÷ 1 ~ 2개',f1(q,2),q>=1.3,f'{len(hi)} · {len(lo)}팀',few(min(len(hi),len(lo)),40))
    add('②','광산 1 ~ 2개 맵의 7분 생존',f1(mean(lo)),mean(lo)>=10,f'{len(lo)}팀',few(len(lo),40))
    bt=[g['m']['producedByType'+c] for g,c in teams]; add('③','3종 이상 뽑은 팀(%)',f1(rate([len(b)>=3 for b in bt]),0),rate([len(b)>=3 for b in bt])>=70,f'{len(bt)}팀',few(len(bt),40))
    ty=Counter()
    for b in bt: ty.update(b)
    k=sum(v>=.02*sum(ty.values()) for v in ty.values()); add('③','비중 2% 이상인 유닛 종류',f'{k} (나온 종류 {len(ty)})',k>=13,f'{sum(ty.values())}기',few(n,24))
    z=rate([bool(T3&set(b)) for b in bt]); add('③','3단계 유닛이 나온 팀(%)',f1(z,0),z>=20,f'{len(bt)}팀',few(len(bt),40))
    W=defaultdict(list); Q=defaultdict(list)
    for g,c in teams:
        o=1. if g['m']['winner']==c else .5 if g['m']['winner']=='Draw' else 0.
        W[g['m'][c.lower()+'Scenario']].append(o); Q[g['m'][c.lower()+'Race']].append(o)
    out=[s for s in ALL12 if s in W and not .25<=mean(W[s])<=.75]; miss=[s for s in ALL12 if s not in W]
    add('③','전략별 승률 25 ~ 75% 밖',f'{len(out)}개'+(f' (판이 없는 전략 {len(miss)})' if miss else ''),not out and not miss,f'전략당 {min(map(len,W.values()),default=0)} ~ {max(map(len,W.values()),default=0)}판',few(min(map(len,W.values()),default=0),16))
    add('③','  전략별 승률(%)',' '.join(f'{s}:{100*mean(W[s]):.0f}' for s in ALL12 if s in W),None,'',0)
    A=defaultdict(lambda:[0,0,0])
    for g in G:
        for d in g['F'].get('Area',[]): e=A[d['Type']]; e[0]+=d['Attacks']; e[1]+=d['Hits']; e[2]=max(e[2],d['Max'])
    add('③','  범위 공격이 한 번에 맞힌 수(평균, 최대)',' '.join(f'{t}:{h/a:.1f}({x:.0f})' for t,(a,h,x) in sorted(A.items())) or '-',None,f'{sum(a for a,_,_ in A.values()):.0f}번',0)
    L=[dur(g) for g in G]; add('④','경기 길이 중앙(초)',f1(med(L),0),420<=med(L)<=540,f'{n}판',few(n,24))
    s,o=rate([x<300 for x in L]),rate([g['m']['endReason'].startswith('Forced') for g in G]); add('④','300초 미만 / 12분 강제 판정(%)',f'{f1(s,0)} / {f1(o,0)}',s<=15 and o<=15,f'{n}판',few(n,40))
    z=rate([g['m'].get('reversalA') for g in G]); add('④','역전(%)',f1(z,0),z>=25,f'{n}판',few(n,40))
    X=[(e,e/dur(g)) for g in G for e in[fixed(g)] if e is not None]; z=100*med([x[1] for x in X]); add('④','결과가 안 뒤집힌 채 흐른 시간(중앙, 경기의 %)',f'{f1(z,0)} ({f1(med([x[0] for x in X]),0)}초)',z<=25,f'{len(X)}판',few(n,24))
    add('⑤','종족 승률 인간 / 정령 / 초월(%)',' / '.join(f1(100*mean(Q[r]),0) for r in('Human','Spirit','Transcendence')),all(.45<=mean(Q[r])<=.55 for r in('Human','Spirit','Transcendence')),f"종족당 {min(map(len,Q.values()),default=0)}판",few(min(map(len,Q.values()),default=0),96))
    # 참고: 인구 상한, 남은 골드(광산 5 ~ 6개 맵의 10분 중앙이 500을 넘으면 따로 승인), 프레임
    g10=[d['Gold'] for g in G if mines(g)>=5 for d in g['F'].get('Gold',[]) if d['T']==600]; g7=[d['Gold'] for g in G for d in g['F'].get('Gold',[]) if d['T']==420]
    add('참고','광산 5 ~ 6개 맵의 10분에 남은 골드 중앙(500 넘으면 따로 승인)',f1(med(g10),0),None,f'{len(g10)}팀',0); add('참고','7분에 남은 골드 중앙(전체)',f1(med(g7),0),None,f'{len(g7)}팀',0)
    e=idle(G,0,720); add('참고','인구 상한에 걸려 있던 시간(경기 전체, 팀 시간의 %)',f1(100*e['PopCap']/e['Sec'] if e['Sec'] else nan),None,'',0)
    add('참고','나올 자리가 없어 멈춘 생산(경기 전체, 건물 시간의 %)',f1(100*e['Space']/e['BuildingSec'] if e['BuildingSec'] else nan,2),None,'',0)
    m7=[sum(s['units'+c] for c in('Blue','Red')) for g in G for s in g['m']['samples']]; add('참고','화면 전체 유닛의 최대(60초 표본)',str(max(m7,default=0)),None,'',0)
    add('참고','생존 1 / 4 / 7 / 10분',' / '.join(f1(mean(alive(G,t))) for t in(60,240,420,600)),None,'',0)
    for lo_,hi_ in((1,2),(3,4),(5,6)): add('참고',f'  광산 {lo_} ~ {hi_}개 맵: 생존 4 / 7 / 10분',' / '.join(f1(mean(alive(G,t,lambda g:lo_<=mines(g)<=hi_))) for t in(240,420,600)),None,f'{sum(lo_<=mines(g)<=hi_ for g in G)}판',0)
    return R
def show(arms,out=print):
    T={a:score(G) for a,G in arms.items()}; K=list(T); out('판 수: '+' · '.join(f'{a} {len(arms[a])}' for a in K))
    for rows in zip(*T.values()):
        mark=lambda r: '' if r[3] is None else ' 자료 없음' if r[2].startswith('-') else (' 통과' if r[3] else ' 어김')+('(방향만)' if r[5] else '')
        if len(rows[0][2])>40 or '전략별 승률(%)' in rows[0][1] or '범위 공격' in rows[0][1]:
            out(f'{rows[0][0]} {rows[0][1]}'); [out(f'     {a}: {r[2]} {r[4]}') for a,r in zip(K,rows)]
        else: out(f'{rows[0][0]} {rows[0][1]} | '+' | '.join(f'{a} {r[2]}{mark(r)} [{r[4]}]' for a,r in zip(K,rows)))
    # 탐색의 멈춤 조건(Plan 4): B ~ D 가 모두 ① 통과선의 절반에도 못 미치면 멈춘다
    if {'B','C','D'}<=set(T):
        half={}
        for a in 'BCD':
            G=arms[a]; x=mean(alive(G,240)),mean(alive(G,420)); a1=mean(alive(G,60,until=420)); i=idle(G); r=100*(1-i['Busy']/i['BuildingSec']) if i['BuildingSec'] else nan
            half[a]=dict(생존4분=x[0]>=5,생존7분=x[1]>=6.5,성장=x[1]/a1>=1.5 if a1 else False,싸움=float(next(q for q in T[a] if '가장 큰 싸움' in q[1])[2].split(' /')[0].replace('-','nan'))>=6)
        out('멈춤 조건(① 통과선의 절반) — '+' · '.join(f"{a}: {sum(v.values())}/4 넘음"+('' if all(v.values()) else f" (못 넘음 {', '.join(k for k,z in v.items() if not z)})") for a,v in half.items())+' → '+('B ~ D 모두 하나도 못 넘음: 멈추고 값을 다시 잡는다' if not any(any(v.values()) for v in half.values()) else '멈춤 조건 아님'))
    return T
def read(roots):
    arms=defaultdict(list)
    for r in roots:
        for f in sorted(glob.glob(r+'/final/*.done')): n=os.path.basename(f)[:-5]; arms[n.split('-')[0]]+=load(r,n)
    return dict(sorted(arms.items()))
def test():
    # 손으로 답을 아는 가짜 판 두 개: 1) 600초, Blue 승, 광산 1  2) 720초 강제, Red 승, 광산 6
    def fake(k,d,w,mi,per,lead,race,sc,types,end='CastleDestroyed'):
        U=[];n=0
        for c in 'BR':
            for j in range(per): U.append([n,c,'Pistoleer',0,10. if j==0 else 30.,0,1]); n+=1
        # 유닛 per 기씩: Blue 는 칸 0, Red 는 칸 3(거리 3 → 한 싸움). 마지막 Red 하나는 멀리(칸 300)
        S_=[[t,[[x[0],0 if x[1]=='B' else (300 if x[0]==n-1 else 3)] for x in U]] for t in range(0,int(d)+1,2)]
        m=dict(matchKey=k,durationGameSec=float(d),winner=w,endReason=end,neutralMineCount=mi,reversalA=k=='a',producedByTypeBlue=types[0],producedByTypeRed=types[1],blueRace=race[0],redRace=race[1],blueScenario=sc[0],redScenario=sc[1],
          samples=[dict(t=t,unitsBlue=(per if t>=240 else 2),unitsRed=(per if t>=240 else 2)) for t in range(0,int(d)+1,60)])
        F=dict(State=[dict(T=float(t),BlueTiles=10+(5 if t>=lead else -5)*(1 if w=='Blue' else -1),RedTiles=10,BlueHp=100,RedHp=100) for t in range(0,int(d),10)],
          Idle=[dict(T=float(t),Sec=60.,BuildingSec=100.,Busy=70. if 240<t<=600 else 0.,Gold=10.,Pop=5.,Space=5.,Ai=10.,NoLine=0.,PopCap=6.) for t in range(60,int(d)+1,60) for _ in 'BR'],
          Gold=[dict(T=float(t),Gold=100.*mi) for t in range(60,int(d)+1,60) for _ in 'BR'],Area=[dict(Type='BattleAxe',Attacks=2.,Hits=6.,Max=4.)])
        return dict(m=m,u=dict(units=U,samples=S_),F=F,S=[])
    G=[fake('a',600,'Blue',1,10,480,('Human','Spirit'),('Human-MassRush','Spirit-Expansion'),({'Pistoleer':50,'Assault':1,'Sniper':49},{'EmberSpirit':100})),
       fake('b',720,'Red',6,20,660,('Spirit','Transcendence'),('Spirit-Expansion','Trans-RegenHold'),({'EmberSpirit':10,'DustSpirit':10,'QuakeSpirit':10},{'RabbitTrickster':1}),'ForcedTiles')]
    R={r[1].strip():r[2] for r in score(G)}; g=lambda s: next(v for k,v in R.items() if s in k)
    want={'첫 유닛':'10.0','쉰 비율':'30.0','팀 생존 유닛 4분':'15.0','팀 생존 유닛 7분':'15.0','성장':'7.5','가장 큰 싸움':'39 / 39','5 ~ 6개 ÷':'2.00','맵의 7분 생존':'10.0','3종 이상':'50','2% 이상':'5 (나온 종류 7)','3단계 유닛':'50','길이 중앙':'660','300초 미만':'0 / 50','역전':'50','안 뒤집힌':'14 (90초)','종족 승률':'100 / 0 / 100','밖':'3개 (판이 없는 전략 9)','한 번에 맞힌':'BattleAxe:3.0(4)','10분에 남은':'600','7분에 남은':'350','인구 상한에':'10.0','나올 자리가':'5.00'}
    bad=[(k,g(k),w) for k,w in want.items() if g(k)!=w]
    # 싸움 크기: a 는 600-420 → 19순간(19기), b 는 31순간(39기) → 중앙 39. 판정 방향도 본다
    J={r[1]:r[3] for r in score(G)}; dirs={'팀의 첫 유닛까지(중앙, 초)':True,'팀 생존 유닛 7분':True,'경기 길이 중앙(초)':False,'역전(%)':True,'종족 승률 인간 / 정령 / 초월(%)':False,'300초 미만 / 12분 강제 판정(%)':False}
    bad+=[(k,J[k],w) for k,w in dirs.items() if J[k]!=w]
    assert biggest({1:'B',2:'R',3:'B'},[[1,0],[2,4],[3,300]]) is None and biggest({1:'B',2:'R',3:'B'},[[1,0],[2,6],[3,3]])==(3,2,1)
    # 두 팔 이상 · 멈춤 조건 줄도 돈다
    show(dict(A=G,B=G,C=G,D=G),out=lambda *_:0); print('틀린 것:',bad) if bad else print(f'가짜 자료 확인 {len(want)+len(dirs)+2}가지 모두 맞음'); sys.exit(bool(bad))
if __name__=='__main__':
    if sys.argv[1]=='test': test()
    A=read([os.path.abspath(x) for x in sys.argv[1:]]); show(A) if A else print('완주한 묶음 없음')

# Q3 성 체력 후보: 기록 재생. 새 성 체력 H 면 「줄어든 체력 >= H」인 첫 시각에 끝난다(성은 공격 안 하고, AI 는 성 체력을 보지 않는다).
# 60초 표본 사이는 두 가지로 메운다: (a) 직선 (b) 구간 끝에 몰림(가장 늦은 경우) — 둘의 차가 오차 폭
import copy,sys
from common import *
BASE=24000
RACES=('Human','Spirit','Transcendence')
from stats import U as US
def _weights(g,side):
    """side 성을 때릴 수 있는(사거리 안에 멈춰 선) 적 유닛의 2초별 DPS 합"""
    s='B' if side=='Blue' else 'R';info={x[0]:x for x in g['u']['units']};cas=g['u']['castles'][0 if s=='B' else 1]
    W={};prev={}
    for t,L in g['u']['samples']:
        cur=dict(L);v=0
        for i,tile in cur.items():
            x=info[i];d=US[x[2]]
            if x[1]!=s and prev.get(i)==tile and dist(tile,cas)<=int(d['attackRange']/0.866)+1:
                v+=d['attackPower']*d['hits']/d['attackCooldown']*(2 if x[2] in('Tank','CannonCart') else 1)
        W[t]=v;prev=cur
    return W
def fine(g,side):
    key=(g['m']['matchKey'],g['run'],side)
    if key in FC: return FC[key]
    C0=coarse(g,side);W=_weights(g,side);out=[C0[0]]
    for (t0,d0),(t1,d1) in zip(C0,C0[1:]):
        ts=[t for t in sorted(W) if t0<t<=t1];tot=sum(W[t] for t in ts);acc=0
        if tot>0 and d1>d0:
            for t in ts:
                acc+=W[t];out.append((t,d0+(d1-d0)*acc/tot))
        out.append((t1,d1))
    FC[key]=out;return out
FC={}
def curve(g,side): return CURVE(g,side)
CURVE=fine
def coarse(g,side):
    pts=[(s['t'],BASE-s['castleHp'+side]) for s in g['m']['samples'] if s['t']<dur(g)-0.5]
    pts.append((dur(g),BASE-g['m']['castleHp'+side]))
    return pts
def cross(pts,H,mode):
    for (t0,d0),(t1,d1) in zip(pts,pts[1:]):
        if d1>=H and d1>d0:
            return t0+(t1-t0)*max(0,(H-d0))/(d1-d0) if mode=='dps' else (t1 if mode=='late' else t0+1)
    return None
def apply(g,hp,mode):
    """hp: 종족 -> 성 체력. 새 g(끝난 시각 · 승자 · 이유만 바꿈)"""
    best=None
    for side,other in(('Blue','Red'),('Red','Blue')):
        t=cross(curve(g,side),hp[race(g,side)],mode)
        if t is not None and t<dur(g)-1e-6 and (best is None or t<best[0]): best=(t,other)
    if not best: return g
    m=dict(g['m']);m['durationGameSec']=best[0];m['winner']=best[1];m['endReason']='CastleDestroyed'
    return dict(g,m=m)
def run(hp,mode,C):
    return [(apply(g,hp,mode),w) for g,w in C]
C=cells('UC')
def show(lab,hp,mode):
    X=run(hp,mode,C);o=goals(X)
    flips=sum(w for (a,w),(b,_) in zip(X,C) if wside(a)!=wside(b));early=sum(w for (a,w),(b,_) in zip(X,C) if dur(b)>=600 and dur(a)<600)
    print(f'{lab:34s} {mode:5s} {fmt(o)}  승자 바뀜 {flips:.1f}/96')
    return o
if __name__=='__main__':
    print('기준',fmt(goals(C)))
    for h in(22800,21600,20400,19200,16800,14400):
        for mode in('dps',):
            show(f'전 종족 {h}',{r:h for r in RACES},mode)
    for h in(21600,19200,16800):
        show(f'정령 성만 {h}',{'Human':BASE,'Spirit':h,'Transcendence':BASE},'dps')
    for h in(21600,19200):
        show(f'정령 성 24000, 인간·초월 {h}',{'Human':h,'Spirit':BASE,'Transcendence':h},'dps')
    print('\n--- 원자료 296 · 옛 교차96 (같은 재생)')
    for nm,X in(('296',[(g,1) for g in D['UCcore']+D['UCguard']+D['Uref']]),('old96',[(g,1) for g in D['Ucross_old']])):
        for h in(24000,21600,19200,16800):
            Y=run({r:h for r in RACES},'dps',X);print(nm,h,fmt(goals(Y)))

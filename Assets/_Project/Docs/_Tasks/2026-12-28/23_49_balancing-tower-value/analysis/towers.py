# 14_29 시험의 타워 가성비를 분포로. 읽기만 한다. 실행: python3 -I towers.py
import sys,glob,statistics as st
from collections import Counter,defaultdict
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; sys.path.insert(0,S+'homerun')
import homelib, homescore as hs
COST={'Human':200,'Spirit':300,'Transcendence':225}
med=lambda v:round(st.median(v),1) if v else '-'; mean=lambda v:round(st.mean(v),1) if v else '-'
pct=lambda v:f'{100*sum(v)/len(v):.0f}%({sum(v)}/{len(v)})' if v else '-'
A=defaultdict(list)
for f in sorted(glob.glob(S+'homerun/explore/final/*.done')):
    n=f.split('/')[-1][:-5]; A[n.split('-')[0]]+=homelib.load(S+'homerun/explore',n)
def rows(g,p):
    m=g['m']; w=m['winner'][0]; tl=hs.tilt(hs.state(g)); dur=m['durationGameSec']
    built={d['Id']:d for k,d in g['H'] if k=='Built'}
    for k,d in g['H']:
        if k not in('Lost','Alive'): continue
        team=d['Team'][0]; race=m[d['Team'].lower()+'Race']; b=built.get(d['Id'],{})
        side='비김' if w not in 'BR' else ('이긴 팀' if team==w else '진 팀')
        t0=b.get('T',d['T']-d['LiveSec'])
        rel=None
        if tl:
            t,L=tl; rel=t0-t
        yield dict(arm=p,race=race,side=side,by=d['By'],lost=k=='Lost',live=d['LiveSec'],kills=d['Kills'],gold=d['KillGold'],cost=COST[race],dmg=d['Damage'],rel=rel,match=(p,m['matchKey']),team=team,
                   tloser=bool(tl) and tl[1][0]==team, forced=m['endReason'].startswith('Forced'),dur=dur)
R=[r for p in('P0','P1','P2','P3') for g in A[p] for r in rows(g,p)]
def show(name,v):
    if not v: return
    q=[r['gold']/r['cost'] for r in v]
    print(f"{name:26} n={len(v):3} | 0기 {pct([r['kills']==0 for r in v])} | 본전 못 함 {pct([x<1 for x in q])} | 2배 이상 {pct([x>=2 for x in q])} | 쓴 골드 대비 잡은 값 중앙 {med(q)} · 합 {sum(r['gold'] for r in v)/sum(r['cost'] for r in v):.2f} | 잡은 수 중앙 {med([r['kills'] for r in v])} 평균 {mean([r['kills'] for r in v])} | 살아 있던 초 중앙 {med([r['live'] for r in v])}")
print('== 팔 · 부서짐'); 
for p in('P0','P1','P2','P3'):
    show(p+' 전체',[r for r in R if r['arm']==p]); show(p+' 부서진 것',[r for r in R if r['arm']==p and r['lost']]); show(p+' 끝까지 남은 것',[r for r in R if r['arm']==p and not r['lost']])
print('== 종족 (P1~P3 행동 타워)'); H=[r for r in R if r['arm']!='P0' and r['by']=='Action']
for x in('Human','Spirit','Transcendence'): show(x,[r for r in H if r['race']==x]); show(x+' 부서진',[r for r in H if r['race']==x and r['lost']])
print('== 이긴 팀 · 진 팀 (P1~P3 전체)')
for x in('이긴 팀','진 팀'): v=[r for r in R if r['arm']!='P0' and r['side']==x]; show(x,v); show(x+' 부서진',[r for r in v if r['lost']]); show(x+' 남은',[r for r in v if not r['lost']])
v=sorted((r for r in R if r['arm']!='P0'),key=lambda r:-r['kills']); tot=sum(r['kills'] for r in v)
for f in(.1,.2,.5):
    k=int(len(v)*f); t=v[:k]; print(f'상위 {f*100:.0f}% 타워({k}개)가 잡은 몫 {100*sum(r["kills"] for r in t)/tot:.0f}% | 그중 이긴 팀 {pct([r["side"]=="이긴 팀" for r in t])} 끝까지 남음 {pct([not r["lost"] for r in t])} 살아 있던 초 중앙 {med([r["live"] for r in t])}')
print('살아 있던 시간 구간별 잡은 수 평균:',{f'{a}~{b}초':(mean([r['kills'] for r in v if a<=r['live']<b]),sum(a<=r['live']<b for r in v)) for a,b in((0,10),(10,30),(30,100),(100,300),(300,800))})
print('== 지은 때 (밀린 팀의 행동 타워, 기운 때 기준)')
v=[r for r in H if r['tloser'] and r['rel'] is not None]; print('n',len(v),'중앙',med([r['rel'] for r in v]),'기운 때보다 30초 넘게 뒤',pct([r['rel']>30 for r in v]))
for nm,c in(('기움 전 ~ 직후(≤10초)',lambda r:r['rel']<=10),('10~60초 뒤',lambda r:10<r['rel']<=60),('60초 넘게 뒤',lambda r:r['rel']>60)): show(nm,[r for r in v if c(r)])
print('== 밀린 팀이 역전했나 (끝내 이김) / 30초 되찾음')
for p in('P0','P1','P2','P3'):
    win=[];win_t=[];win_n=[]
    for g in A[p]:
        tl=hs.tilt(hs.state(g))
        if not tl: continue
        t,L=tl; o=hs.one(g); ok=g['m']['winner'][0]==L[0]; forced=g['m']['endReason'].startswith('Forced')
        has=any(k=='Built' and d['Team'][0]==L for k,d in g['H'])
        (win_t if has else win_n).append((ok,o['back'],forced))
    for nm,v in(('타워 지은 밀린 팀',win_t),('안 지은 밀린 팀',win_n)):
        print(f"  {p} {nm}: 이김 {pct([x[0] for x in v])} · 그중 강제 판정 승 {sum(x[0] and x[2] for x in v)} · 되찾음 {pct([x[1] for x in v])}")
print('== 지으려다 못 지은 것')
for p in('P1','P2','P3'):
    sk=Counter(d['Reason'] for g in A[p] for k,d in g['H'] if k=='Skip'); paid=[d['SaveSec'] for g in A[p] for k,d in g['H'] if k=='Paid']
    print(p,dict(sk),'| 지은 수',len(paid),'모은 초 중앙',med(paid),'평균',mean(paid),'5초 이하',pct([x<=5 for x in paid]),'20초 넘음',pct([x>20 for x in paid]))

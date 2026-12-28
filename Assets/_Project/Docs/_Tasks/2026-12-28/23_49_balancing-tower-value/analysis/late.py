# 타워가 후반·고급 유닛 앞에서도 힘을 쓰나: 상대 3단계 유닛이 있을 때/없을 때, 시간대별
import sys,glob,re,statistics as st
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; sys.path[:0]=[S+'homerun',S+'framerun']
import homelib
T3=set(eval(re.search(r'T3\s*=\s*(\{[^}]*\}|set\([^)]*\)|\([^)]*\))',open(S+'framerun/scorecard.py').read()+open(S+'framerun/framelib.py').read())[1]))
print('3단계:',sorted(T3))
G=[g for a in('P1','P2','P3') for f in sorted(glob.glob(S+f'homerun/explore/final/{a}-*.done')) for g in homelib.load(S+'homerun/explore',f.split('/')[-1][:-5])]
def cube(i): c,q=i%11,i//11; z=q-(c-(c&1))//2; return c,z,-c-z
import collections
R=[]; first=[]
for g in G:
    u=g['u']; D=g['m']['durationGameSec']; U={x[0]:x for x in u['units']}; dead={d[1]:d[0] for d in u['deaths']}
    b={d['Id']:d for k,d in g['H'] if k=='Built'}
    for c in 'BR':
        v=[x[4] for x in u['units'] if x[1]==c and x[2] in T3]
        if v: first.append(min(v))
    for k,d in g['H']:
        if k not in('Lost','Alive'): continue
        t0=b.get(d['Id'],{}).get('T',d['T']-d['LiveSec']); me=d['Team'][0]; a=g['m']['matchKey']
        t3=[(x[4],dead.get(x[0],D)) for x in u['units'] if x[1]!=me and x[2] in T3]
        n3=sum(s<=d['T'] and e>=t0 for s,e in t3)
        R.append(dict(t0=t0,live=d['LiveSec'],lost=k=='Lost',kills=d['Kills'],T=d['T'],n3=n3,alive3=any(s<=t0<=e for s,e in t3),arm=None))
def show(n,v):
    if v: print(f"{n:34} n={len(v):3} 부서짐 {100*st.mean(r['lost'] for r in v):.0f}% 산 초 중앙 {st.median(r['live'] for r in v):.0f} 잡은 수 중앙 {st.median(r['kills'] for r in v)} 분당 잡은 수 {60*sum(r['kills'] for r in v)/sum(r['live'] for r in v):.2f}")
print('팀의 첫 3단계 유닛 나온 때(초) 중앙',st.median(first),'팀',len(first),'/',2*len(G))
for a,z in((0,120),(120,240),(240,420),(420,721)): show(f'지은 때 {a}~{z}초',[r for r in R if a<=r['t0']<z])
show('지을 때 상대 3단계 있음',[r for r in R if r['alive3']]); show('지을 때 상대 3단계 없음',[r for r in R if not r['alive3']])
show('240초 뒤 지음 · 상대 3단계 있음',[r for r in R if r['alive3'] and r['t0']>=240]); show('240초 뒤 지음 · 상대 3단계 없음',[r for r in R if not r['alive3'] and r['t0']>=240])
# 7분에 살아 있던 타워가 끝까지 남았나
v=[r for r in R if r['t0']<=420 and r['T']>=420]; print('7분에 서 있던 타워',len(v),'그 뒤 부서짐',f"{100*st.mean(r['lost'] for r in v):.0f}%")
for n,c in(('산 동안 상대 3단계 없음',lambda r:r['n3']==0),('1~3기',lambda r:1<=r['n3']<=3),('4기 이상',lambda r:r['n3']>=4)):
    w=[r for r in v if c(r)]; print('  ',n,len(w),'부서짐',f"{100*st.mean(r['lost'] for r in w):.0f}%" if w else '-')

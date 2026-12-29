from lib import *
G=load(); ST3=set()
import re as _r
src=open(S+'minerun/src-mine/Assets/_Project/Scripts/Domain/Building/ProductionLineUnits.cs').read()
E_=[x for x in pickle.load(open('sim.pkl','rb')) if 'kind' in x]
T3={'InfernoSpirit','LionKnight','BearGuard','TorrentSpirit','BoulderSpirit','GaleSpirit','CannonCart'}
def run(sel,name):
    tot=Counter();n=0;inc=[];u=[];tg=[];c0=0;mn=Counter()
    for k,g in G.items():
        if not g['l'] or not sel(g): continue
        a=g['l'];b=OPP[a];n+=1
        hp=[(d['T'],int(d[a+'Hp'])) for d in g['S']]; t9=next((T for T,h in hp if h<43200),g['dur']); end=g['dur']
        on=[d['T'] for d in g['on'] if d['Team']==a]; rel=[(d['T'],d['Reason'],d) for d in g['rel'] if d['Team']==a]; tw=[x for x in g['tw'] if x['team']==a]
        op=[];ev=sorted([d for d in g['mine'] if d['Team']==a],key=lambda d:d['T']); m=1; last=0;gold=0;mt=0
        seq=[(d['T'],1 if d['What']=='Built' else -1) for d in ev]
        t=t9;
        while t<end:
            mines=1+sum(v for x,v in seq if x<=t); gold+=15*max(0,mines); mt+=mines<=0
            up=sum(x['t0']<=t<x['t1'] for x in tw); r=[x for x in rel if x[0]<=t]; o=[x for x in on if x<=t]
            state='모으는 중(버티기)' if o and (not r or r[-1][0]<o[-1]) else '푼 뒤 30초 쉼' if r and t-r[-1][0]<30 else '평소'
            tot['타워 2개(시험 상한)' if up>=2 else f'타워 {up}개 · {state}']+=1; t+=1
        inc.append(gold); u.append(mt/max(1,end-t9)); tg.append(sum(x['t0']>=t9 for x in tw)); 
        lo=[x for x in rel if x[0]>=t9]; mn.update(x[1] for x in lo)
    s=sum(tot.values()); print(f'\n== {name}: {n}판, 성 체력 90% 아래로 내려간 뒤 끝까지'); 
    for c,v in tot.most_common(): print('   ',c,f'{100*v/s:.0f}%')
    print('    그동안 들어온 채굴 골드(중앙 · 평균)',med(inc),avg(inc),'· 채굴소 0개 시간 몫',avg(u),'· 그동안 지은 타워',avg(tg),'· 푼 까닭',mn.most_common(7))
run(lambda g:g['dur']<300,'5분 미만 패')
run(lambda g:g['dur']>=300 and 'Forced' not in g['m']['endReason'],'5분 이상 패')
print('\n수비를 한 번도 안 켠 5분 미만 패배의 진 팀: 성이 90% 아래로 내려간 때 채굴소 수')
C=Counter()
for k,g in G.items():
    if g['l'] and g['dur']<300 and not any(d['Team']==g['l'] for d in g['on']):
        a=g['l']; f=next((z[0] for z in g['near'] if z[2][a]>=1 and z[1][OPP[a]]-z[1][a]>=2),None)
        C['조건 맞은 때 채굴소 '+str(1+sum(1 if d['What']=='Built' else -1 for d in g['mine'] if d['Team']==a and d['T']<=(f or 0)))]+=1
print(dict(C))

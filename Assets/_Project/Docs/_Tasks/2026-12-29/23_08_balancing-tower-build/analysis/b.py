from lib import *
G=load(); random.seed(3)
def ci(v):
    if len(v)<8: return ''
    b=sorted(100*st.mean(random.choices(v,k=len(v))) for _ in range(2000)); return f'[{b[50]:.0f}~{b[1949]:.0f}]'
print('== 타워를 하나도 못 지은 처음 밀린 팀: 왜')
for (arm,k),g in G.items():
    if not g['tilt'] or not g['l']: continue
    t,a=g['tilt']
    if any(x['team']==a for x in g['tw']): continue
    on=[(d['T'],d['Gold'],d['Enemies'],d['Allies'],d['Near']) for d in g['on'] if d['Team']==a]; rel=[(d['T'],d['Reason']) for d in g['rel'] if d['Team']==a]
    print(arm,k,'광산',g['m']['neutralMineCount'],'밀림',t,'끝',round(g['dur']),'이김' if g['w']==a else '짐','전략',g['m'][a.lower()+'Scenario'],'| 켬',[(round(o[0]),'골드'+o[1],f'{o[2]}대{o[3]} 가까이{o[4]}') for o in on][:4],'| 풂',[(round(x),y) for x,y in rel][:5])
print('\n== 수비를 처음 켰을 때 까닭별 결과(모든 팀, 첫 번째 켬)')
O=defaultdict(list)
for g in G.values():
    if not g['l']: continue
    for a in TM:
        on=[d for d in g['on'] if d['Team']==a]
        if not on: continue
        d=on[0]; r=[x for x in g['rel'] if x['Team']==a]; f=r[0]['Reason'] if r else '끝까지'
        tw=[x for x in g['tw'] if x['team']==a and x['t0']<=d['T']]
        kind='이미 2개' if d['To']=='Hold' else ('NoTile' if f=='NoTile' and r[0]['From']=='Tower' else '지음/그밖')
        lead=int(d['Enemies'])-int(d['Allies']); O[kind].append((g['w']==a,g['w']!=a and g['dur']<300,lead,int(d['Towers']),d['T']))
for k,v in O.items(): print(' ',k,len(v),'이김',pc([x[0] for x in v]),ci([x[0] for x in v]),'5분 미만 패',pc([x[1] for x in v]),ci([x[1] for x in v]),'차이',avg([x[2] for x in v]),'이미 선 타워',avg([x[3] for x in v]),'켠 때',med([x[4] for x in v]))
print(' NoTile 이고 이미 선 타워 0개만',(lambda v:(len(v),'이김',pc([x[0] for x in v]),'5분 미만 패',pc([x[1] for x in v])))([x for x in O['NoTile'] if x[3]==0]))
print(' 지음 이고 켤 때 타워 0개만',(lambda v:(len(v),'이김',pc([x[0] for x in v]),'5분 미만 패',pc([x[1] for x in v])))([x for x in O['지음/그밖'] if x[3]==0]))
for lo,hi in((2,3),(4,6),(7,99)):
    for kk in('NoTile','지음/그밖'):
        v=[x for x in O[kk] if x[3]==0 and lo<=x[2]<=hi]; print('   차이',lo,hi,kk,len(v),'이김',pc([x[0] for x in v]),'5분 미만 패',pc([x[1] for x in v]))
print('\n== NoTile 전체: 전략 · 종족 · 맵 · 시각')
C=Counter();N=Counter();T=[]
seen=set()
for g in G.values():
    for a in TM:
        r=[x for x in g['rel'] if x['Team']==a]; s=g['m'][a.lower()+'Scenario']; on=any(x['Team']==a for x in g['on'])
        N[s]+=on; h=[x for x in r if x['Reason']=='NoTile']; C[s]+=bool(h); T+=[x['T'] for x in h]
for s in sorted(N): print('  ',s,f'{C[s]}/{N[s]}')
print('  횟수',len(T),'시각 4분위',[round(x) for x in st.quantiles(T,n=4)])
print('  그때 서 있던 타워',Counter(int(x['Towers']) for g in G.values() for x in g['rel'] if x['Reason']=='NoTile'),'넣은 유닛 0기',sum(x['Reason']=='NoTile' and x['Put']=='0' for g in G.values() for x in g['rel']))

import json,re,gzip,sys,statistics as st
from collections import defaultdict,Counter
MINE=re.compile('Mining')
for arm in('old','U'):
    R=[];mx=defaultdict(float);turn=0;turnraw=0;rb=0;noc=0;elig=0;pay=0;h2=[0]*3
    kinds=Counter()
    for b in('ht-1','ht-2','ht-3','ht-4','hs-1','hs-2'):
        p=f'{arm}-alt-{b}'
        ms=[json.loads(l) for l in open(p+'.jsonl')]
        us=[json.loads(l) for l in open(p+'-units.jsonl')]
        assert len(ms)==len(us)==20
        done=defaultdict(list);todo={}
        for l in gzip.open(p+'.key.log.gz','rt'):
            if '[Balancing] ' not in l: continue
            k=l.split('[Balancing] ')[1].split()[0]
            f=dict(x.split('=',1) for x in l.split() if '=' in x)
            if k=='STEPDONE':
                kinds[f['Kind']]+=1
                if not MINE.search(f['What']): done[f['Match'],f['Team']].append(float(f['T']))
            elif k=='TODO180': todo[f['Match'],f['Team']]=sum(int(f[x]) for x in('Steps','Rebuild','Restore','Deferred'))
            elif k=='UNITTURN': turn=max(turn,float(f['NetSec']));turnraw=max(turnraw,float(f['LongestSec']))
            elif k=='STEPSTALL':
                for x in('NoTileSec','OtherSec','GoldSec'): mx[x]=max(mx[x],float(f[x]))
            elif k=='REBUILDWAIT': rb=max(rb,float(f['Sec']))
        for m,u in zip(ms,us):
            assert m['mapSeed']==u['mapSeed'] and not m['error']
            side='Blue' if m['blueRace']!='Human' else 'Red'
            sc=m[side.lower()+'Scenario']; opp=m[('red' if side=='Blue' else 'blue')+'Scenario']
            z=not any(x[1]==side[0] and x[4]>180 for x in u['units'])
            if sc=='Trans-RegenHold' and m['durationGameSec']>300 and todo.get((u['matchKey'],side),0)>0:
                elig+=1; noc+=not any(t>180 for t in done[u['matchKey'],side])
            R.append((b[:2],sc,opp,m['winner']==side,z,m['durationGameSec'],m['endReason'],m['mapSeed'],m['neutralMineCount'],m['winner']))
    print('==',arm,len(R),dict(mx),'재건',rb,'차례',turn,turnraw,'건설0',noc,'/',elig,dict(kinds))
    for g in('ht','hs'):
        q=[r for r in R if r[0]==g]; print(g,'승',sum(r[3] for r in q),'/',len(q),Counter(r[9] for r in q))
    for sc in sorted({(r[1],r[2]) for r in R}):
        q=[r for r in R if (r[1],r[2])==sc]; print('  ',sc,'승',sum(r[3] for r in q),'생산0',sum(r[4] for r in q),'/',len(q),'중앙',round(st.median(r[5] for r in q)),'<300',sum(r[5]<300 for r in q))
    d=[r[5] for r in R]; print('길이 <300',sum(x<300 for x in d),'mid',sum(300<=x<600 for x in d),'>=600',sum(x>=600 for x in d),'median',st.median(d),Counter(r[6] for r in R))

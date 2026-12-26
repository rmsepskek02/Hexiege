# 05_45 시험 기록(U·UR 팔)을 읽어 경기 단위 자료로 만든다. 읽기만 한다.
import json,gzip,re,statistics as st,pickle
from collections import Counter,defaultdict
REC='/home/user/Hexiege/Assets/_Project/Docs/_Tasks/2026-12-26/05_45_balancing-retaliation-result/analysis/records/'
KV=re.compile(r'(\w+)=(\S*)')
def cube(t):
    c=t%11;r=t//11;return c,r-(c-(c&1))//2
def dist(a,b):
    p,q=cube(a),cube(b);dq=p[0]-q[0];dr=p[1]-q[1];return (abs(dq)+abs(dr)+abs(dq+dr))//2
def load(arm):
    G=[]
    for kind,N in(('core',6),('cross',4)):
        for i in range(1,N+1):
            n=f'{arm}-ret-{kind}-{i}'
            J=[json.loads(l) for l in open(REC+n+'.jsonl',encoding='utf-8-sig') if l.strip()]
            U={}
            for l in gzip.open(REC+n+'-units.jsonl.gz','rt'):
                u=json.loads(l);U[u['matchKey']]=u
            ev=defaultdict(list)
            for l in gzip.open(REC+n+'.key.log.gz','rt',errors='replace'):
                w=l.split(None,2)
                if len(w)>2 and w[1] in('RETDEATH','RETHIT','PAY'):
                    d=dict(KV.findall(l));d['k']=w[1]
                    if 'Match' in d: ev[d['Match']].append(d)
            for m in J:
                k=m['matchKey'];G.append(dict(kind=kind,run=n,m=m,u=U[k],ev=ev[k]))
    for g in G:
        u=g['u'];dead={x[1]:(x[0],x[2]) for x in u['deaths']}
        killer={int(e['Unit']):(int(e['Killer']),e['KillerType'],e['Writer'],e['Target'],float(e['T'])) for e in g['ev'] if e['k']=='RETDEATH'}
        pos=defaultdict(dict)
        for t,L in u['samples']:
            for i,tile in L: pos[i][t]=tile
        units={}
        for x in u['units']:
            i=x[0];units[i]=dict(id=i,team=x[1],type=x[2],born=x[4],tile=x[5],dead=dead.get(i,(None,None))[0],dtile=dead.get(i,(None,None))[1],pos=pos[i],k=killer.get(i))
        g['units']=units;g['castle']={'B':u['castles'][0],'R':u['castles'][1]}
        g['T']=g['m']['durationGameSec']
    return G

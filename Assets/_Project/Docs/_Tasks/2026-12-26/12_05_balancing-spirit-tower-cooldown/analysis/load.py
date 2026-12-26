# 05·11:35 시험 기록(stallrun/final)을 읽어 경기 단위 자료(pickle)로 만든다. 읽기만 한다.
import json,gzip,re,os,pickle
from collections import defaultdict
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad'
F=S+'/stallrun/final/'
KV=re.compile(r'(\w+)=(\S*)')
def cube(t):
    c=t%11;r=t//11;return c,r-(c-(c&1))//2
def dist(a,b):
    p,q=cube(a),cube(b);dq=p[0]-q[0];dr=p[1]-q[1];return (abs(dq)+abs(dr)+abs(dq+dr))//2
def readrun(n,kind,arm):
    J=[json.loads(l) for l in open(F+n+'.jsonl',encoding='utf-8-sig') if l.strip()]
    U={}
    for l in open(F+n+'-units.jsonl'):
        u=json.loads(l);U[u['matchKey']]=u
    ev=defaultdict(lambda:defaultdict(list))
    keys=[m['matchKey'] for m in J];idx=-1
    for l in gzip.open(F+n+'.key.log.gz','rt',errors='replace'):
        mm=re.match(r'\[Balancing\] Match (\d+)/',l)
        if mm: idx=int(mm[1])-1;continue
        if l.startswith('[Balancing] PAY ') and idx>=0:
            d=dict(KV.findall(l));d['ok']=' PAY OK ' in l;ev[keys[idx]]['PAY'].append(d);continue
        w=l.split(None,3)
        if w and w[0]=='[Balancing]' and len(w)>2:
            d=dict(KV.findall(l))
            if 'Match' in d: ev[d['Match']][w[1]].append(d)
    return [dict(run=n,kind=kind,arm=arm,m=m,u=U[m['matchKey']],ev=dict(ev[m['matchKey']])) for m in J]
def build():
    D={}
    for key,arm,kind,N in [('UCcore','UC','core',6),('UCguard','UC','guard',4),('Uref','U','ref',4),('Ucore','U','core',6),('Uguard','U','guard',4)]:
        D[key]=[g for i in range(1,N+1) for g in readrun(f'{arm}-cart-{kind}-{i}',kind,arm)]
    D['Ucross_old']=[g for i in range(1,5) if os.path.exists(F+f'U-ret-cross-{i}.jsonl') for g in readrun(f'U-ret-cross-{i}','xcross','U')]
    pickle.dump(D,open('D.pkl','wb'))
    print({k:len(v) for k,v in D.items()})
if __name__=='__main__': build()

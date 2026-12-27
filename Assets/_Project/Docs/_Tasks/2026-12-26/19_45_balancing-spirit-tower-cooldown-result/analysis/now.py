# 지금 기준값(AI U + 수레 124)의 목표 거리. 96칸 무게. 이번 타워 시험 UC 128판을 합침
import json,glob,random,statistics as st
from collections import defaultdict
F='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/final/'
R=lambda p:[json.loads(l) for f in sorted(glob.glob(F+p)) if 'units' not in f for l in open(f)]
A=R('UC-cart-core-*.jsonl')+R('UC-cart-guard-*.jsonl')+R('U-cart-ref-*.jsonl'); B=R('UC-tower-s1-*.jsonl')
old=R('U-cart-core-*.jsonl')+R('U-cart-guard-*.jsonl')+R('U-cart-ref-*.jsonl')
def cells(ms):
    c=defaultdict(list)
    for m in ms: c[m['blueScenario'],m['redScenario']].append(m)
    return c
def wmed(c):
    v=sorted((m['durationGameSec'],1/len(x)) for x in c.values() for m in x); s=0;t=len(c)/2
    for a,w in v:
        s+=w
        if s>=t: return a
def stat(c):
    g=lambda f:100*st.mean(st.mean(f(m) for m in x) for x in c.values())
    L=lambda m:m['durationGameSec']; r={'<300':g(lambda m:L(m)<300),'300-600':g(lambda m:300<=L(m)<600),'>=600':g(lambda m:L(m)>=600),'강제':g(lambda m:m['endReason'].startswith('Forced')),'중앙':wmed(c)}
    for race in('Human','Spirit','Transcendence'):
        w=[]
        for x in c.values():
            for s in('Blue','Red'):
                if x[0][s.lower()+'Race']==race: w.append(st.mean(m['winner']==s for m in x))
        r[race]=100*st.mean(w)
    return r
def boot(c,n=400):
    random.seed(1); o=defaultdict(list)
    for _ in range(n):
        # 한 판뿐인 칸은 흔들림을 못 잡으므로 칸 자체도 다시 뽑는다
        ks=random.choices(list(c),k=len(c)); d={(i,k):random.choices(c[k],k=len(c[k])) for i,k in enumerate(ks)}
        for k,v in stat(d).items(): o[k].append(v)
    return {k:(sorted(v)[int(.025*n)],sorted(v)[int(.975*n)]) for k,v in o.items()}
for n,ms in(('수레186',old),('수레124 앞',A),('수레124 합침',A+B)):
    c=cells(ms); s=stat(c); b=boot(c); print(n,len(ms),'칸',len(c)); print('  ',{k:f'{v:.1f} [{b[k][0]:.0f}~{b[k][1]:.0f}]' for k,v in s.items()})
c=cells(A+B)
sc=defaultdict(list)
for k,x in c.items():
    for i,s in enumerate(('Blue','Red')): sc[k[i]].append(st.mean(m['winner']==s for m in x))
print({k:round(100*st.mean(v),1) for k,v in sorted(sc.items())})

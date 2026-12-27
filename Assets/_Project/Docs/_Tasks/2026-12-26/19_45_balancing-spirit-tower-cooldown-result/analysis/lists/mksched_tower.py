# 일정. 1단계: 목록 하나의 세 팔을 한 사본에서 잇달아 돌리고(가까운 시간), 그때 다른 사본은 같은 차례에 다른 팔을 돌린다. 팔의 차례(1 · 2 · 3번째)와 사본은 고르게.
import itertools
from collections import Counter
D='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/'; P=list(itertools.permutations(('UC','UT','UN'))); best=None
def rot(p,k): return p[k:]+p[:k]
for ch in itertools.product(range(6),repeat=4):
    for sh in itertools.product((1,2),repeat=4):
        A=[P[i] for i in ch]; B=[rot(P[i],s) for i,s in zip(ch,sh)]; c=Counter((a,j) for o in A+B for j,a in enumerate(o)); v=sum(x*x for x in c.values())+.01*sum(x*x for x in Counter((k,a,j) for k,X in enumerate((A,B)) for o in X for j,a in enumerate(o)).values())+.01*sum(x*x for x in Counter(A+B).values())
        if best is None or v<best[0]: best=(v,A,B)
_,A,B=best; print('팔 × 차례',dict(Counter((a,j+1) for o in A+B for j,a in enumerate(o))))
w=lambda n,L: open(D+f'sched-tower-{n}.txt','x').write(''.join(f'{a} {l}\n' for a,l in L))
w('s1-1',[(a,f'tower-s1-{2*i+1}') for i,o in enumerate(A) for a in o]); w('s1-2',[(a,f'tower-s1-{2*i+2}') for i,o in enumerate(B) for a in o])
q=lambda i:('UC','UT') if i%2==0 else ('UT','UC')
w('x-1',[(a,f'tower-x-{2*i+1}') for i in range(4) for a in q(i)]); w('x-2',[(a,f'tower-x-{2*i+2}') for i in range(4) for a in q(i+1)])
for r in(1,2): w(f's2-{r}',[('UC',f'tower-s2-{2*i+r}') for i in range(8)])
w('chk-1',[('UC','tower-chk-1'),('UN','tower-chk-1'),('UT','tower-chk-1')]); w('chk-2',[('UN','tower-chk-2'),('UT','tower-chk-2'),('UC','tower-chk-2')])
w('chkr-1',[('UT','tower-chk-3')]); w('chkr-2',[('UC','tower-chk-4')])

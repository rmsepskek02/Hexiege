# 일정(사본마다 돌릴 「팔 목록」의 차례)을 만든다.  python3 -I mksched.py make|check
# 같은 차례에 두 사본이 같은 목록의 두 팔을 나란히 돌린다(컴퓨터 사정이 두 팔에 똑같이 걸리게). 사본마다 H15 · G15 가 번갈아 온다.
import os,sys
from collections import Counter
D=os.path.dirname(os.path.abspath(__file__))+'/'; A=('H15','G15'); S={}
for r in(1,2):
    S['x',r]=[(A[(b+r)%2],f'siege-x-{b}') for b in range(1,17)]; S['chk',r]=[(A[(b+r)%2],f'siege-chk-{b}') for b in(1,2)]; S['add',r]=[('G15',f'siege-add-{r}')]; S['bear',r]=[('G15',f'siege-bear-{r}'),('H15',f'siege-bear-{3-r}')]
for (q,r),v in S.items():
    f=D+f'sched-{q}-{r}.txt'; t=''.join(f'{a} {l}\n' for a,l in v)
    if sys.argv[1]=='make' and not os.path.exists(f): open(f,'x').write(t)
    assert open(f).read()==t,f
for q,n in(('x',16),('chk',2)): c=Counter(S[q,1]+S[q,2]); assert len(c)==2*n and set(c.values())=={1} and all(Counter(a for a,_ in S[q,r])=={x:n//2 for x in A} for r in(1,2))
print('일정: 본 시험 사본마다 16묶음(팔마다 8), 점검 사본마다 2묶음, 추가 사본마다 1묶음, 곰 사본마다 2묶음')

from lane import *
import itertools
for uu,sp,K,L in itertools.product((0.6,0.45,0.35),(1.0,3.0,5.0),(2,),(16,)):
    o=stats(runs(2,uu=uu,spread=sp,K=K,L=L))
    print(uu,sp,K,L,o,flush=True)

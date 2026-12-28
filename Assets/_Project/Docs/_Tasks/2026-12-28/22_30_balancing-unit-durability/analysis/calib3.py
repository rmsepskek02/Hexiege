from lane import *
import itertools
for uu,sp,third,mloss,prod,L in itertools.product((0.45,0.55),(3.0,4.0),(False,),(0.0,0.6),(0.75,0.9),(16,)):
    R=runs(2,uu=uu,spread=sp,third=third,mloss=mloss,prod=prod,L=L); o=stats(R)
    pm=st.mean(sum(r['made'])/2/(r['T']/60) for r in R)
    print(uu,sp,third,mloss,prod,'분당생산',round(pm,1),o,flush=True)

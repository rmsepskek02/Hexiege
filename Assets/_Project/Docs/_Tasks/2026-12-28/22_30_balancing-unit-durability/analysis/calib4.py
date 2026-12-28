from lane import *
for uu,sp,prod,ml in((0.55,3.0,0.55,0.0),(0.6,4.0,0.55,0.0),(0.55,4.0,0.55,0.0),(0.45,3.0,0.55,0.0),(0.55,3.0,0.65,0.0)):
    R=runs(3,uu=uu,spread=sp,third=False,prod=prod,mloss=ml); o=stats(R)
    pm=st.mean(sum(r['made'])/2/(r['T']/60) for r in R)
    print(uu,sp,prod,ml,'분당생산',round(pm,1),o,flush=True)

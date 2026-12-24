# 정령 Expansion 새 순서의 초반 골드 흐름(근사): 1선, 수입 3.5/광산, 저축 규칙 반영, R2 가속 포함
for mine2 in (None,30):
  for r2 in (True,False):
    g=400.0; t=0; steps=[('b','Aqua',75,5),('p','Tide',0,5),('b','Tower',300,15),('b','Tidal',150,15),('p','Stream',0,5),('b','Fire',75,15),('b','next',200,15)]
    i=0; st=0; busy=0; q=0; line=None; log=[]; r2cd=0; got=False; dur=7.5
    dt=0.5
    while t<240 and i<len(steps):
        g+=3.5*dt*(2 if mine2 and got else 1); t+=dt; st+=dt; r2cd-=dt; busy-=dt
        if mine2 and not got and t>=mine2 and g>=50: g-=50; got=True; log.append(('mine2',t))
        k,n,c,d=steps[i]
        if r2 and t%10==0 and r2cd<=0 and g>=200 and st<d: st=d; r2cd=20
        if st>=d and g>=c:
            if k=='b': g-=c; log.append((n,t))
            else: line=n
            i+=1; st=0; continue
        if busy<=0 and q>0: q-=1; busy=dur
        if line and q<1 and t%2==0:
            cost=230 if line=='Stream' else 115; dur=15 if line=='Stream' else 7.5
            k,n,c,d=steps[i]
            res = st>=d and c>0 and g<c+cost
            if g>=cost and not res: g-=cost; q+=1; log.append(('u:'+line,t))
    print('mine2',mine2,'R2',r2,' '.join(f'{n}@{int(x)}' for n,x in log))

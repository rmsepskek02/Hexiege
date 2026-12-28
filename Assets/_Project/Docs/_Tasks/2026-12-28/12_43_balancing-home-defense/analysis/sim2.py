# 대안 확인: 체력 3150 두 개, 피해 220. 실행: python3 sim2.py
P=__file__.replace('sim2','sim'); __file__=P; exec(open(P).read().split("print('부대 수'")[0])
for N in(5,8,15):
    v=[s for s in squads if len(s)>=N]
    for lab,kw in[('체력 3150 2개',dict(n=2,hp=3150)),('피해 220 1개',dict(dmg=220)),('체력 2100 + 피해 220 1개',dict(dmg=220,hp=2100)),('체력 2100 + 피해 220 2개',dict(dmg=220,hp=2100,n=2))]:
        r=[sim(s[:N],**kw) for s in v]; print(N,lab,med([x[0] for x in r]),med([x[1] for x in r]),f'{100*sum(x[0]>=120 for x in r)/len(r):.0f}%')

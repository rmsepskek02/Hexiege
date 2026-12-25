# 손계산을 대신하는 단순 모형: RegenHold, 120초부터, 수입 초당 3.5, 공격 · 파괴 · 생산 시간 없음.
# 라인 0 = Rabbit 115(싼 유닛), 라인 2 = Mushroom 335 · Bloom 265(비싼 선두). 단계 = (대기 초, 값)
import sys
R=int(sys.argv[1]) if len(sys.argv)>1 else 200
STEPS=[(15,'연구소',200),(10,'연구',R),(15,'마법',200),(10,'업글',150),(15,'연구2',R),(15,'타워',225),(30,'업글2',225)]
L2=[265,335,335]
def run(mode,inc=3.5,end=480,dt=.25):
    g=100;t=120;i=0;w=0;u=[];d=[];bl=rel=0;xb=xr=0;p=0;owe=False;turn=0;rt=0
    while t<end:
        g+=inc*dt;t+=dt;w+=dt
        due=i<len(STEPS) and w>=STEPS[i][0]; sc=STEPS[i][2] if due else 0
        if due and g>=sc and not(mode=='번갈아' and owe): g-=sc;d.append((round(t),STEPS[i][1]));i+=1;w=0;owe=True;bl=rel=0;due=False;sc=0
        # 저축 상한 시계
        if mode=='20-5':
            if rel>0: rel-=dt; bl=0 if rel<=0 else bl
            elif due: bl+=dt; rel=5 if bl>=20 else 0
        if xr>0: xr-=dt; xb=0 if xr<=0 else xb
        elif g<L2[p%3]: xb+=dt; xr=5 if xb>=20 else 0
        else: xb=0
        rt+=dt
        if rt<2: continue
        rt=0; hold=due and not(mode=='20-5' and rel>0) and not(mode=='번갈아' and owe)
        # 라인 0
        if g>=115 and not(hold and g<sc+115) and not(xr<=0 and g<L2[p%3]): g-=115;u.append((round(t),'R'));owe=False
        c=L2[p%3]
        if g>=c and not(hold and g<sc+c): g-=c;p+=1;u.append((round(t),'비싼'));owe=False
    return u,d
for inc in(3.5,5.5):
    for m in('지금','20-5','번갈아'):
        u,d=run(m,inc); print(f'수입 {inc} {m:4s} 유닛 {len(u)} (180초 뒤 {sum(a>180 for a,_ in u)}) {u[:8]}\n      건설 {len(d)}/{len(STEPS)} {d}')

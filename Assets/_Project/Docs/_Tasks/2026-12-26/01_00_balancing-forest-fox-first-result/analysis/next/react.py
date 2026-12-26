# 「맞으면 때린 적에게 반응」이 있다면: 성을 치던 근접 3기 대 수레 1대. 단순 계산(길막 · 회전 · 추적 지연 없음).
# 수레 첫 발 t=0(이때부터 반응), 4초마다 186을 한 기에게. 반응한 유닛은 2.5칸을 달려가 때린다. late = 셋째가 수레에 붙기까지 늦는 시간
def run(hp,atk,cd,first,spd,late,n=3,react=True):
    cart=620;h=[hp]*n;arr=[2.5/spd]*(n-1)+[2.5/spd+late] if react else [1e9]*n
    nxt=[a+first for a in arr];shot=0.;t=0
    while cart>0 and any(x>0 for x in h):
        k=[nxt[i] for i in range(n) if h[i]>0]; t=min(k+[shot])
        if shot<=t: i=next(i for i in range(n) if h[i]>0); h[i]-=186; shot+=4; continue
        for i in range(n):
            if h[i]>0 and nxt[i]<=t: cart-=atk; nxt[i]+=cd
    return ('수레 죽음' if cart<=0 else '전멸'),round(t,1),'초, 남은 유닛',sum(x>0 for x in h),'수레 HP',max(0,cart)
for nm,a in(('토끼',(250,65,2,.667,2)),('잔물결 정령',(380,69,3,1.5,1))):
    print(nm,'지금(반응 없음)',run(*a,0,react=False)); 
    for late in(0,4,8): print('   반응함, 셋째가',late,'초 늦음',run(*a,late))

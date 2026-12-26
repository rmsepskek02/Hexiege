# 검정력: 같은 맵 짝의 순감소 = (해당→비해당) - (비해당→해당). 짝이 저절로 뒤바뀌는 비율 noise(한쪽 방향당), 참 효과 delta
import math,random
def dist(n,p_dn,p_up):
    d={0:1.0}
    for _ in range(n):
        e={}
        for k,v in d.items():
            for dk,p in((1,p_dn),(-1,p_up),(0,1-p_dn-p_up)): e[k+dk]=e.get(k+dk,0)+v*p
        d=e
    return d
def P(n,base,delta,noise,ok,ng):
    """base: 기준 팔의 비율, delta: 참 감소폭. 흔들림은 양방향 noise"""
    up=noise*(1-delta/base*.5); d=dist(n,delta+up,up)
    a=sum(v for k,v in d.items() if k>=ok); c=sum(v for k,v in d.items() if k<=ng);return a,1-a-c,c
def seq(n,base,delta,noise,ok,ng,ok2,ng2):
    """애매하면 n 더 재서 합산"""
    up=noise*(1-delta/base*.5); d=dist(n,delta+up,up)
    a=sum(v for k,v in d.items() if k>=ok);c=sum(v for k,v in d.items() if k<=ng)
    for k,v in d.items():
        if ng<k<ok:
            for j,w in d.items():
                if k+j>=ok2: a+=v*w
                elif k+j<=ng2: c+=v*w
    return a,1-a-c,c
for lab,base,ok,ng,ok2,ng2,deltas in(
    ('E1 정령 TowerElite 승(128짝)',0.68,13,4,24,13,(0,.05,.10,.15,.20,.25)),
    ('E2 600초 이상(128짝)',0.60,12,4,22,12,(0,.05,.10,.15,.20))):
    print(lab,f'통과>={ok} 어김<={ng}; 합산 통과>={ok2} 어김<={ng2}')
    for noise in(.07,.12):
        for dl in deltas:
            a,m,c=P(128,base,dl,noise,ok,ng);A,M,C=seq(128,base,dl,noise,ok,ng,ok2,ng2)
            print(f'  흔들림 {noise} 참 효과 {100*dl:.0f}%p: 1차 통과 {a:.2f} 애매 {m:.2f} 어김 {c:.2f} | 추가 포함 통과 {A:.2f} 애매 {M:.2f} 어김 {C:.2f}')

# 성 48,000 어림. A1·A2(24,000) 기록: 끝난 뒤는 알 수 없어 「마지막 때리던 속도가 이어진다」로 늘려 본다. 72,000 기록(homerun P1)은 48,000 에서 잘라 읽는다. 실행: python3 -I c.py
exec(open(__file__.replace('c.py','a.py')).read().split("race={}")[0])
sys.path.insert(0,S+'homerun'); import homelib
for k in(1.0,0.5):
    L=[];F=0
    for g in G:
        s=sorted(g['F']['State'],key=lambda d:d['T']); d=g['m']['durationGameSec']
        if g['m']['endReason'].startswith('Forced'): L.append(720);F+=1;continue
        c='Blue' if s[-1]['BlueHp']<s[-1]['RedHp'] else 'Red'
        hit=[x for x in s if x[c+'Hp']<24000]; t0=hit[0]['T'] if hit else d-60
        rate=24000/max(10,d-max(t0,d-90))*k
        t=d+24000/rate; F+=t>=720; L.append(min(720,t))
    print(f'속도 ×{k}: 길이 중앙 {med(L)} | 300초 미만 {100*sum(x<300 for x in L)/len(L):.0f}% | 420~540 {100*sum(420<=x<=540 for x in L)/len(L):.0f}% | 12분 도달 {100*F/len(L):.0f}%')
P=[]
for f in sorted(glob.glob(S+'homerun/explore/final/P1-*.done')): P+=homelib.load(S+'homerun/explore',f.split('/')[-1][:-5])
for hp in(24000,48000):
    L=[];F=0
    for g in P:
        s=sorted(g['F']['State'],key=lambda d:d['T']); full=s[0]['BlueHp']
        h=[x['T'] for x in s if max(full-x['BlueHp'],full-x['RedHp'])>=hp]
        L.append(h[0] if h else g['m']['durationGameSec']); F+= not h and g['m']['endReason'].startswith('Forced')
    print('P1 을',hp,'로 읽기: 중앙',med(L),'300초 미만',f"{100*sum(x<300 for x in L)/len(L):.0f}%",'강제',f"{100*F/len(L):.0f}%")
A=[g for g in G]
d=[g['m']['durationGameSec'] for g in G]; print('A1+A2 24,000 실측: 중앙',med(d),'5분 미만',sum(x<300 for x in d),'강제',sum(g['m']['endReason'].startswith('Forced') for g in G),'/',len(G))

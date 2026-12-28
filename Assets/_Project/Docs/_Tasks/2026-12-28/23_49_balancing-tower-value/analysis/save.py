# 「골드가 모자라 못 지음」이 실제로 포기였나 + 타워 값이 쌓이는 시간. 실행: python3 -I save.py
exec(open(__file__.replace('save.py','towers.py')).read().split('def rows')[0])
for p in('P1','P2','P3'):
    off=[d for g in A[p] for k,d in g['H'] if k=='Off']
    ab=[d for d in off if d['SavingBefore']]
    idle=sum(d['IdleSec'] for d in off); save=sum(d['SaveSec'] for d in off)
    inc0=sum(d['Income']==0 for g in A[p] for k,d in g['H'] if k=='Skip' and d['Reason']=='Gold')
    print(p,'행동 켜짐',len(off),'| 모으던 중에 끝남(포기)',len(ab),'| 모은 초 합',round(save),'| 쉰 건물 초 합',round(idle),'| 판당',round(idle/len(A[p])),'| 수입 0 표시 골드 줄',inc0)

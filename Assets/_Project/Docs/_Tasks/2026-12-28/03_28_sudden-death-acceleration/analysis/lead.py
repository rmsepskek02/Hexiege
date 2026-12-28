from base import *
A,U,EV=load()
for T in (480,600):
    X=[m for m in A if dur(m)>T and sample(m,T)]
    for name,key in (('성 체력',lambda s:(s['castleHpBlue']-s['castleHpRed'],s['tilesBlue']-s['tilesRed'])),('땅',lambda s:(s['tilesBlue']-s['tilesRed'],s['castleHpBlue']-s['castleHpRed']))):
        Y=[(m,key(sample(m,T))) for m in X];Y=[(m,'Blue' if d>(0,0) else 'Red') for m,d in Y if d!=(0,0) and m['winner'] in('Blue','Red')]
        fl=lambda x:x[1]!=x[0]['winner'];w=sum(m['_w'] for m,_ in Y)
        print(f'{T}초에 앞선 쪽({name} 기준)이 진 비율: {100*sum(x[0]["_w"] for x in Y if fl(x))/w:.1f}% (판 {sum(map(fl,Y))}/{len(Y)})')
# 480초 뒤 성 피해
X=[m for m in A if dur(m)>480]
tot=[];rate=[]
for m in X:
    s=sample(m,480)
    for c in ('Blue','Red'):
        end=m['castleHp'+c]; d=s['castleHp'+c]-end; tot.append(d); rate.append(d/(dur(m)-480)*60)
print('480초 뒤 끝까지 한 성이 받은 피해 사분위',q(tot),'| 분당',q(rate),'| 480초 뒤 피해 0인 성 %',round(100*sum(d<=0 for d in tot)/len(tot)))
Fm=[m for m in X if forced(m)]
print('강제 판정',len(Fm),'판: 약한 성 남은 체력 사분위',q([min(m['castleHpBlue'],m['castleHpRed']) for m in Fm]),'| 그 성이 480~720초에 받은 피해',q([(sample(m,480)['castleHp'+c]-m['castleHp'+c]) for m in Fm for c in [min(('Blue','Red'),key=lambda c:m['castleHp'+c])]]))
for lo,hi in ((0,480),(480,9999)):
    Y=[m for m in A if lo<=dur(m)<hi and m['blueRace']!=m['redRace']];o={}
    for r in ('Human','Spirit','Transcendence'):
        n=w=0
        for m in Y:
            for c in('Blue','Red'):
                if m[c.lower()+'Race']==r:n+=m['_w'];w+=m['_w']*(m['winner']==c)
        o[r]=round(100*w/n,1)
    print(f'길이 {lo}~{hi}초 판의 종족 승률',o,'판',len(Y))

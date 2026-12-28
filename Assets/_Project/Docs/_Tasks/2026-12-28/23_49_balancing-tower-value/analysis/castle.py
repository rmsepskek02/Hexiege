# 성 체력만 바꾼 재생: 성 체력은 끝나는 때만 바꾼다(10초 표본). 실행: python3 -I castle.py
exec(open(__file__.replace('castle.py','towers.py')).read().split('def rows')[0])
sys.path.insert(0,S+'framerun'); import framelib
C=[]
for i in(1,2,3,4): C+=framelib.load(S+'framerun/explore',f'C-frame-x-{i}')
B=[]
for i in(1,2,3,4): B+=framelib.load(S+'framerun/explore',f'B-frame-x-{i}')
def cut(g,hp):
    s=hs.state(g); m=g['m']; full=s[0]['BlueHp']
    for x in s:
        lb,lr=full-x['BlueHp'],full-x['RedHp']
        if max(lb,lr)>=hp: return x['T'],'R' if lb>lr else 'B',False,x['T']
    return m['durationGameSec'],m['winner'][0],m['endReason'].startswith('Forced'),None
print('팔 | 성 체력 | 길이 중앙 | 300초 미만 | 420~540 | 12분 강제 | 밀린 팀 승 | 되찾음(끝나기 전)')
for p,G in(('P0',A['P0']),('C',C),('P1',A['P1']),('P2',A['P2']),('P3',A['P3'])):
    for hp in(24000,36000,48000,72000):
        d=[];f=[];lw=[];bk=[]
        for g in G:
            t,w,fc,c=cut(g,hp); d.append(t); f.append(fc); tl=hs.tilt([x for x in hs.state(g) if x['T']<=t])
            if tl:
                t0,L=tl; lw.append(w==L); W=hs.O[L]; ok=[x['T']>t0 and x[hs.T[L]+'Units']>=x[hs.T[W]+'Units']>0 for x in hs.state(g) if x['T']<=t]
                bk.append(any(all(ok[k:k+3]) and len(ok[k:k+3])==3 for k in range(len(ok))))
        print(f"{p:3} {hp:6} | {med(d):6} | {pct([x<300 for x in d])} | {pct([420<=x<=540 for x in d])} | {pct(f)} | {pct(lw)} | {pct(bk)}")
print('검산: B(성 24,000 실측) 길이 중앙',med([g['m']['durationGameSec'] for g in B]),'300초 미만',pct([g['m']['durationGameSec']<300 for g in B]))

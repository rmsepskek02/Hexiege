from base import *
A,U,EV=load()
print('판',len(A),'칸',len({(m['blueScenario'],m['redScenario']) for m in A}))
print('길이 분포(96칸 무게 %):',{k:round(share(A,p),1) for k,p in {'<300':lambda m:dur(m)<300,'300-480':lambda m:300<=dur(m)<480,'480-600':lambda m:480<=dur(m)<600,'600-720':lambda m:dur(m)>=600 and not forced(m),'강제':forced}.items()})
for T in (480,600):
    X=[m for m in A if dur(m)>T and sample(m,T)]
    print(f'\n== {T}초에 진행 중: {len(X)}/{len(A)}판, 무게 {share(A,lambda m:dur(m)>T):.1f}%')
    S=[sample(m,T) for m in X]
    print(' 팀별 살아 있는 유닛 사분위',q([s[k] for s in S for k in('unitsBlue','unitsRed')]))
    print(' 팀별 성 체력(%) 사분위',q([100*s[k]/24000 for s in S for k in('castleHpBlue','castleHpRed')]),' 약한 쪽',q([100*min(s['castleHpBlue'],s['castleHpRed'])/24000 for s in S]))
    print(' 팀별 보유 골드 사분위',q([s[k] for s in S for k in('goldBlue','goldRed')]),' 115 미만인 팀 %',round(100*sum(s[k]<115 for s in S for k in('goldBlue','goldRed'))/(2*len(S))),' 350 이상 %',round(100*sum(s[k]>=350 for s in S for k in('goldBlue','goldRed'))/(2*len(S))))
    print(' 더 많은 쪽 점유율(%) 사분위',q([100*max(s['tilesBlue'],s['tilesRed'])/m['totalTiles'] for m,s in zip(X,S)]),' 최대',round(max(100*max(s['tilesBlue'],s['tilesRed'])/m['totalTiles'] for m,s in zip(X,S))))
    tw=[sum(1 for t,tm,ty,c in EV[m['matchKey']] if ty=='AutoTower' and t<=T and tm==side) for m in X for side in('Blue','Red')]
    mine=[sum(1 for t,tm,ty,c in EV[m['matchKey']] if ty=='MiningPost' and t<=T and tm==side) for m in X for side in('Blue','Red')]
    print(' 타워를 지은 팀 %',round(100*sum(x>0 for x in tw)/len(tw)),'(지은 수, 파괴는 기록 없음) / 채굴소 지은 수 분포',dict(sorted(Counter(mine).items())))
types=Counter(ty for v in EV.values() for t,tm,ty,c in v if not ty.startswith('unit:'));print('\n건물 종류',dict(types))

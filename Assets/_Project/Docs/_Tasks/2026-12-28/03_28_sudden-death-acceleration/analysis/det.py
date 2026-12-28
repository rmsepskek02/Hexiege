# 같은 경기(matchKey)를 두 번 돌린 쌍에서 결과가 같은가. 바뀐 값이 끼지 않는 경기만 본다. 읽기만.
import json,glob,os
F='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/final/'
def R(prefix):
    M,U={},{}
    for f in sorted(glob.glob(F+prefix+'-*.jsonl')):
        for l in open(f,encoding='utf-8-sig'):
            if not l.strip():continue
            d=json.loads(l)
            (U if f.endswith('-units.jsonl') else M)[d['matchKey']]=d
    return M,U
def cmp(a,b,cond,label):
    A,AU=R(a);B,BU=R(b);keys=[k for k in A if k in B and cond(A[k],B[k])]
    same=dur=win=prod=0;first=[];upre=0;nu=0
    for k in keys:
        x,y=A[k],B[k]
        s=x['durationGameSec']==y['durationGameSec'] and x['winner']==y['winner']
        same+=s; win+=x['winner']==y['winner']; dur+=abs(x['durationGameSec']-y['durationGameSec'])<2
        prod+= x['samples'][:4]==y['samples'][:4]
        if k in AU and k in BU:
            nu+=1
            p=sorted((u[4],u[1],u[2]) for u in AU[k]['units']);q=sorted((u[4],u[1],u[2]) for u in BU[k]['units'])
            i=0
            while i<min(len(p),len(q)) and p[i][1:]==q[i][1:] and abs(p[i][0]-q[i][0])<0.5:i+=1
            t=min(p[i][0] if i<len(p) else 1e9,q[i][0] if i<len(q) else 1e9)
            first.append(t)
    first.sort()
    print(f'{label}: 짝 {len(keys)} | 길이·승자 완전히 같음 {same} | 승자 같음 {win} | 길이 차 2초 미만 {dur} | 180초까지 표본 같음 {prod} | 생산 순서·시각(0.5초)이 처음 갈린 시각 중앙값 {round(first[len(first)//2]) if first else "기록 없음"}초 (480초까지 안 갈림 {sum(t>=480 for t in first)}/{nu})')
noSiege=lambda x,y:'Human-SiegeTech' not in (x['blueScenario'],x['redScenario'])
noElite=lambda x,y:'Spirit-TowerElite' not in (x['blueScenario'],x['redScenario'])
allm=lambda x,y:True
cmp('U-cart-guard','UC-cart-guard',noSiege,'수레 없는 경기(U 대 UC 지킴)')
cmp('U-cart-core','UC-cart-core',noSiege,'수레 없는 경기(U 대 UC 핵심)')
for a,b in (('UC-tower-s1','UT-tower-s1'),('UC-tower-s1','UN-tower-s1')):
    cmp(a,b,noElite,f'정령 타워 없는 경기({a} 대 {b})'); cmp(a,b,allm,f'전체({a} 대 {b})')

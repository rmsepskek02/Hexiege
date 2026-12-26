# 문서 정리 때 더한 확인: 첫 채굴소 직전 골드, 여우가 함께 모인 판, 이긴 맵, 진영만 바꾼 두 판이 얼마나 닮았나. 결과를 본 뒤 셈한 것이라 판정에 쓰지 않는다.
import json,gzip,re,statistics as st
from collections import Counter
exec(open('/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/x3an/recount.py').read().split('med=lambda')[0])
before=[]
for i in range(1,5):
    side=None
    for l in gzip.open(f'{F}UX-x3-ht-{i}.key.log.gz','rt'):
        if m:=re.search(r'\] Match \d+/\d+ (\w+)\((\S+)\) vs (\w+)',l): side='Red' if m[1]=='Human' else 'Blue'
        elif 'PAY OK' in l and f'Team={side} ' in l and 'Type=MiningPost' in l:
            t=float(re.search(r' T=([\d.]+)',l)[1])
            if t<52: before.append(int(re.search(r'Gold=(\d+)',l)[1]))
print('첫 채굴소 직전 골드(판 수)',Counter(before))
for arm in('U','UX'):
    G=list(load(arm)); c=Counter(); fc=Counter(); seeds=Counter(); ws={}; seq=[];w9=[]; ff=Counter()
    for m,u,ev,me,op in G:
        T={x[0]:x for x in u['units']}; dead={x[1]:x[0] for x in u['deaths']}; win=m['winner']==me
        f=sorted((x for x in u['units'] if x[1]==me[0] and x[2]=='FoxMagician'),key=lambda x:x[4]); ids=[x[0] for x in f[:3]]
        got=None; tog=0
        for t,l in u['samples']:
            pos={k:p for k,p in l if T[k][2]=='FoxMagician' and T[k][1]==me[0]}
            if any(sum(d(p,q)<=3 for q in pos.values())>=3 for p in pos.values()) and got is None: got=t
            if len(ids)==3 and all(i in pos for i in ids) and any(all(d(pos[i],pos[j])<=3 for j in ids) for i in ids): tog=1
        cart=min((x for x in u['units'] if x[2]=='CannonCart'),key=lambda x:x[4]); cd=dead.get(cart[0])
        ff[tog]+=1
        if win: ws.setdefault(m['mapSeed'],[]).append(me)
        if got is not None: w9.append((got,cd,win,m['mapSeed'],me))
        c[(cd is not None, cd is not None and cd<=240, win)]+=1
    print(arm,'첫 세 여우가 3칸 안에 모인 판',dict(ff),'| 이긴 맵',ws); print('  3기 이상 모인 판 (시각,첫 수레 죽음,승,맵,진영)',w9); print('  (수레 죽음,240내,승)',dict(c))
    by={}
    for m,u,ev,me,op in G: by.setdefault(m['mapSeed'],[]).append((m['durationGameSec'],m['winner']==me))
    print('  맵',len(by),'· 진영만 바꾼 두 판의 길이 차 5초 안',sum(abs(v[0][0]-v[1][0])<=5 for v in by.values()),'· 승패 같음',sum(v[0][1]==v[1][1] for v in by.values()),'· 한 판이라도 이긴 맵',sum(any(x[1] for x in v) for v in by.values()))

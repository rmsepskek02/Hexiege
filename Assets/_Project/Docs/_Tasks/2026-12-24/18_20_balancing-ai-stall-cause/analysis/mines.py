# 건물 종류별 파괴(로그 HP0 확인분), 채굴소 수명
from rebuild import *
for s,pair in(('s2A',HS),('def',HS),('s2A',HT),('s2base',HT),('def',HT)):
    R=[g for g in runs(s) if frozenset((g.j['blueScenario'],g.j['redScenario']))==pair]; R=[g for g in R if solve(g)]
    print(f'\n## {s} n={len(R)}')
    for n in sorted(pair):
        d=defaultdict(list);life=[];by=Counter();sd=[];cnt=Counter()
        for g in R:
            x=g.by(n)
            for k,(t,c,q) in enumerate(g.seq):
                if c!=x.c: continue
                cnt[q]+=1
                for h in g.hits.get(g.base+4+k,[]):
                    if h[3]==0: d[q].append(h[0]);by[(q,h[1])]+=1; 
                    if h[3]==0 and q=='MiningPost': life.append(h[0]-t)
            # 시작 광산: 성2 다음 번호 둘
            for hid in(g.base+2,g.base+3):
                for h in g.e['hit']:
                    if not h[4] and h[3]==hid and h[6]==0 and race(h[1])!=g.j['blueRace' if x.c=='B' else 'redRace']: sd.append(h[0]-g.off)
        print(' ',n,'건물사망 합계(기록)/판',round(mean(g.j['buildingsDied'+('Blue' if g.by(n).c=='B' else 'Red')] for g in R),2),'시작광산 파괴 확인',len(sd),'중앙',round(st.median(sd)) if sd else None)
        print('   ',{q:(f'{len(v)}/{cnt[q]}',f'중앙{st.median(v):.0f}s') for q,v in d.items()}); print('    막타',by.most_common(8)); 
        if life: print('    추가 채굴소 수명(확인분) 중앙',round(st.median(life)),'n',len(life))

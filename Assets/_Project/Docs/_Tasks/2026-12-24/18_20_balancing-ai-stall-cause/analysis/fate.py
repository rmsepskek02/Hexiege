# 첫 생산 건물(번호가 모호하지 않음)의 파괴 여부와 빌드오더 정지의 관계
from rebuild import *
def fate(g,x,ty):
    """x편 ty 건물의 (지은 시각, 마지막 기록 HP, HP0 시각)"""
    out=[]
    for k,(t,c,q) in enumerate(g.seq):
        if c==x.c and q==ty:
            hs=g.hits.get(g.base+4+k,[]);z=[h for h in hs if h[3]==0]
            out.append((t,min((h[3] for h in hs),default=None),z[0][0] if z else None,hs[-1][0] if hs else None,Counter(h[1] for h in hs).most_common(2)))
    return out
if __name__=='__main__':
    for s,pair,n,first,ups in(('s2A',HT,'Trans-RegenHold','PrimalAltar','PrimalDen'),('s2base',HT,'Trans-RegenHold','PrimalAltar','PrimalDen'),('def',HT,'Trans-RegenHold','PrimalAltar','PrimalDen'),('s1A',HT,'Trans-RegenHold','PrimalAltar','PrimalDen'),('s1base',HT,'Trans-RegenHold','PrimalAltar','PrimalDen'),('s2A',HS,'Spirit-Expansion','AquaSpring','TidalNexus'),('def',HS,'Spirit-Expansion','AquaSpring','TidalNexus')):
        R=[g for g in runs(s) if frozenset((g.j['blueScenario'],g.j['redScenario']))==pair]
        rows=[]
        for g in R:
            if not solve(g): rows.append((g,None,None));continue
            x=g.by(n);f=fate(g,x,first)[0];rows.append((g,x,f))
        ok=[r for r in rows if r[1]]
        dead=[r for r in ok if r[2][2] is not None]
        print(f'\n## {s} {n} {first}: 판 {len(rows)} 복원 {len(ok)}  파괴 기록 확인 {len(dead)}  파괴 시각 중앙값 {st.median(r[2][2] for r in dead) if dead else 0:.0f}s')
        idx=[i for i,q in enumerate(ok[0][1].steps) if q[1]==ups][0]
        for lab,cond in(('업그레이드 단계 앞까지만 감(정지)',lambda x:x.last<idx),('업그레이드 단계 통과',lambda x:x.last>=idx)):
            Y=[r for r in ok if cond(r[1])]
            if not Y: continue
            print(f'  {lab}: {len(Y)}판, 승 {sum(r[1].win for r in Y)}, 첫 건물 파괴 확인 {sum(r[2][2] is not None for r in Y)}, 마지막 기록HP 중앙 {st.median([r[2][1] if r[2][1] is not None else 1500 for r in Y])}')
        for r in ok:
            g,x,f=r
            lastu=max((u['t'] for u in x.units),default=0)
            print(f"   {g.j['matchKey'][:34]:34s} {g.map:12s} 광{g.nm} T={g.T:4.0f} {'승' if x.win else '패'} 단계끝={x.steps[x.last][1][:14]:14s} {first} minHP={f[1]} 0시각={f[2] and round(f[2])} 막타격={f[3] and round(f[3])} by={f[4]} 마지막생산={lastu:.0f} 최종골드={g.j['finalGold'+('Blue' if x.c=='B' else 'Red')]}")

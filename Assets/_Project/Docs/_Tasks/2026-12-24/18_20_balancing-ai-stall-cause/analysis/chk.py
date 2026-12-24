from rebuild import *
print('detectRange',{k:(v['detectRange'],v['attackRange']) for k,v in C.US.items()})
print('건물 최대HP(정령)',{k:C.BS[k]['spiritMaxHp'] for k in('AquaSpring','TidalNexus','FireSpire','BlazeConduit','StoneMound')},'(초월)',{k:C.BS[k]['transcendenceMaxHp'] for k in('PrimalAltar','PrimalDen','FeralAltar','FeralDen','SporePatch','FloralNursery','HealShrine','MiningPost','MagicBuilding')})
fl=Counter()
for s,pair in(('s2A',HS),('def',HS)):
    G=[g for g in runs(s) if frozenset((g.j['blueScenario'],g.j['redScenario']))==pair]
    # 첫 세 정령 유닛의 타격 대상
    fu=0;fb=0;e_dead=[];em=defaultdict(list);kill=Counter();noc=[]
    for g in G:
        for h in g.e['hit']:
            if h[1]=='FlameSpirit': fl[h[5]]+=1
        ids=sorted({h[2] for h in g.e['hit'] if h[1]=='TideSpirit'})[:3]
        for h in g.e['hit']:
            if h[2] in ids and h[1]=='TideSpirit':
                if h[4]: fu+=h[5]
                else: fb+=h[5]
        solve(g);o=g.by('Spirit-Expansion')
        for h in g.e['hit']:
            if h[4] and h[6]==0 and race(h[1])=='Human': kill[(h[1],'<180' if h[0]-g.off<180 else '180-300' if h[0]-g.off<300 else '300+')]+=1
        i0=9;em['정지' if o.last<i0 else '통과'].append((sum(u['type']=='EmberSpirit' for u in o.units),sum(u['type']=='TideSpirit' for u in o.units)))
    print(s,'처음 Tide 3기 피해: 유닛',round(fu/len(G)),'건물·성',round(fb/len(G)),'| 인간 유닛의 처치(로그 확인)/판',{f'{a} {b}':round(c/len(G),2) for (a,b),c in sorted(kill.items())},'| Ember,Tide 수',{k:(round(mean(a for a,b in v),1),round(mean(b for a,b in v),1)) for k,v in em.items()})
print('Flame 타격값',fl.most_common(3))
# RegenHold A: 제단을 때린 LittleKnight 수와 시작시각, 제단 정지 판의 연구·마법 지불
for s in('s2A','s1A'):
    G=[g for g in runs(s) if frozenset((g.j['blueScenario'],g.j['redScenario']))==HT]
    t0=[];nat=[];life=[]
    for g in G:
        solve(g);x=g.by('Trans-RegenHold')
        if x.last>=6: continue
        k=[i for i,q in enumerate(g.seq) if q[1]==x.c and q[2]=='PrimalAltar'][0];ids=g.base+4+k
        hs=[h for h in g.e['hit'] if not h[4] and h[3]==ids]
        if hs: t0.append(hs[0][0]-g.off);nat.append(len({h[2] for h in hs}));life.append((max(h[6]+h[5] for h in hs)-min(h[6] for h in hs))/(hs[-1][0]-hs[0][0]+3))
    print(s,'정지 판',len(t0),'제단 첫 타격 중앙',round(st.median(t0)),'s, 때린 유닛 수',Counter(nat),'초당 피해 중앙',round(st.median(life),1),'→ 1500HP 소진 예상',round(st.median(t0)+1500/st.median(life)),'s')
# 초반(0~180초) 초월 A/기준 지출 구성
for s in('s2A','s2base','def'):
    G=load(s,HT)
    for a,b in((0,90),(90,180),(180,360)):
        print(s,f'{a}-{b}s RegenHold 유닛 {mean(sum(UC[u["type"]] for u in g.by("Trans-RegenHold").units if a<=u["t"]<b) for g in G):.0f}G / 비유닛 건물(연구소·마법·회복·타워) {mean(sum(p[3] for p in g.by("Trans-RegenHold").pay if a<=p[0]<b and p[2] in("Research","MagicBuilding","HealShrine","AutoTower")) for g in G):.0f}G || MassRush 유닛 {mean(sum(UC[u["type"]] for u in g.by("Human-MassRush").units if a<=u["t"]<b) for g in G):.0f}G / 비유닛 {mean(sum(p[3] for p in g.by("Human-MassRush").pay if a<=p[0]<b and p[2] in("Research","FlightFacility")) for g in G):.0f}G')
# ForestExpansion: 단계 도달
import steps
steps.run(load('s2A',frozenset(('Trans-ForestExpansion','Human-SiegeTech'))),'Trans-ForestExpansion','s2A')

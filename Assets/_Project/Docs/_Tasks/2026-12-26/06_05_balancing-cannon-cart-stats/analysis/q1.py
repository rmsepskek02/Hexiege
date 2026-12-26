# Q1. 수레 한 기의 삶: 생존 시간, 처치, 죽인 유닛의 가치, 누가 수레를 잡나, 성 옆에 선 시간
import sys;sys.path.insert(0,sys.argv[1]);from load import *
G=load('U');pickle.dump(G,open(sys.argv[1]+'/U.pkl','wb'))
pickle.dump(load('UR'),open(sys.argv[1]+'/UR.pkl','wb'))
COST={'RabbitTrickster':115,'TideSpirit':115,'EmberSpirit':115,'StreamSpirit':230,'DustSpirit':115,'BoulderSpirit':230,'MushroomBomber':335,'FoxMagician':155,'CannonCart':250,'LittleKnight':120,'SpearMan':240,'Pistoleer':120}
def weakrace(m): return m['redRace'] if m['blueRace']=='Human' else m['blueRace']
for name,sel in(('핵심 초월',lambda g:g['kind']=='core' and weakrace(g['m'])=='Transcendence'),('핵심 정령',lambda g:g['kind']=='core' and weakrace(g['m'])=='Spirit'),
  ('지킴 SiegeTech',lambda g:g['kind']=='cross' and 'Human-SiegeTech' in(g['m']['blueScenario'],g['m']['redScenario']))):
    X=[g for g in G if sel(g)]
    C=[];
    for g in X:
        h='B' if g['m']['blueRace']=='Human' else 'R'; e='R' if h=='B' else 'B'
        for c in g['units'].values():
            if c['type']!='CannonCart' or c['team']!=h: continue
            end=c['dead'] if c['dead'] is not None else g['T']
            vic=[v for v in g['units'].values() if v['k'] and v['k'][0]==c['id'] and v['team']==e]
            siege=sum(2 for t,tl in c['pos'].items() if dist(tl,g['castle'][e])<=3)
            C.append(dict(g=g,c=c,life=end-c['born'],died=c['dead'] is not None,vic=vic,siege=siege,first=not C or C[-1]['g'] is not g))
    n=len(X);F=[c for c in C]
    print(f'== {name}: 판 {n}, 수레 {len(C)}기 (판당 {len(C)/n:.2f}), 인간 승 {sum(g["m"]["winner"]==("Blue" if g["m"]["blueRace"]=="Human" else "Red") for g in X)}/{n}')
    print(f'  생산 시각 중앙 {st.median(c["c"]["born"] for c in C):.0f}초, 잡힘 {sum(c["died"] for c in C)}, 산 시간 중앙(잡히거나 경기 끝) {st.median(c["life"] for c in C):.0f}초, 잡힌 것의 수명 중앙 {st.median([c["life"] for c in C if c["died"]] or [0]):.0f}초')
    k=[len(c['vic']) for c in C]; gold=[sum(COST.get(v['type'],0) for v in c['vic']) for c in C]
    print(f'  수레 1기 처치: 평균 {st.mean(k):.2f} 중앙 {st.median(k)} 최대 {max(k)}, 죽인 값 평균 {st.mean(gold):.0f}골드(수레 250), 종류 {dict(Counter(v["type"] for c in C for v in c["vic"]))}')
    print('  죽인 때 상대 대상: 건물(반응 없음)',sum(v['k'][3].startswith('B') for c in C for v in c['vic']),'유닛',sum(v['k'][3].startswith('U') for c in C for v in c['vic']),'기타',sum(v['k'][3][0] not in'BU' for c in C for v in c['vic']))
    who=Counter((c['c']['k'][1] if c['c']['k'] else '?') for c in C if c['died']);print('  수레를 잡은 것',dict(who))
    print(f'  적 성 3칸 안에 선 시간: 평균 {st.mean(c["siege"] for c in C):.0f}초/기, 그 시간×93(=372/4초) 평균 {93*st.mean(c["siege"] for c in C):.0f}; 판당 {93*sum(c["siege"] for c in C)/n:.0f} / 진 쪽 성 24000 (상한치)')
    d=Counter();tot=0
    for g in X:
        e='R' if g['m']['blueRace']=='Human' else 'B'
        for v in g['units'].values():
            if v['team']==e and v['dead'] is not None:
                tot+=1;d[v['k'][1] if v['k'] else '?']+=1
    print(f'  약한 쪽 사망 {tot} 중 죽인 것',{a:f'{b} ({100*b/tot:.0f}%)' for a,b in d.most_common(6)})
    hd=Counter()
    for g in X:
        h='B' if g['m']['blueRace']=='Human' else 'R'
        for v in g['units'].values():
            if v['team']==h and v['dead'] is not None: hd[(v['type'],v['k'][1] if v['k'] else '?')]+=1
    print('  인간 사망(종류, 죽인 것)',hd.most_common(8))
    # 생산 골드와 사망 골드
    for lab,side in(('약한',lambda g:'R' if g['m']['blueRace']=='Human' else 'B'),('인간',lambda g:'B' if g['m']['blueRace']=='Human' else 'R')):
        made=sum(COST.get(v['type'],300) for g in X for v in g['units'].values() if v['team']==side(g));lost=sum(COST.get(v['type'],300) for g in X for v in g['units'].values() if v['team']==side(g) and v['dead'] is not None)
        print(f'  {lab} 생산 {made/n:.0f}골드/판 · 잃음 {lost/n:.0f}')

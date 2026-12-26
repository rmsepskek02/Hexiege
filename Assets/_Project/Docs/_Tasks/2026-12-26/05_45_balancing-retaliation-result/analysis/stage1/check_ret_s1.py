#!/usr/bin/env python3
# 1단계 동작 확인: B1 · B3 · B4 · B5 만 계산한다. 승자 · 경기 길이는 읽지도 적지도 않는다. B2 는 판이 적어 기록만(silent_ret.py).
#   python3 -I check_ret_s1.py <결과 폴더>
import os,sys
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from retcommon import *
root=sys.argv[1]; L=sys.argv[2:] or ['ret-s1-1','ret-s1-2']; u=[load(root,'U-'+l) for l in L]; ur=[load(root,'UR-'+l) for l in L]
core=lambda n,g:{g['blueScenario'],g['redScenario']} in({'Human-SiegeTech','Trans-ForestExpansion'},{'Human-SiegeTech','Spirit-Expansion'})
print('판',sum(len(r['g']) for r in u),sum(len(r['g']) for r in ur)); V,r=judge_b(u,ur,core)
P=r['pairs']; made=Counter()
for q in ur:
    for g in q['g']:
        for s in('Blue','Red'):
            for t,n in g['producedByType'+s].items(): made[t]+=n
ALL='Pistoleer Assault Sniper LittleKnight SpearMan BattleAxe Tank CannonCart FlameSpirit EmberSpirit InfernoSpirit DustSpirit BoulderSpirit TideSpirit StreamSpirit TorrentSpirit BearGuard FoxMagician LionKnight RhinoBreaker EagleArcher RabbitTrickster BloomFairy MushroomBomber QuakeSpirit'.split()
print('안 나온 유닛:',[t for t in ALL if not made[t]]); print('나왔지만 반격한 적은 없는 유닛:',[t for t in ALL if made[t] and not r['units'][t]])
for t in ALL:
    q=[b for *_,a,b in P if a['Type']==t]
    if q: print(f'  {t}: 만든 수 {made[t]}, 반격 {len(q)}, 피해 준 것 {sum(b["Damage"]>0 for b in q)}, 이유 {dict(Counter(b["Reason"] for b in q))}')
w=[a['Wait'] for *_,a,_ in P]; print(f'맞은 뒤 반격까지 {sum(w)/max(1,len(w)):.2f}초(최대 {max(w or [0]):.2f}) · 시작할 때 사거리 안 {sum(a["InRange"] for *_,a,_ in P)}/{len(P)}')
print('U 에서 반격 시작',sum(len(e.get('RETSTART',[])) for q in u for e in q['ev'].values()),'· 결론',V)
for a in('U','UR'):      # B2 는 기록만
    v=[silent_file(f'{root}/final/{a}-{l}-units.jsonl') for l in L]; n,k=sum(x[0] for x in v),sum(x[1] for x in v); print(f'(기록만) B2 옛 방식 반응 못 한 죽음 {a}: {k}/{n} = {100*k/n:.0f}%')

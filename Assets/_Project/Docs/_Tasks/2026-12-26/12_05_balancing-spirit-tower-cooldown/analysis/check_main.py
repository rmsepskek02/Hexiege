# 원고와 따로 짠 확인: UC 핵심·지킴 + U 참고를 읽는다
import json,glob,statistics as st
from collections import defaultdict,Counter
F='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/final/'
R=lambda pat:[json.loads(l) for p in sorted(glob.glob(F+pat)) if 'units' not in p for l in open(p)]
base=R('UC-cart-core-*.jsonl')+R('UC-cart-guard-*.jsonl')+R('U-cart-ref-*.jsonl'); old=R('U-ret-cross-*.jsonl')
print(len(base),len(old))
def cells(ms):
    c=defaultdict(list)
    for m in ms: c[frozenset((m['blueScenario'],m['redScenario']))].append(m)
    return c
T={'Human-TowerEconomy','Spirit-TowerElite'}
for name,ms in(('기준',base),('옛96',old)):
    c=cells(ms); print('==',name,'대진 칸',len(c),Counter(len(v) for v in c.values()))
    def agg(ks,f): return 100*st.mean(st.mean(f(m) for m in c[k]) for k in ks)
    A=list(c);tw=[k for k in A if k&T];no=[k for k in A if not k&T]
    for n,ks in(('전체',A),('타워낀',tw),('안낀',no)):
        print(n,len(ks),'강제 %.1f 600+ %.1f <300 %.1f'%(agg(ks,lambda m:m['endReason'].startswith('Forced')),agg(ks,lambda m:m['durationGameSec']>=600),agg(ks,lambda m:m['durationGameSec']<300)))
    w=defaultdict(list)
    for k in A:
        for s in k: w[s].append(st.mean(m['winner'] in('Blue','Red') and m[m['winner'].lower()+'Scenario']==s for m in c[k]))
    for s in sorted(w): print('  ',s,len(w[s]),'%.1f'%(100*st.mean(w[s])))
    print('  강제판 타워짓기',Counter(sum(m['buildingsPlacedByType'+x].get('DefenseTower',0) if isinstance(m['buildingsPlacedByType'+x],dict) else 0 for x in('Blue','Red')) >0 for m in ms if m['endReason'].startswith('Forced')))
    mx=max(max(m['finalTilesBlue'],m['finalTilesRed'])/m['totalTiles'] for m in ms); print('  끝 타일 최고',round(mx,3)); 
print(base[-1]['buildingsPlacedByTypeBlue'])

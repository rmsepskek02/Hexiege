import re
exec(re.split(r"\nprint\(len",open('/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/cartres/v.py').read())[0])
from collections import Counter,defaultdict
names=Counter()
for m in base+old:
    for x in('Blue','Red'): names.update(m['buildingsPlacedByType'+x])
print(names)
for nm,ms in(('기준',base),('옛',old)):
    d=defaultdict(list)
    for m in ms:
        for x in('Blue','Red'):
            b=m['buildingsPlacedByType'+x]; d[m[x.lower()+'Scenario']].append(sum(v for k,v in b.items() if 'ower' in k))
    print(nm,{k:(len(v),sum(v)) for k,v in d.items()})
    mx=max(max(s.get('tilesBlue',0),s.get('tilesRed',0))/m['totalTiles'] for m in ms for s in m['samples']); print('표본 타일 최고',mx, list(ms[0]['samples'][0])[:12], Counter(m['endReason'] for m in ms))

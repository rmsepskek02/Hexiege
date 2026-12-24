import json,glob,os
from collections import defaultdict
seen=set();R=defaultdict(lambda: defaultdict(lambda:[0,0]))
fs=[f for f in glob.glob('/home/user/Hexiege/Assets/_Project/Docs/_Tasks/**/*.jsonl*',recursive=True)]+glob.glob('/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/*/final/*.jsonl')
import hashlib,gzip
for f in fs:
    if 'units' in f: continue
    o=gzip.open if f.endswith('.gz') else open
    raw=o(f,'rb').read();h=hashlib.md5(raw).hexdigest()
    if h in seen: continue
    seen.add(h);k=os.path.basename(f)
    for l in raw.decode(errors='ignore').splitlines():
        try:j=json.loads(l)
        except: continue
        if 'blueScenario' not in j: continue
        for a,b,w in((j['blueScenario'],j['redScenario'],'Blue'),(j['redScenario'],j['blueScenario'],'Red')):
            if a in('Spirit-Expansion','Human-SiegeTech','Trans-RegenHold','Human-MassRush') and j['winner'] in('Blue','Red') and a!=b:
                r=R[(a,b)][k];r[0]+=j['winner']==w;r[1]+=1
for (a,b),v in sorted(R.items()): print(a,'vs',b,'|',' '.join(f'{k.replace(".jsonl","")}:{x[0]}/{x[1]}' for k,x in sorted(v.items())))

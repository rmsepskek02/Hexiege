# 번갈아 쓰기 시험의 판 목록. stall/mkspec.py 와 같은 칸 · 같은 배치에서 시드만 안 쓴 21·22번째로 바꾼다(13→21, 14→22).
import csv,glob,os,re
from collections import Counter
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; DOC='/home/user/Hexiege/Assets/_Project/Docs/_Tasks/'
strata={};seen=set();cell={}
for r in csv.reader(open(S+'r13/gen/seeds10000.csv')):
    if len(r)!=4: continue
    seed,h,t,m=r
    if h in seen or m not in('2','4'): continue
    seen.add(h); strata.setdefault((t,m),[]).append(seed); cell[seed]=(t,m)
print({k:len(v) for k,v in strata.items()})
assert min(map(len,strata.values()))>=23,'칸에 맵이 모자람'
new={v[a]:v[b] for v in strata.values() for a,b in((13,21),(14,22))}
used={}
for b in(S,DOC):
    for p in glob.glob(b+'**/*',recursive=True):
        if not p.endswith(('.txt','.jsonl')) or any(x in p for x in('/m1/','/m2/','/up1/','/up2/','/buildcheck/','/alt/')) or os.path.getsize(p)>2e7: continue
        for x in re.findall(r'"mapSeed":(\d+)|(?:Human|Spirit|Transcendence),(?:Human|Spirit|Transcendence),(\d+),\d,\d',open(p,errors='replace').read()): used.setdefault(x[0] or x[1],p)
hit={s:used[s] for s in new.values() if s in used}; print('쓴 시드',len(used),'겹침',hit or '없음'); assert not hit
for n in('ht-1','ht-2','ht-3','ht-4','hs-1','hs-2'):
    L=[]
    for l in open(S+f'stall/{n}.txt').read().strip().strip(';').split(';'): f=l.split(','); f[2]=new[f[2]]; L.append(','.join(f))
    open(S+f'stall/alt-{n}.txt','w').write(';'.join(L)); print('alt-'+n,len(L),len({l.split(',')[2] for l in L}),Counter(cell[l.split(',')[2]][1] for l in L))
print(sorted(new.values(),key=int))

# 여우 먼저(X3) 시험의 판 목록. 맵 종류 5 × 광산 2 · 4 = 10칸마다 아직 안 쓴 맵 4개, 모두 40개. 묶음 하나 = 칸마다 1개(10맵) × 진영 2 = 20판.
# 「쓴 시드」 = 지금까지의 결과(.jsonl) · 목록(.txt) · 로그(key.log, .gz) · 표(.csv, .json)에 경기로 나온 시드 전부.
# s2-*(확인 측정용으로 남긴 60개)는 목록 파일로 함께 걸리고, 따로 한 번 더 겹침을 본다.
import csv,glob,gzip,os,re
from collections import Counter
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; ROOTS=(S,'/tmp/claude-0/-home-user-Hexiege/','/home/user/Hexiege/Assets/_Project/Docs/_Tasks/')
strata={};seen=set();cell={}
for r in csv.reader(open(S+'r13/gen/seeds10000.csv')):
    if len(r)!=4: continue
    seed,h,t,m=r
    if h in seen or m not in('2','4'): continue
    seen.add(h); strata.setdefault((t,m),[]).append(seed); cell[seed]=(t,m)
R='(?:Human|Spirit|Transcendence)'; pat=re.compile(rf'"mapSeed":\s*(\d+)|{R},{R},(\d+),\d,\d|{R}-{R}-s(\d+)-b\d|\] Match \d+/\d+ .*? seed=(\d+)')
used={}; n=0
for b in ROOTS:
    for d,ds,fs in os.walk(b):
        ds[:]=[x for x in ds if x not in('Library','Assets','Packages','buildcheck','.git','m1','m2') or (x=='Assets' and b!=S and 'Hexiege/Assets' in d)]
        for f in fs:
            p=os.path.join(d,f)
            if not f.endswith(('.txt','.jsonl','.key.log','.key.log.gz','.csv','.json')) or f.startswith('x3-') or os.path.getsize(p)>3e7: continue
            try: s=(gzip.open if p.endswith('.gz') else open)(p,'rt',errors='replace').read()
            except (OSError,EOFError): print('못 읽음',p); continue
            n+=1
            for x in pat.findall(s): used.setdefault(next(filter(None,x)),p)
for p in glob.glob(S+'racerun/up[12]/Logs/*.jsonl'):
    n+=1
    for x in pat.findall(open(p,errors='replace').read()): used.setdefault(next(filter(None,x)),p)
split=lambda n:open(f'{S}stall/{n}.txt').read().strip().strip(';').split(';'); sd=lambda ns:{l.split(',')[2] for k in ns for l in split(k)}
s2=sd(['s2-a','s2-b']); alt=sd([f'alt-ht-{i}' for i in(1,2,3,4)]+['alt-hs-1','alt-hs-2']); s1=sd([f'ht-{i}' for i in(1,2,3,4)]+['hs-1','hs-2'])
print(f'읽은 파일 {n}개, 쓴 시드 {len(used)}개(추출표의 것 {sum(x in cell for x in used)}개). s2-* {len(s2)}개 · alt-* {len(alt)}개 · 1차 {len(s1)}개가 모두 들어 있나: {s2|alt|s1<=set(used)}'); assert s2|alt|s1<=set(used)
free={k:[x for x in v if x not in used] for k,v in strata.items()}
print('칸마다 남은 맵:',{'-'.join(k):len(v) for k,v in sorted(free.items())}); assert len(free)==10 and min(map(len,free.values()))>=4,'맵이 모자람'
pick={k:v[:4] for k,v in free.items()}; new=[x for v in pick.values() for x in v]; types=sorted({k[0] for k in strata})
print('겹침 검사: 쓴 시드 전부와',set(new)&set(used) or '0개','· s2-* 와',set(new)&s2 or '0개','· 새 맵',len(set(new)),'개')
allL=[]
for b in range(4):
    L=[]
    for i,k in enumerate((t,m) for m in '24' for t in types):
        s=pick[k][b]; two=[f'Human,Transcendence,{s},2,3',f'Transcendence,Human,{s},3,2']; L+=two if (i+b)%2==0 else two[::-1]     # 같은 맵의 두 판을 잇달아, 어느 진영이 먼저인지는 번갈아
    assert len(L)==20==len(set(L)) and all(L[i].split(',')[2]==L[i+1].split(',')[2] and L[i][0]!=L[i+1][0] for i in range(0,20,2))
    open(f'{S}stall/x3-ht-{b+1}.txt','w').write(';'.join(L)); allL+=L
    ms=[l.split(',')[2] for l in L[::2]]; print(f'x3-ht-{b+1}: {len(L)}판, 맵 {len(ms)}개, 칸 {len({cell[m] for m in ms})}/10, 대진',dict(Counter(tuple(l.split(',')[i] for i in(0,1,3,4)) for l in L)),ms)
assert set(allL)=={f'Human,Transcendence,{s},2,3' for s in new}|{f'Transcendence,Human,{s},3,2' for s in new} and len(allL)==80
print('모두',len(allL),'판, 칸마다 맵',sorted(Counter(cell[s] for s in new).values()))

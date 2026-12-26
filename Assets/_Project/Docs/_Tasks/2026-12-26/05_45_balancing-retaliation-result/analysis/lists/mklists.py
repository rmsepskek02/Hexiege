# 반격 규칙 시험의 판 목록. 본측정(핵심 120 = 60맵 × 2대진, 교차 96)과 1단계(24)를 만들고 검사 결과를 적는다.
# 맵: 표본표 seeds10000.csv 에서 아직 안 쓴 광산 2 · 4개 맵(164개)만. 종류마다 12개, 광산은 되는 만큼 반씩. 표에 적힌 차례대로 앞에서부터 고른다.
import csv,json,re,sys,glob
from collections import Counter,defaultdict
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; D=S+'stallrun/'
src=open(S+'ret/basis.py').read().split("def cube")[0]      # 「쓴 시드」 훑기는 설계 때 쓴 코드를 그대로 쓴다
src=src.replace("used.add(next(filter(None,x)))","used.add(next(filter(None,x)))")
import os
if glob.glob(S+'stall/ret-*.txt'): sys.exit('ret 목록이 이미 있음 — 다시 만들지 않는다')
g={}; exec(src,g); used,strata=g['used'],g['strata']
forb=set(open(D+'forbidden-seeds.txt').read().split())
seeds=lambda t:{l.split(',')[2] for l in t.replace('\n',';').split(';') if l.count(',')==4}
s2=set().union(*(seeds(open(p).read()) for p in glob.glob(S+'stall/s2-*.txt')))
free={k:[x for x in v if x not in used and x not in forb and x not in s2] for k,v in strata.items()}
print('안 쓴 맵',{k:len(v) for k,v in sorted(free.items())},'합',sum(map(len,free.values())))
types=['Canyon','FullyOpen','ObstacleOpen','Outer','ThreeLane']; pick={}
for t in types:
    a,b=free[t+'-2'],free[t+'-4']; na=min(len(a),max(6,12-len(b))); nb=12-na; pick[t]=(a[:na],b[:nb]); print(f'{t}: 광산 2개 {na} · 4개 {nb}')
cell={x:(t,m) for t in types for m,v in zip('24',pick[t]) for x in v}
# 종류마다 광산 2 · 4 를 섞은 한 줄로 세운다. 묶음 b(0~5)는 종류마다 (2b, 2b+1) 번째 맵 = 10개
def mix(a,b):
    a,b=list(a),list(b); o=[]; na,nb=len(a),len(b)
    for i in range(12):
        k=round((i+1)*na/12)-round(i*na/12); o.append((a if k else b).pop(0))
    return o
row={t:mix(*pick[t]) for t in types}; maps=[x for t in types for x in row[t]]
HT=lambda s,f:f'Human,Transcendence,{s},2,3' if f else f'Transcendence,Human,{s},3,2'
HS=lambda s,f:f'Human,Spirit,{s},2,3' if f else f'Spirit,Human,{s},3,2'
core=[]
for b in range(6):
    L=[]
    for i,t in enumerate(types):
        for j in(0,1):
            s=row[t][2*b+j]; f=(i+j+b)%2==0          # 같은 종류 안에서 진영을 번갈아(6 · 6). 두 대진은 진영을 엇갈리게 둔다
            L+=[HT(s,f),HS(s,not f)]
    core.append(L)
# 교차: 종족 쌍 3 × 전략 짝 16 × 진영 2 = 96. 맵은 60개를 종류가 고르게 돌아가는 차례로 다시 쓴다(36개만 두 번)
rr=[row[t][i] for i in range(12) for t in types]
def mkcross(mul,off):
    o=[]; n=0
    for a in range(4):
        for b in range(4):
            for x,y in(('Human','Transcendence'),('Human','Spirit'),('Transcendence','Spirit')):
                for side in(0,1):
                    s=rr[(n*mul)%60 if n<60 else ((n-60)*mul+off)%60]; n+=1
                    o.append(f'{x},{y},{s},{a},{b}' if side==0 else f'{y},{x},{s},{b},{a}')
    return o
# 핵심과 똑같은 판(같은 맵 · 진영 · 전략)이 교차에 또 들어가지 않는 첫 배치를 고른다
allcore={x for L in core for x in L}; cross=next(q for m in(7,11,13,17,19,23) for o in range(60) for q in[mkcross(m,o)] if not set(q)&allcore and len(set(q))==96)
crossL=[cross[i::4] for i in range(4)]
# ── 1단계: 이미 쓴 맵. 핵심 두 대진 6 · 6 + 앞선 기록에서 버섯 · 느린 유닛 · 물결 정령이 나온 판 12. 승패 · 길이는 읽지 않는다 ──
cand=defaultdict(list); seen=set()
for f in [p for p in sorted(glob.glob(S+'**/*.jsonl',recursive=True)) if not re.search(r'/(m1|m2|up1|up2|Library)/',p)]:
    if 'units' in f: continue
    for l in open(f,encoding='utf-8-sig',errors='replace'):
        try: m=json.loads(l)
        except ValueError: continue
        if 'blueScenarioIndex' not in m or m.get('error') or m['blueRace']==m['redRace'] or m['mapSeed']<10000: continue
        k=f"{m['blueRace']},{m['redRace']},{m['mapSeed']},{m['blueScenarioIndex']},{m['redScenarioIndex']}"
        if k in seen or str(m['mapSeed']) in s2|forb: continue
        seen.add(k); T=set(m.get('producedByTypeBlue') or {})|set(m.get('producedByTypeRed') or {})
        for t in T: cand[t].append((k,T))
used1=[]; got=[]
def add(L):
    for x in L:
        if x not in got: got.append(x); return True
for t,k in(('TorrentSpirit',4),('MushroomBomber',3),('QuakeSpirit',3),('BoulderSpirit',1),('InfernoSpirit',1)):
    c=[x for x,T in sorted(cand[t],key=lambda z:(-len(z[1]&{'TorrentSpirit','MushroomBomber','QuakeSpirit','BoulderSpirit','InfernoSpirit','Tank','RhinoBreaker'}),z[0]))]
    for _ in range(k): add(c) or print('모자람',t)
old=[l for i in(1,2) for l in open(f'{S}stall/x3-ht-{i}.txt').read().split(';')][::4][:6]
x12=list(dict.fromkeys(l.split(',')[2] for i in(1,2) for l in open(f'{S}stall/x3-ht-{i}.txt').read().split(';')))
olds=[HS(s,i%2==0) for i,s in enumerate(x12[1::3][:6])]      # 정령 핵심 대진: 앞선 alt-hs 맵은 금지 시드라 이미 쓴 x3 맵을 쓴다
# 모자란 만큼은 이미 쓴 x3 맵에서 느린 유닛이 많은 정령 TowerElite 를 버섯이 나오는 초월 RegenHold · 인간 SiegeTech 와 붙인다
name={}
for f in glob.glob(S+'racerun/up1/Logs/*.jsonl')+glob.glob(D+'final/U-x3-ht-1.jsonl')+[p for p in glob.glob(S+'**/*.jsonl',recursive=True) if '/up' not in p and '/m' not in p.replace('/m1/','/m').replace('/m2/','/m')]:
    if 'units' in f: continue
    for l in open(f,encoding='utf-8-sig',errors='replace'):
        try: m=json.loads(l)
        except ValueError: continue
        if 'blueScenarioIndex' in m:
            for q in('blue','red'): name[m[q+'Scenario']]=(m[q+'Race'],m[q+'ScenarioIndex'])
print('전략 번호',name)
te,rh,sg=name['Spirit-TowerElite'][1],name['Trans-RegenHold'][1],name['Human-SiegeTech'][1]
xs=list(dict.fromkeys(l.split(',')[2] for i in(3,4) for l in open(f'{S}stall/x3-ht-{i}.txt').read().split(';')))
for i in range(12-len(got)):
    s=xs[i]; got.append([f'Spirit,Transcendence,{s},{te},{rh}',f'Transcendence,Spirit,{s},{rh},{te}',f'Spirit,Human,{s},{te},{sg}',f'Human,Spirit,{s},{sg},{te}'][i%4])
st1=old+olds+got
out={f'ret-core-{i+1}':L for i,L in enumerate(core)}|{f'ret-cross-{i+1}':L for i,L in enumerate(crossL)}|{'ret-s1-1':[x for i,x in enumerate(st1) if (i//6+i)%2==0],'ret-s1-2':[x for i,x in enumerate(st1) if (i//6+i)%2]}
for k,L in out.items(): open(f'{S}stall/{k}.txt','w').write(';'.join(L))
# ── 검사: 파일을 다시 읽어서 본다 ──
rd=lambda p:[l for f in sorted(glob.glob(f'{S}stall/{p}')) for l in open(f).read().split(';')]
C,X,A=rd('ret-core-*.txt'),rd('ret-cross-*.txt'),rd('ret-s1-*.txt'); sd=lambda L:[l.split(',')[2] for l in L]
print('핵심',len(C),'판 맵',len(set(sd(C))),'· 교차',len(X),'판 맵',len(set(sd(X))),'· 1단계',len(A),'판')
assert len(C)==len(set(C))==120 and len(X)==len(set(X))==96 and len(A)==len(set(A))==24 and not set(C)&set(X)
new=set(sd(C)); print('중복 판 0 · 금지 시드',len(new&forb),'· s2 예약',len(new&s2),'· 이미 쓴 시드',len(new&used)); assert not new&(forb|s2|used) and set(sd(X))<=new and len(new)==60
key=lambda l:tuple(l.split(',')[i] for i in(0,1,3,4))
print('핵심 대진 · 진영',dict(Counter(map(key,C)))); assert set(Counter(map(key,C)).values())=={30}
for h in('Transcendence','Spirit'):
    q=[l for l in C if h in l]; assert len(set(sd(q)))==60; print(h,'맵 종류 × 인간 진영',dict(sorted(Counter((cell[l.split(',')[2]][0],'Blue' if l.startswith('Human') else 'Red') for l in q).items())))
print('칸별 맵 수',dict(sorted(Counter(cell.values()).items())))
assert len(set(map(key,X)))==96; print('교차 맵 종류',dict(Counter(cell[s][0] for s in sd(X))),'· 맵마다 쓴 횟수',dict(Counter(Counter(sd(X)).values())))
for p in((0,'Human','Transcendence'),(0,'Human','Spirit'),(0,'Transcendence','Spirit')): print('교차',p[1:],dict(sorted(Counter(cell[l.split(',')[2]][0] for l in X if set(l.split(',')[:2])==set(p[1:])).items())))
print('1단계 맵이 모두 이미 쓴 맵인가',set(sd(A))<=used,'· 금지 · s2 겹침',len(set(sd(A))&(forb|s2)),'· 대진',dict(Counter(map(key,A)))); assert set(sd(A))<=used and not set(sd(A))&(forb|s2|new)

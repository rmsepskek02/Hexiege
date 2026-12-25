import sys,glob,os; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/forest_fix')
from load import *
T='/home/user/Hexiege/Assets/_Project/Docs/_Tasks/'
def rd(p):
    ms=[json.loads(l) for l in open(p+'.jsonl')]; us=[json.loads(l) for l in gzip.open(p+'-units.jsonl.gz','rt')]
    assert len(ms)==len(us)
    for m,u in zip(ms,us):
        assert m['mapSeed']==u['mapSeed']; yield m,u
def cube(t): q,r=t%11,t//11; return q,r-(q-(q&1))//2
def d(a,b):
    q1,r1=cube(a);q2,r2=cube(b);return (abs(q1-q2)+abs(r1-r2)+abs(q1+r1-q2-r2))//2
sets={}
R=T+'2026-12-24/11_10_balancing-race-paid-buildings-result/records/'
for f in sorted(glob.glob(R+'*.jsonl')):
    b=os.path.basename(f)[:-6]
    if b.split('-')[1]=='s2': sets.setdefault('12-24 '+b.split('-')[0],[]).append(f[:-6])
R=glob.glob(T+'2026-12-25/13_23*/analysis/records/')[0]
for f in sorted(glob.glob(R+'*.jsonl')):
    b=os.path.basename(f)[:-6]; sets.setdefault('13_23 '+b.split('-')[0],[]).append(f[:-6])
R=glob.glob(T+'2026-12-25/16_03*/analysis/records/')[0]
for f in sorted(glob.glob(R+'*.jsonl')):
    b=os.path.basename(f)[:-6]; sets.setdefault('16_03 '+b.split('-')[0],[]).append(f[:-6])
for name,ps in sets.items():
    G=[(m,u) for p in ps for m,u in rd(p) if 'Trans-ForestExpansion' in(m['blueScenario'],m['redScenario']) and 'Human-SiegeTech' in(m['blueScenario'],m['redScenario'])]
    if not G: continue
    win=0;c=defaultdict(list);ty=Counter();opty=Counter();f3=0;short=0;cw=Counter()
    for m,u in G:
        me='Blue' if m['blueRace']!='Human' else 'Red';op='Red' if me=='Blue' else 'Blue';s=me[0]; w=m['winner']==me; win+=w; short+=m['durationGameSec']<300
        dead={x[1]:x[0] for x in u['deaths']}; mine=sorted([x for x in u['units'] if x[1]==s],key=lambda x:x[4]); en=[x for x in u['units'] if x[1]!=s]
        f3+=all(x[0] in dead and dead[x[0]]<75 for x in mine[:3])
        for a,b in((60,180),(180,300)): c[a].append(sum(a<x[4]<=b for x in mine)); c['op',a].append(sum(a<x[4]<=b for x in en))
        for x in mine:
            if x[4]<=240: ty[x[2]]+=1
        for x in en:
            if x[4]<=240: opty[x[2]]+=1
        ca=[x for x in en if x[2]=='CannonCart'][0]; cd=dead.get(ca[0]); c['cartdead240'].append(bool(cd and cd<=240)); cw[(bool(cd and cd<=300),w)]+=1
        for t in(180,300):
            for x in m['samples']:
                if x['t']==t: c['hp',t].append(x['castleHp'+me]); c['ohp',t].append(x['castleHp'+op])
    n=len(G); print(f'== {name}: 승 {win}/{n} · 300초 미만 {short} · 중앙 {st.median(m["durationGameSec"] for m,_ in G):.0f}초 · 첫3기 75초 안 전멸 {f3} · 첫 수레 240초 안에 죽음 {sum(c["cartdead240"])}')
    print('   생산 60~180/180~300 내',round(st.mean(c[60]),2),round(st.mean(c[180]),2),'상대',round(st.mean(c['op',60]),2),round(st.mean(c['op',180]),2),'| 내 성 HP180/300',st.median(c['hp',180]),st.median(c['hp',300]),'상대 성',st.median(c['ohp',180]),st.median(c['ohp',300]))
    print('   240초까지 내',dict(ty),'상대',dict(opty),'| (수레 300초 안에 죽음,이김)',dict(cw))

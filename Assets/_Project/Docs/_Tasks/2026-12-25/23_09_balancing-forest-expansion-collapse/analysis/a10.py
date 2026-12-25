# 문서 담당이 더한 확인: 여우로 시작하는 기존 컨셉 RangedHarass 는 60초에 여우가 몇 기이고 첫 채굴소가 늦어지나.
# 앞 부분은 저장소의 12-24 11_10 기록, 뒤 부분은 저장소에 없는 전체 로그의 PAY 줄을 읽는다. 지금 AI(old) 상태이고 상대가 섞여 있다.
import json,gzip,glob,re,os,statistics as st
from collections import Counter,defaultdict
R='/home/user/Hexiege/Assets/_Project/Docs/_Tasks/2026-12-24/11_10_balancing-race-paid-buildings-result/records/'
c=Counter();opp=Counter()
for p in sorted(glob.glob(R+'*.jsonl')):
    if os.path.basename(p).startswith('b-') or not os.path.exists(p[:-6]+'-units.jsonl.gz'): continue
    for l,u in zip(open(p),gzip.open(p[:-6]+'-units.jsonl.gz','rt')):
        m=json.loads(l);u=json.loads(u)
        for s,o in(('blue','red'),('red','blue')):
            if m[s+'Scenario']=='Trans-RangedHarass': c[sum(x[1]==s[0].upper() and x[2]=='FoxMagician' and x[4]<=60 for x in u['units'])]+=1; opp[m[o+'Scenario']]+=1
print('RangedHarass 60초까지 나온 여우 수별 판',dict(c),'상대',dict(opp))
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/racerun/'
d=defaultdict(list)
for p in sorted(glob.glob(S+'*.log.gz')):
    if 'regression' in p or 'import' in p or '/b-' in p: continue
    cur=None
    for l in gzip.open(p,'rt',errors='replace'):
        m=re.search(r'\[Balancing\] Match \d+/\d+ \w+\(([\w-]+)\) vs \w+\(([\w-]+)\)',l)
        if m:
            cur={'Blue':[m[1],[]],'Red':[m[2],[]]}; continue
        if cur is None: continue
        m=re.search(r'PAY OK T=([\d.]+) Team=(\w+) Type=MiningPost',l)
        if m: cur[m[2]][1].append(float(m[1]))
        if '[Balancing] Done' in l:
            for n,t in cur.values():
                if n.startswith('Trans'): d[n].append(t)
            cur=None
for n,v in sorted(d.items()):
    f=sorted(t[0] if t else 9999 for t in v); s=sorted(t[1] if len(t)>1 else 9999 for t in v); q=lambda x:(x[len(x)//4],st.median(x),x[3*len(x)//4])
    print(n,'판',len(v),'첫 채굴소 q1/중앙/q3',q(f),'둘째',q(s))

import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/forest_fix')
from load import *
def cube(t): q,r=t%11,t//11; return q,r-(q-(q&1))//2
def d(a,b):
    q1,r1=cube(a);q2,r2=cube(b);return (abs(q1-q2)+abs(r1-r2)+abs(q1+r1-q2-r2))//2
def dist(v): c=Counter(min(6,x) for x in v); n=len(v); return f'n={n} '+' '.join(f'{k}:{c[k]/n*100:.0f}%' for k in sorted(c)) if n else '-'
for sc in('Trans-ForestExpansion','Trans-RegenHold','Spirit-Expansion'):
  for arm in('old','U'):
    early=dict(toOp=[],near=[],nt=Counter()); late=dict(toMy=[],toOp=[],near=[],nt=Counter(),friends=[]); siege=Counter(); firstsiege=[]; siegeN=[]; hits=[]; cartpos=[]
    G=[g for g in load(arm) if g['sc']==sc]
    for g in G:
        u=g['u']; c=g['me'][0]; cb,cr=u['castles']; my,op=(cb,cr) if c=='B' else (cr,cb)
        T={x[0]:x for x in u['units']}; S={t:dict((a,b) for a,b in l) for t,l in u['samples']}
        assert g['m']['mapSeed']==u['mapSeed']
        fs=None
        for t,p in sorted(S.items()):
            near=[k for k,v in p.items() if T[k][1]!=c and d(v,my)<=4]
            if near and fs is None: fs=t
            if t<=300 and near:
                for k in near: siege[T[k][2]]+=1
        firstsiege.append(fs if fs else 999)
        order=[x[0] for x in sorted(u['units'],key=lambda x:x[4]) if x[1]==c]
        for tt,k,tile in u['deaths']:
            if T[k][1]!=c: continue
            t=int(tt//2*2); p=S.get(t,{}); en=[(d(v,tile),T[j][2]) for j,v in p.items() if T[j][1]!=c]
            n=min(en) if en else (99,'없음'); 
            if order.index(k)<3 and tt<75: early['toOp'].append(d(tile,op)); early['near'].append(n[0]); early['nt'][n[1]]+=1
            elif 75<=tt<=300: 
                late['toMy'].append(d(tile,my)); late['near'].append(n[0]); late['nt'][n[1]]+=1; late['friends'].append(sum(T[j][1]==c for j in p)-1)
    print('=====',sc,arm); print(' 첫3기 죽은곳: 상대 성까지',dist(early['toOp']),'| 가장 가까운 적까지',dist(early['near']),dict(early['nt']))
    print(' 75~300초 죽은곳: 내 성까지',dist(late['toMy']),'| 가까운 적',dist(late['near']),dict(late['nt']),'| 옆에 산 아군',dist(late['friends']))
    print(' 내 성 4칸 안에 적이 처음 온 시각 중앙',st.median(firstsiege),'| 적 종류별 2초표본',dict(siege.most_common(5)))

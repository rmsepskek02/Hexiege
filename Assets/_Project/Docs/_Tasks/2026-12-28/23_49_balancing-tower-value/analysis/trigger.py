# 「밀림」을 더 일찍 알아챌 수 있나 + 모으는 때의 사정. 타워 행동 없는 42판(P0+C). 실행: python3 -I trigger.py
exec(open(__file__.replace('trigger.py','idle.py')).read().split("acc=defaultdict")[0])
import json
def cube(p): c,r=p%11,p//11; z=r-(c-(c&1))//2; return c,z,-c-z
def dist(a,b): return max(abs(x-y) for x,y in zip(cube(a),cube(b)))
def near(s,U,castle,me,R):
    e=a=0
    for i,p in s:
        if dist(p,castle)<=R:
            if U[i][1]==me: a+=1
            else: e+=1
    return e,a
def count(s,U,me):
    a=sum(U[i][1]==me for i,p in s); return len(s)-a,a
CON={'지금(6칸, 적 3 이상·아군보다 많음)':('n',6,3),'6칸 적 2 이상':('n',6,2),'8칸 적 2 이상':('n',8,2),'전장 전체 적이 2기 이상 많음':('g',0,2),'전장 2기 많고 8칸에 적 1':('gn',8,2)}
res={k:[] for k in CON}
for g in G:
    u=g['u']; U={x[0]:x for x in u['units']}; tl=hs.tilt(hs.state(g))
    for k,me in enumerate('BR'):
        castle=u['castles'][k]
        for n,(kind,R,m) in CON.items():
            on=None
            for t,s in u['samples']:
                if kind=='n': e,a=near(s,U,castle,me,R); ok=e>=m and e>a
                else:
                    e,a=count(s,U,me); ok=e-a>=m
                    if ok and kind=='gn': ok=near(s,U,castle,me,R)[0]>=1
                if ok: on=t; break
            res[n].append((on, tl[0] if tl and tl[1][0]==me else None, bool(tl and tl[1][0]!=me)))
for n,v in res.items():
    lose=[(o,t) for o,t,w in v if t is not None]; d=[o-t for o,t in lose if o is not None]
    other=[o for o,t,w in v if t is None]
    print(f"{n:28} 밀린 팀 {len(lose)}: 켜짐 {len(d)}, 기운 때 대비 중앙 {st.median(d):+.0f}초, 기움+10초 안 {100*sum(x<=10 for x in d)/len(lose):.0f}% | 안 밀린 팀 {len(other)} 중 켜짐 {sum(o is not None for o in other)} ({100*sum(o is not None for o in other)/len(other):.0f}%)")

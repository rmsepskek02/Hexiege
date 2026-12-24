# 건물 번호 복원: 번호는 성2·시작광산2 다음 지어진/업그레이드된 순서로 1씩 는다(BuildingData._nextId).
# 경기별 전체 번호 수 - 놓은 건물 수 = 성공한 업그레이드 수(정확). 위치는 타격 기록과 모순이 없도록 끼워 넣는다.
from lib import *
import itertools
RACE={**{k:'Human' for k in('Pistoleer','Assault','Sniper','LittleKnight','SpearMan','BattleAxe','Tank','CannonCart')},**{k:'Spirit' for k in C.US if k.endswith('Spirit')}}
def race(t): return RACE.get(t,'Transcendence')
def maxhp(t,r):
    f={'Human':'humanMaxHp','Spirit':'spiritMaxHp','Transcendence':'transcendenceMaxHp'}[r]; return int(C.BS[t][f])
def runs(setname):
    """run 전체를 읽어 경기별 기준 번호를 구한다."""
    out=[]
    for n in SETS[setname]:
        SETS['_t']=[n];G=load('_t')
        for g in G: g.set=setname
        if setname in('s2A','s1A'):
            G2=[]
            SETS['_t']=[n]
            for g in G:
                g2=Game(setname,g.j,g.u,g.e);G2.append(g2)
            G=G2
        bases=[]
        for g in G:
            rb={'B':g.j['blueRace'],'R':g.j['redRace']};c=defaultdict(set)
            for h in g.e['hit']:
                if not h[4] and h[6]+h[5]>5000 and h[1]: c['R' if race(h[1])==rb['B'] else 'B'].add(h[3])
            g.cast=c;bases.append(None)
        # Blue=첫 번호인지 확인
        both=[(min(g.cast['B']),min(g.cast['R'])) for g in G if g.cast['B'] and g.cast['R']]
        assert len({b-r for b,r in both})==1,set(b-r for b,r in both)
        d=both[0][1]-both[0][0]
        for g in G:
            if not(g.cast['B'] or g.cast['R']): g.base=None;continue
            if d==1: g.base=min(g.cast['B']) if g.cast['B'] else min(g.cast['R'])-1
            else: g.base=min(g.cast['R']) if g.cast['R'] else min(g.cast['B'])-1
        for a,b in zip(G,G[1:]+[None]):
            a.nup=(b.base-a.base-4-len(a.e['pay'])) if b and a.base is not None and b.base is not None else None
        out+=[g for g in G]
    return out
def solve(g):
    """각 업그레이드가 언제(어느 지불 뒤에) 일어났는지 추정. 반환 best=[(event list)]"""
    if g.base is None: return None
    kill=[h for h in g.e['hit'] if not h[4] and h[6]==0 and h[3] in(g.base,g.base+1)]
    allh=[h for h in g.e['hit']]
    g.off=(kill[-1][0]-g.T) if kill else (max(h[0] for h in allh)-g.T)
    ev=[(p[0],p[1],p[2]) for p in g.e['pay']]
    hits=defaultdict(list)
    for h in g.e['hit']:
        if not h[4] and h[3]>=g.base+4: hits[h[3]].append((h[0]-g.off,h[1],h[5]+h[6],h[6]))
    cand={}
    for c,x in g.s.items():
        L=[]
        for i,s in enumerate(x.steps):
            if s[0]!='Upgr': continue
            lo=max([x.when[j] for j in x.when if j<i and x.steps[j][0]=='Place'],default=0); hi=min([x.when[j] for j in x.when if j>i],default=g.T)
            L.append((i,s[1],lo,hi,i<=x.last))
        cand[c]=L
    best=None
    lbB=sum(q[4] for q in cand['B']);lbR=sum(q[4] for q in cand['R'])
    K=g.nup if g.nup is not None else lbB+lbR
    r={'B':g.j['blueRace'],'R':g.j['redRace']}
    sols=[]
    for kb in range(lbB,len(cand['B'])+1):
        kr=K-kb
        if kr<lbR or kr>len(cand['R']): continue
        items=[(c,)+q for c,k in(('B',kb),('R',kr)) for q in cand[c][:k]]
        slots=[[p for p in range(len(ev)+1) if (p==0 or ev[p-1][0]<=q[4]+.01) and (p==len(ev) or ev[p][0]>=q[3]-.01)] for q in items]
        if any(not s for s in slots): continue
        n=1
        for s in slots:n*=len(s)
        if n>40000: slots=[s if len(s)<=4 else s[:2]+s[-2:] for s in slots]
        for ch in itertools.product(*slots):
            # 같은 편 순서 유지
            ok=True;last={}
            for q,p in zip(items,ch):
                if last.get(q[0],-1)>p: ok=False;break
                last[q[0]]=p
            if not ok: continue
            seq=[]
            by=defaultdict(list)
            for q,p in zip(items,ch): by[p].append(q)
            for p in range(len(ev)+1):
                for q in by.get(p,[]): seq.append((max(q[3],ev[p-1][0] if p else 0),q[0],q[2]))
                if p<len(ev): seq.append(ev[p])
            bad=0
            for hid,hs in hits.items():
                k=hid-g.base-4
                if k>=len(seq): bad+=len(hs);continue
                t,c,ty=seq[k]
                for ht,at,before,after in hs:
                    if race(at)==r[c] or ht<t-1.5 or before>maxhp(ty,r[c]): bad+=1
            for a in g.e['act']:
                k=int(a['BuildingId'])-g.base-4
                if k>=len(seq) or seq[k][2] not in('FlightFacility','MagicBuilding') or seq[k][1]!=a['Team'][0]: bad+=1
            sols.append((bad,kb,seq))
    if not sols: return None
    m=min(s[0] for s in sols);S=[s for s in sols if s[0]==m];g.kbs={s[1] for s in S};g.bad=m;g.seq=S[0][2];g.kb=S[0][1];g.kr=K-g.kb;g.amb=len(S)
    # 생산 건물의 마지막 HP
    g.hits=hits
    return g
if __name__=='__main__':
    for s in('s2A','s2base','def'):
        R=runs(s);print(s,len(R),'업그레이드 수 음수:',sum((g.nup or 0)<0 for g in R))
        for pair in(HS,HT):
            G=[g for g in R if frozenset((g.j['blueScenario'],g.j['redScenario']))==pair]
            ok=[solve(g) for g in G];print(' ',set(pair),len(G),'풀림',sum(o is not None for o in ok),'모순0',sum(o is not None and o.bad==0 for o in ok),'편별 업글수 유일',sum(o is not None and len(o.kbs)==1 for o in ok))

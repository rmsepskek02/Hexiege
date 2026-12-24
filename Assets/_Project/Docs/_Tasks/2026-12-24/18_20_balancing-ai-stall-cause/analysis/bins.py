from lib import *
def table(G,name,label,sel=lambda x:True):
    X=[(g,g.by(name)) for g in G if sel(g.by(name))]
    print(f'\n### {label} {name}  n={len(X)} 승={sum(x.win for _,x in X)}')
    print('구간      n  생산수 생산골드 건물 채굴소(골드/개) | 끝시점 골드 산유닛수 산유닛가치 타일 성체력')
    for a in range(0,600,60):
        b=a+60; Y=[(g,x) for g,x in X if g.T>=b]
        if len(Y)<5: break
        pr=[[u for u in x.units if a<=u['t']<b] for g,x in Y]
        pay=[[p for p in x.pay if a<=p[0]<b] for g,x in Y]
        al=[[u for u in x.units if u['t']<=b and (u['dead'] is None or u['dead']>b)] for g,x in Y]
        s=[x.samp.get(b) for g,x in Y]; s=[q for q in s if q]
        print(f"{a:3d}-{b:3d} {len(Y):3d} {mean(map(len,pr)):6.2f} {mean(sum(UC[u['type']] for u in p) for p in pr):7.0f} {mean(sum(q[3] for q in p if q[2]!='MiningPost') for p in pay):5.0f} {mean(sum(q[3] for q in p if q[2]=='MiningPost') for p in pay):5.0f}/{mean(sum(q[2]=='MiningPost' for q in p) for p in pay):.2f} | {mean(q['gold'] for q in s):5.0f} {mean(map(len,al)):5.2f} {mean(sum(UC[u['type']] for u in p) for p in al):6.0f} {mean(q['tiles'] for q in s):5.1f} {mean(q['castleHp'] for q in s):7.0f}")
def totals(G,name,label):
    X=[(g,g.by(name)) for g in G]
    for lab,Y in(('전체',X),('승',[q for q in X if q[1].win]),('패',[q for q in X if not q[1].win])):
        if not Y: continue
        ug=mean(sum(UC[u['type']] for u in x.units) for g,x in Y); bg=mean(sum(p[3] for p in x.pay if p[2]!='MiningPost') for g,x in Y)
        mg=mean(sum(p[3] for p in x.pay if p[2]=='MiningPost') for g,x in Y); mn=mean(sum(p[2]=='MiningPost' for p in x.pay) for g,x in Y); up=mean(sum(q[2] for q in x.upg) for g,x in Y)
        fg=mean(g.j['finalGold'+('Blue' if x.c=='B' else 'Red')] for g,x in Y)
        inc=mean((sum(UC[u['type']] for u in x.units)+sum(p[3] for p in x.pay)+sum(q[2] for q in x.upg)+g.j['finalGold'+('Blue' if x.c=='B' else 'Red')]-400)/g.T for g,x in Y)
        print(f"{label:7s} {name:20s}{lab} n={len(Y):2d} 길이={mean(g.T for g,x in Y):4.0f} 유닛골드={ug:5.0f} 건물={bg:4.0f} 채굴소={mg:4.0f}({mn:.2f}개) 업글·연구(추정하한)={up:4.0f} 최종골드={fg:4.0f} 수입/초={inc:.2f} (=평균 가동 채굴소 {inc/3.5:.2f}개)")
if __name__=='__main__':
    for S1,pair,names in(('s2A',HS,('Spirit-Expansion','Human-SiegeTech')),('def',HS,('Spirit-Expansion','Human-SiegeTech')),('s2A',HT,('Trans-RegenHold','Human-MassRush')),('s2base',HT,('Trans-RegenHold','Human-MassRush')),('s1A',HT,('Trans-RegenHold','Human-MassRush')),('s1base',HT,('Trans-RegenHold','Human-MassRush')),('def',HT,('Trans-RegenHold','Human-MassRush'))):
        G=load(S1,pair)
        for n in names: table(G,n,S1)
        for n in names: totals(G,n,S1)

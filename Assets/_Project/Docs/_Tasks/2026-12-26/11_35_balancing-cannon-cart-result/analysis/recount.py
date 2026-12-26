# 판정기와 따로 짠 재집계 (판정기 함수를 쓰지 않는다). 사용: recount.py <final 폴더>
import json,gzip,re,sys,statistics as st
from collections import Counter,defaultdict
F=sys.argv[1]; N={'core':6,'guard':4,'ref':4}
def load(a,p):
    o=[]
    for i in range(1,N[p]+1):
        b=f'{F}/{a}-cart-{p}-{i}'; ms=[json.loads(l) for l in open(b+'.jsonl')]
        ev=defaultdict(list)
        for l in gzip.open(b+'.key.log.gz','rt',errors='replace'):
            m=re.search(r'\[Balancing\] (RETHIT|RETDEATH) (.*)',l)
            if m: f=dict(x.split('=',1) for x in m[2].split() if '=' in x); f['k']=m[1]; ev[f['Match']].append(f)
        o+=[(m,ev[m['matchKey']]) for m in ms]
    return o
D={a:{p:load(a,p) for p in N if not(a=='UC' and p=='ref')} for a in('U','UC')}
med=st.median
sc=lambda m,c:m[c+'Scenario']
win=lambda m,s:m['winner'] in('Blue','Red') and sc(m,m['winner'].lower())==s
def side(m,s): return 'Blue' if sc(m,'blue')==s else 'Red'
ST='Human-SiegeTech'
for a in D: print(a,{p:len(v) for p,v in D[a].items()},'끝난 이유',dict(Counter(m['endReason'] for v in D[a].values() for m,_ in v)),'error',sum(m['error'] is not None for v in D[a].values() for m,_ in v))
print('--- B2 첫 타격 → 죽음(처음 때린 수레가 죽인 유닛)')
for a in D:
    r=defaultdict(list);h=defaultdict(Counter)
    for m,ev in D[a]['core']:
        first={};n=Counter()
        for f in ev:
            k=(f['Team'],f['Unit'])
            if f['k']=='RETHIT':
                if f['FoeType']=='CannonCart': first.setdefault(k,(float(f['T']),f['Foe'],f['Type']))
                else: first.setdefault(k,None)
            else:
                x=first.get(k); foe=f.get('Foe') or f.get('By') or f.get('Killer')
                if x and foe==x[1]: r[x[2]].append(float(f['T'])-x[0])
    print(a,{k:(len(v),round(med(v),2)) for k,v in r.items() if k in('RabbitTrickster','TideSpirit')})
print('--- 핵심')
for foe in('Trans-ForestExpansion','Spirit-Expansion'):
    q={a:{m['mapSeed']:m for m,_ in D[a]['core'] if foe in(sc(m,'blue'),sc(m,'red'))} for a in D}
    assert set(q['U'])==set(q['UC']) and len(q['U'])==60,(foe,len(q['U']))
    a1=[k for k in q['U'] if q['U'][k]['durationGameSec']<300<=q['UC'][k]['durationGameSec']]; b1=[k for k in q['U'] if q['UC'][k]['durationGameSec']<300<=q['U'][k]['durationGameSec']]
    df=[q['UC'][k]['durationGameSec']-q['U'][k]['durationGameSec'] for k in q['U']]
    print(foe,'순감소',len(a1)-len(b1),f'({len(a1)}-{len(b1)})','길이차 중앙',round(med(df),2),'사분위',[round(x,1) for x in st.quantiles(df,n=4)],'길어짐/짧아짐',sum(x>0 for x in df),sum(x<0 for x in df))
    for a in q:
        L=[m['durationGameSec'] for m in q[a].values()]; V=list(q[a].values())
        print('  ',a,'<300',sum(x<300 for x in L),'>=600',sum(x>=600 for x in L),'중앙',round(med(L),1),'약한쪽 승',sum(win(m,foe) for m in V),'인간 승',sum(win(m,ST) for m in V),'인간 성체력 중앙',med([m['castleHp'+side(m,ST)] for m in V]),'수레 잡힌 판',sum(m['diedByType'+side(m,ST)].get('CannonCart',0)>0 for m in V),'수레 생산',sum(m['producedByType'+side(m,ST)].get('CannonCart',0) for m in V))
print('--- 지킴')
for a in D:
    V=[m for m,_ in D[a]['guard']]; L=[m['durationGameSec'] for m in V]; n=len(V)
    print(a,n,'SiegeTech 승',sum(win(m,ST) for m in V),'강제',sum(m['endReason'].startswith('Forced') for m in V),'>=600',sum(x>=600 for x in L),'<300',sum(x<300 for x in L),'중앙',round(med(L),1))
    w=Counter();c=Counter()
    for m in V: o=sc(m,'red' if side(m,ST)=='Blue' else 'blue');c[o]+=1;w[o]+=win(m,ST)
    print('   상대별 인간 승',{k:f'{w[k]}/{c[k]}' for k in sorted(c)})
g={a:{(m['mapSeed'],m['blueScenario'],m['redScenario']):m for m,_ in D[a]['guard']} for a in D}
df=[g['UC'][k]['durationGameSec']-g['U'][k]['durationGameSec'] for k in g['U']]; print('지킴 길이차 중앙',round(med(df),2),'승패 바뀐 짝',Counter((win(g['U'][k],ST),win(g['UC'][k],ST)) for k in g['U']))

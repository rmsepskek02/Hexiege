# 공통 함수. 교차 96칸 무게(판정기 analyze_cart.cells 와 같은 방식)를 여기서 다시 만든다.
import pickle,statistics as st
from collections import Counter,defaultdict
from load import dist,cube
D=pickle.load(open('D.pkl','rb'))
SG='Human-SiegeTech'
def scen(g,side): return g['m'][side.lower()+'Scenario']
def race(g,side): return g['m'][side.lower()+'Race']
def wside(g): return g['m']['winner'] if g['m']['winner'] in('Blue','Red') else None
def dur(g): return g['m']['durationGameSec']
def forced(g): return g['m']['endReason'].startswith('Forced')
def cells(arm='UC'):
    """[(g, 무게)] 96칸. arm=UC: 참고 80(U) + UC 의 SiegeTech 대진 / arm=U: 참고 80 + U 의 SiegeTech 대진"""
    out=[(g,1.0) for g in D['Uref']]
    by=defaultdict(list)
    for g in D[('UC' if arm=='UC' else 'U')+'core']+D[('UC' if arm=='UC' else 'U')+'guard']:
        by[(scen(g,'Blue'),scen(g,'Red'))].append(g)
    assert len(by)==16,len(by)
    for k,v in by.items():
        out+= [(g,1.0/len(v)) for g in v]
    return out
def wmed(X):
    X=sorted(X);tot=sum(w for _,w in X);c=0
    for i,(x,w) in enumerate(X):
        c+=w
        if c>tot/2+1e-9: return x
        if abs(c-tot/2)<=1e-9: return (x+X[i+1][0])/2
def goals(C):
    tot=sum(w for _,w in C)
    f=lambda p:100*sum(w for g,w in C if p(g))/tot
    o={'<300':f(lambda g:dur(g)<300),'300-600':f(lambda g:300<=dur(g)<600),'>=600':f(lambda g:dur(g)>=600),'forced':f(forced),'median':wmed([(dur(g),w) for g,w in C])}
    for r in('Human','Spirit','Transcendence'):
        n=w_=0
        for g,w in C:
            for s in('Blue','Red'):
                if race(g,s)==r and g['m']['blueRace']!=g['m']['redRace']:
                    n+=w
                    if wside(g)==s: w_+=w
        o[r]=100*w_/n if n else None
    return o
def fmt(o): return ' '.join(f'{k}={v:.1f}' for k,v in o.items())

# 메인 세션 확인: 타워가 거의 쏘지 않으면(UN) 전체 목표가 어디까지 움직이나. 96칸 무게.
# TowerElite 없는 80칸 = 수레 시험 기록(UC 핵심 · 지킴 + U 참고), TowerElite 16칸 = 이번 타워 시험의 한 팔 128판
# 세는 법(cells · stat)은 지금 목표 거리를 센 now.py 와 똑같다
import json,glob,statistics as st
from collections import defaultdict
F='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/final/'
R=lambda p:[json.loads(l) for f in sorted(glob.glob(F+p)) if 'units' not in f for l in open(f)]
def cells(ms):
    c=defaultdict(list)
    for m in ms: c[m['blueScenario'],m['redScenario']].append(m)
    return c
def wmed(c):
    v=sorted((m['durationGameSec'],1/len(x)) for x in c.values() for m in x); s=0;t=len(c)/2
    for a,w in v:
        s+=w
        if s>=t: return a
def stat(c):
    g=lambda f:100*st.mean(st.mean(f(m) for m in x) for x in c.values())
    L=lambda m:m['durationGameSec']; r={'5분 미만':g(lambda m:L(m)<300),'5~10분':g(lambda m:300<=L(m)<600),'10분 이상':g(lambda m:L(m)>=600),'강제':g(lambda m:m['endReason'].startswith('Forced')),'중앙(초)':wmed(c)}
    for race in('Human','Spirit','Transcendence'):
        w=[]
        for x in c.values():
            for s in('Blue','Red'):
                if x[0][s.lower()+'Race']==race: w.append(st.mean(m['winner']==s for m in x))
        r[race]=100*st.mean(w)
    return r
T=lambda m:any('TowerElite' in m[k] for k in('blueScenario','redScenario'))
B=[m for m in R('UC-cart-core-*.jsonl')+R('UC-cart-guard-*.jsonl')+R('U-cart-ref-*.jsonl') if not T(m)]
print('TowerElite 없는 판',len(B),'칸',len(cells(B)))
for a in('UC','UT','UN'):
    N=R(f'{a}-tower-s1-*.jsonl'); assert len(N)==128 and all(map(T,N)); c=cells(B+N); assert len(c)==96
    print(a,'128판:',' · '.join(f'{k} {v:.1f}' for k,v in stat(c).items()))

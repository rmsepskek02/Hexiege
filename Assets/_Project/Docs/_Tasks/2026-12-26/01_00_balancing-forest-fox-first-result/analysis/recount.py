# 메인 세션이 판정기와 따로 짠 재집계 + 원인 살펴보기
import json,gzip,statistics as st
from collections import Counter,defaultdict
F='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/final/'
def cube(t): q,r=t%11,t//11; return q,r-(q-(q&1))//2
def d(a,b):
    q1,r1=cube(a);q2,r2=cube(b);return (abs(q1-q2)+abs(r1-r2)+abs(q1+r1-q2-r2))//2
def load(arm):
    for i in range(1,5):
        p=f'{F}{arm}-x3-ht-{i}'; ms=[json.loads(l) for l in open(p+'.jsonl')]; us=[json.loads(l) for l in open(p+'-units.jsonl')]
        ev=defaultdict(list)
        for l in gzip.open(p+'.key.log.gz','rt'):
            if '[Balancing] ' in l and 'Match=' in l:
                k=l.split('[Balancing] ')[1].split()[0]; f=dict(x.split('=',1) for x in l.split() if '=' in x); f['k']=k; ev[f['Match']].append(f)
        assert len(ms)==len(us)==20
        for m,u in zip(ms,us):
            assert m['mapSeed']==u['mapSeed']; me='Red' if m['blueRace']=='Human' else 'Blue'; yield m,u,ev[u['matchKey']],me,('Blue' if me=='Red' else 'Red')
med=lambda v: round(st.median(v)) if v else None
for arm in('U','UX'):
    G=list(load(arm)); w=sum(m['winner']==me for m,_,_,me,_ in G); L=[m['durationGameSec'] for m,*_ in G]; cart=0;c=defaultdict(list); wc=Counter(); siege=Counter(); lost=defaultdict(list); n60=Counter(); why=Counter(); opdead=[];medead=[]
    for m,u,ev,me,op in G:
        dead={x[1]:x[0] for x in u['deaths']}; s=me[0]; my=u['castles'][0 if s=='B' else 1]; T={x[0]:x for x in u['units']}
        c0=min((x for x in u['units'] if x[2]=='CannonCart'),key=lambda x:x[4]); cd=dead.get(c0[0]); ok=cd is not None and cd<=240; cart+=ok; win=m['winner']==me; wc[(ok,win)]+=1
        n60[sum(x[1]==s and x[2]=='FoxMagician' and x[4]<=60 for x in u['units'])]+=1
        opdead.append(sum(T[k][1]!=s for k in dead)); medead.append(sum(T[k][1]==s for k in dead))
        for x in m['samples']:
            if x['t'] in(120,180,240,300): c['성',x['t']].append(x['castleHp'+me]); c['상대성',x['t']].append(x['castleHp'+op])
        near=None
        for t,l in u['samples']:
            e=[T[k][2] for k,p in l if T[k][1]!=s and d(p,my)<=4]
            if e and near is None: near=t
            if t<=300:
                for x in e: siege[x]+=1
        c['near'].append(near or 999)
        for t in(120,180,240):
            c['상대생존',t].append(sum(x[1]!=s and x[4]<=t<dead.get(x[0],1e9) for x in u['units'])); c['내생존',t].append(sum(x[1]==s and x[4]<=t<dead.get(x[0],1e9) for x in u['units']))
        ls=[float(f['T']) for f in ev if f['k']=='LOST' and f['Team']==me]
        if ls: lost['첫 건물'].append(ls[0])
        for f in ev:
            if f['k']=='LOST' and f['Team']==me: why[f['Type']]+=1
    print(f'== {arm}: 승 {w}/{len(G)} · <300 {sum(x<300 for x in L)} · 300~600 {sum(300<=x<600 for x in L)} · >=600 {sum(x>=600 for x in L)} · 중앙 {st.median(L):.1f} · 첫수레 240내 {cart} · 60초 여우 {dict(n60)}')
    print('   (수레 잡음,이김)',dict(wc),'잃은 유닛 내/상대 평균',round(st.mean(medead),1),round(st.mean(opdead),1)); print('   ',{f'{k[0]}{k[1]}':(med(v) if '성' in k[0] else round(st.mean(v),2)) for k,v in c.items() if k!='near'},'적 도착',med(c['near']))
    print('    내 성 4칸 안 적 표본',dict(siege),'첫 건물 잃은 시각',med(lost['첫 건물']),len(lost['첫 건물']),dict(why))
    print('    이긴 판 길이',[round(m['durationGameSec']) for m,_,_,me,_ in G if m['winner']==me],'진 판 중 <300',sum(m['winner']!=me and m['durationGameSec']<300 for m,_,_,me,_ in G))

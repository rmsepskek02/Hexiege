from lib import *; import statistics as st
G=load(); pickle.dump(G,open('g.pkl','wb'))
print(len(G),'시작 채굴소 확인: 60초 채굴소',Counter(d['Mines'] for g in G.values() for d in g['alive'] if d['T']==60))
print('LOST 줄 예',next(g['blost'][:3] for g in G.values() if g['blost']))
# 원래 채굴소(Built 없이 Lost)
dist0=[];
for g in G.values():
    for t,v in g['lostiv'].items():
        for b,l,i in v:
            if b==0: dist0.append(dist(i,g['castle'][t]))
print('시작 채굴소가 부서진 수',len(dist0),'성에서 거리',Counter(dist0))
dm=Counter(dist(d['Tile'],g['castle'][d['Team']]) for g in G.values() for d in g['mine'] if d['What']=='Built'); print('지은 채굴소 거리',sorted(dm.items()))
# 수입 줄과 구간 셈이 맞는지: 처음 3분 채굴소 시간
for lab,sel in(('5분 미만',lambda g:g['dur']<300),('5분 이상',lambda g:g['dur']>=300)):
    X=[g for g in G.values() if sel(g) and g['l']]
    print('==',lab,len(X))
    for who in('w','l'):
        f=[];c=[];nl=[];h=[]
        for g in X:
            v=[x for x in g['lostiv'][g[who]] if x[1]<=180]; nl.append(len(v)); f.append(min([x[1] for x in v],default=None)); h.append(any(x[0]==0 for x in v))
        ff=sorted(x for x in f if x); print(who,'3분 안에 채굴소를 잃은 팀',len(ff),'/',len(X),'첫 상실 중앙',ff and st.median(ff),'잃은 수 평균',round(st.mean(nl),2),'시작 채굴소를 잃음',sum(h))
    # 순서: 기움 vs 진 팀의 첫 상실
    o=Counter();gap=[]
    for g in X:
        v=[x[1] for x in g['lostiv'][g['l']]]; fl=min(v,default=None); t=g['tilt'] if g['tilt'] and g['tilt'][1]==g['l'] else None
        o['상실 없음' if fl is None else '진 팀이 처음 밀린 적 없음' if not t else '기운 뒤 잃음' if fl>=t[0] else '기울기 전에 잃음']+=1
        if fl and t: gap.append(fl-t[0])
    print('순서',dict(o),'첫 상실 − 기움(초) 사분위',[round(x) for x in st.quantiles(gap,n=4)], '기움 시각 중앙',st.median(g['tilt'][0] for g in X if g['tilt']))

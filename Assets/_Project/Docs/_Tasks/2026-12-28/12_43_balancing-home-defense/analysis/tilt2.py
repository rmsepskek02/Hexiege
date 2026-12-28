# 기운 뒤 채굴소 · 생산 건물 · 전략 · 부대 크기. 실행: python3 tilt2.py
exec(open(__file__.replace('tilt2','tilt')).read().split('res={}')[0])
for arms in('B','C','D','BCD'):
    gs=[g for a in arms for g in G[a]]; R=defaultdict(list); lose=Counter(); tot=Counter(); attn=defaultdict(list)
    for g in gs:
        tl=tilt(g)
        m=g['m']
        for c in 'BR': tot[m[T[c].lower()+'Scenario']]+=1
        if not tl: continue
        t,L=tl; W=O[L]; lose[m[T[L].lower()+'Scenario']]+=1
        for dt in(0,60,120,180):
            for c,n in((L,'짐'),(W,'이김')):
                if t+dt+60<m['durationGameSec']:
                    v=at(g,'Alive',t+dt+59,c,'Mines'); b=at(g,'Alive',t+dt+59,c,'Barracks')
                    if v is not None: R[f'채굴소 기움+{dt} {n}'].append(v); R[f'생산건물 기움+{dt} {n}'].append(b)
        for c,n in((L,'짐'),(W,'이김')):
            R['경기 전체 부서진 건물 '+n].append(m['buildingsDied'+T[c]])
            last=[d for d in g['F']['Alive'] if d['Team']==T[c]]
            if last: R['마지막 표본 타워 '+n].append(max(last,key=lambda d:d['T'])['Towers'])
    print('==',arms,len(gs))
    for k,v in R.items(): print(' ',k,'평균',mean(v),f'n={len(v)}')
    if arms=='BCD':
        for s in sorted(tot): print('  밀린 비율',s,f'{lose[s]}/{tot[s]}')

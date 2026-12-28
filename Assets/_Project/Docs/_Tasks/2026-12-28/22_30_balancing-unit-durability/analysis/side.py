# 몇 대에 죽나 · 반올림 · 타워 · 스킬 · 회복. 실행: python3 side.py
import math,statistics as st
exec(open('lane.py').read().split('# 실제 경기의')[0])
RACE=lambda n:'정령' if n.endswith('Spirit') else ('초월' if n in('BearGuard','FoxMagician','LionKnight','RhinoBreaker','EagleArcher','RabbitTrickster','MushroomBomber','BloomFairy') else '인간')
T1=['Pistoleer','LittleKnight','EmberSpirit','TideSpirit','DustSpirit','RabbitTrickster','FoxMagician']
hits=lambda hp,a:math.ceil(hp/a-1e-9)
for k in(1.25,1.5,2,2.5):
    # 공격자 x 방어자 모든 짝에서 「몇 대」가 정확히 k배와 다른 정도
    R={}
    for an,a in US.items():
        if not a['atk']: continue
        for dn,d in US.items():
            r=hits(d['hp']*k,a['atk'])/hits(d['hp'],a['atk'])/k
            R.setdefault((RACE(an),RACE(dn)),[]).append(r)
    ra={x:round(st.mean(v for(a,d),l in R.items() if d==x for v in l),3) for x in('인간','정령','초월')}
    allv=[v for l in R.values() for v in l]
    print(f'x{k}: 「몇 대에 죽나」 ÷ k 평균(맞는 종족별) {ra} | 0.8 ~ 1.2 밖인 짝 {100*st.mean(abs(v-1)>0.2 for v in allv):.0f}%')
print('\n1단계끼리 1대1 (초 = 몇 대 ÷ 타격 빈도) 지금 → x1.5 → x2 : 방어자 기준 중앙')
for d in T1:
    o=[]
    for k in(1,1.5,2):
        v=[(hits(US[d]['hp']*k,US[a]['atk']),hits(US[d]['hp']*k,US[a]['atk'])*US[a]['cd']/US[a]['n']) for a in T1]
        o.append(f"{st.median(x for x,_ in v):.0f}대 {st.median(y for _,y in v):.0f}초")
    print(' ',d,' → '.join(o))
big={}
for k in(1,1.25,1.5,2,2.5):
    v=[hits(d['hp']*k,a['atk'])*a['cd']/a['n'] for a in US.values() if a['atk'] for d in US.values()]
    big[k]=(round(st.median(v)),round(sorted(v)[int(len(v)*.9)]),round(max(v)))
print('모든 짝 1대1 죽이는 초 (중앙, 상위 10%, 최대):',big)
print('\n타워(210 · 5초)가 죽이는 데 드는 발수')
for d in T1+['SpearMan','BattleAxe','Tank','QuakeSpirit']: print(' ',d,[hits(US[d]['hp']*k,210) for k in(1,1.5,2)])
print('\n범위 피해 150(폭탄 · 운석)이 체력에서 차지하는 몫, 1단계 중앙:',[f"{100*st.median(min(1,150/(US[d]['hp']*k)) for d in T1):.0f}%" for k in(1,1.25,1.5,2)])
print('지속 피해 40/초 x 4초 = 160, 1단계 중앙 몫:',[f"{100*st.median(min(1,160/(US[d]['hp']*k)) for d in T1):.0f}%" for k in(1,1.5,2)])

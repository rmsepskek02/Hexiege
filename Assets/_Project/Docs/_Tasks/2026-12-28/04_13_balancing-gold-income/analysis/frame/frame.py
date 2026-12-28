# 전체 틀 확인: 생산 시간을 그대로(또는 짧게) 두고 수입·유닛 값만으로 「광산 1개 = 생산 건물 1채」를 맞추면? (추정 모형)
import sys; sys.path.insert(0,'.')
import model
from model import *
rec=model.mines
g=lambda a,b:(lambda t:a+(b-a)*min(max((t-60)/540,0),1))
C=[('지금 3.5',{}),('10, 시간x2(철회)',dict(v=10,kT=2)),('10 시간·값 그대로',dict(v=10)),('15 그대로',dict(v=15)),('10, 값x0.65',dict(v=10,kc=.65)),('8, 값x0.65',dict(v=8,kc=.65)),('7, 값x0.65',dict(v=7,kc=.65)),('10, 값x0.8',dict(v=10,kc=.8)),('12, 값x0.8',dict(v=12,kc=.8))]
for nm,mf in(('채굴소 적음 1→1.5',g(1,1.5)),('채굴소 보통 1.2→2.1(기록)',rec),('채굴소 많음 1.2→3',g(1.2,3)),('채굴소 아주 많음 1.5→4',g(1.5,4))):
  model.mines=mf; print('==',nm,'| 건물/분당/생존, 인구상한 없이 52')
  for n,kw in C:
    out=[]
    for e in({},dict(flatlife=70)):
      h=run(mode='more',**kw,**e); out.append(' · '.join(f"{w['nl']:.0f}/{w['pr']:.0f}/{w['alive']:.0f}" for w in(win(h,t,60) for t in(90,240,420,600))))
    print(f'{n:<18}',' | 생존70초 '.join(out))

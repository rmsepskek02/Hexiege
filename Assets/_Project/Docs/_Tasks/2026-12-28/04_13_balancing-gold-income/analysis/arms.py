# [철회된 안의 근거] 채굴 10만 · 생산 시간 2배 · 시간에 따라 오르는 수입을 견준 앞 원고의 계산이다. 지금 계산은 frame/ 에 있다(2026-12-28).
from model import *
ARMS=[('지금 3.5',{}),('폐기: 채굴10만',dict(v=10)),('채굴10·시간x2',dict(v=10,kT=2)),('채굴8·시간x2',dict(v=8,kT=2)),('채굴12·시간x2',dict(v=12,kT=2)),('채굴10·시간x2.5',dict(v=10,kT=2.5)),('채굴10·시간x1.5',dict(v=10,kT=1.5)),('채굴7·시간x2·값x0.75',dict(v=7,kT=2,kc=.75)),('채굴7·시간x2',dict(v=7,kT=2)),
      ('원래값(시작400)',dict(v=10,kT=.67,kc=.42)),('원래값(시작5000)',dict(v=10,kT=.67,kc=.42,start=5000))]
TS=(60,180,300,420,600,720)
for mode,nm in(('ai','AI 건설 순서(생산 줄 2~3)'),('more','골드가 남으면 더 짓는 경우(최대 5채)')):
    print('=====',nm,'| 칸: 건물수 / 분당생산 / 생존유닛 / 보유골드')
    print(f"{'팔':<22}"+''.join(f'{t//60:>2}분'+' '*17 for t in TS))
    for n,kw in ARMS:
        h=run(mode=mode,**kw)
        print(f'{n:<22}'+' '.join(f"{w['nl']:.1f}/{w['pr']:4.1f}/{w['alive']:4.1f}/{w['gold']:5.0f}" for w in(win(h,t,60) for t in TS)))
print('\n===== 건물 수를 고정(분당 생산, 6~8분 평균) 1·2·3·4·5채')
for n,kw in ARMS[:-1]:
    r=[win(run(fixed=k,**kw),480) for k in(1,2,3,4,5)]
    print(f'{n:<22} 분당 '+' '.join(f"{w['pr']:5.1f}" for w in r)+'  | 생존 '+' '.join(f"{w['alive']:5.1f}" for w in r))
print('\n===== 생존 시간 폭(x0.6 짧음 / 기록 / x1.5 김), 더 짓는 경우, 생존 유닛 3·7·10분')
for n,kw in ARMS:
    print(f'{n:<22} '+' | '.join(f"{t//60}분 "+'/'.join(f"{run(mode='more',lk=k,**kw)[t]['alive']:.0f}" for k in(.6,1,1.5)) for t in(180,420,600)))
print('\n===== 광산 적음(x0.75) / 많음(x1.3), 더 짓는 경우: 7분 건물수·분당·생존')
for n,kw in ARMS[:9]:
    print(f'{n:<22}',' · '.join(f"{w['nl']:.1f}/{w['pr']:.1f}/{w['alive']:.0f}" for w in(win(run(mode='more',mk=k,**kw),420,60) for k in(.75,1.3))))

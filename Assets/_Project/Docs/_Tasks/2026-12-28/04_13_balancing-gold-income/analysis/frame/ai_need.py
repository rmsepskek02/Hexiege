# AI 건설 순서(생산 줄 2~3) 그대로일 때 광산 수별로 돈이 남는가, 생산이 얼마나 주는가. 추정.
exec(open('frame_calc.py').read().split('TS=')[0])
for f in(0.7,0.95):
    print('광산 지킴',f,'| 광산수: 분당생산 AI순서/더짓기 (7분, 10분) · 10분 남는 골드 AI순서')
    for n in range(1,7):
        model.mines=mf(n,f); a=run(v=10,kc=.65,mode='ai'); b=run(v=10,kc=.65,mode='more')
        print(f' 광산{n}:',' '.join(f"{win(a,t,60)['pr']:.0f}/{win(b,t,60)['pr']:.0f}" for t in(420,600)),round(a[600]['gold']))

# Q8. 후보 수치를 모형에 넣는다
import sys,statistics as st,math
sys.argv=[sys.argv[0],sys.argv[1]]
from model import *
import q6lib
DPS={'RabbitTrickster':32.5,'TideSpirit':23,'EmberSpirit':27,'StreamSpirit':51,'DustSpirit':20,'BoulderSpirit':20,'MushroomBomber':23,'FoxMagician':26,'EagleArcher':42}
CAND=[('현재',186,4,620),('A 공격166',166,4,620),('B 공격150',150,4,620),('C 공격124',124,4,620),('D 공격110',110,4,620),('E 공격93',93,4,620),('F 체력440',186,4,440),('G 공격124+체력500',124,4,500),('H 주기6(186)',186,6,620)]
def hrate(g):
    h='blue' if g['m']['blueRace']=='Human' else 'red';H=h.title()
    D=24000-g['m']['castleHp'+H];sm=g['m']['samples'];T=g['T']
    old=next((s for s in reversed(sm) if s['t']<=T-90),sm[0])
    return D,max(0,(old['castleHp'+H]-g['m']['castleHp'+H])/(T-old['t']))
base={}
for w in('Transcendence','Spirit'):
    X=core(w);print(f'== {w} 핵심 60판 (기록: 300초 미만 {sum(g["T"]<300 for g in X)}, 중앙 {st.median(g["T"] for g in X):.0f}초)')
    basecart=sum(q6lib.dead(g,186,620) for g in X)
    for name,a,c,hp in CAND:
        f=(a/186)*(4/c);T=[];ex=[];kills=0;kills0=0;flip=0;flipU=0;cartd=0
        for g in X:
            s0=serve(g,186,4);s1=serve(g,a,c);extra=0;extradmg=0
            for (_,v,k0,d0),(_,_,k1,d1) in zip(s0,s1):
                de=max(0,min(d1,g['T'])-min(d0,g['T']));ex.append(max(0,d1-d0));extradmg+=max(0,d1-d0)*DPS.get(v['type'],25)
                kills0+=d0<=g['T']+2;kills+=d1<=g['T']+2
            won=g['m'][g['m']['winner'].lower()+'Race']=='Human' and g['m']['endReason']=='CastleDestroyed'
            tn=g['T']+(castle(g,f,atk=a,cyc=c)[0]-castle(g,1)[0]) if won else g['T']
            tn=min(720,max(tn,g['T']));T.append(tn)
            D,r=hrate(g);dt=tn-g['T']
            if won:
                flip+= D+r*dt>=24000
                flipU+= D+r*dt+extradmg>=24000
            cartd+=q6lib.dead(g,a,hp)
        cd=sum((next(u for u in g['units'].values() if u['type']=='CannonCart')['dead'] is not None) for g in X)+cartd-basecart
        print(f'  {name:18s} 처치당 늘어난 생존 중앙 {st.median(ex) if ex else 0:4.1f}초 · 기록 시간 안 수레 처치 {kills0}→{kills} · 인간 성 함락 시각 중앙 {st.median(T):.0f} · 300초 미만 {sum(t<300 for t in T)} · 300~600 {sum(300<=t<600 for t in T)} · 600↑ {sum(t>=600 for t in T)} · 수레 잡힌 판(추정) {cd} · 늘어난 시간에 인간 성까지 깨질 판 {flip} (유닛 생존분 전부 성에 넣은 상한 {flipU})')

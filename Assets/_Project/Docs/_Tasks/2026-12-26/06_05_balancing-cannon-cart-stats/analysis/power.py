# Q10. (가) 건물 2배만 낮추는 안(코드) (나) 생산 시간 지연의 단순 이동 (다) 두 팔의 판 어긋남과 검정력
import sys,pickle,statistics as st,math,random
sys.argv=[sys.argv[0],sys.argv[1]]
from model import *
UR=pickle.load(open(sys.argv[1]+'/UR.pkl','rb'))
def won(g): return g['m'][g['m']['winner'].lower()+'Race']=='Human' and g['m']['endReason']=='CastleDestroyed'
for w in('Transcendence','Spirit'):
    X=core(w)
    for lab,f in(('건물 2배→1.33배',124/186),('건물 2배→1.5배',0.75)):
        for o in(1,1.5,2):
            T=[min(720,max(g['T'],g['T']+castle(g,f,others=o)[0]-castle(g,1,others=o)[0])) if won(g) else g['T'] for g in X]
            print(w,lab,f'그 밖×{o}: 300초 미만 {sum(t<300 for t in T)} 중앙 {st.median(T):.0f}')
    for d in(15,30): print(w,f'수레가 {d}초 늦게 나온 만큼 함락이 그대로 밀린다고만 본 300초 미만: {sum(g["T"]+(d if won(g) else 0)<300 for g in X)}')
    R={g['m']['specLine']:g for g in UR if g['kind']=='core' and w in(g['m']['blueRace'],g['m']['redRace'])}
    a=b=c=0;diff=[]
    for g in X:
        h=R[g['m']['specLine']];p=g['T']<300;q=h['T']<300
        a+=p and not q;b+=q and not p;c+=g['m']['winner']!=h['m']['winner'];diff.append(h['T']-g['T'])
    print(w,f'U 대 UR(변화가 작았던 비교): 300초 미만이 U만 {a}, UR만 {b}, 승자 다름 {c}/60, 길이 차 중앙 {st.median(diff):+.1f} 사분위 {[round(x) for x in st.quantiles(diff,n=4)]}')
random.seed(1)
def sim(n,true_net,noise,pass_,fail,N=40000):
    p10=noise+true_net/n;p01=noise;P=F=0
    for _ in range(N):
        net=0
        for _ in range(n):
            u=random.random()
            if u<p10: net+=1
            elif u<p10+p01: net-=1
        P+=net>=pass_;F+=net<=fail
    return P/N,1-P/N-F/N,F/N
print('## E1 (300초 미만 판 순감, 60짝; 반대로 뒤집힐 확률 0.08)  통과≥12 · 어김≤5')
for r in(0,6,9,12,15,19,26): print(f'  참 순감 {r}: 통과 {100*sim(60,r,0.08,12,5)[0]:.0f}% 애매 {100*sim(60,r,0.08,12,5)[1]:.0f}% 어김 {100*sim(60,r,0.08,12,5)[2]:.0f}%')
def b(n,p,k): return sum(math.comb(n,i)*p**i*(1-p)**(n-i) for i in range(k,n+1))
print('## G1 (SiegeTech 지킴 96판 승): 통과≥48 · 애매 39~47 · 어김≤38')
for p in(0.35,0.4,0.45,0.5,0.55,0.65,0.75,0.85): print(f'  참 승률 {p:.0%}: 통과 {100*b(96,p,48):.0f}% 애매 {100*(b(96,p,39)-b(96,p,48)):.0f}% 어김 {100*(1-b(96,p,39)):.0f}%')

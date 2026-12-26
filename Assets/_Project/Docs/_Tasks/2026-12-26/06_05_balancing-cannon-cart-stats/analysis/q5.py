# Q5. 모형 검증 1: 60초 구간의 약한 성 체력 감소 = a × (수레가 적 성 4칸 안에 멈춘 초) + b × (그 밖의 인간 유닛이 멈춘 유닛·초)
import sys,pickle,statistics as st
from load import dist
G=pickle.load(open(sys.argv[1]+'/U.pkl','rb'))
rows=[]
for g in G:
    m=g['m'];hs=[s for s in('blue','red') if m[s+'Race']=='Human']
    if not hs: continue
    h=hs[0][0].upper();e='Red' if h=='B' else 'Blue';U=g['units'];ec=g['castle'][e[0]]
    sm=m['samples']
    for a,b in zip(sm,sm[1:]):
        x=[0,0,0]
        for u in U.values():
            if u['team']!=h: continue
            ts=sorted(u['pos'])
            for p,q in zip(ts,ts[1:]):
                if a['t']<q<=b['t'] and u['pos'][p]==u['pos'][q]:
                    d=dist(u['pos'][q],ec)
                    if u['type']=='CannonCart' and d<=4: x[0]+=2
                    elif u['type']=='Tank' and d<=4: x[1]+=2
                    elif d<=1 or (u['type']=='Pistoleer' and d<=2): x[2]+=2
        rows.append((x,a['castleHp'+e]-b['castleHp'+e],b['castleHp'+e]>0,g['kind']))
def solve(A,y):
    n=len(A[0]);M=[[sum(r[i]*r[j] for r in A) for j in range(n)]+[sum(r[i]*v for r,v in zip(A,y))] for i in range(n)]
    for i in range(n):
        for k in range(n):
            if k!=i and M[i][i]:
                f=M[k][i]/M[i][i];M[k]=[a-f*b for a,b in zip(M[k],M[i])]
    return [M[i][n]/M[i][i] if M[i][i] else 0 for i in range(n)]
for lab,R in(('전체 구간(성이 남은)',[r for r in rows if r[2]]),):
    A=[r[0] for r in R];y=[r[1] for r in R];c=solve(A,y)
    pred=[sum(a*b for a,b in zip(c,x)) for x in A];mu=st.mean(y)
    print(lab,'n',len(R),'계수(체력/초): 수레 %.1f (설계값 93) · 전차 %.1f (140) · 근접/권총 %.1f'%tuple(c),'R2',round(1-sum((p-v)**2 for p,v in zip(pred,y))/sum((v-mu)**2 for v in y),2))
    tot=sum(y);print('  성 피해 몫: 수레 %.0f%% 전차 %.0f%% 그 밖 %.0f%%'%tuple(100*c[i]*sum(x[i] for x in A)/tot for i in range(3)))
# 수레가 잡힌 판 / 안 잡힌 판
for w in('Transcendence','Spirit'):
    for died in(False,True):
        X=[g for g in G if g['kind']=='core' and w in(g['m']['blueRace'],g['m']['redRace']) and (next(u for u in g['units'].values() if u['type']=='CannonCart')['dead'] is not None)==died]
        print(w,'수레 잡힘' if died else '수레 생존',len(X),'판, 길이 중앙',round(st.median(g['T'] for g in X)),'인간 승',sum(g['m'][g['m']['winner'].lower()+'Race']=='Human' for g in X), '잡힌 시각', sorted(round(next(u for u in g['units'].values() if u['type']=='CannonCart')['dead']) for g in X) if died else '')

from lib import *; import statistics as st, random
G=pickle.load(open('g.pkl','rb')); me=lambda v:round(st.mean(v),2) if v else None; md=lambda v:round(st.median(v),1) if v else None
def mines(g,t,T):  # 시각 T에 산 채굴소
    n=1+sum(d['What']=='Built' and d['T']<=T and d['Team']==t for d in g['mine'])-sum(d['What']=='Lost' and d['T']<=T and d['Team']==t for d in g['mine']); return n
bad=sum(mines(g,d['Team'],d['T'])!=int(d['Mines']) for g in G.values() for d in g['alive']); print('채굴소 수 셈이 60초 표본과 어긋난 줄',bad,'/',sum(len(g['alive']) for g in G.values()))
for g in G.values():
    side={x[0]:x[1] for x in g['u']['units']}; g['smp']={t:[(side[i],p) for i,p in al] for t,al in g['u']['samples']}
def cnt(g,T):
    s=g['smp'].get(2*int(T//2),[]); return sum(a=='B' for a,_ in s),sum(a=='R' for a,_ in s)
def near(g,t,tile,T,r=3):
    s=g['smp'].get(2*int(T//2),[]); a=sum(x==t[0] and dist(p,tile)<=r for x,p in s); b=sum(x!=t[0] and dist(p,tile)<=r for x,p in s); return a,b
def arrive(g,t,tile,T0,T1,r=3):  # 상실 직전 적이 계속 3칸 안에 있던 시작
    k=2*int(T1//2); 
    while k>=T0 and near(g,t,tile,k,r)[1]>0: k-=2
    return T1-k
print('\n== 잃을 때 모습. 5분 미만 판의 진 팀 / 5분 이상 판의 진 팀 / 이긴 팀(모두), 3분까지')
for lab,L in (('짧은 판 진 팀',[(g,g['l']) for g in G.values() if g['dur']<300]),('긴 판 진 팀',[(g,g['l']) for g in G.values() if g['dur']>=300 and g['l']]),('이긴 팀',[(g,g['w']) for g in G.values() if g['l']])):
    for z,f in(('성 2~3칸',lambda d:d<=3),('4칸 이상',lambda d:d>3)):
        R=[]
        for g,t in L:
            for b,l,i in g['lostiv'][t]:
                if l<=180 and f(dist(i,g['castle'][t])):
                    B,Rr=cnt(g,l); mine,en=(B,Rr) if t=='Blue' else (Rr,B); a,e=near(g,t,i,l-2); later=[d['T'] for d in g['mine'] if d['Team']==t and d['What']=='Built' and int(d['Tile'])==i and d['T']>l]
                    R.append((a,e,mine,en,arrive(g,t,i,b,l),later[0]-l if later else None,l-b,min(g['dur'],180)))
        if R: print(f'{lab} {z}: {len(R)}번({len(L)}팀) · 근처(3칸) 아군/적 평균 {me([r[0] for r in R])}/{me([r[1] for r in R])} · 근처 아군 0기 {round(100*sum(r[0]==0 for r in R)/len(R))}% · 맵 전체 아군/적 {me([r[2] for r in R])}/{me([r[3] for r in R])} · 이미 2기 이상 밀림 {round(100*sum(r[3]-r[2]>=2 for r in R)/len(R))}% · 적이 온 뒤 부서질 때까지 중앙 {md([r[4] for r in R])}초 · 다시 지음 {sum(r[5] is not None for r in R)} 중앙 {md([r[5] for r in R if r[5]])}초')
print('\n== 3분 채굴소의 차이를 나눠 봄(팀 평균): 처음 1 + 지음 − 잃음')
for lab,sel in(('5분 미만',lambda g:180<=g['dur']<300),('5분 이상',lambda g:g['dur']>=300)):
    X=[g for g in G.values() if sel(g) and g['l']]
    for who in 'wl':
        bu=[sum(d['What']=='Built' and d['T']<=180 and d['Team']==g[who] for d in g['mine']) for g in X]; lo=[len([1 for x in g['lostiv'][g[who]] if x[1]<=180]) for g in X]
        print(lab,who,len(X),'지음',me(bu),'잃음',me(lo),'남음',me([mines(g,g[who],180) for g in X]),'| 확장을 한 번도 안 함 %',round(100*sum(b==0 for b in bu)/len(X)),'| 60·90·120·150초 채굴소',[me([mines(g,g[who],T) for g in X]) for T in(60,90,120,150)],'유닛',[me([dict(zip(('Blue','Red'),cnt(g,T)))[g[who]] for g in X]) for T in(60,90,120,150,180)])
print('\n== 채굴소가 줄어 못 번 골드(진 팀, 3분까지, 이긴 팀과의 차이)')
for lab,sel in(('5분 미만',lambda g:180<=g['dur']<300),('5분 이상',lambda g:g['dur']>=300)):
    X=[g for g in G.values() if sel(g) and g['l']]; d=[15*sum(mines(g,g['w'],T)-mines(g,g['l'],T) for T in range(1,181)) for g in X]; print(lab,'평균',me(d),'중앙',md(d))

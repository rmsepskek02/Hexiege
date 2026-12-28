# 두 번째 방법 검산 + 5번 전체 목표 환산
import gzip,re,pickle,math
for a in ('UC','UT'):
    f=sum(int(x) for n in range(1,9) for x in re.findall(r'Spirit=fires:(\d+)',gzip.open(f'../stallrun/final/{a}-tower-s1-{n}.key.log.gz','rt').read()))
    print(a,'TOWER-ARC End 합계의 정령 발사',f)
D=pickle.load(open('D.pkl','rb'))
for a in ('UC','UT'):
    k=sum(s['hp']==0 and s['race']=='Spirit' for g in D if g['arm']==a for s in g['shots']);print(a,'HP=0 발 수',k)
E2=[g for g in D if g['arm']=='UC']
print('표본 표 문턱: eff(P,8)>=190 → P>=',min(p for p in range(150,260) if int(p*120/128+0.5)>=190),' eff(P,16)>=190 → P>=',min(p for p in range(150,260) if int(p*120/136+0.5)>=190))
# 128짝의 순감소 k → 96칸 지표 변화(%p)
base=dict(u300=15.1,mid=51.3,o600=33.5,forced=19.8,H=46.9,S=59.8,T=43.2)
def goals(kw,kl,kf):
    print(f'  승 -{kw} · 600+ -{kl} · 강제 -{kf}: 정령 {base["S"]-kw/128/4*100:.1f} 인간 {base["H"]+kw/128/8*100:.1f} 초월 {base["T"]+kw/128/8*100:.1f} 600+ {base["o600"]-kl/128/6*100:.1f} 강제 {base["forced"]-kf/128/6*100:.1f}')
for lab,w,l,f in (('168 낮게',0,0,0),('168 높게',7,4,5),('사거리3.5 낮게',4,2,3),('사거리3.5 높게',11,7,7),('105 낮게',5,3,3),('105 높게',27,17,18),('UN(화력0, 상한)',46,28,30)):
    print(lab);goals(w,l,f)

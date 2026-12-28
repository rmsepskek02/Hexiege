# 3번: 되맞춤과 예측. UC 발사 기록을 위력 P 로 다시 재생
import pickle,math,random
from collections import Counter,defaultdict
D=pickle.load(open('D.pkl','rb'))
def eff(P,d): return P if d<=0 else max(1,int(math.floor(P*(1-d/(d+120))+0.5)))
def seqs(a):
    U=defaultdict(list)
    for i,g in enumerate(x for x in D if x['arm']==a):
        for s in g['shots']:
            if s['race']=='Spirit': U[(i,s['tg'])].append(s)
    return list(U.values())
def defof(v):
    ap=[s['ap'] for s in v if s['hp']>0]
    return 8 if 197 in ap else 16 if 185 in ap else 0
S=seqs('UC')
# 안 죽인 n번째 타격 뒤 다음 타격이 온 비율
num=Counter();den=Counter()
for v in S:
    for k,s in enumerate(v):
        if s['hp']>0: den[min(k+1,3)]+=1; num[min(k+1,3)]+=len(v)>k+1
q={k:num[k]/den[k] for k in den}
print('안 죽인 k번째 타격 뒤 다음 타격 비율(UC):',{k:f'{q[k]:.3f} ({num[k]}/{den[k]})' for k in sorted(q)},'(3=3번째 이상)')
def replay(P,qf):
    kills=0.0;extra=0.0;shots=0.0;lost=0.0
    for v in S:
        d=defof(v);e=eff(P,d);h=v[0]['ap']+v[0]['hp'];dead=False
        for k,s in enumerate(v):
            if k>0: h-=max(0,v[k-1]['hp']-(s['ap']+s['hp']))  # 사이에 남에게 받은 피해(회복은 무시)
            shots+=1
            if h<=e or h<=0: dead=True;break
            h-=e
        if dead: kills+=1;continue
        if v[-1]['hp']>0: continue          # 원래도 타워가 못 죽인 유닛
        surv=1.0;k=len(v)
        while h>0:
            p=qf if qf is not None else q[min(k,3)]
            surv*=p;shots+=surv;extra+=surv;k+=1;h-=e
        kills+=surv;lost+=1-surv
    return kills,extra,shots,lost
base=replay(210,None)
print('되재생 확인 210: 처치',base[0],'(기록 953) 발사',base[2],'(기록 2238)')
ut=seqs('UT')
utextra=sum(len(v)-1 for v in ut)  # 뒤따른 타격마다 적이 1초 더 산다
print(f'UT(6초)가 실제로 적에게 더 준 생존 시간 ≈ 뒤따른 타격 수 {utextra} × 1초 = {utextra}초; 처치 953→906 (-{47/953:.1%})')
print('\n위력 | 재생 처치(q=기록) q=0.5 | 추가 발 | 적 추가 생존초 | UT의 몇 배')
for P in (200,190,189,180,168,150,125,105):
    a=replay(P,None);b=replay(P,0.5)
    print(f'{P:4} | {a[0]:6.0f} (-{1-a[0]/953:.1%}) {b[0]:6.0f} (-{1-b[0]/953:.1%}) | {a[1]:5.0f} | {a[1]*5:6.0f} | {a[1]*5/utextra:.1f}')
# 눈금 UN 대 UC, 되맞춤
UN=dict(win=46,long=28,forced=30,kill=918)
obs=dict(win=1,long=-7,forced=-4)
# 표준편차: UC·UT 불일치 짝 수의 제곱근
sd=dict(win=math.sqrt(29),long=math.sqrt(21),forced=math.sqrt(24))
models={'가 화력(DPS) 비례: 1-5/6':1-5/6,'나 실제 처치 감소 비례':47/918,'다 처치당 필요 발수 비례(주기는 발수 불변)':0.0}
print('\nUT 되맞춤 (실제 승 +1 · 600+ -7 · 강제 -4; 괄호는 z)')
for n,f in models.items():
    print(f'  {n}: '+' · '.join(f'{k} {UN[k]*f:+.1f} (z={(UN[k]*f-obs[k])/sd[k]:.1f})' for k in obs))
tbl={}
full={t:0 for t in ()}

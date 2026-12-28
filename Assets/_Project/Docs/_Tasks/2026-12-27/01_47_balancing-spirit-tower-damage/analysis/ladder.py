# 2번: 위력별 계단표(정본 UnitStatsConfig.asset) + 실제로 타워에 맞은 유닛 구성
import pickle,re,math
from collections import Counter,defaultdict
D=pickle.load(open('D.pkl','rb'))
R='/home/user/Hexiege/Assets/_Project/'
src=open(R+'Scripts/Domain/Unit/UnitType.cs',encoding='utf-8-sig').read()
ids={int(v):k for k,v in re.findall(r'^\s*(\w+)\s*=\s*(\d+),?',src,re.M)}
hp={}
for b in open(R+'Resources/Config/UnitStatsConfig.asset').read().split('- unitType: ')[1:]:
    t=int(b.split()[0]);hp[ids[t]]=(int(re.search(r'maxHp: (\d+)',b)[1]),int(re.search(r'goldCost: (\d+)',b)[1]))
def eff(P,d): return P if d<=0 else max(1,int(math.floor(P*(1-d/(d+120))+0.5)))
A=[g for g in D if g['arm']=='UC']
hit=Counter();kill=Counter();units=defaultdict(list)
for i,g in enumerate(A):
    for s in g['shots']:
        if s['race']=='Spirit': units[(i,s['tg'])].append(s)
for v in units.values():
    t=v[0]['type'];hit[t]+=1;kill[t]+=v[-1]['hp']==0
tot=sum(hit.values());tk=sum(kill.values())
C=[210,200,190,189,188,180,168,150,125,105]
print('유닛            HP 값 | 맞음(비중) 처치(비중) | 만피 발수: '+' '.join(map(str,C)))
def types(n): return type(n)==str
for t,n in hit.most_common():
    name=ids[t] if isinstance(t,int) else t
    h,c=hp[name]
    print(f'{name:16}{h:5}{c:4} | {n:4} {n/tot:6.1%} {kill[t]:4} {kill[t]/tk:6.1%} | '+' '.join(f'{math.ceil(h/P):3}' for P in C))
print('합',tot,tk)
print('\n1발 피해가 바뀌는 문턱(만피 n발 유지 최소 위력, 방어 0)')
for t,n in hit.most_common():
    name=ids[t] if isinstance(t,int) else t;h=hp[name][0];k=math.ceil(h/210)
    print(f'  {name:16} 지금 {k}발, 위력 {math.ceil(h/k)} 미만이면 {k+1}발 이상' )
print('\n가중 평균 만피 발수(맞은 구성):')
for P in C:
    ex=sum(n for t,n in hit.items() if math.ceil(hp[ids[t] if isinstance(t,int) else t][0]/P)>math.ceil(hp[ids[t] if isinstance(t,int) else t][0]/210))
    av=sum(n*math.ceil(hp[ids[t] if isinstance(t,int) else t][0]/P) for t,n in hit.items())/tot
    print(f'  {P}: 평균 {av:.2f}발, 발수가 느는 유닛 비중 {ex/tot:.1%}')
# 실제 HP 기준: 처치 발 직전 HP(=Applied)와 유닛별 합
first=[v[0]['ap']+v[0]['hp'] for v in units.values()]
print('첫 타격 직전 HP < 만피:',sum(f<hp[ids[v[0]['type']] if isinstance(v[0]['type'],int) else v[0]['type']][0] for f,v in zip(first,units.values())),'/',tot)
dv=Counter(s['ap'] for v in units.values() for s in v if s['hp']>0);print('비처치 타격 피해 값(방어 연구):',dv)

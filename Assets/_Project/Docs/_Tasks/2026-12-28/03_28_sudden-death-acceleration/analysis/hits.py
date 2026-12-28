import re,math
from base import *
A,U,EV=load()
cfg=open('/home/user/Hexiege/Assets/_Project/Resources/Config/UnitStatsConfig.asset').read()
ids={v:int(n) for v,n in re.findall(r'(\w+)\s*=\s*(\d+)',open('/home/user/Hexiege/Assets/_Project/Scripts/Domain/Unit/UnitType.cs').read())}
name={v:k for k,v in ids.items()}
S={}
for b in cfg.split('- unitType: ')[1:]:
    d={k:float(v) for k,v in re.findall(r'^\s+(maxHp|attackPower|attackCooldown|moveSpeed|attackRange|defense|isHealer): ([\d.]+)',b,re.M)}
    S[name[int(b.split()[0])]]=d
# 480초 뒤 진행 중인 판에서 만든 유닛 비중(그 판의 상대끼리 짝)
pairs=Counter();units=Counter()
for m in A:
    if dur(m)<=480:continue
    u=U[m['matchKey']]['units']
    side={c:Counter(x[2] for x in u if x[1]==c and x[4]>360) for c in'BR'}
    for a,d in (('B','R'),('R','B')):
        nd=sum(side[d].values())
        for t,n in side[a].items():
            units[t]+=n*m['_w']
            for t2,n2 in side[d].items():pairs[t,t2]+=n*m['_w']*n2/nd
def atk(t,cart):
    return cart if t=='CannonCart' else S[t]['attackPower']
rnd=lambda x:math.floor(x+0.5)
for cart in (124,186):
    print(f'\n== 수레 공격력 {cart} (연구 없음, 만피, 방어 0)')
    for M in (1.2,1.25,1.3,1.5):
        tot=sum(w for (a,d),w in pairs.items() if S[a]['attackPower']>0 and not S[a].get('isHealer'))
        less=half=one=0;h0=h1=0
        for (a,d),w in pairs.items():
            if S[a]['attackPower']<=0 or S[a].get('isHealer'):continue
            x=math.ceil(S[d]['maxHp']/atk(a,cart));y=math.ceil(S[d]['maxHp']/rnd(atk(a,cart)*M))
            h0+=w*x;h1+=w*y
            if y<x:less+=w
            if y==1 and x>1:one+=w
        print(f' x{M}: 발수가 주는 짝 {100*less/tot:.0f}% | 평균 발수 {h0/tot:.2f} -> {h1/tot:.2f} ({100*(h1/h0-1):.0f}%) | 새로 한 방 {100*one/tot:.1f}%')
tu=sum(units.values())
print('\n비중 상위(360초 뒤 생산, 480초 넘긴 판):')
for t,n in units.most_common(10):
    s=S[t];a=atk(t,124)
    print(f' {t:16s} {100*n/tu:4.1f}% HP {s["maxHp"]:.0f} 공 {a:.0f} 주기 {s["attackCooldown"]} 이속 {s["moveSpeed"]} | 성 24000 타격 수: ' +' '.join(f'x{M}={math.ceil(24000/(rnd(a*M)*(2 if t in("CannonCart","Tank") else 1)))}' for M in (1,1.25,1.5)))
print('\n가장 많은 짝의 발수 (x1 / x1.25 / x1.5)')
for (a,d),w in pairs.most_common(30):
    if S[a]['attackPower']>0 and not S[a].get('isHealer'):
        print(f' {a}->{d}: '+' / '.join(str(math.ceil(S[d]['maxHp']/rnd(atk(a,124)*M))) for M in (1,1.25,1.5)))

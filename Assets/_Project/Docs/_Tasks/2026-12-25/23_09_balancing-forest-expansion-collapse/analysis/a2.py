import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/forest_fix')
from load import *
W=11
def xy(t): return t%W,t//W
def hexd(a,b):
    # FlatTop odd-q 추정이 맞는지는 이동 기록으로 따로 확인
    def cube(t):
        q,r=xy(t); z=r-(q-(q&1))//2; return q,z
    (q1,r1),(q2,r2)=cube(a),cube(b); return (abs(q1-q2)+abs(r1-r2)+abs(q1+r1-q2-r2))//2
def desc(v): 
    v=sorted(v); n=len(v); return f'n={n} min {v[0]:.0f} q1 {v[n//4]:.0f} med {st.median(v):.0f} q3 {v[3*n//4]:.0f} max {v[-1]:.0f}' if v else '-'
for sc in('Trans-ForestExpansion','Spirit-Expansion'):
  for arm in('old','U'):
    G=[g for g in load(arm) if g['sc']==sc]
    first3=[];cart=[];cartdur=[];n=Counter();alltypes=Counter();enq=Counter();wip=0;kills=[];life=[];done=defaultdict(list);opdone=defaultdict(list);lost=defaultdict(list);spent=defaultdict(list);only=0
    for g in G:
        c=g['me'][0];dead={d[1]:d[0] for d in g['u']['deaths']}
        mine=sorted([x for x in g['u']['units'] if x[1]==c],key=lambda x:x[4]); opu=sorted([x for x in g['u']['units'] if x[1]!=c],key=lambda x:x[4])
        d3=[dead.get(x[0]) for x in mine[:3]]; first3+= [d for d in d3 if d]
        c0=[x for x in opu if x[2]=='CannonCart'][0]; cart.append(c0[4]); cd=dead.get(c0[0]); cartdur.append(cd or g['dur']); n['cart dead' if cd else 'cart survives']+=1
        lastd=max([d for d in d3 if d] or [0])
        # 첫 3기가 다 죽을 때 상대 유닛이 수레 하나뿐이었나
        if all(d3): 
            wip+=1; only+=sum(x[4]<=lastd for x in opu)==1 and (not cd or cd>lastd)
        for x in mine:
            alltypes[x[2]]+=1
            life.append((dead.get(x[0]) or g['dur'])-x[4])
        kills.append(sum(1 for x in mine if x[0] in dead)/max(1,sum(1 for x in opu if x[0] in dead)))
        sp=Counter(); spo=Counter()
        seen=set()
        for f in g['ev']:
            if f['k']=='UNITENQ' and f['Team']==g['me']: enq[f['Type']]+=1
            if f['k']=='UNITENQ' and float(f['T'])<=180: (sp if f['Team']==g['me'] else spo)['unit']+=COST[f['Type']]
            if f['k']=='STEPDONE':
                key=f['What']+('' if f['What']!='MiningPost' else '')
                if float(f['T'])<=180: (sp if f['Team']==g['me'] else spo)['mine' if f['What']=='MiningPost' else 'build']+=int(f['Cost'])
                if (f['Team'],key) not in seen:
                    seen.add((f['Team'],key)); (done if f['Team']==g['me'] else opdone)[key].append(float(f['T']))
            if f['k']=='LOST' and f['Team']==g['me']: lost[f['Type']].append(float(f['T']))
        for k in('unit','mine','build'): spent['me '+k].append(sp[k]);spent['op '+k].append(spo[k])
    print('=====',sc,arm)
    print(' cart spawn',desc(cart),'cart end',desc(cartdur),dict(n)); print(' 첫 3기 죽은 시각',desc(first3),'모두 죽은 판',wip,'그중 상대가 수레 1대뿐',only)
    print(' 내 유닛 수명',desc(life),'내 손실/상대 손실 중앙',st.median(kills)); print(' 생산',dict(alltypes),'등록',dict(enq))
    print(' 0~180초 지출 평균',{k:round(st.mean(v)) for k,v in spent.items()})
    for nm,dd in(('me',done),('op',opdone),('lost',lost)): print(' ',nm,{k:(len(v),round(st.median(v))) for k,v in sorted(dd.items(),key=lambda z:st.median(z[1]))})

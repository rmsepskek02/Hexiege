exec(open(__file__.replace('early.py','towers.py')).read().split("print('== 팔")[0])
for p in('P1','P2','P3',None):
    v=[]
    for a in ([p] if p else ['P1','P2','P3']):
        for g in A[a]:
            b={d['Id']:d['T'] for k,d in g['H'] if k=='Built'}
            for k,d in g['H']:
                if k in('Lost','Alive') and b.get(d['Id'],d['T']-d['LiveSec'])<=240:
                    c=COST[g['m'][d['Team'].lower()+'Race']]; v.append((d['KillGold']/c, d['KillGold']/(round(c*.65/5)*5)))
    print(p or '합',len(v),'1배 넘음 %.0f%%'%(100*st.mean(x>1 for x,y in v)),'값x0.65로 셈 %.0f%%'%(100*st.mean(y>1 for x,y in v)))

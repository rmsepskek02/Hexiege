import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/forest_fix')
from load import *
med=lambda x: round(st.median(x),1) if x else None
for sc in('Trans-ForestExpansion','Trans-RegenHold','Spirit-Expansion'):
  for arm in('old','U'):
    G=[g for g in load(arm) if g['sc']==sc]
    print('=====',sc,arm,len(G),'win',sum(g['win'] for g in G),'vs',G[0]['osc'])
    for side in('me','op'):
        row=defaultdict(list)
        for g in G:
            s=g[side]; c=s[0]; dead={d[1]:d[0] for d in g['u']['deaths']}
            U=[x for x in g['u']['units'] if x[1]==c]
            for t in(60,90,120,150,180,240,300):
                if g['dur']<t: continue
                row['units_cum',t].append(sum(x[4]<=t for x in U)); row['alive',t].append(sum(x[4]<=t<dead.get(x[0],1e9) for x in U))
                row['aliveGold',t].append(sum(COST[x[2]] for x in U if x[4]<=t<dead.get(x[0],1e9)))
            for smp in g['m']['samples']:
                if smp['t']<=300: row['castle',smp['t']].append(smp['castleHp'+s]);row['tiles',smp['t']].append(smp['tiles'+s]);row['gold',smp['t']].append(smp['gold'+s])
            for f in g['ev']:
                if f['k']=='LOST' and f.get('Team')==s: row['lostT','x'].append(float(f.get('T',0)))
        print(' --',side)
        for k in('units_cum','alive','aliveGold','castle','tiles','gold'):
            print('   ',k,{t:(round(st.mean(v),1) if 'units' in k or k=='alive' else med(v)) for (kk,t),v in row.items() if kk==k})
        print('    n@t',{t:len(v) for (kk,t),v in row.items() if kk=='alive'})
        types=Counter();
        for g in G:
            for x in g['u']['units']:
                if x[1]==g[side][0] and x[4]<=240: types[x[2]]+=1
        print('    types<=240',dict(types))
        cat=Counter()
        for g in G:
            for f in g['ev']:
                if f['k']=='STEPDONE' and f['Team']==g[side] and float(f['T'])<=240: cat[f['What']]+=1
        print('    done<=240',dict(cat.most_common(14)))

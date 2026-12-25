import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/forest_fix')
from load import *
for sc in('Trans-ForestExpansion','Trans-RegenHold','Spirit-Expansion'):
  for arm in('old','U'):
    G=[g for g in load(arm) if g['sc']==sc]; print('=====',sc,arm)
    for side in('me','op'):
        inc=defaultdict(list); mc=Counter(); mt=defaultdict(list); ktype=Counter();ownd=Counter()
        for g in G:
            s=g[side]; smp={x['t']:x['gold'+s] for x in g['m']['samples']}
            def sp(a,b): 
                return sum(int(f['Cost']) for f in g['ev'] if f['k']=='STEPDONE' and f['Team']==s and a<float(f['T'])<=b)+sum(COST[f['Type']] for f in g['ev'] if f['k']=='UNITENQ' and f['Team']==s and a<float(f['T'])<=b)
            for a in(0,60,120,180,240):
                if a in smp and a+60 in smp: inc[a].append((sp(a,a+60)+smp[a+60]-smp[a])/60)
            i=0
            for f in g['ev']:
                if f['k']=='STEPDONE' and f['Team']==s and f['What']=='MiningPost': mc[f['Cost']]+=1; i+=1; mt[i].append(float(f['T']))
            t={x[0]:(x[1],x[2]) for x in g['u']['units']}
            for dd in g['u']['deaths']:
                if t[dd[1]][0]==s[0]: ownd[t[dd[1]][1]]+=1
                else: ktype[t[dd[1]][1]]+=1
        print(' ',side,'초당 수입 추정(중앙)',{a:round(st.median(v),2) for a,v in inc.items()},'채굴소값',dict(mc),'n번째 채굴소',{i:(len(v),round(st.median(v))) for i,v in mt.items() if i<6}); print('     잃은 유닛',dict(ownd))
    # 동시에 살아 있는 내 유닛 수(60초 뒤), 상대도
    mx=[];ov=[]
    for g in G:
        c=g['me'][0]; dead={x[1]:x[0] for x in g['u']['deaths']}
        ts=range(60,int(min(300,g['dur'])),2)
        a=[sum(x[1]==c and x[4]<=t<dead.get(x[0],1e9) for x in g['u']['units']) for t in ts]; mx.append(max(a)); ov+=a
    c=Counter(min(3,x) for x in ov); n=sum(c.values()); print('  60~300초 동시에 살아 있는 내 유닛 0/1/2/3+ 비율',[round(c[i]/n*100) for i in range(4)],'최대 중앙',st.median(mx))

# (타워 칸은 기록에 없어 자기 성에서 4칸 안을 대신 쓴다. 타워는 성에서 1~3칸)
# 3단계 적이 타워 사거리(4칸) 안에 들어온 뒤 타워가 어떻게 되나. 겨루는 상대: 1·2단계만 들어온 타워
import sys,re
src=open('late.py').read().split("def cube")[0]; exec(src)
import statistics as st
def cube(c,q): z=q-(c-(c&1))//2; return c,z,-c-z
P=[]
for g in G:
    u=g['u']; U={x[0]:x for x in u['units']}
    b={d['Id']:d for k,d in g['H'] if k=='Built'}
    for k,d in g['H']:
        if k not in('Lost','Alive') : continue
        if d['Dist']>3: continue
        ci=u['castles'][0 if d['Team'][0]=='B' else 1]; c0=cube(ci%11,ci//11); t0=d['T']-d['LiveSec']; me=d['Team'][0]; s3=[];s12=[]
        for t,s in u['samples']:
            if not t0<=t<=d['T']+2: continue
            n3=n1=0
            for i,p in s:
                if U[i][1]==me: continue
                if max(abs(x-y) for x,y in zip(c0,cube(p%11,p//11)))<=4:
                    if U[i][2] in T3: n3+=1
                    else: n1+=1
            if n3: s3.append((t,n3,n1))
            if n1: s12.append((t,n1))
        P.append((s3,s12,k=='Lost',d['T'],t0,d['Kills'],b.get(d['Id'],{}).get('T',0)))
print('타워',len(P),'3단계가 한 번이라도 사거리 안',sum(bool(p[0]) for p in P),'1·2단계만',sum(bool(p[1]) and not p[0] for p in P),'아무도 안 옴',sum(not p[0] and not p[1] for p in P))
for n,v in (('3단계 접근',[(p[0][0][0],p) for p in P if p[0]]),('1·2단계만 접근',[(p[1][0][0],p) for p in P if p[1] and not p[0]])):
    print(n,len(v),'부서짐 %.0f%%'%(100*st.mean(p[2] for _,p in v)),'첫 접근 뒤 30초 안 부서짐 %.0f%%'%(100*st.mean(p[2] and p[3]-t<=30 for t,p in v)),'60초 %.0f%%'%(100*st.mean(p[2] and p[3]-t<=60 for t,p in v)),'잡은 수 중앙',st.median(p[5] for _,p in v))
o=[(p[0][0][0],p) for p in P if p[0] and p[0][0][0]-p[4]>10]
if o: print('3단계가 오기 전부터(10초 넘게) 서 있던 타워',len(o),'부서짐 %.0f%% · 30초 안 %.0f%%'%(100*st.mean(p[2] for _,p in o),100*st.mean(p[2] and p[3]-t<=30 for t,p in o)), '3단계가 머문 초 중앙',st.median(2*len(p[0]) for _,p in o))

for n,c in (('3단계 1기',lambda m:m==1),('2기',lambda m:m==2),('3기 이상',lambda m:m>=3)):
    w=[(p[0][0][0],p) for p in P if p[0] and c(max(x[1] for x in p[0]))]
    if w: print('  동시에 가장 많이 온',n,len(w),'부서짐 %.0f%%'%(100*st.mean(p[2] for _,p in w)),'잡은 수 중앙',st.median(p[5] for _,p in w))

import json,glob,gzip,re,pickle,os,statistics as st,random
from collections import defaultdict,Counter
S='/tmp/claude-0/s/902346096828/scratchpad/'
kv=lambda l:dict(re.findall(r'(\w+)=(\S+)',l)); W=11
def cube(i): i=int(i);c,r=i%W,i//W; z=r-(c-(c&1))//2; return c,z,-c-z
def dist(a,b): return max(abs(x-y) for x,y in zip(cube(a),cube(b)))
OPP={'Blue':'Red','Red':'Blue'}; TM=('Blue','Red')
P={'[FRAME] State ':'S','[HOMEDEF] On ':'on','[HOMEDEF] Hold ':'hold','[HOMEDEF] Release ':'rel','[HOMEDEF] Built ':'T','[HOMEDEF] Lost ':'tlost','[HOMEDEF] Alive ':'talive','[HOMEDEF] Skip ':'skip','[HOMEDEF] Mine ':'mine','[FRAME] Alive ':'alive','[FRAME] Gold ':'gold','[EXTRA] Build ':'xb','[Balancing] LOST ':'blost','[Balancing] STEPDONE ':'step','[Balancing] REBUILD ':'reb'}
def load():
    if os.path.exists('g.pkl'): return pickle.load(open('g.pkl','rb'))
    G={}
    for run,arms,tag in(('goldrun',('F15','N15'),'gold'),('minerun',('B15','H15'),'mine')):
        for a in arms:
            for f in sorted(glob.glob(f'{S}{run}/main/final/{a}-{tag}-x-*.jsonl')):
                if 'units' in f: continue
                for l in open(f,encoding='utf-8-sig'):
                    if l.strip(): m=json.loads(l); G[a,m['matchKey']]=dict(m=m,**{k:[] for k in P.values()})
                for l in open(f[:-6]+'-units.jsonl',encoding='utf-8-sig'):
                    if l.strip(): u=json.loads(l); G[a,u['matchKey']]['u']=u
                for l in gzip.open(f[:-6]+'.key.log.gz','rt',errors='replace'):
                    if l[0]!='[': continue
                    k=P.get(' '.join(l.split(' ',2)[:2])+' ')
                    if k:
                        d=kv(l)
                        if 'Match' in d: d['T']=float(d['T']); G[a,d['Match']][k].append(d)
    for g in G.values():
        m=g['m'];g['w']=m['winner'];g['l']=OPP.get(g['w']);g['dur']=m['durationGameSec'];g['cs']=dict(zip(TM,g['u']['castles']))
        U={x[0]:(x[1],x[2],x[4]) for x in g['u']['units']}; g['U']=U
        c={i:dist(i,j) for j in () for i in ()}
        D={t:[dist(i,g['cs'][t]) for i in range(W*21)] for t in TM}; g['D']=D
        near=[]   # 2초마다 (T, 유닛 수 B,R, 상대가 내 성 8칸·3칸 안에 든 수(B성,R성))
        for t,al in g['u']['samples']:
            n={'B':0,'R':0};n8={'B':0,'R':0};n3={'B':0,'R':0}
            for i,tile in al:
                s=U[i][0]; n[s]+=1; d=D['Red' if s=='B' else 'Blue'][tile]; n8[s]+=d<=8; n3[s]+=d<=3
            near.append((t,dict(Blue=n['B'],Red=n['R']),dict(Blue=n8['R'],Red=n8['B']),dict(Blue=n3['R'],Red=n3['B'])))
        g['near']=near; g['tilt']=None; q=g['S']; n=lambda s,c:int(s[c+'Units'])
        for i in range(len(q)-1):
            for a in TM:
                b=OPP[a]
                if not g['tilt'] and all(n(q[j],b)-n(q[j],a)>=4 and n(q[j],b)>=2*max(1,n(q[j],a)) for j in(i,i+1)): g['tilt']=(q[i]['T'],a)
        # 타워 구간
        tw=[]; end={d['Id']:d for d in g['tlost']+g['talive']}; lost={d['Id'] for d in g['tlost']}
        for d in g['T']:
            e=end.get(d['Id'],{}); tw.append(dict(team=d['Team'],t0=d['T'],t1=d['T']+float(e.get('LiveSec',0)),lost=d['Id'] in lost,by=d['By'],dist=int(d['Dist']),kills=int(e.get('Kills',0)),kg=int(e.get('KillGold',0)),dmg=int(e.get('Damage',0)),tile=int(d['Tile'])))
        g['tw']=tw
        for k in('u',): g.pop(k)
    pickle.dump(G,open('g.pkl','wb')); return G
med=lambda v:round(st.median(v),1) if v else None
avg=lambda v:round(st.mean(v),2) if v else None
pc=lambda v:f'{100*sum(v)/len(v):.0f}% ({sum(v)}/{len(v)})' if v else '-'

import json,glob,gzip,re,pickle
from collections import defaultdict,Counter
M='/tmp/claude-0/s/902346096828/scratchpad/goldrun/main/final/'
kv=lambda l:dict(re.findall(r'(\w+)=(\S+)',l)); W=11
def cube(i): i=int(i);c,r=i%W,i//W; z=r-(c-(c&1))//2; return c,z,-c-z
def dist(a,b): return max(abs(x-y) for x,y in zip(cube(a),cube(b)))
OPP={'Blue':'Red','Red':'Blue'}
def load():
    G={}
    for a in('F15','N15'):
        for f in sorted(glob.glob(M+a+'-gold-x-*.jsonl')):
            if 'units' in f: continue
            for l in open(f,encoding='utf-8-sig'):
                if l.strip(): m=json.loads(l); G[a,m['matchKey']]=dict(m=m,S=[],mine=[],alive=[],gold=[],reb=[],T=[],xb=[],inc=[],blost=[])
            for l in open(f[:-6]+'-units.jsonl',encoding='utf-8-sig'):
                if l.strip(): u=json.loads(l); G[a,u['matchKey']]['u']=u
            for l in gzip.open(f[:-6]+'.key.log.gz','rt',errors='replace'):
                for p,k in(('[FRAME] State ','S'),('[HOMEDEF] Mine ','mine'),('[FRAME] Alive ','alive'),('[FRAME] Gold ','gold'),('[HOMEDEF] Built ','T'),('[EXTRA] Build ','xb'),('[FRAME] Income ','inc'),('[Balancing] LOST ','blost')):
                    if l.startswith(p): d=kv(l); d['T']=float(d['T']); G[a,d['Match']][k].append(d)
    for g in G.values():
        m=g['m'];w=m['winner']; g['dur']=m['durationGameSec']; g['w']=w; g['l']=OPP[w] if w in OPP else None
        n=lambda s,c:int(s[c+'Units']); g['tilt']=None
        S=g['S']
        for i in range(len(S)-1):
            for a in OPP:
                b=OPP[a]
                if not g['tilt'] and all(n(S[j],b)-n(S[j],a)>=4 and n(S[j],b)>=2*max(1,n(S[j],a)) for j in(i,i+1)): g['tilt']=(S[i]['T'],a)
        cs=dict(zip(('Blue','Red'),g['u']['castles'])); g['castle']=cs
        # 채굴소의 살아 있던 구간: 처음부터 있던 것은 Built 기록이 없다
        iv=defaultdict(list); op={}
        for d in sorted(g['mine'],key=lambda d:d['T']):
            k=(d['Team'],d['Tile'])
            if d['What']=='Built': op[k]=d['T']
            else: iv[d['Team']].append((op.pop(k,0.),d['T'],int(d['Tile'])))
        g['lostiv']=iv; g['open']={(t,int(i)):v for (t,i),v in op.items()}
    return G

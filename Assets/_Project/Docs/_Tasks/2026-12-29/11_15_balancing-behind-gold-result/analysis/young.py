# 풀어낸 유닛이 15초 안에 죽은 몫을 푼 까닭별로 나눈 것. 실행: 이 폴더에서 python3 -I young.py
import glob,gzip,json,re
from collections import defaultdict
kv=lambda l:dict(re.findall(r'(\w+)=(\S+)',l))
M='../../06_15_balancing-behind-gold/analysis/run/records/main/final/'
for a in('F15','N15'):
    c=defaultdict(list)
    for f in sorted(glob.glob(M+a+'-gold-x-*-units.jsonl.gz')):
        b=f[:-15]; U={}
        for l in gzip.open(f,'rt',encoding='utf-8-sig'):
            if l.strip(): u=json.loads(l);U[u['matchKey']]=u
        D={}
        for l in open(b+'.jsonl',encoding='utf-8-sig'):
            if l.strip(): m=json.loads(l);D[m['matchKey']]=m['durationGameSec']
        rel={};out=[]
        for l in gzip.open(b+'.key.log.gz','rt',errors='replace'):
            if l.startswith('[HOMEDEF] Release '):
                d=kv(l);rel[d['Match'],d.get('Team'),d['Batch']]=d
            elif l.startswith('[HOMEDEF] Out '): out.append(kv(l))
        for d in out:
            if d.get('Batch') in(None,'0'):continue
            u=U[d['Match']];i=int(d['Id'])
            born={x[0]:x[4] for x in u['units']};dead={x[1]:x[0] for x in u['deaths']}
            if i not in born:continue
            if i in dead or D[d['Match']]-born[i]>=15:
                r=rel.get((d['Match'],d.get('Team'),d['Batch']))
                k='?' if r is None else 'other' if r['Reason']!='Gold' else 'early' if int(r['EmptyLines'])<int(r['Lines']) else 'gold'
                y=i in dead and dead[i]-born[i]<15
                c[k].append(y);c['all'].append(y)
    print(a,{k:(round(100*sum(v)/len(v),1),len(v)) for k,v in c.items()})

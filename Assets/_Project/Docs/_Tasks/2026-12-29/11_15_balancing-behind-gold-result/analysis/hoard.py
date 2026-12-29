# 골드를 1,000 이상 쌓아 둔 채 못 쓴 팀을 센다(채점기와 따로 만든 추가 확인, 첫 경기 전에 정한 지표가 아님).
# 사용: python3 -I hoard.py <경기 기록 폴더 final>
import json,glob,gzip,re,sys
from collections import defaultdict
kv=lambda l:dict(re.findall(r'(\w+)=(\S+)',l)); M=sys.argv[1]+'/'
for a in('F15','N15'):
    res={};end=0;S=defaultdict(list)
    for f in glob.glob(M+a+'-gold-x-*.jsonl'):
        if 'units' in f: continue
        for l in open(f,encoding='utf-8-sig'):
            if l.strip():
                m=json.loads(l);lo='Red' if m['winner']=='Blue' else 'Blue';res[m['matchKey']]=(m,lo);end+=m['finalGold'+lo]>=1000
        for l in gzip.open(f[:-6]+'.key.log.gz','rt',errors='replace'):
            if l.startswith('[FRAME] Gold'): d=kv(l);S[d['Match'],d['Team']].append((float(d['T']),float(d['Gold'])))
            if l.startswith('[FRAME] Alive'): d=kv(l);S[d['Match'],d['Team'],'b'].append((float(d['T']),int(d['Barracks'])))
    L=W=0;bar=[]
    for k,(m,lo) in res.items():
        for t in('Blue','Red'):
            h=[x for x in S[k,t] if x[1]>=1000]
            if h: L+=t==lo;W+=t!=lo; bar+=[dict(S[k,t,'b'])[h[0][0]]]
    print(a,len(res),'판 · 골드 1,000 이상인 적이 있는 진 팀',L,'· 이긴 팀',W,'· 끝날 때 1,000 이상 남긴 진 팀',end,'· 처음 1,000을 넘은 때의 생산 건물',sorted(bar))

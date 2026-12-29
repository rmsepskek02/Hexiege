# 남겨 둔 검사 확인: 추가 건물 줄 가운데 자리를 기다린 것(SpaceSec>0)이 「긴 프레임을 봐준 덕에」 통과한 적이 있나
import glob,gzip,re
kv=lambda l:dict(re.findall(r'(\w+)=(\S+)',l)); n=s=over=0; mx=-9;mxs=-9
for f in glob.glob('/tmp/claude-0/s/902346096828/scratchpad/minerun/main/final/*.key.log.gz'):
    for l in gzip.open(f,'rt',errors='replace'):
        if 'SpaceSec=' in l and 'MakeSec=' in l:
            d=kv(l)
            try: e=float(d['MakeSec'])-float(d['SpaceSec'])-float(d['Set'])
            except ValueError: continue
            n+=1; mx=max(mx,e)
            if float(d['SpaceSec'])>0: s+=1; mxs=max(mxs,e); over+=e>.3334
print('줄',n,'자리 기다린 줄',s,'설정보다 늦은 최대(전체/기다린 것)',round(mx,4),round(mxs,4),'기다린 것 중 0.3334초 넘게 늦은 것',over)

# 셋째 여우가 왜 늦나: 확인 경기의 초월 골드 줄을 80초까지 본다. 같은 맵 · 같은 대진의 U(round3)와 60초 유닛 수도 견준다. 승패는 읽지 않는다.
import gzip,json,re
D='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/'
n=0;cur=None;rows={}
for f in('UX-x3v-fe','UX-x3v-mix'):
    for l in gzip.open(D+f'verify-x3/final/{f}.key.log.gz','rt'):
        if m:=re.search(r'\] Match \d+/\d+ (\w+)\((\S+)\) vs (\w+)\((\S+)\) seed=(\d+)',l): cur=(f,m[5],m[1],m[2] if m[1][0]=='T' else m[4],'Blue' if m[1][0]=='T' else 'Red' if m[3][0]=='T' else None); rows[cur]=[]
        elif cur and cur[4] and f' Team={cur[4]} ' in l and ('PAY OK' in l or 'UNITENQ' in l):
            t=float(re.search(r' T=([\d.]+)',l)[1])
            if t<130: rows[cur].append(f"{t:g} {re.search(r'Type=(\w+)',l)[1]}"+(' '+re.search(r'Gold=(\S+)',l)[1] if 'Gold=' in l else ''))
for k,v in rows.items():
    if k[4]: print(k[0][4:],k[1],k[3],k[4],'|',' · '.join(v))

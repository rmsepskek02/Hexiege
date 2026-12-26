# 새 U(반격 코드가 들어 있지만 꺼짐)와 앞선 U(코드 없음)의 경기가 같은가. 같은 판을 되풀이했을 때의 원래 흔들림과 견준다.
# 승자와 경기 길이는 적지 않는다. 진영마다 「지은 것 · 뽑은 것 · 유닛 나옴」의 차례가 처음 달라지는 시각과, 그 전까지 같은 사건의 시각 차를 본다.
#   python3 -I same_ret.py <폴더:묶음> <폴더:묶음> ...
import json,sys,gzip,re,statistics as st
def load(a):
    d,n=a.split(':'); G={}
    for l in open(f'{d}/final/{n}-units.jsonl',encoding='utf-8-sig'):
        if l.strip():
            u=json.loads(l); G[u['specLine']]=g=dict(rng=u.get('rngChanged'),key=u['matchKey'],s={})
            for t in 'BR':
                g['s']['유닛 나옴 '+t]=[(x[4],x[2]) for x in u['units'] if x[1]==t]
                T={x[0]:x for x in u['units']}; g['s']['죽음 '+t]=[(x[0],T[x[1]][2]) for x in sorted(u['deaths']) if T[x[1]][1]==t]
    for l in gzip.open(f'{d}/final/{n}.key.log.gz','rt',errors='replace'):
        m=re.match(r'\[Balancing\] STEPDONE Match=(\S+) T=(\S+) Team=(\S)\S* (.*)',l)
        if m:
            for g in G.values():
                if g['key']==m[1]: g['s'].setdefault('일 '+m[3],[]).append((float(m[2]),m[4].strip()))
    return G
def cmp(a,b):
    d=[]
    for x,y in zip(a,b):
        if x[1]!=y[1]: return d,min(x[0],y[0])
        d.append(abs(x[0]-y[0]))
    return d,None
R=[load(a) for a in sys.argv[1:]]; nm=[a.split('/')[-1] for a in sys.argv[1:]]
for i in range(len(R)):
    for j in range(i+1,len(R)):
        ks=[k for k in R[i] if k in R[j]]; print(f'\n{nm[i]} 대 {nm[j]}: 같은 판 {len(ks)} · 난수 상태를 바꾼 판 {sum(bool(R[q][k]["rng"]) for q in(i,j) for k in ks)}')
        for f in('일','유닛 나옴','죽음'):
            dif=[];cut=[];same=0;early=[]
            for k in ks:
                c=[]
                for t in 'BR':
                    d,z=cmp(R[i][k]['s'].get(f'{f} {t}',[]),R[j][k]['s'].get(f'{f} {t}',[])); dif+=d
                    if z is not None: c.append(z)
                if c: cut.append(round(min(c)))
                else: same+=1
            print(f'  {f}: 차례가 끝까지 같은 판 {same}/{len(ks)}, 달라진 시각(초) {sorted(cut)}; 같은 사건의 시각 차 중앙 {st.median(dif):.3f} · 평균 {st.mean(dif):.2f} · 1초 이하 {100*sum(x<=1 for x in dif)/len(dif):.0f}% ({len(dif)}건)')

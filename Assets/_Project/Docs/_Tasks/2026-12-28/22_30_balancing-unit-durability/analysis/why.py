# 유닛이 왜 20초 만에 죽나 (B · C · P0, 66판). 읽기만 한다. 실행: python3 why.py
import sys,glob,gzip,re,statistics as st
from collections import Counter,defaultdict
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; sys.path.insert(0,S+'framerun')
from framelib import load
KV=re.compile(r'(\w+)=(\S+)')
TIER={}
for a in 'Pistoleer LittleKnight EmberSpirit TideSpirit DustSpirit RabbitTrickster FoxMagician'.split(): TIER[a]=1
for a in 'Assault SpearMan CannonCart FlameSpirit BoulderSpirit StreamSpirit LionKnight RhinoBreaker EagleArcher MushroomBomber BloomFairy'.split(): TIER[a]=2
for a in 'Sniper BattleAxe Tank InfernoSpirit QuakeSpirit TorrentSpirit BearGuard'.split(): TIER[a]=3
race=lambda n:'정령' if n.endswith('Spirit') else ('초월' if n in('BearGuard','FoxMagician','LionKnight','RhinoBreaker','EagleArcher','RabbitTrickster','MushroomBomber','BloomFairy') else '인간')
def cube(i): c,q=i%11,i//11; z=q-(c-(c&1))//2; return c,z,-c-z
C=[cube(i) for i in range(231)]; di=lambda a,b:max(abs(x-y) for x,y in zip(C[a],C[b]))
med=lambda v:round(st.median(v),1) if v else '-'
W=Counter(); E=defaultdict(list); first=Counter(); n=0; byrace=defaultdict(list); bytier=defaultdict(list)
for root,a,l in [(S+'framerun/explore',a,f'{a}-frame-x-{i}') for a in 'BC' for i in(1,2,3,4)]+[(S+'homerun/explore','P0',f.split('/')[-1][:-5]) for f in sorted(glob.glob(S+'homerun/explore/final/P0-*.done'))]:
    G=load(root,l); ret=defaultdict(list)
    for s in gzip.open(f'{root}/final/{l}.key.log.gz','rt',errors='replace'):
        if s.startswith('[Balancing] RETDEATH '):
            d=dict(KV.findall(s)); ret[d['Match']].append(d)
    for g in G:
        u=g['u']; U={x[0]:x for x in u['units']}; dead={d[1]:d[0] for d in u['deaths']}; n+=1
        for d in ret[g['m']['matchKey']]: W[d['Writer']]+=1
        T=u['samples']; eng={}
        for t,s in T:
            P=[(i,U[i][1],p) for i,p in s]
            for i,c,p in P:
                en=sum(c2!=c and di(p,q)<=2 for _,c2,q in P); al=sum(c2==c and j!=i and di(p,q)<=2 for j,c2,q in P)
                if en or i in eng: eng.setdefault(i,[]).append((t,en,al))
        for i,v in eng.items():
            if i not in dead: continue
            x=[y for y in v if y[1]>0]
            if not x: continue
            en=st.mean(y[1] for y in x); al=st.mean(y[2] for y in x); life=dead[i]-v[0][0]
            E['적'].append(en); E['아군'].append(al); E['시간'].append(life)
            r=(en)/(al+1)
            k='1대1 안팎(적 ÷ (아군+나) 1.0 이하)' if r<=1.0 else ('밀림(1 ~ 2배)' if r<=2 else '둘러싸임(2배 초과)')
            E['bin '+k].append(life); E['1v1' ].append(en<=1.2 and al<0.5)
            nm=U[i][2]; byrace[race(nm)].append(life); bytier[TIER[nm]].append(life)
print('판',n); tot=sum(W.values())
print('죽인 것(Writer):',{k:f'{100*v/tot:.0f}% ({v})' for k,v in W.most_common()})
print('2칸 안 적 평균(만난 뒤) 중앙',med(E['적']),'| 2칸 안 아군 중앙',med(E['아군']),'| 2칸 안에 적이 온 뒤 죽기까지 중앙',med(E['시간']),'초 n=',len(E['시간']))
print('순수 1대1(적 1.2 이하 · 아군 0.5 미만)의 몫',f"{100*st.mean(E['1v1']):.0f}%")
tb=len(E['시간'])
for k,v in E.items():
    if k.startswith('bin '): print(' ',k[4:],f'{100*len(v)/tb:.0f}%','죽기까지 중앙',med(v))
print('종족',{k:med(v) for k,v in byrace.items()}); print('단계',{k:(med(v),len(v)) for k,v in sorted(bytier.items())})

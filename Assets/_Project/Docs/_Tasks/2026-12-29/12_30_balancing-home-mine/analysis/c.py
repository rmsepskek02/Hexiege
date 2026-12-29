import io,contextlib
with contextlib.redirect_stdout(io.StringIO()): exec(open('b.py').read())
import csv
mp={int(r[0]):r[2] for r in csv.reader(open('../goldrun/maps/seeds13000.csv')) if len(r)==5 and r[0].isdigit()}
def u(g,t,T): return dict(zip(('Blue','Red'),cnt(g,T)))[t]
sc=lambda g,t:g['m'][t.lower()+'Scenario']; race=lambda g,t:g['m'][t.lower()+'Race']
def built(g,t,T): return sum(d['What']=='Built' and d['T']<=T and d['Team']==t for d in g['mine'])
print('== 3분까지 확장을 한 번도 안 한 팀'); C=Counter();N=Counter();ex=[]
for k,g in G.items():
    for t in OPP:
        if g['dur']<180: continue
        s=sc(g,t);N[s]+=1;N['광산',(g['m']['neutralMineCount']+1)//2]+=1;N['맵',mp[g['m']['mapSeed']]]+=1
        if built(g,t,180)==0: C[s]+=1;C['광산',(g['m']['neutralMineCount']+1)//2]+=1;C['맵',mp[g['m']['mapSeed']]]+=1;ex.append((k,t,g['w']==t,g['dur']))
for x in N: print('  ',x,f'{C[x]}/{N[x]}')
print('  이 팀들의 승',sum(e[2] for e in ex),'/',len(ex))
print('첫 확장 시각(중앙) 전략별');
F=defaultdict(list)
for g in G.values():
    for t in OPP:
        f=min([d['T'] for d in g['mine'] if d['Team']==t and d['What']=='Built'],default=None); F[sc(g,t)].append(f)
for s,v in sorted(F.items()): 
    w=[x for x in v if x]; print('  ',s,round(st.median(w)),'60초 안',sum(x is not None and x<=60 for x in v),'/',len(v))
wr=lambda R:(round(100*st.mean(R)) if R else None,len(R))
def boot(R):
    if len(R)<5: return ''
    b=sorted(100*st.mean(random.choices(R,k=len(R))) for _ in range(2000)); return f'[{b[50]:.0f} ~ {b[1949]:.0f}]'
random.seed(1)
print('\n== 유닛 수가 비슷할 때(차이 2기 이하) 채굴소가 더 많은 쪽의 승률')
for T in(60,90,120,150,180):
    R=[]
    for g in G.values():
        if g['dur']<T or not g['l']: continue
        a,b=mines(g,'Blue',T),mines(g,'Red',T)
        if a!=b and abs(u(g,'Blue',T)-u(g,'Red',T))<=2: R.append(float(g['w']==('Blue' if a>b else 'Red')))
    R2=[float(g['w']==('Blue' if u(g,'Blue',T)>u(g,'Red',T) else 'Red')) for g in G.values() if g['dur']>=T and g['l'] and mines(g,'Blue',T)==mines(g,'Red',T) and abs(u(g,'Blue',T)-u(g,'Red',T))>=4]
    print(T,'초: 채굴소 많은 쪽 승',wr(R),boot(R),'| 채굴소 같고 유닛 4기 이상 많은 쪽 승',wr(R2),boot(R2))
print('\n== 처음 크게 밀린 뒤 60초 안에 채굴소를 잃었나 → 끝내 이김 · 5분 미만 패배. 기운 때 유닛 차로 나눔')
for z,f in(('차이 4~6기',lambda d:d<=6),('차이 7기 이상',lambda d:d>6),('모두',lambda d:True)):
    for lost in(True,False):
        R=[];S5=[]
        for g in G.values():
            if not g['tilt'] or g['tilt'][0]>240 or g['dur']<g['tilt'][0]+60: continue
            T,t=g['tilt']; d=u(g,OPP[t],T)-u(g,t,T)
            if not f(d): continue
            q=any(T<=x[1]<=T+60 for x in g['lostiv'][t])
            if q==lost: R.append(float(g['w']==t)); S5.append(float(g['w']!=t and g['dur']<300))
        print(z,'잃음' if lost else '안 잃음','끝내 이김',wr(R),boot(R),'5분 안에 짐',wr(S5),boot(S5))
print('\n== 기운 때의 채굴소 수(밀린 팀 − 앞선 팀)별')
Q=defaultdict(list)
for g in G.values():
    if g['tilt'] and g['tilt'][0]<=240 and g['l']:
        T,t=g['tilt']; d=mines(g,t,T)-mines(g,OPP[t],T); Q['적음' if d<0 else '같음' if d==0 else '많음'].append((float(g['w']==t),float(g['w']!=t and g['dur']<300)))
for k,v in Q.items(): print(k,'끝내 이김',wr([x[0] for x in v]),boot([x[0] for x in v]),'5분 안에 짐',wr([x[1] for x in v]),boot([x[1] for x in v]))

import io,contextlib
with contextlib.redirect_stdout(io.StringIO()): exec(open('c.py').read())
L=[g for g in G.values() if g['l']]
print('== 중립 광산 수별'); 
for n in range(1,7):
    X=[g for g in G.values() if g['m']['neutralMineCount']==n]; 
    if not X: continue
    f=[]
    for g in X:
        if g['dur']>=180 and g['l']:
            a,b=mines(g,g['w'],180),mines(g,g['l'],180); f.append((a,b))
    first=[]
    for g in X:
        b=sorted((d['T'],d['Team']) for d in g['mine'] if d['What']=='Built')
        if b and g['l'] and not(len(b)>1 and b[0][0]==b[1][0]): first.append(float(b[0][1]==g['w']))
    print(n,'판',len(X),'5분 미만',sum(g['dur']<300 for g in X),f"{100*sum(g['dur']<300 for g in X)/len(X):.0f}%",'길이 중앙',md([g['dur'] for g in X]),'3분 채굴소 이긴/진',me([x[0] for x in f]),me([x[1] for x in f]),'먼저 확장한 쪽 승',wr(first),boot(first))
print('\n== 시작 채굴소(성 2칸)를 잃은 뒤 다시 지었나')
for lab,sel in(('5분 미만',lambda g:g['dur']<300),('5분 이상',lambda g:g['dur']>=300)):
    n=r=0;dl=[];left=[];w=0
    for g in L:
        if not sel(g): continue
        for t in OPP:
            for b,l,i in g['lostiv'][t]:
                if b==0:
                    n+=1; w+=g['w']==t; q=[d['T'] for d in g['mine'] if d['Team']==t and d['What']=='Built' and int(d['Tile'])==i and d['T']>l]
                    if q: r+=1; dl.append(q[0]-l)
                    else: left.append(g['dur']-l)
    print(lab,'잃음',n,'다시 지음',r,'걸린 초',sorted(round(x) for x in dl),'못 지은 채 남은 경기 시간 중앙',md(left),'그 팀이 이김',w)
def rebuilt(home):
    n=r=0
    for g in L:
        for t in OPP:
            for b,l,i in g['lostiv'][t]:
                if (b==0)==home and g['dur']-l>=45: n+=1; r+=any(d['Team']==t and d['What']=='Built' and int(d['Tile'])==i and l<d['T']<=l+45 for d in g['mine'])
    return r,n
print('잃고 45초 이상 남은 경우, 45초 안에 다시 지음: 시작 채굴소',rebuilt(True),'확장 채굴소',rebuilt(False))
print('\n== 짧게 끝난 56판 가르기(진 팀, 위에서부터 먼저 맞는 것)')
K=Counter();KK=defaultdict(list)
for k,g in G.items():
    if g['dur']>=300: continue
    t=g['l'];v=[x for x in g['lostiv'][t]]; T=g['tilt'][0] if g['tilt'] else 999
    ref=min(180,g['dur']); own=built(g,t,ref)
    c='확장을 한 번도 못 함' if own==0 else '시작 채굴소를 3분 안에 잃음' if any(x[0]==0 and x[1]<=ref for x in v) else '확장만 3분 안에 잃음' if any(x[1]<=ref for x in v) else '3분까지 잃은 적 없음'
    K[c]+=1; KK[c].append((g['m']['neutralMineCount'],sc(g,t)+' < '+sc(g,g['w'])))
for c,n in K.most_common(): print('  ',c,n,'중립 광산',sorted(Counter(x[0] for x in KK[c]).items()))
print('이긴 전략',Counter(sc(g,g['w']) for g in L if g['dur']<300).most_common()); print('진 전략',Counter(sc(g,g['l']) for g in L if g['dur']<300).most_common()); print('종족 이김',Counter(race(g,g['w']) for g in L if g['dur']<300))
print('\n== 기운 때 채굴소가 적음/같음/많음: 다른 설명을 걷어 봄')
def tab(name,f):
    Q=defaultdict(list)
    for g in L:
        if g['tilt'] and g['tilt'][0]<=240 and f(g):
            T,t=g['tilt']; d=mines(g,t,T)-mines(g,OPP[t],T); Q['적음' if d<0 else '같음' if d==0 else '많음'].append((float(g['w']==t),float(g['w']!=t and g['dur']<300)))
    print(name,{k:('끝내 이김',wr([x[0] for x in v]),'5분 안 짐',wr([x[1] for x in v])[0]) for k,v in sorted(Q.items())})
tab('원소 러시 뺌',lambda g:'Spirit-ElementalRush' not in(sc(g,'Blue'),sc(g,'Red'))); tab('유닛 차 4~6',lambda g:u(g,OPP[g['tilt'][1]],g['tilt'][0])-u(g,g['tilt'][1],g['tilt'][0])<=6); tab('유닛 차 7+',lambda g:u(g,OPP[g['tilt'][1]],g['tilt'][0])-u(g,g['tilt'][1],g['tilt'][0])>6)
tab('광산 1~2',lambda g:g['m']['neutralMineCount']<=2); tab('광산 3~6',lambda g:g['m']['neutralMineCount']>2); tab('F15',lambda g:g is G.get(('F15',g['m']['matchKey']))); tab('N15',lambda g:g is G.get(('N15',g['m']['matchKey'])))
tab('확장 전부 시작만 있음 = 진 적 없는(잃기 전) 판',lambda g:not[x for t in OPP for x in g['lostiv'][t] if x[1]<=g['tilt'][0]])

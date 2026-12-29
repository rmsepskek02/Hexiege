import io,contextlib
with contextlib.redirect_stdout(io.StringIO()): exec(open('d.py').read())
gold=lambda g,t,T:next((float(d['Gold']) for d in g['gold'] if d['Team']==t and T<=d['T']<T+60),None)
for name,home in(('시작 채굴소',True),('확장',False)):
    n=w=0;clear=[];w3=0;re45=0;clr_re=0
    for g in L:
        for t in OPP:
            for b,l,i in g['lostiv'][t]:
                if (b==0)!=home or g['dur']-l<45: continue
                n+=1; run=0;ok=None
                for T in range(2*int(l//2)+2,2*int(min(l+45,g['dur'])//2),2):
                    a,e=near(g,t,i,T,2); run=run+2 if e==0 else 0
                    if run>=6 and ok is None: ok=T-l
                r=any(d['Team']==t and d['What']=='Built' and int(d['Tile'])==i and l<d['T']<=l+45 for d in g['mine']); re45+=r
                if ok: w+=1; clr_re+=r; clear.append(ok)
    print(name,'잃고 45초 이상 남음',n,'· 그 45초 안에 2칸 이내 적이 6초 이상 없던 때가 있음',w,f'{100*w/n:.0f}%','· 처음 그렇게 된 때(중앙)',md(clear),'· 그중 45초 안에 다시 지음',clr_re,f'{100*clr_re/w:.0f}%')
A=[(g,t,l) for g in L for t in OPP for b,l,i in g['lostiv'][t] if b==0]
print('시작 채굴소를 잃은 팀',len(set((id(g),t) for g,t,_ in A)),'그중 이김',sum(g['w']==t for g,t,_ in A),'· 잃은 시각 중앙',md([x[2] for x in A]),'· 잃을 때 이미 2배·4기 이상 밀림',sum(u(g,OPP[t],l)>=2*max(1,u(g,t,l)) and u(g,OPP[t],l)-u(g,t,l)>=4 for g,t,l in A))
los=[]
for g in L:
    for t in OPP:
        for b,l,i in g['lostiv'][t]:
            if b==0:
                q=[d['T'] for d in g['mine'] if d['Team']==t and d['What']=='Built' and int(d['Tile'])==i and d['T']>l]; los.append(15*((q[0] if q else g['dur'])-l))
print('시작 채굴소가 없던 동안 못 번 골드(건당) 중앙',md(los),'평균',me(los))
z=[g for g in L for t in OPP if any(mines(g,t,T)==0 for T in range(30,int(g['dur']),5))]; print('채굴소가 0개가 된 적이 있는 팀',len(z))
zl=sum(5 for g in L for T in range(30,int(g['dur']),5) if mines(g,g['l'],T)==0); print('진 팀이 채굴소 0개로 있던 시간, 판당 초',round(zl/len(L),1),'짧은 판만',round(sum(5 for g in L if g['dur']<300 for T in range(30,int(g['dur']),5) if mines(g,g['l'],T)==0)/56,1))

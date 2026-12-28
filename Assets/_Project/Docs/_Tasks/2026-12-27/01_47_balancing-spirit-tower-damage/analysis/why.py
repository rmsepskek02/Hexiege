# 1번: 주기 5→6초가 왜 안 들었나. 정령 타워 발사 기록(UC·UT)
import pickle,statistics as st
from collections import Counter,defaultdict
D=pickle.load(open('D.pkl','rb'))
for a,cd in(('UC',5),('UT',6)):
    A=[g for g in D if g['arm']==a]
    life=busy=emp=ready=0;gaps=[];nshot=0;ov=ovn=0;dmg=0;applied_nl=Counter();unit=defaultdict(list);towers=0;never=0;firstwait=[];life_l=0;ready_l=0
    for gi,g in enumerate(A):
        sh=[s for s in g['shots'] if s['race']=='Spirit']
        end=g['m']['durationGameSec'];by=defaultdict(list)
        for s in sh: by[s['tw']].append(s); unit[(gi,s['tg'])].append(s)
        pl=sorted(g['place']);used=[]
        assign={}
        for tw in sorted(by):
            c=[p for p in pl if p not in used and p<=by[tw][0]['t']+0.3]
            p=c[0] if c else by[tw][0]['t'];used.append(p);assign[tw]=p
        rest=[p for p in pl if p not in used]
        for tw,p in list(assign.items())+[(None,p) for p in rest]:
            towers+=1
            S=by.get(tw,[]) if tw is not None else []
            if not S: never+=1;life+=end-p;ready+=end-p;life_l+=0;continue
            e=g['emp'].get(tw,0)
            L=end-p;life+=L;emp+=e
            b=sum(min(cd,end-s['t']) for s in S);busy+=b;ready+=max(0,L-b-e)
            Ll=min(end,S[-1]['t']+cd)-p;life_l+=Ll;ready_l+=max(0,Ll-b-e)
            firstwait.append(S[0]['t']-p)
            gaps+=[y['t']-x['t'] for x,y in zip(S,S[1:])]
        for s in sh:
            nshot+=1;dmg+=s['ap']
            if s['hp']==0: ov+=210-s['ap'];ovn+=1
            else: applied_nl[s['ap']]+=1
    print(f'=== {a} 주기{cd} : 타워 {towers}(한 번도 안 쏨 {never}), 발사 {nshot}, 처치 {ovn}')
    print(f' 타워 수명 합 {life:.0f}초: 재장전 {busy/life:.1%} · EMP {emp/life:.1%} · 쏠 수 있는데 안 쏨 {ready/life:.1%}  (마지막 발사까지로 자른 하한: 안 쏨 {ready_l/life_l:.1%})')
    print(f' 분당 발사 {nshot/life*60:.2f}, 낼 수 있는 최대 {60/cd:.1f} → 가동률 {nshot/life*cd:.1%}; 첫 발까지 대기 중앙 {st.median(firstwait):.0f}초')
    n=len(gaps)
    for lab,lo,hi in (('주기 딱(±0.1)',cd-0.2,cd+0.1),('주기~+2',cd+0.1,cd+2),('+2~+10',cd+2,cd+10),('+10~+30',cd+10,cd+30),('+30 넘게',cd+30,1e9)):
        k=sum(lo<x<=hi for x in gaps);print(f'   간격 {lab}: {k} ({k/n:.1%})')
    print(f' 간격 중앙 {st.median(gaps):.1f} 평균 {st.mean(gaps):.1f}; 주기 미만 {sum(x<cd-0.2 for x in gaps)}')
    print(f' 총 적용 피해 {dmg}, 처치 발의 버려진 피해 {ov} = 210×발사의 {ov/(210*nshot):.1%}; 처치 발당 평균 {ov/ovn:.0f}; 안 죽인 발의 적용 피해 {applied_nl.most_common(6)}')
    hits=Counter(len(v) for v in unit.values());tot=len(unit)
    killed=[v for v in unit.values() if v[-1]['hp']==0]
    surv=[v for v in unit.values() if v[-1]['hp']>0]
    print(f' 맞은 유닛 {tot}: 발수 분포 {dict(sorted(hits.items()))}')
    print(f'   타워가 죽인 유닛 {len(killed)}: 발수 {dict(sorted(Counter(len(v) for v in killed).items()))}')
    g2=[y['t']-x['t'] for v in unit.values() for x,y in zip(v,v[1:])]
    print(f'   같은 유닛 연속 두 발 간격: 중앙 {st.median(g2):.1f}, 주기 딱 {sum(x<=cd+0.1 for x in g2)/len(g2):.1%}')
    # 살아남은 유닛의 뒷일
    later=Counter()
    for (gi,tg),v in unit.items():
        if v[-1]['hp']==0: continue
        d=A[gi]['deaths'].get(tg)
        if d is None: later['끝까지 생존']+=1
        else:
            x=d-v[-1]['t'];later['딴 것에 죽음 ≤%d초'%cd if x<=cd else '딴 것에 죽음 그 뒤']+=1
    print(f'   타워에 맞고 타워로는 안 죽은 {len(surv)}: {dict(later)}')
    first=[v[0] for v in unit.values()]
    print(f'   첫 발에 즉사 {sum(s["hp"]==0 for s in first)/tot:.1%}')

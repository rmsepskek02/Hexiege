# Q7. 재생 모형. (가) 처치: 기록의 도착 시각(수레 3칸 안 첫 표본 −1초)에 선착순, 발수×주기. (나) 성: q5 회귀식 62.1×f×수레 + 21.7×그 밖, 기록의 실제 주둔 시각.
import sys,pickle,statistics as st,math
from load import dist
G=pickle.load(open(sys.argv[1]+'/U.pkl','rb'))
HP={'RabbitTrickster':250,'TideSpirit':380,'EmberSpirit':440,'StreamSpirit':380,'DustSpirit':540,'BoulderSpirit':880,'MushroomBomber':500,'FoxMagician':250,'EagleArcher':440}
def core(w): return [g for g in G if g['kind']=='core' and w in(g['m']['blueRace'],g['m']['redRace'])]
def hc(g):
    h='B' if g['m']['blueRace']=='Human' else 'R'
    return h,next(u for u in g['units'].values() if u['type']=='CannonCart' and u['team']==h)
def victims(g):
    h,c=hc(g);o=[]
    for v in g['units'].values():
        if v['k'] and v['k'][0]==c['id'] and v['team']!=h:
            a=next((t for t in sorted(v['pos']) if t in c['pos'] and dist(v['pos'][t],c['pos'][t])<=3),None)
            o.append((max(v['born'],(a if a is not None else v['dead']-4)-1),v))
    return sorted(o,key=lambda x:x[0])
def serve(g,atk,cyc):
    free=-1e9;out=[]
    for a,v in victims(g):
        k=math.ceil(HP[v['type']]/atk)
        done=max(free+k*cyc,a+(k-1)*cyc+0.6); free=done; out.append((a,v,k,done))
    return out
def castle(g,f,extra_shots_cyc=None,atk=186,cyc=4.0,others=1.0):
    h,c=hc(g);e='R' if h=='B' else 'B';ec=g['castle'][e];T=g['T']
    Pc={};Po={}
    for u in g['units'].values():
        if u['team']!=h: continue
        ts=sorted(u['pos'])
        for p,q in zip(ts,ts[1:]):
            if u['pos'][p]!=u['pos'][q]: continue
            d=dist(u['pos'][q],ec)
            if u['type']=='CannonCart' and d<=4: Pc[q]=2
            elif u['type']!='Tank' and (d<=1 or (u['type']=='Pistoleer' and d<=2)): Po[q]=Po.get(q,0)+2
    loss={}   # 추가 발수만큼 성에서 빠지는 수레 시간
    for a,v,k,done in serve(g,atk,cyc):
        t=int(v['dead']//2*2)
        k0=math.ceil(HP[v['type']]/186)
        if t in c['pos'] and dist(c['pos'][t],ec)<=5: loss[t]=loss.get(t,0)+(k*cyc-k0*4)
    D=0;hist=[];debt=0
    for t in range(2,int(T//2*2)+1,2):
        debt+=max(0,loss.get(t,0));
        pc=Pc.get(t,0);use=max(0,pc-debt);debt=max(0,debt-pc) if pc else debt
        r=62.1*f*use+21.7*others*Po.get(t,0);D+=r;hist.append((t,r))
        if D>=24000: return t,D
    # 기록이 끝난 뒤: 마지막 90초 평균 속도로 이어 간다(성이 수레에 계속 맞는다고 가정)
    last=[r for t,r in hist if t>T-90]
    rate=sum(last)/(2*len(last)) if last else 0
    if rate<=0: return 720,D
    return min(720,T+(24000-D)/rate),D
def q(a): return [round(x) for x in st.quantiles(a,n=4)]
if __name__=='__main__':
    for w in('Transcendence','Spirit'):
        X=core(w)
        err=[];
        for g in X:
            for a,v,k,done in serve(g,186,4): err.append(done-v['dead'])
        print(w,f'(가) 처치 시각 재현: 수레에 죽은 {len(err)}기, 모형−실제 중앙 {st.median(err):+.1f}초, ±4초 안 {sum(abs(x)<=4 for x in err)/len(err):.0%}, ±8초 안 {sum(abs(x)<=8 for x in err)/len(err):.0%}')
        W=[g for g in X if g['m'][g['m']['winner'].lower()+'Race']=='Human' and g['m']['endReason']=='CastleDestroyed']
        pr=[castle(g,1)[0] for g in W];ac=[g['T'] for g in W]
        print(f'  (나) 성 함락 시각 재현(인간이 성 깬 {len(W)}판): 실제 중앙 {st.median(ac):.0f} 모형 중앙 {st.median(pr):.0f}, 판별 오차 중앙 {st.median(p-a for p,a in zip(pr,ac)):+.0f}초 절대 {st.median(abs(p-a) for p,a in zip(pr,ac)):.0f}초; 300초 미만 실제 {sum(a<300 for a in ac)} 모형 {sum(p<300 for p in pr)}; 600초↑ 실제 {sum(a>=600 for a in ac)} 모형 {sum(p>=600 for p in pr)}')

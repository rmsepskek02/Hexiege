# ① 초반 교전을 이긴 쪽이 끝내 이긴 비율(팔별) ② 유닛이 얼마나 사나 · 왜 쌓이지 않나 ③ 12분까지 간 판의 모습
import sys,glob,statistics as st
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; sys.path.insert(0,S+'framerun')
from framelib import load,costs
C=costs('B'); med=lambda v:round(st.median(v),1) if v else None
def games(root,a): return [g for f in sorted(glob.glob(f'{root}/final/{a}-*.done')) for g in load(root,f.split('/')[-1][:-5])]
for root,arms in((S+'homerun/explore',('P0','P1','P2','P3')),(S+'framerun/explore',('A','B','C'))):
  for a in arms:
    G=games(root,a); K=costs('A') if a=='A' else C; r={90:[],120:[]}; L=[];Lq=[];fight=[];pm=[];F=[];n12=0;walk=[]
    for g in G:
      u=g['u'];m=g['m'];U={x[0]:x for x in u['units']};D=m['durationGameSec'];w=m['winner'][0];dead={d[1]:d[0] for d in u['deaths']}
      for t in r:
        k={c:sum(K[U[d[1]][2]] for d in u['deaths'] if d[0]<=t and U[d[1]][1]==c) for c in 'BR'}
        if D>t and k['B']!=k['R']: r[t].append((k['B']<k['R'])==(w=='B'))
      # 수명: 끝날 때 산 유닛은 끝까지를 넣어 「산 시간 합 / 죽은 수」로 센다
      L.append((sum(dead.get(i,D)-x[4] for i,x in U.items()),len(dead)))
      pm.append(len(U)/2/(D/60)); n12+=D>=719
      # 처음 적과 3칸 안에 들어간 뒤 죽을 때까지
      cs={}
      def cube(i): c,q=i%11,i//11; z=q-(c-(c&1))//2; return c,z,-c-z
      for t,s in u['samples']:
        P=[(i,U[i][1],cube(p)) for i,p in s]
        for i,c,p in P:
          if i not in cs and any(c2!=c and max(abs(x-y) for x,y in zip(p,q))<=3 for _,c2,q in P): cs[i]=t
      F+=[dead[i]-cs[i] for i in dead if i in cs]; walk+=[cs[i]-U[i][4] for i in cs]
    p=lambda v:f'{100*st.mean(v):.0f}%({len(v)})'
    print(f"{a} {len(G)}판 | 유닛을 덜 잃은 쪽 승: 90초 {p(r[90])} 120초 {p(r[120])} | 팀 분당 생산 {st.mean(pm):.1f} · 유닛 수명 {sum(x for x,_ in L)/sum(y for _,y in L):.0f}초 (분당 생산 x 수명 = {st.mean(pm)*sum(x for x,_ in L)/sum(y for _,y in L)/60:.1f}기) | 나와서 첫 적까지 {med(walk)}초, 적을 만난 뒤 죽기까지 중앙 {med(F)}초 | 12분 {n12}")

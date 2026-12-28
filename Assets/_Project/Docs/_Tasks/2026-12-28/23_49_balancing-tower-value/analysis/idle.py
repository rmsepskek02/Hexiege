# 생산이 왜 쉬나 (기준: P0 + 탐색 C, 채굴 10 · 값 ×0.65, 수비 행동 없음). 실행: python3 -I idle.py
import sys,glob,statistics as st
from collections import defaultdict
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; sys.path.insert(0,S+'homerun'); sys.path.insert(0,S+'framerun')
import homelib, homescore as hs, framelib
G=[]
for f in sorted(glob.glob(S+'homerun/explore/final/P0-*.done')): G+=homelib.load(S+'homerun/explore',f.split('/')[-1][:-5])
for i in (1,2,3,4): G+=framelib.load(S+'framerun/explore',f'C-frame-x-{i}')
T={'B':'Blue','R':'Red'}
acc=defaultdict(lambda:defaultdict(float)); K=('BuildingSec','Busy','Gold','Pop','Space','Ai','NoLine','PopCap')
gold=defaultdict(list); bar=defaultdict(list); prod_lines=defaultdict(list)
for g in G:
    m=g['m']; w=m['winner'][0]; mines=m['neutralMineCount']; mm=f'광산 {((mines+1)//2)*2-1}~{((mines+1)//2)*2}'
    for d in g['F'].get('Idle',[]):
        c=d['Team'][0]; side='이긴 팀' if c==w else ('진 팀' if w in 'BR' else '비김')
        win='0~4분' if d['T']<=240 else ('4~10분' if d['T']<=600 else '10분~')
        for key in ('전체',win,mm,side,win+' '+side,'전체 '+mm if False else mm+' '+win):
            for k in K: acc[key][k]+=d[k]
    for d in g['F'].get('Gold',[]): gold[(min(d['T'],600)//60, mm)].append(d['Gold'])
    for d in g['F'].get('Alive',[]):
        c=d['Team'][0]; bar[d['T']//60].append(d['Barracks']); bar[(d['T']//60,'이긴' if c==w else '진')].append(d['Barracks'])
print('판',len(G))
print('구분 | 건물시간(초) | 만듦 | 골드 | AI가 주문 안 함 | 자리 | 줄 없음 | 인구  (%)')
def row(k):
    a=acc[k]; b=a['BuildingSec']
    if b: print(f"{k:16} {b:7.0f} | "+' | '.join(f'{100*a[x]/b:.1f}' for x in ('Busy','Gold','Ai','Space','NoLine','Pop')))
for k in ('전체','0~4분','4~10분','10분~','이긴 팀','진 팀','광산 1~2','광산 3~4','광산 5~6','4~10분 이긴 팀','4~10분 진 팀','광산 1~2 4~10분','광산 3~4 4~10분','광산 5~6 4~10분'): row(k)
print('남은 골드 중앙(분, 광산):')
for mm in ('광산 1~2','광산 3~4','광산 5~6'): print(' ',mm,{int(t):round(st.median(v)) for (t,q),v in sorted(gold.items()) if q==mm})
print('생산 건물 수 평균(분):',{int(k):round(st.mean(v),2) for k,v in sorted((k,v) for k,v in bar.items() if not isinstance(k,tuple))})
for s in ('이긴','진'): print(' ',s,{int(k[0]):round(st.mean(v),2) for k,v in sorted((k,v) for k,v in bar.items() if isinstance(k,tuple) and k[1]==s)})

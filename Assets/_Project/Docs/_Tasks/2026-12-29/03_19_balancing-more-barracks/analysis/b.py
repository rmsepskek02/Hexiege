# 앞 시험 192판: 광산 묶음별 팀 평균 채굴소 · 생산 건물(살아 있는 팀), 수입별로 돌릴 수 있는 건물 수. 실행: python3 -I b.py
import sys,glob,statistics as st
from collections import defaultdict
S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/'; sys.path.insert(0,S+'valuerun')
from valuelib import load
G=[g for f in sorted(glob.glob(S+'valuerun/main/final/*.done')) for g in load(S+'valuerun/main',f.split('/')[-1][:-5])]
print('판',len(G)); A=defaultdict(list)
for g in G:
    m=(g['m']['neutralMineCount']-1)//2
    for d in g['F'].get('Alive',[]):
        if not d.get('Last'): A[m,int(d['T'])].append((d['Mines'],d['Barracks']))
for t in(60,240,420):
    for m in range(3):
        v=A[m,t]; k=st.mean(x[0] for x in v); print(f'{t//60}분 광산 {2*m+1}~{2*m+2} [{len(v)}팀] 채굴소 {k:.2f}(최대 {max(x[0] for x in v):.0f}) 생산 건물 {st.mean(x[1] for x in v):.2f} | 돌릴 수 있는 건물 '+' '.join(f'채굴{r}:{k*r/10:.1f}' for r in(10,15,20,25)))

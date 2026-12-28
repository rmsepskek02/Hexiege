# 480초 시점 팀별 생존 수·115골드 미만 비율을 표본에서 직접 다시 센다(g.py 와 다른 길).
import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/sudden')
from base import *
A,U,EV=load()
al=[];g=[]
for m in A:
    s=sample(m,480)
    if s and dur(m)>=480:
        for c in('Blue','Red'): al.append(s['units'+c]); g.append(s['gold'+c])
print('480초 팀',len(al),'생존 평균',round(st.mean(al),2),'중앙',st.median(al),'115골드 미만 %',round(100*st.mean(x<115 for x in g)),'골드 중앙',st.median(g))

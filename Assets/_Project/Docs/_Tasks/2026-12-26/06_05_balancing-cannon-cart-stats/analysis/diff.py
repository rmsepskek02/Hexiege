import sys,statistics as st
sys.argv=[sys.argv[0],sys.argv[1]]
from model import *
def won(g): return g['m'][g['m']['winner'].lower()+'Race']=='Human' and g['m']['endReason']=='CastleDestroyed'
for w in('Transcendence','Spirit'):
    for o in(1,1.5,2,3):
        d=[max(0,castle(g,124/186,atk=124,others=o)[0]-castle(g,1,others=o)[0]) if won(g) else 0 for g in core(w)]
        print(w,'공격124 · 그 밖×',o,'판별 늘어나는 시간 중앙',round(st.median(d)),'사분위',[round(x) for x in st.quantiles(d,n=4)], '300초 미만',sum(g['T']+x<300 for g,x in zip(core(w),d)))

# 문서 담당이 더한 확인: X3 에서 여우가 나오는 시각(모형)과, 12-24 A 에서 여우가 실제로 나온 시각.
import sys; sys.path.insert(0,'/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/forest_fix')
import io,contextlib
with contextlib.redirect_stdout(io.StringIO()):
    import sim3
for k in(.8,1.,1.2):
    sim3.sim2.INC['FE']=[x*k for x in(4.1,5.8,4.7,4.6,5.2)]; o,c,d=sim3.sim(sim3.X3,'FE',1,0,300); print('X3 수입',k,{a:b for a,b in c.items()},'건설',d)
with contextlib.redirect_stdout(io.StringIO()):
    exec(open('/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/forest_fix/a7.py').read().split("for name,ps in sets.items():")[0])
f=[];rows=[]
for p in sets['12-24 a']:
    for m,u in rd(p):
        S=(m['blueScenario'],m['redScenario'])
        if 'Trans-ForestExpansion' in S and 'Human-SiegeTech' in S:
            s='B' if m['blueRace']!='Human' else 'R'; t=sorted(x[4] for x in u['units'] if x[1]==s and x[2]=='FoxMagician'); f.append(t)
for i in range(4): v=[t[i] for t in f if len(t)>i]; print(f'12-24 A 여우 {i+1}번째: {len(v)}판, 중앙 {st.median(v):.0f}초')

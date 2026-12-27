# 가짜 자료(무작위 승패 · 길이)를 만들어 judge_tower.sh 와 재집계가 판정기와 같은 값을 내는지, 0 이 아닌 코드에서 재집계가 안 열리는지 본다.
import os,random,subprocess,sys,tempfile
D='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun'; sys.path.insert(0,D); import analyze_tower as A
MN=A.mines(); seen={}
def world(seed,p):
    def f(a,l,i,m):
        r=random.Random(f'{seed}-{l}-{i}'); w,g,s=r.random(),r.random(),r.random(); q=p[a] if '-s2-' not in l else (.5,.3,.15); e={}
        if a=='UT' and '-s2-' not in l and r.random()<.08: w=r.random()
        win=A.setw(m,A.Z,w<q[0]) if A.Z in(m['blueRace'],m['redRace']) else ('Blue' if w<.45 else 'Red')
        if r.random()<.02: win='Draw'
        d=r.uniform(600,720) if g<q[1] else r.uniform(120,299.99) if s<q[2] else r.uniform(300,599.99)
        return dict(winner=win,durationGameSec=round(d,2),endReason='ForcedTiles' if d>=700 else 'CastleDestroyed')
    return f
for seed in range(40):
    r=random.Random(seed); p={'UC':(.7,.4,.05),'UT':(r.choice([.55,.62,.7]),r.choice([.28,.32,.4]),.08),'UN':(r.choice([.4,.6,.7]),r.choice([.2,.4]),.05)}
    with tempfile.TemporaryDirectory(dir=D,prefix='tmp-tower-') as t:
        A.fake(t,A.P1+A.PX+A.P2,MN,world(seed,p))
        for q,fn in(('s1',A.run_s1),('x',A.run_x),('s2',A.run_s2)):
            o=[]; rc=0
            try: v=fn(t,o.append,lambda:True,MN); v=v if isinstance(v,str) else v[0]
            except A.Refuse as e: o.append(f'판정 거부: {e}'); rc=3; v='거부'
            open(f'{t}/tower-verdict-{q}.txt','w').write('\n'.join(o)+'\n'); open(f'{t}/rc-{q}','w').write(str(rc))
            x=subprocess.run([D+'/judge_tower.sh',q],env=dict(os.environ,TOWERJUDGE=t),capture_output=True,text=True)
            assert x.returncode==rc and os.path.exists(f'{t}/tower-recount-{q}.txt')==(rc==0),(seed,q,rc,x.returncode,x.stdout[-1500:],x.stderr[-800:]); seen[q,v]=seen.get((q,v),0)+1
print('판정기 → 묶음 명령 → 재집계 40벌 모두 맞음',seen)

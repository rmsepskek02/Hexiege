# X3(여우 먼저): Plan 23_09 1절 표대로 Trans-ForestExpansion 의 단계 순서 · phaseIndex · 지연만 바꾼다.
#   python3 -I make_X.py <저장소 원본> <만들 파일>     만든 뒤 스스로 검사하고 결과를 적는다.
import re,sys
from collections import Counter
src,dst=sys.argv[1:3]; raw=open(src,'rb').read(); assert b'\r' not in raw; t=raw.decode('utf-8')
HEAD='  - scenarioName: Trans-ForestExpansion\n    steps:\n'; assert t.count(HEAD)==1
def cut(t): i=t.index(HEAD)+len(HEAD); return i,t.index('    skillSlotPriority:',i)
def steps(b): L=['    - '+x for x in b.split('    - actionType')[1:]]; L=[x.replace('    - ','    - actionType',1) for x in L]; assert ''.join(L)==b; return L
i,j=cut(t); old=steps(t[i:j]); assert len(old)==17
# 표의 한 줄 = (지금 자리, 새 phaseIndex, 새 지연(쉬움, 보통, 어려움)). 13 ~ 17번은 글자 하나도 안 바꾼다.
N=lambda e,n,h:(e,n,h)
T=[(5,0,N('7.5','5','4')),(6,0,N('7.5','5','4')),(7,1,N('67.5','45','32')),(1,1,N('37.5','25','18')),(2,1,N('7.5','5','4')),(8,2,N('15','10','7')),
   (9,2,N('37.5','25','18')),(10,2,N('37.5','25','18')),(11,2,N('22.5','15','10')),(12,2,N('7.5','5','4')),(3,2,N('37.5','25','18')),(4,2,N('7.5','5','4'))]+[(k,None,None) for k in range(13,18)]
assert sorted(x[0] for x in T)==list(range(1,18))
def put(s,k,v): s,n=re.subn(rf'(?m)^(      {k}: ).*$',rf'\g<1>{v}',s); assert n==1,(k,n); return s
new=[]
for k,ph,d in T:
    s=old[k-1]
    if d:
        s=put(s,'phaseIndex',ph)
        for a,v in zip(('Easy','Normal','Hard'),d): s=put(s,'delaySeconds'+a,v)
    new.append(s)
out=t[:i]+''.join(new)+t[j:]; open(dst,'wb').write(out.encode('utf-8'))
# ── 검사: 파일을 다시 읽어서 본다 ──
u=open(dst,'rb').read().decode('utf-8'); a,b=cut(u); q=steps(u[a:b])
def scen(t): p=re.split(r'(?m)^(?=  - scenarioName: )',t); return p[0],{re.match(r'  - scenarioName: (\S+)',x)[1]:x for x in p[1:]}
h0,s0=scen(t); h1,s1=scen(u); assert h0==h1 and list(s0)==list(s1) and len(s0)==4
for n in s0: print(f'시나리오 {n}: '+('원본과 바이트까지 같음' if s0[n].encode()==s1[n].encode() else '바뀜')); assert (s0[n]!=s1[n])==(n=='Trans-ForestExpansion')
assert u[b:]==t[j:] and u[:a]==t[:i]; print('ForestExpansion 의 단계 밖(이름 · skillSlotPriority · rallyMode): 원본과 바이트까지 같음')
bare=lambda s:re.sub(r'(?m)^      (phaseIndex|delaySeconds\w+): .*\n','',s)
assert Counter(map(bare,old))==Counter(map(bare,q)) and len(q)==17; print('단계 17개의 내용 묶음: phaseIndex · 지연을 빼면 원본과 같음(순서만 다름)')
assert old[12:]==q[12:]; print('13 ~ 17번 단계: 글자까지 같음')
v=lambda s,k:(re.findall(rf'(?m)^      {k}: (\S+)$',s) or ['-'])[0]
ph=[int(v(s,'phaseIndex')) for s in q]; assert ph==sorted(ph) and set(ph)=={0,1,2,3}
for s in q:      # 쉬움 ×1.5, 어려움 ×0.7(짝수 반올림) — 기존 값의 방식
    e,n,hd=(float(v(s,'delaySeconds'+x)) for x in('Easy','Normal','Hard')); assert e==n*1.5 and hd==round(n*7/10),(e,n,hd)
for k,s in enumerate(q,1): print(f'{k:2d} P{v(s,"phaseIndex")} 행동{re.match(r"    - actionType: (.)",s)[1]} 건물{v(s,"buildingType")} 유닛{v(s,"unitType")} 연구{v(s,"upgradeGroup")}/{v(s,"upgradeStat")} 라인{v(s,"targetBuildingLine")} 목록{re.findall(r"(?m)^      - (.+)$",s)} 지연 {v(s,"delaySecondsNormal")} ({v(s,"delaySecondsEasy")} / {v(s,"delaySecondsHard")})')

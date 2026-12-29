# check4 통과선(2026-12-29, check3 를 본 뒤 · check4 첫 경기 전에 고정)
#  ① 풀기 묶음 ÷ 생산 건물 수의 중앙 2기 이상  ② 건물당 1기 미만 풀기 25% 이하  ③ 「값이 모임」 풀기는 모두 건물당 2기  ④ 0기 풀기는 예외 까닭뿐
import sys,statistics as st; S='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/valuerun'; sys.path.insert(0,S)
import valuescore as v
A=v.read([S+'/'+sys.argv[1]]); R=[d for g in A.values() for r in g.values() for k,d in r['H'] if k=='Release']
q=[(d['Put']/max(1,d['Barracks']),d['Reason'],d['Put'],d['Barracks']) for d in R]; EX=('NoIncome','NoBarracks','Enemy3','Time45')
a=st.median(x[0] for x in q)>=2; b=sum(x[0]<1 for x in q)/len(q)<=.25; c=all(x[0]>=2 for x in q if x[1]=='Gold'); d=not[x for x in q if x[2]==0 and x[1] not in EX]
print(len(q),'번 · 건물당 중앙',st.median(x[0] for x in q),'· 1기 미만',sum(x[0]<1 for x in q),'·',[a,b,c,d],'통과' if all((a,b,c,d)) else '어김')

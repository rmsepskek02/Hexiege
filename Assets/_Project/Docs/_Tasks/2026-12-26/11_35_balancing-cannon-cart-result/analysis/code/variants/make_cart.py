# 수레 공격력 186 → 124 변형을 만들고, 저장소 원본과의 차이가 정확히 그 한 줄인지 검사한다. 원본은 읽기만 한다.
#   python3 -I make_cart.py make|check
import sys,re,hashlib
R='/home/user/Hexiege/Assets/_Project/Resources/Config/UnitStatsConfig.asset'
V='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/variants/cart/UnitStatsConfig.asset'
A=open(R,'rb').read()
at=[m.start() for m in re.finditer(rb'(?m)^  - unitType: 7\r?$',A)]; assert len(at)==1,'unitType 7 이 하나가 아님'
end=A.index(b'\n  - unitType:',at[0]+5); blk=A[at[0]:end]; assert blk.count(b'attackPower: 186')==1 and blk.count(b'attackPower:')==1
W=A[:at[0]]+blk.replace(b'attackPower: 186',b'attackPower: 124')+A[end:]
if sys.argv[1]=='make': open(V,'xb').write(W)
B=open(V,'rb').read(); a,b=A.split(b'\n'),B.split(b'\n'); d=[(i+1,x,y) for i,(x,y) in enumerate(zip(a,b)) if x!=y]
assert B==W and len(a)==len(b) and len(d)==1 and d[0][1].strip()==b'attackPower: 186' and d[0][2].strip()==b'attackPower: 124',d
assert a[max(j for j in range(d[0][0]) if a[j].startswith(b'  - unitType:'))]==b'  - unitType: 7'
print('차이 한 줄:',d[0][0],'번째 줄',d[0][1].decode().strip(),'→',d[0][2].decode().strip(),'· 원본',hashlib.md5(A).hexdigest(),'· 변형',hashlib.md5(B).hexdigest())

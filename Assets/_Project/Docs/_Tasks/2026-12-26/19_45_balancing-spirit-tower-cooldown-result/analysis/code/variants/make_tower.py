# 정령 방어 타워 주기 변형(UT 5→6, UN 5→3600)을 만들고, 저장소 원본과의 차이가 정확히 그 한 줄인지 검사한다. 원본은 읽기만 한다.
#   python3 -I make_tower.py make|check
import sys,re,hashlib
R='/home/user/Hexiege/Assets/_Project/Resources/Config/BuildingStatsConfig.asset'
V='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/variants/tower/'
F={'UT':b'6','UN':b'3600'}; OLD=b'spiritAttackCooldown: 5'
A=open(R,'rb').read(); md=lambda x:hashlib.md5(x).hexdigest(); assert md(A)=='ba4214cdb5b9e9793b0ca08235b1ce1f','원본 지문이 다름'
at=[m.start() for m in re.finditer(rb'(?m)^  - buildingType: 2$',A)]; assert len(at)==1,'buildingType 2 가 하나가 아님'
end=A.index(b'\n  - buildingType:',at[0]+5); blk=A[at[0]:end]; L=blk.split(b'\n'); assert L.count(b'    '+OLD)==1 and blk.count(b'spiritAttackCooldown:')==1
for arm,v in F.items():
    new=b'spiritAttackCooldown: '+v; W=A[:at[0]]+blk.replace(OLD,new)+A[end:]; p=V+f'BuildingStatsConfig.{arm}.asset'
    if sys.argv[1]=='make': open(p,'xb').write(W)
    B=open(p,'rb').read(); a,b=A.split(b'\n'),B.split(b'\n'); d=[i for i,(x,y) in enumerate(zip(a,b)) if x!=y]
    assert B==W and len(a)==len(b) and len(d)==1 and a[d[0]]==b'    '+OLD and b[d[0]]==b'    '+new,d
    assert a[max(j for j in range(d[0]) if a[j].startswith(b'  - buildingType:'))]==b'  - buildingType: 2'
    print(f'{arm} 차이 한 줄: {d[0]+1}번째 줄',a[d[0]].decode().strip(),'→',b[d[0]].decode().strip(),'· 원본',md(A),'· 변형',md(B))

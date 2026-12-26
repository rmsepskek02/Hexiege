# 설정 에셋에서 유닛 · 건물 수치를 읽는다(정본)
import re
from load import S
P='/home/user/Hexiege/Assets/_Project/Resources/Config/'
ENUM=dict(re.findall(r'^\s*(\w+)\s*=\s*(\d+),?',open('/home/user/Hexiege/Assets/_Project/Scripts/Domain/Unit/UnitType.cs').read(),re.M))
NAME={int(v):k for k,v in ENUM.items()}
U={}
for b in open(P+'UnitStatsConfig.asset').read().split('  - unitType: ')[1:]:
    d={k:float(v) for k,v in re.findall(r'(\w+): ([-\d.]+)',b)};d['hits']=max(1,len(re.findall(r'\n    - ([\d.]+)',b)))
    U[NAME[int(b.split(chr(10))[0])]]=d

# 로그의 「맵 준비 완료」 줄에서 시드 → 맵 종류
import gzip,re,glob,json
from load import F
M={}
for p in glob.glob(F+'*.key.log.gz'):
    for l in gzip.open(p,'rt',errors='replace'):
        m=re.search(r'Event=MapPreparationSucceeded.*Seed=(\d+), MapType=(\w+), NeutralMineCount=(\d+)',l)
        if m: M[int(m[1])]=m[2]
json.dump(M,open('maps.json','w'));print(len(M))

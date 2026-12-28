from lane import *
print('설정 수',len(SET))
for L in(12,16,20):
  for K in(2,3):
    for sp in(1.0,):
      print(L,K,stats(runs(2,L=L,K=K)),flush=True)

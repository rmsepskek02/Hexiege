from common import *
print('UC',fmt(goals(cells('UC'))));print('U ',fmt(goals(cells('U'))))
print('ref80 ',fmt(goals([(g,1) for g in D['Uref']])))
print('old cross96',fmt(goals([(g,1) for g in D['Ucross_old']])))
for k in('Uref','Ucross_old','UCguard'):
    print(k,Counter((scen(g,'Blue'),scen(g,'Red')) for g in D[k]).most_common(3),len(Counter((scen(g,'Blue'),scen(g,'Red')) for g in D[k])))
    print(k,Counter(s for g in D[k] for s in(scen(g,'Blue'),scen(g,'Red'))))
print(D['Uref'][0]['m'].keys())
print({k:len(v) for k,v in D['Uref'][0]['ev'].items()})
for k in('REBUILD','STEPSTALL','STEPEND','LOST','TODO','UNITTURN','REBUILDWAIT','SKIPLAB','MINE-WAIT'):
    for g in D['Uref']:
        if g['ev'].get(k): print(k,g['ev'][k][:2]);break

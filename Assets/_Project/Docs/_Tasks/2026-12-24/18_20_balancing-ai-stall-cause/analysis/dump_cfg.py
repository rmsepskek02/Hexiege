import re,sys
P='/home/user/Hexiege/Assets/_Project/'
def enum(f):
    d={};n=-1
    s=open(f,encoding='utf-8-sig').read(); s=re.sub(r'//.*','',s); b=s[s.index('enum'):]; b=b[b.index('{')+1:b.index('}')]
    for x in b.split(','):
        x=x.strip()
        if not x: continue
        if '=' in x: k,v=x.split('='); n=int(v); k=k.strip()
        else: n+=1;k=x
        d[n]=k
    return d
U=enum(P+'Scripts/Domain/Unit/UnitType.cs'); B=enum(P+'Scripts/Domain/Building/BuildingType.cs')
def stats(f,key,start='_stats:'):
    out=[];cur=None
    for l in open(f):
        m=re.match(r'  - (\w+): (\S+)',l)
        if m: cur={m[1]:m[2]};out.append(cur);continue
        m=re.match(r'    (\w+): ?(\S*)',l)
        if m and cur is not None: cur[m[1]]=m[2]
    return out
US={U[int(x['unitType'])]:x for x in stats(P+'Resources/Config/UnitStatsConfig.asset','unitType') if 'unitType' in x}
BS={B[int(x['buildingType'])]:x for x in stats(P+'Resources/Config/BuildingStatsConfig.asset','buildingType') if 'buildingType' in x and 'humanMaxHp' in x}
def scen(f):
    res={};name=None;steps=None
    for l in open(f):
        m=re.match(r'  - scenarioName: (\S+)',l)
        if m: name=m[1];res[name]=dict(steps=[],other=[]);continue
        if not name: continue
        m=re.match(r'    - (\w+): (\S+)',l)
        if m: res[name]['steps'].append({m[1]:m[2],'pattern':[]});continue
        m=re.match(r'      (\w+): (\S+)',l)
        if m and res[name]['steps']: res[name]['steps'][-1][m[1]]=m[2];continue
        m=re.match(r'      - (\d+)',l)
        if m: res[name]['steps'][-1]['pattern'].append(U[int(m[1])]);continue
        res[name]['other'].append(l.strip())
    return res
if __name__=='__main__':
    print('UNITS: name hp atk range speed cd hitN def prodT gold pop')
    for k,x in US.items():
        print(k,*[x.get(c) for c in('maxHp','attackPower','attackRange','moveSpeed','attackCooldown','defense','productionTime','goldCost','populationCost')])
    print('BUILDINGS'); 
    for k,x in BS.items(): print(k,x['humanMaxHp'],x['humanGoldCost'],x['spiritGoldCost'],x['transcendenceGoldCost'],'up',x['upgradeCost'])
    files=[P+'Resources/Config/AIScenarioConfig_%s.asset'%r for r in('Human','Spirit','Transcendence')]+sys.argv[1:]
    for f in files:
        for n,s in scen(f).items():
            print('==',n,' '.join(s['other']))
            t=0
            for st in s['steps']:
                a=int(st['actionType']);t+=float(st['delaySecondsNormal'])
                w=['Place '+B[int(st['buildingType'])],'Upgr ->'+B[int(st['buildingType'])],'Prod '+'/'.join(st['pattern'] or [U[int(st['unitType'])]]),'Research g%s s%s'%(st.get('upgradeGroup'),st.get('upgradeStat'))][a]
                print('  P%s L%s +%s =%s %s'%(st['phaseIndex'],st['targetBuildingLine'],st['delaySecondsNormal'],t,w))

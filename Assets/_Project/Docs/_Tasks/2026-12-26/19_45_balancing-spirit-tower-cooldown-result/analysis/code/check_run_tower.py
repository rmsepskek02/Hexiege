#!/usr/bin/env python3
# 한 묶음이 끝날 때의 검사. 승패 · 길이 · 발사 수는 적지 않는다(이상이 있을 때만 어떤 검사가 틀렸는지 적는다).
#   python3 -I check_run_tower.py <결과 폴더> <팔> <목록>      0 = 이상 없음, 1 = 이상
import gzip,json,os,re,sys
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
from retcommon import play_errors
CD={'UC':5.0,'UT':6.0,'UN':3600.0}; KV=re.compile(r'(\w+)=(\S*)')
def tower(key,games):
    """key.log.gz → 경기마다 (정령 주기, 인간 주기, 초월 주기, 정령 타워 발사 수). 경기 차례는 TOWERCD 줄로 가른다"""
    o=[]
    for l in gzip.open(key,'rt',errors='replace'):
        if l.startswith('[Balancing] TOWERCD '):
            d=dict(KV.findall(l)); o.append([d['Match'],float(d['Spirit']),float(d['Human']),float(d['Trans']),None])
        elif '[TOWER-ARC] End' in l and 'Event=End' in l:
            if not o or o[-1][4] is not None: return None
            o[-1][4]=int(re.search(r'Spirit=fires:(\d+)',l)[1])
    return o if [x[0] for x in o]==[m['matchKey'] for m in games] and all(x[4] is not None for x in o) else None
def placed(m,race): return sum((m.get('buildingsPlacedByType'+s) or {}).get('AutoTower',0) for s in('Blue','Red') if m[s.lower()+'Race']==race)
def check(root,arm,lst):
    F=f'{root}/final/{arm}-{lst}'; bad=[]; G=[json.loads(x) for x in open(F+'.jsonl',encoding='utf-8-sig') if x.strip()]; t=tower(F+'.key.log.gz',G)
    if t is None: bad.append('TOWERCD · TOWER-ARC End 줄이 경기와 짝이 안 맞음')
    else:
        if any(x[1]!=CD[arm] for x in t): bad.append(f'경기에서 읽힌 정령 타워 주기가 {CD[arm]:g} 이 아님: {sorted({x[1] for x in t})}')
        if any(x[2:4]!=[5.0,5.0] for x in t): bad.append('인간 · 초월 타워 주기가 5 가 아님')
        if any(x[4] and not placed(m,'Spirit') for x,m in zip(t,G)): bad.append('정령 타워가 없는데 발사 기록이 있음')
        if arm=='UN' and any(x[4]>placed(m,'Spirit') for x,m in zip(t,G)): bad.append('UN 인데 타워 수보다 많이 쏨')
    if '-s2-' in lst and any(placed(m,'Spirit') for m in G): bad.append('2단계 대진에 정령 타워가 있음')
    if any(m['winner'] not in('Blue','Red','Draw') or m['endReason'] in('Timeout','Error','None') or m['error'] for m in G): bad.append('끝나지 않은 판이 있음')
    e=play_errors(f'{root}/arm/{arm}-{lst}.log.gz')
    if e!=(0,0): bad.append(f'첫 경기 시작 뒤 새 예외 {e[0]} · 새 [ERROR] 줄 {e[1]}')
    return bad,G,t
if __name__=='__main__':
    b,_,_=check(*sys.argv[1:4]); print(' · '.join(b) or '맞음'); sys.exit(bool(b))

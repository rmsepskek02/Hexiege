#!/usr/bin/env python3
# 정령 타워 주기 시험 재집계 — 판정기와 따로 짠 셈(판정기 · retcommon 을 부르지 않는다). 보통 judge_tower.sh 가 부른다.
#   python3 -I recount_tower.py <s1|x|s2> [결과 폴더]
# tower-verdict-<단계>.txt 의 마지막 줄이 「판정기 종료 코드 0」일 때만 결과를 연다. 센 값이 판정 글의 숫자와 다르면 종료 코드 1.
import glob,json,re,sys
D='/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun'; st=sys.argv[1]; root=sys.argv[2] if len(sys.argv)>2 else D; assert st in('s1','x','s2')
try: text=open(f'{root}/tower-verdict-{st}.txt').read()
except OSError: sys.exit('판정 글이 없어 재집계를 열지 않는다')
if text.strip().split('\n')[-1]!='판정기 종료 코드 0': sys.exit('판정기가 0 으로 끝나지 않아 재집계를 열지 않는다')
rows=[]
for tag in('s1','x','s2'):
    for p in sorted(glob.glob(f'{root}/final/U?-tower-{tag}-*.jsonl')):
        if p.endswith('-units.jsonl'): continue
        arm=p.split('/')[-1][:2]
        if tag=='x' and f'256짝' not in text and not(st=='s2' and '1단계 + 추가' in text): continue
        if tag=='s2' and st!='s2': continue
        for line in open(p,encoding='utf-8-sig'):
            if not line.strip(): continue
            g=json.loads(line); b,r,seed,bi,ri=g['specLine'].split(','); names=(f'{b}{bi}',f'{r}{ri}')
            win={'Blue':names[0],'Red':names[1]}.get(g['winner']); rows.append(dict(arm=arm,tag=tag,seed=seed,names=names,win=win,sec=g['durationGameSec'],forced=g['endReason'][:6]=='Forced'))
bad=[]
def same(what,mine,pattern):
    """판정 글에서 같은 숫자를 찾아 견준다"""
    m=re.search(pattern,text); ok=bool(m) and all(abs(float(x)-float(y))<=.0501 for x,y in zip(m.groups(),mine)); print(f'{what}: {mine} — '+('판정 글과 같음' if ok else f'판정 글과 다름({m and m.groups()})')); ok or bad.append(what)
if st!='s2':
    print(f'== 재집계 {st} =='); tags=('s1',) if st=='s1' else ('s1','x'); need=128*len(tags); T={}
    for r in rows:
        if r['tag'] in tags: T.setdefault((r['seed'],)+r['names'],{})[r['arm']]=r
    assert len(T)==need and len({k[0] for k in T})==need,'짝 수'
    A={a:dict(w={k for k,v in T.items() if a in v and v[a]['win']=='Spirit1'},l={k for k,v in T.items() if a in v and not v[a]['sec']<600},s={k for k,v in T.items() if a in v and v[a]['sec']<300}) for a in('UC','UT','UN')}
    body=text if st=='s1' else text[text.index('256짝'):]; whole=text; text=body
    e1=len(A['UC']['w']-A['UT']['w'])-len(A['UT']['w']-A['UC']['w']); e2=len(A['UC']['l']-A['UT']['l'])-len(A['UT']['l']-A['UC']['l']); g2=len(A['UT']['s']-A['UC']['s'])-len(A['UC']['s']-A['UT']['s']); g1=len(A['UT']['w'])
    same('E1 순감소',(e1,),r'E1 TowerElite 승의 순감소 ([+-]\d+)'); same('E2 순감소',(e2,),r'E2 600초 이상의 순감소 ([+-]\d+)'); same('G1 UT 의 승',(g1,),r'G1 UT 의 TowerElite 승 (\d+)/'); same('G2 순증가',(g2,),r'G2 300초 미만의 순증가 ([+-]\d+)')
    hi=(13,12,45,10) if st=='s1' else (24,22,90,20); lo=(4,4) if st=='s1' else (13,12)
    fail=e1<=lo[0] or e2<=lo[1] or g1<hi[2] or g2>hi[3]; ok=e1>=hi[0] and e2>=hi[1] and not fail; v='어김' if fail else '통과' if ok else '애매' if st=='s1' else '효과 불명'
    m=re.search(r'## (?:1단계|합산) 최종: (.+?) \(',text); print('판정:',v,'—','판정 글과 같음' if m and m[1]==v else '판정 글과 다름'); (m and m[1]==v) or bad.append('판정')
    if st=='s1':
        d1=len(A['UC']['w']-A['UN']['w'])-len(A['UN']['w']-A['UC']['w']); d2=len(A['UC']['l']-A['UN']['l'])-len(A['UN']['l']-A['UC']['l']); d='D1' if d1>12 or d2>11 else 'D2' if max(d1,d2)<5 else 'D3'; same('진단 순감소(승, 600초)',(d1,d2),r'원인 진단[\s\S]*?순감소 ([+-]\d+)[\s\S]*?순감소 ([+-]\d+)'); f'진단 {d}:' in text or bad.append('진단'); print('진단:',d)
else:
    print('== 재집계 s2 ==')
    def rate(arm,f,only):
        """칸마다 비율을 먼저 내고 칸끼리 고르게 평균(%)"""
        c={}
        for r in rows:
            if (r['tag']=='s2' or r['arm']==arm) and any(only in n for n in r['names']): c.setdefault(r['names'],[]).append(bool(f(r)))
        return 100*sum(sum(v)/len(v) for v in c.values())/len(c),len(c)
    v={}
    for a in('UC','UT'):
        x,k=rate(a,lambda r:(r['win'] or '').startswith('Human'),'Human'); assert k==64,k; v[a]=x
    same('G3 인간 승률',(v['UC'],v['UT']),r'인간 승률 UC ([\d.]+)% · UT ([\d.]+)%')
    for name,f,o,pat in(('300초 미만',lambda r:r['sec']<300,'','300초 미만\\(15% 이하\\)'),('600초 이상',lambda r:r['sec']>=600,'','600초 이상\\(30% 이하\\)'),('강제 판정',lambda r:r['forced'],'','12분 강제 판정\\(15% 이하\\)'),('정령 승률',lambda r:(r['win'] or '').startswith('Spirit'),'Spirit','종족 승률 Spirit[^:]*'),('초월 승률',lambda r:(r['win'] or '').startswith('Trans'),'Trans','종족 승률 Transcendence[^:]*')):
        same(name,tuple(rate(a,f,o)[0] for a in('UC','UT')),pat+r': UC ([\d.]+) ±[\d.]+% · UT ([\d.]+) ±')
    w='최종 통과' if v['UT']>=45-1e-9 or v['UT']>=v['UC']-1e-9 else '어김'; ok=f'## 최종: {w} ' in text; print('판정:',w,'—','판정 글과 같음' if ok else '판정 글과 다름'); ok or bad.append('판정')
print('재집계 결과:','모두 같음' if not bad else '다른 것 '+', '.join(bad)); sys.exit(bool(bad))

# 성적표에 더할 지표의 지금 값. 실행: python3 metric.py
exec(open(__file__.replace('metric','tilt')).read().split('res={}')[0])
for a in 'BCD':
    held=[]; back=[]; alive=[]; stall=[]; longest=[]; tw=[]
    for g in G[a]:
        m=g['m']; s=state(g); tl=tilt(g); w=m['winner'][0]
        tw.append(sum(max([d['Towers'] for d in g['F'].get('Alive',[]) if d['Team']==T[c]] or [0]) for c in 'BR'))
        # 멈춤: 땅 차가 3칸 안에서만 움직이고 양 성 체력이 그대로인 가장 긴 구간
        best=0; i=0
        for j in range(len(s)):
            while True:
                seg=s[i:j+1]; d=[x['BlueTiles']-x['RedTiles'] for x in seg]
                if max(d)-min(d)<=3 and seg[0]['BlueHp']==seg[-1]['BlueHp'] and seg[0]['RedHp']==seg[-1]['RedHp']: break
                i+=1
            best=max(best,s[j]['T']-s[i]['T'])
        longest.append(best)
        if not tl: continue
        t,L=tl; W=O[L]
        if L!=w: held.append(m['durationGameSec']-t)
        ok=[x['T']>t and x[T[L]+'Units']>=x[T[W]+'Units']>0 for x in s]
        back.append(any(all(ok[k:k+3]) and len(ok[k:k+3])==3 for k in range(len(ok))))
        v=[x for x in s if x['T']==t+60]
        if v: alive.append(v[0][T[L]+'Units'])
    print(a,'| 밀린 뒤 버틴 초(끝내 진 판) 중앙',med(held),f'({len(held)})','| 30초 이상 유닛 수를 되찾음',pct(back),
          '| 밀리고 60초 뒤 진 쪽 생존 중앙',med(alive),'| 가장 긴 멈춤 중앙(초)',med(longest),'90초 넘는 판',pct([x>90 for x in longest]),'| 판당 타워(팀별 최대의 합) 평균',mean(tw))

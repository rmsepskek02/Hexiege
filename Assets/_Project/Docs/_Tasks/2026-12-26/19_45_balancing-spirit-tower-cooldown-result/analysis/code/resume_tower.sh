#!/bin/bash
# 사용: resume_tower.sh <일정 s1|x|s2> — 처음 시작과 컨테이너 재시작 뒤 이어 돌리기를 모두 이것으로 한다.
#   준비 지문 확인 → 덧층 다시 붙이기 → 설정을 원본으로 → 소스 확인 → 끝난 묶음은 두고 끊긴 묶음 조각만 치움(보지 않는다) → 두 사본의 일정을 켬.
#   x · s2 는 앞 단계의 판정이 허락할 때만 켠다(analyze_tower.py gate). 확인 경기(chk · chkr)는 TOWEROUT 을 줄 때만.
. /tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/tower_lib.sh; Q=$1; O=${TOWEROUT:-$D}
BASE=/tmp/claude-0/-home-user-Hexiege/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/buildcheck/proj
cd $D; [[ $Q =~ ^(s1|x|s2|chk|chkr)$ && -s sched-tower-$Q-1.txt ]] || { echo "인자 오류"; exit 1; }
if [ $O = $D ]; then
  [[ $Q =~ ^(s1|x|s2)$ ]] || { echo "확인 일정은 본시험 폴더에서 돌리지 않음"; exit 1; }
  md5sum -c --quiet tower-ready.md5 || { echo "준비 지문과 다름"; exit 1; }
  [ $Q = s1 ] || python3 -I analyze_tower.py gate $Q || { echo "앞 단계의 판정이 $Q 를 허락하지 않음"; exit 1; }
fi
[ -e $O/STOP-tower ] && { echo "STOP-tower 있음: 먼저 원인 확인"; cat $O/STOP-tower; exit 1; }
pgrep -f 'Editor/Unity -batchmode' > /dev/null && { echo "Unity 가 이미 돌고 있음"; exit 1; }
pgrep -f 'seq_tower.sh [12]' > /dev/null && { echo "일정 스크립트가 이미 돌고 있음"; exit 1; }
[ -d $BASE/Assets ] || { echo "바탕 사본 없음"; exit 1; }
A=$O/aborted-tower-$(date -u +%m%dT%H%M%SZ); mkdir -p $O
for r in 1 2; do
  M=$S/racerun/m$r
  mountpoint -q $M || { mount -t overlay overlay -o lowerdir=$BASE,upperdir=$S/racerun/up$r,workdir=$S/racerun/wk$r $M || exit 1; echo "사본 $r 다시 붙임"; }
  rm -f $M/Temp/UnityLockfile
  restore_orig $r || { echo "사본 $r 되돌리기 실패"; exit 1; }
  ./check_src_tower.sh $r || exit 1
  while read -r v l; do N=$v-$l; [ -e $O/final/$N.done ] && continue
    for f in $O/arm/$N.* $O/final/$N.* $O/final/$N-* $M/Logs/$N.* $M/Logs/$N-*; do [ -e $f ] || continue
      d=$A/$(basename $(dirname $f)); mkdir -p $d; mv $f $d/ || exit 1; echo "치움 $f"; done
  done < sched-tower-$Q-$r.txt
done
[ -d $A ] && w="끊긴 조각은 보지 않고 $(basename $A) 로 옮김" || w="치울 조각 없음"
echo "[시작 · 재개 $Q] $w $(date -u +%FT%TZ)" >> $O/arm-runs-tower.txt
for r in 1 2; do setsid nohup ./seq_tower.sh $r $Q > $O/seq$r-tower-$Q.out 2>&1 < /dev/null & done
echo "켬: $Q"

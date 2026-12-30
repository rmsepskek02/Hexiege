#!/bin/bash
# 사용: resume_siege.sh <chk|add|bear|x> <결과 폴더 이름> — 처음 시작과 재시작 뒤 이어 돌리기를 모두 이것으로 한다.
#   점검 = chk check1(다시 하면 check2 …) · 존재 확인이 안 됐을 때의 추가 G15 4판 = add add1 · 곰이 타워와 싸우는 것을 보는 추가 8판씩 두 팔 = bear bear1 · 본 시험 = x main
#   준비 지문 확인 → 덧층 다시 붙이기 → 설정을 원본으로 → 소스 확인 → 끊긴 묶음 조각만 치움(옮김) → 두 사본의 일정을 켬.
. "$(dirname "$(readlink -f "$0")")/siege_lib.sh"; Q=$1
[[ $Q =~ ^(chk|add|bear|x)$ && $2 =~ ^[a-z0-9-]+$ && -s $D/sched-$Q-1.txt ]] || { echo "인자 오류"; exit 1; }
[ $Q != x ] || [ $2 = main ] || { echo "본 시험의 결과 폴더는 main"; exit 1; }
export SIEGEOUT=$D/$2; O=$SIEGEOUT; cd $D
md5sum -c --quiet ready.md5 || { echo "준비 지문과 다름"; exit 1; }
[ -e $O/STOP-siege ] && { echo "STOP-siege 있음: 먼저 원인 확인"; cat $O/STOP-siege; exit 1; }
pgrep -f '[E]ditor/Unity -batchmode' > /dev/null && { echo "Unity 가 이미 돌고 있음"; exit 1; }
pgrep -f '[s]eq_siege.sh [12]' > /dev/null && { echo "일정 스크립트가 이미 돌고 있음"; exit 1; }
[ -d $BASE/Assets ] || { echo "바탕 사본 없음"; exit 1; }
A=$O/aborted-$(date -u +%m%dT%H%M%SZ); mkdir -p $O
for r in 1 2; do
  M=$S/racerun/m$r
  mkdir -p $M $S/racerun/up$r $S/racerun/wk$r
  mountpoint -q $M || { mount -t overlay overlay -o lowerdir=$BASE,upperdir=$S/racerun/up$r,workdir=$S/racerun/wk$r $M || exit 1; echo "사본 $r 다시 붙임"; }
  [ -e $M/Temp/UnityLockfile ] && rm -f $M/Temp/UnityLockfile
  restore_orig $r || { echo "사본 $r 되돌리기 실패"; exit 1; }
  ./check_src_siege.sh $r || exit 1
  while read -r v l; do N=$v-$l; [ -e $O/final/$N.done ] && continue
    # 다른 회차(점검을 새로 할 때)의 완주한 결과가 사본 Logs 에 남아 있으면 그것도 옮겨 이름이 겹치지 않게 한다(원본은 그 회차 final 에 있다)
    for f in $O/arm/$N.* $O/final/$N.* $O/final/$N-* $M/Logs/$N.* $M/Logs/$N-*; do [ -e $f ] || continue
      d=$A/$(basename $(dirname $f)); mkdir -p $d; mv $f $d/ || exit 1; echo "치움 $f"; done
  done < sched-$Q-$r.txt
done
echo "[시작 · 재개 $Q] 배속 $(scale) $(date -u +%FT%TZ)" >> $O/arm-runs-siege.txt
for r in 1 2; do setsid nohup ./seq_siege.sh $r $Q > $O/seq$r-$Q.out 2>&1 < /dev/null & done
echo "켬: $Q → $O"

#!/bin/bash
# 사용: resume_cart.sh cart (본시험 전용) — 컨테이너 재시작 뒤 이어 돌리기. 덧층을 다시 붙이고, 유닛 수치를 원본으로 되돌리고, 끊긴 묶음 조각을 치우고, 두 사본의 일정을 다시 켠다.
. /tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/cart_lib.sh; Q=$1
BASE=/tmp/claude-0/-home-user-Hexiege/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/buildcheck/proj
cd $D; [ "$Q" = cart ] && [ -s sched-$Q-1.txt ] || { echo "인자 오류"; exit 1; }
[ -e STOP-cart ] && { echo "STOP-cart 있음: 먼저 원인 확인"; cat STOP-cart; exit 1; }
pgrep -f 'Editor/Unity -batchmode' > /dev/null && { echo "Unity 가 이미 돌고 있음"; exit 1; }
pgrep -f 'seq_cart.sh [12]' > /dev/null && { echo "일정 스크립트가 이미 돌고 있음"; exit 1; }
[ -d $BASE/Assets ] || { echo "바탕 사본 없음"; exit 1; }
A=aborted-cart-$(date -u +%m%dT%H%MZ)
for r in 1 2; do
  M=$S/racerun/m$r
  mountpoint -q $M || mount -t overlay overlay -o lowerdir=$BASE,upperdir=$S/racerun/up$r,workdir=$S/racerun/wk$r $M || exit 1
  rm -f $M/Temp/UnityLockfile
  restore_orig $r || { echo "사본 $r 되돌리기 실패"; exit 1; }
  ./check_src_cart.sh $r || exit 1
  while read -r v l; do N=$v-$l; [ -e final/$N.done ] && continue
    for f in arm/$N.* final/$N.* final/$N-* $M/Logs/$N.* $M/Logs/$N-*; do [ -e $f ] || continue
      d=$A/$(basename $(dirname $f)); mkdir -p $d; mv $f $d/; echo "치움 $f"; done
  done < sched-$Q-$r.txt
done
echo "[재개] 컨테이너 재시작 → 끊긴 조각은 보지 않고 $A 로 옮기고 이어서 돌림 $(date -u +%FT%TZ)" >> arm-runs-cart.txt
for r in 1 2; do setsid nohup ./seq_cart.sh $r $Q > seq$r-$Q.out 2>&1 < /dev/null & done

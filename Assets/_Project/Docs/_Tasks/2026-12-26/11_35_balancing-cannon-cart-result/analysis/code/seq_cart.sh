#!/bin/bash
# 사용: seq_cart.sh <사본 1|2> <일정 이름 cart|cart-chk> — sched-<이름>-<사본>.txt 를 위에서부터 돌린다.
# 하나라도 실패하면 다음으로 넘어가지 않는다. 이미 완주한 묶음(final/*.done)은 건너뛰므로, 멈춘 뒤 다시 켤 수 있다.
D=/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun; O=${CARTOUT:-$D}; Q=$D/sched-$2-$1.txt
[[ $1 =~ ^[12]$ && -s $Q ]] || { echo "인자 오류"; exit 1; }
while read -r v l <&9; do [ -e $O/final/$v-$l.done ] && continue; $D/run_arm_cart.sh $1 $v $l || exit 1; done 9< $Q
echo "[사본 $1] 일정 $2 끝까지 $(date -u +%FT%TZ)" >> $O/arm-runs-cart.txt

#!/bin/bash
# 사용: seq_value.sh <사본 1|2> <일정 chk|add|x> — sched-<일정>-<사본>.txt 를 위에서부터 돌린다. 완주한 묶음과 멈춘 팔(STOP-arm-<팔>)의 묶음은 건너뛴다. 보통 resume_value.sh 가 부른다.
D=/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/valuerun; O=${VALUEOUT:?}; Q=$D/sched-$2-$1.txt
[[ $1 =~ ^[12]$ && -s $Q ]] || { echo "인자 오류"; exit 1; }
K=; trap '[ -n "$K" ] && kill -TERM $K 2>/dev/null && wait $K; exit 143' TERM INT HUP
while read -r v l <&9; do [ -e $O/final/$v-$l.done ] && continue
 [ -e $O/STOP-arm-$v ] && { echo "[사본 $1] 건너뜀 $v $l (그 팔은 멈춤) $(date -u +%FT%TZ)" >> $O/arm-runs-value.txt; continue; }
 $D/run_arm_value.sh $1 $v $l 9<&- & K=$!; wait $K || exit 1; K=; [ $2 != x ] || $D/stop_check.sh $1 9<&- || exit 1; done 9< $Q
echo "[사본 $1] 일정 $2 끝까지 $(date -u +%FT%TZ)" >> $O/arm-runs-value.txt

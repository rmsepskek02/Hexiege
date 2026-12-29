#!/bin/bash
# 사용: stop_check.sh <사본> — 본 시험의 묶음이 하나 끝날 때마다 seq_value.sh 가 부른다. 24판이 모인 팔마다 두 가지만 본다(design.md 7절):
#   12분 강제 판정 40% 이상, 90초 넘게 멈춘 판 25% 이상. 걸린 팔만 STOP-arm-<팔> 을 남겨 그 팔의 남은 묶음을 건너뛰게 한다. 다른 팔은 계속 돈다.
#   승패 · 성적은 보지도 적지도 않는다. 채점기가 오류로 죽으면 STOP-value 를 남겨 모두 멈춘다.
. /tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/valuerun/value_lib.sh; O=${VALUEOUT:?}
[ -e $O/STOP-value ] && exit 1
q=$(python3 -I $D/valuescore.py stop $O 2>&1) || { echo "[멈춤 확인 m$1] 채점기 오류: $(tail -1 <<< "$q") $(date -u +%FT%TZ)" >> $O/STOP-value; exit 1; }
echo "[멈춤 확인 m$1] $(head -1 <<< "$q") $(date -u +%FT%TZ)" >> $O/arm-runs-value.txt
while read -r _ p w; do [ -e $O/STOP-arm-$p ] || { echo "$w $(date -u +%FT%TZ)" > $O/STOP-arm-$p; echo "[멈춤 확인 m$1] $p 만 멈춤: $w" >> $O/arm-runs-value.txt; }; done < <(grep '^멈춤 ' <<< "$q")
exit 0

#!/bin/bash
# 사용: stop_check.sh <사본> — 탐색의 묶음이 하나 끝날 때마다 seq_home.sh 가 부른다. 팔마다 24판이 모인 뒤부터 두 가지만 본다(Plan 4절 멈춤 조건):
#   12분 강제 판정 40% 이상, 90초 넘게 멈춘 판 25% 이상. 걸리면 STOP-home 을 남겨 두 사본 모두 다음 묶음을 켜지 않는다. 승패 · 성적은 보지도 적지도 않는다.
. /tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/homerun/home_lib.sh; O=${HOMEOUT:?}
[ -e $O/STOP-home ] && exit 1
q=$(python3 -I $D/homescore.py stop $O 2>&1); rc=$?
echo "[멈춤 확인 m$1] $(tail -1 <<< "$q") $(date -u +%FT%TZ)" >> $O/arm-runs-home.txt
[ $rc = 0 ] && exit 0
echo "[멈춤 확인 m$1] $(tail -1 <<< "$q") $(date -u +%FT%TZ)" >> $O/STOP-home; exit 1

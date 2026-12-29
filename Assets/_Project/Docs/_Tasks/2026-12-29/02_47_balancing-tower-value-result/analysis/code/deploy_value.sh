#!/bin/bash
# 사용: deploy_value.sh <1|2> — 고정본 src-value 에서 달라진 .cs 만 사본에 넣는다. 다른 파일은 건드리지 않는다.
. /tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/valuerun/value_lib.sh; M=$S/racerun/m$1; mountpoint -q $M || exit 1
pgrep -f "Editor/Unity .*-projectPath $M( |$)" > /dev/null && { echo "이 사본에서 Unity 가 돌고 있음"; exit 1; }
cd $D/src-value && find Assets -name '*.cs' | while read -r f; do cmp -s $f $M/$f || { cp $f $M/$f && echo "m$1 넣음 $f"; }; done

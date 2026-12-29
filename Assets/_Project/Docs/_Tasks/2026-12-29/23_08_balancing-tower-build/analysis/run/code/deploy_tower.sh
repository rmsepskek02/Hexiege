#!/bin/bash
# 사용: deploy_tower.sh <1|2> — 고정본 src-tower 에서 달라진 .cs 만 사본에 넣는다. 다른 파일은 건드리지 않는다.
. "$(dirname "$(readlink -f "$0")")/tower_lib.sh"; M=$S/racerun/m$1; mountpoint -q $M || exit 1
pgrep -f "[E]ditor/Unity .*-projectPath $M( |$)" > /dev/null && { echo "이 사본에서 Unity 가 돌고 있음"; exit 1; }
cd $D/src-tower && find Assets -name '*.cs' | while read -r f; do cmp -s $f $M/$f || { cp $f $M/$f && echo "m$1 넣음 $f"; }; done

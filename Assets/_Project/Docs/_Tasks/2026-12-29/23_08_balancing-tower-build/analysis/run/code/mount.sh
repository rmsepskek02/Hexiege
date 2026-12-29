#!/bin/bash
# 사용: mount.sh — 사본 두 개(racerun/m1 · m2)를 바탕 프로젝트 위에 붙이고, 설정을 원본으로, 소스를 src-tower 로 맞춘다. 여러 번 불러도 된다. Unity 가 돌고 있으면 하지 않는다.
. "$(dirname "$(readlink -f "$0")")/tower_lib.sh"
pgrep -f '[E]ditor/Unity -batchmode' > /dev/null && { echo "Unity 가 돌고 있음"; exit 1; }
for r in 1 2; do M=$S/racerun/m$r; mkdir -p $M $S/racerun/up$r $S/racerun/wk$r
  mountpoint -q $M || mount -t overlay overlay -o lowerdir=$BASE,upperdir=$S/racerun/up$r,workdir=$S/racerun/wk$r $M || exit 1
  restore_orig $r && $D/deploy_tower.sh $r; $D/check_src_tower.sh $r || exit 1; done

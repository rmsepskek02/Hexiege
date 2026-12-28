#!/bin/bash
# 사용: same_as_before.sh <사본> <목록 이름> — A 가 새 코드 전(앞 시험 UC)과 같은지 보려고, 앞에 돌린 판 몇 개를 시작 골드 400 으로 다시 돌린다. 점검 16판과 별개(결과: same/).
. /tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/framerun/frame_lib.sh; r=$1; L=$2; M=$S/racerun/m$r; mkdir -p $D/same
pgrep -f "Editor/Unity .*-projectPath $M( |$)" > /dev/null && exit 1
trap "restore_orig $r && echo 'm$r 원본으로 되돌림'" EXIT; restore_orig $r && $D/check_src_frame.sh $r && put $r A && same_arm $r A || exit 1
export HEXIEGE_PYTHON=python3; N=same-$L; lock_start
xvfb-run -a $UNITY -batchmode -nographics -projectPath $M -buildTarget Android -executeMethod Hexiege.Tests.BalancingHarnessEntry.Run -balancingOut $N -balancingSpec "$(cat $D/same/$L.spec)" -balancingAiRules FU -balancingRetaliation off -balancingInitialGold 400 -frameArm A \
 -balancingUnitLogSec 2 -balancingTimeScale 8 -balancingWatchdogSec 43200 -logFile $D/same/$N.log > $D/same/$N.out 2>&1 < /dev/null 8>&- & X=$!
( sleep 45 ) 8>&-; unlock_start; wait $X; echo "rc=$?"; cp $M/Logs/$N*.jsonl $D/same/; gzip -1 $D/same/$N.log

#!/bin/bash
# 사용: regress_bar.sh <사본> <M10|M15|M20|M25|L15> [off] — 그 팔의 설정으로 임포트(컴파일) + 회귀 24종을 한 번 돌리고 원본으로 되돌린다. off 를 붙이면 생산 건물 더 짓기를 끈다. 결과: regress-bar.txt
. /tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/barrun/bar_lib.sh
[[ $1 =~ ^[12]$ && $2 =~ $ARMS ]] || exit 1
M=$S/racerun/m$1; N=bar-$2$3; AR=$(args_of $2); [ "$3" = off ] && AR=${AR/-moreBarracks on/-moreBarracks off}; G=$D/regress-bar.txt; export HEXIEGE_PYTHON=python3; pgrep -f "Editor/Unity .*-projectPath $M( |$)" > /dev/null && { echo "이미 도는 중"; exit 1; }
trap "restore_orig $1 || echo '되돌리기 실패' >> $G" EXIT
restore_orig $1 && $D/check_src_bar.sh $1 >> $G && put $1 $2 && same_arm $1 $2 || { echo "[$N] 준비 실패" >> $G; exit 1; }
u() { n=$1; shift; lock_start; xvfb-run -a $UNITY -batchmode -nographics -projectPath $M -buildTarget Android -quit "$@" -logFile $D/logs/$n.log > $D/logs/$n.out 2>&1 < /dev/null 8>&- & x=$!
 ( sleep 25 ) 8>&-; unlock_start; wait $x; rc=$?
 echo "$n exit=$rc errorCS=$(grep -ac 'error CS' $D/logs/$n.log) PASS=$(grep -acE '^\[.*self-validation PASS' $D/logs/$n.log) FAIL=$(grep -acE 'self-validation FAIL' $D/logs/$n.log) $(date -u +%T)" >> $G; }
u import-$N; [ $(grep -ac 'error CS' $D/logs/import-$N.log) = 0 ] || exit 1
u regression-$N -executeMethod Hexiege.Editor.Combat.RunUnitActionSelfValidation.Run -balancingAiRules FU -balancingRetaliation off $AR
same_arm $1 $2 || echo "  실행 중 설정 파일이 바뀜" >> $G
grep -aE 'self-validation (PASS|FAIL)|must |InvalidOperationException' $D/logs/regression-$N.log | cut -c1-300 | sort -u > $D/logs/regression-$N.key.log
gzip -1 -f $D/logs/regression-$N.log $D/logs/import-$N.log; echo "끝 $N" >> $G

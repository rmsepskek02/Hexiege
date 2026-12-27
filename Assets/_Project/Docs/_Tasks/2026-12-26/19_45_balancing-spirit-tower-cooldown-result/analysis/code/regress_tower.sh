#!/bin/bash
# 사용: regress_tower.sh <사본> <UC|UT|UN> — 그 팔의 수치로 임포트 + 회귀 24종을 한 번 돌린다(규칙 FU, 반격 off). 끝나면 원본으로 되돌린다. 결과: regress-tower.txt
. /tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/tower_lib.sh
[[ $1 =~ ^[12]$ && $2 =~ ^(UC|UT|UN)$ ]] || exit 1
M=$S/racerun/m$1; C=$M/Assets/_Project/Resources/Config; N=tower-$2; G=$D/regress-tower.txt; export HEXIEGE_PYTHON=python3; pgrep -f "Editor/Unity .*-projectPath $M( |$)" > /dev/null && { echo "이미 도는 중"; exit 1; }
trap "restore_orig $1 || echo '되돌리기 실패' >> $G" EXIT
restore_orig $1 && $D/check_src_tower.sh $1 >> $G && cp $(unit_of $2) $C/$UF && cp $(bld_of $2) $C/$B || exit 1
u() { n=$1; shift; lock_start; xvfb-run -a $UNITY -batchmode -nographics -projectPath $M -buildTarget Android -quit "$@" -logFile $D/logs/$n.log > $D/logs/$n.out 2>&1 < /dev/null 8>&- & x=$!
 ( sleep 25 ) 8>&-; unlock_start; wait $x; rc=$?
 echo "$n exit=$rc errorCS=$(grep -ac 'error CS' $D/logs/$n.log) PASS=$(grep -acE '^\[.*self-validation PASS' $D/logs/$n.log) FAIL=$(grep -acE 'self-validation FAIL' $D/logs/$n.log) $(date -u +%T)" >> $G; }
cfgdb_open $1; u import-$N; cfgdb $1 $(unit_of $2) $(bld_of $2) $D/logs/import-$N.log || echo "  수치를 다시 읽은 기록 없음" >> $G; echo "  $DBNOTE" >> $G
[ $(grep -ac 'error CS' $D/logs/import-$N.log) = 0 ] || exit 1
u regression-$N -executeMethod Hexiege.Editor.Combat.RunUnitActionSelfValidation.Run -balancingAiRules FU -balancingRetaliation off
cmp -s $(unit_of $2) $C/$UF && cmp -s $(bld_of $2) $C/$B || echo "  실행 중 수치 파일이 바뀜" >> $G
grep -aE 'self-validation (PASS|FAIL)|must |InvalidOperationException' $D/logs/regression-$N.log | cut -c1-300 | sort -u > $D/logs/regression-$N.key.log
gzip -1 -f $D/logs/regression-$N.log $D/logs/import-$N.log; echo "끝 $N" >> $G

#!/bin/bash
# 사용: regress_cart.sh <사본> <U|UC> — 그 팔의 유닛 수치로 임포트 + 회귀 24종을 한 번 돌린다(규칙 FU, 반격 off). 끝나면 원본으로 되돌린다. 결과: regress-cart.txt
. /tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/cart_lib.sh
[[ $1 =~ ^[12]$ && $2 =~ ^(U|UC)$ ]] || exit 1
M=$S/racerun/m$1; N=cart-$2; export HEXIEGE_PYTHON=python3; pgrep -f "Editor/Unity .*-projectPath $M( |$)" > /dev/null && { echo "이미 도는 중"; exit 1; }
trap "restore_orig $1 || echo '되돌리기 실패' >> $D/regress-cart.txt" EXIT
restore_orig $1 && cp $(unit_of $2) $M/Assets/_Project/Resources/Config/$UF || exit 1
u() { n=$1; shift; xvfb-run -a /opt/unity/6000.3.5f2/Editor/Unity -batchmode -nographics -projectPath $M -buildTarget Android -quit "$@" -logFile $D/logs/$n.log > $D/logs/$n.out 2>&1 < /dev/null; rc=$?
 echo "$n exit=$rc errorCS=$(grep -ac 'error CS' $D/logs/$n.log) PASS=$(grep -acE '^\[.*self-validation PASS' $D/logs/$n.log) FAIL=$(grep -acE 'self-validation FAIL' $D/logs/$n.log) $(date -u +%T)" >> $D/regress-cart.txt; }
unitdb_open $1; u import-$N; unitdb $1 $(unit_of $2) $D/logs/import-$N.log || echo "  유닛 수치를 다시 읽은 기록 없음" >> $D/regress-cart.txt; echo "  $DBNOTE" >> $D/regress-cart.txt
[ $(grep -ac 'error CS' $D/logs/import-$N.log) = 0 ] || exit 1
u regression-$N -executeMethod Hexiege.Editor.Combat.RunUnitActionSelfValidation.Run -balancingAiRules FU -balancingRetaliation off
cmp -s $(unit_of $2) $M/Assets/_Project/Resources/Config/$UF || echo "  실행 중 유닛 수치 파일이 바뀜" >> $D/regress-cart.txt
grep -aE 'self-validation (PASS|FAIL)|must |InvalidOperationException' $D/logs/regression-$N.log | cut -c1-300 | sort -u > $D/logs/regression-$N.key.log
gzip -1 -f $D/logs/regression-$N.log $D/logs/import-$N.log; echo "끝 $N" >> $D/regress-cart.txt

#!/bin/bash
# 사용: replay.sh <지난 시험의 결과 폴더(main)> <결과를 적을 새 폴더> — 지난 시험(siegerun 의 H15 · G15, minerun 의 B15 · H15 등)의 완주한 묶음을 이번 검사기로 다시 검사한다. 지난 폴더는 읽기만 한다. 도구를 고친 뒤 헛된 멈춤이 없는지 볼 때 쓴다.
#   전체 로그(arm/*.log.gz)가 있는 폴더여야 한다. 셋씩 나란히 돌린다.
D=$(dirname "$(readlink -f "$0")"); R=$(readlink -f "$1"); mkdir -p "$2" || exit 1; W=$(readlink -f "$2"); export D R W
ls $R/final/*.done | xargs -n1 basename | sed 's/\.done$//' | xargs -P3 -I{} bash -c 'n={}; python3 -I $D/check_run_bear.py $R ${n%%-*} ${n#*-} > $W/$n.check.txt 2>&1; echo "$n $? $(tail -1 $W/$n.check.txt | cut -c1-400)"' > $W/sum.txt
t=$(wc -l < $W/sum.txt); b=$(awk '$2!=0' $W/sum.txt | wc -l); awk '$2!=0' $W/sum.txt; echo "다시 검사 $t묶음 · 어긋난 묶음 $b"; exit $((b>0 || t==0))

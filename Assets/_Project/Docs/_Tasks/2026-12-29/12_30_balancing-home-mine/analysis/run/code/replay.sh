#!/bin/bash
# 사용: replay.sh <지난 시험의 records/main 폴더> <풀어 놓을 새 폴더> — 지난 기록(M15 · M20)을 이번 검사기 · 채점기가 읽는 꼴로 풀고, 묶음마다 검사기를 돌린다. 도구를 고친 뒤 옛 기록이 여전히 맞는지 볼 때 쓴다.
D=$(dirname "$(readlink -f "$0")"); mkdir -p $2/final $2/arm || exit 1; cp $1/M15-* $1/M20-* $2/final/ || exit 1; bad=0
gunzip -f $2/final/*-units.jsonl.gz
for f in $2/final/*-summary.txt; do n=$(basename $f -summary.txt); touch $2/final/$n.done; q=$(python3 -I $D/check_run_mine.py $2 ${n%%-*} ${n#*-}) || bad=$((bad+1)); echo "$n $(tail -1 <<< "$q" | cut -c1-160)"; done
echo "어긋난 묶음 $bad"; exit $((bad>0))

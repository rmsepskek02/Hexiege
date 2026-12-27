#!/bin/bash
# 사용: judge_tower.sh <s1|x|s2> — 판정기를 돌리고, 종료 코드가 0 일 때만 재집계를 연다. 무효(4)나 거부(3)면 재집계를 열지 않고 그 코드로 끝난다.
# 판정 글: tower-verdict-<단계>.txt   재집계 글: tower-recount-<단계>.txt   TOWERJUDGE: 시험용 폴더(가짜 자료)
D=/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun; O=${TOWERJUDGE:-$D}; Q=$1; cd $D || exit 1
[[ $Q =~ ^(s1|x|s2)$ ]] || { echo "사용: judge_tower.sh s1|x|s2"; exit 2; }
V=$O/tower-verdict-$Q.txt; rm -f $O/tower-recount-$Q.txt
if [ $O = $D ]; then
  md5sum -c --quiet tower-ready.md5 || { echo "준비 지문과 다름: 판정하지 않음"; exit 2; }
  python3 -I analyze_tower.py real $Q > $V 2>&1; rc=$?
else rc=$(cat $O/rc-$Q); fi
printf '\n판정기 종료 코드 %s\n' $rc >> $V; cat $V
[ $rc = 0 ] || { echo "판정기가 0 으로 끝나지 않아 재집계를 열지 않음"; exit $rc; }
python3 -I recount_tower.py $Q $O > $O/tower-recount-$Q.txt 2>&1; r2=$?; cat $O/tower-recount-$Q.txt; [ $r2 = 0 ] || { echo "재집계가 판정과 다름: 결과를 쓰기 전에 확인할 것"; exit 6; }

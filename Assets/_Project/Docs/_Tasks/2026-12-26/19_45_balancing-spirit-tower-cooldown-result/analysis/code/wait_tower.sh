#!/bin/bash
# 사용: wait_tower.sh <초, 최대 7000> <일정 이름> — 두 사본이 끝나거나, 멈추거나, 시간이 다 될 때까지 기다린다.
# 승패가 든 파일은 열지 않는다. 로그에서는 끝난 판의 줄 수만 센다.
D=/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun; O=${TOWEROUT:-$D}; cd $O || exit 1
[[ $1 =~ ^[0-9]+$ && -s $D/sched-tower-$2-1.txt ]] || { echo "인자 오류"; exit 1; }
T=$1; [ $T -gt 7000 ] && T=7000; end=$((SECONDS+T)); r="시간이 다 됨(실행은 계속)"
while :; do
 [ -e STOP-tower ] && { r="멈춤: $(cat STOP-tower)"; break; }
 [ $(cat arm-runs-tower.txt 2>/dev/null | grep "일정 $2 끝까지" | cut -d] -f1 | sort -u | wc -l) -ge 2 ] && { r="모두 끝남"; break; }
 pgrep -f "seq_tower.sh [12] $2$" > /dev/null || { r="돌리는 스크립트가 없음"; break; }
 grep -q "일정 $2 끝까지" arm-runs-tower.txt 2>/dev/null || [ $(pgrep -fc "seq_tower.sh [12] $2$") -ge 2 ] || { r="사본 하나의 스크립트가 없음"; break; }
 [ -z "$(find arm arm-runs-tower.txt -maxdepth 1 -mmin -15 -print -quit 2>/dev/null)" ] && { r="15분 동안 진행 없음"; break; }
 [ $SECONDS -ge $end ] && break
 sleep 20
done
echo "$r"
for c in 1 2; do while read -r v l; do
 w=$(tr ';' '\n' < $D/../stall/$l.txt | grep -c ,)
 if [ -e final/$v-$l.done ]; then echo "사본 $c $v $l $w/$w 완주"; elif [ -e arm/$v-$l.log ]; then echo "사본 $c $v $l $(grep -ac '^\[Balancing\] Done ' arm/$v-$l.log)/$w 도는 중"; else echo "사본 $c $v $l 0/$w 대기"; fi
done < $D/sched-tower-$2-$c.txt; done
df -h $D | tail -1

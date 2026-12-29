#!/bin/bash
# 사용: wait_value.sh <초, 최대 7000> <일정 chk|add|x> <결과 폴더 이름> — 두 사본이 끝나거나, 멈추거나, 시간이 다 될 때까지 기다린다.
D=/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/valuerun; O=$D/$3; cd $O || exit 1
[[ $1 =~ ^[0-9]+$ && -s $D/sched-$2-1.txt ]] || { echo "인자 오류"; exit 1; }
T=$1; [ $T -gt 7000 ] && T=7000; end=$((SECONDS+T)); r="시간이 다 됨(실행은 계속)"
fin() { grep "일정 $2 끝까지" arm-runs-value.txt 2>/dev/null | cut -d] -f1 | sort -u | wc -l; }
while :; do
 [ -e STOP-value ] && { r="멈춤: $(cat STOP-value)"; break; }
 [ $(fin . $2) -ge 2 ] && { r="모두 끝남"; break; }
 # 일정 스크립트는 저마다 한 프로세스다. 끝난 사본 수 + 도는 스크립트 수가 2 보다 작으면 하나가 말없이 죽은 것이다.
 [ $(( $(fin . $2) + $(pgrep -fc "seq_value.sh [12] $2$") )) -ge 2 ] || { sleep 3; [ $(fin . $2) -ge 2 ] && continue; r="돌리는 스크립트가 없음"; break; }
 [ -z "$(find arm arm-runs-value.txt -maxdepth 1 -mmin -15 -print -quit 2>/dev/null)" ] && { r="15분 동안 진행 없음"; break; }
 [ $SECONDS -ge $end ] && break
 sleep 5
done
echo "$r"
for c in 1 2; do while read -r v l; do
 w=$(tr ';' '\n' < $D/lists/$l.txt | grep -c ,)
 if [ -e final/$v-$l.done ]; then echo "사본 $c $v $l $w/$w 완주"; elif [ -e arm/$v-$l.log ]; then echo "사본 $c $v $l $(grep -ac '^\[Balancing\] Done ' arm/$v-$l.log)/$w 도는 중"; elif [ -e STOP-arm-$v ]; then echo "사본 $c $v $l 0/$w 건너뜀(그 팔은 멈춤)"; else echo "사본 $c $v $l 0/$w 대기"; fi
done < $D/sched-$2-$c.txt; done
df -h $D | tail -1

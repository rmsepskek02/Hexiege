#!/bin/bash
# 사용: rekey_siege.sh <결과 폴더 이름> — 옛 무늬로 뽑아 둔 key.log 에 건물 보호막의 줄을 채운다(전체 로그가 있는 묶음만). 경기가 도는 폴더에는 쓰지 않는다. 여러 번 불러도 된다.
# 보호막 줄을 뺀 나머지가 옛 key.log 와 한 글자도 다르지 않을 때만 바꾼다. 무늬가 맞은 줄만 넣으므로 전체 로그의 다른 내용(환경 변수 등)은 섞이지 않고, collect.sh 의 비밀 값 검사도 그대로 거친다.
. "$(dirname "$(readlink -f "$0")")/siege_lib.sh"
O=$D/$1; [ -d $O/arm ] && [ -n "$1" ] || { echo "결과 폴더 없음"; exit 1; }
pgrep -f '^(/bin/)?bash [^ ]*run_arm_sieg[e]\.sh ' > /dev/null && { echo "경기가 도는 중이라 하지 않음"; exit 1; }
for g in $O/arm/*.log.gz; do
  N=$(basename $g .log.gz); K=$O/arm/$N.key.log; [ -e $K ] && [ -e $O/final/$N.key.log.gz ] || { echo "$N: key.log 가 없어 건너뜀"; continue; }
  keylines <(zcat $g) > $K.new; cmp -s <(grep -avE "$SHIELDRE" $K.new) <(grep -avE "$SHIELDRE" $K) && cmp -s <(zcat $O/final/$N.key.log.gz) $K || { rm -f $K.new; echo "$N: 옛 기록과 달라 바꾸지 않음"; exit 1; }
  if cmp -s $K.new $K; then rm $K.new; echo "$N: 그대로"; else gzip -c $K.new > $O/final/$N.key.log.gz.new && mv $O/final/$N.key.log.gz.new $O/final/$N.key.log.gz && mv $K.new $K; echo "$N: 보호막 줄 $(grep -acE "$SHIELDRE" $K)개 채움"; fi
done

#!/bin/bash
# 사용: recheck_value.sh <결과 폴더 이름> <팔> <목록> <까닭> — 완주했지만 「검사 도구의 잘못」으로 멈춘 묶음에 완주 조건 전부를 다시 적용한다. 경기는 돌리지 않는다.
# 조건은 run_arm_value.sh 의 것을 그대로 꺼내 쓴다(따로 베끼면 달라질 수 있어서). 승패 · 성적은 보지 않는다. 통과하면 .done 을 만든다.
. /tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/valuerun/value_lib.sh
O=$D/$1; V=$2; L=$3; N=$V-$L; F=$O/final; W=$O/arm; RUNS=$O/arm-runs-value.txt; R=-
[[ $V =~ $ARMS && -s $D/lists/$L.txt && -n $4 && ! -e $F/$N.done ]] || { echo "인자 오류 또는 이미 완주"; exit 1; }
WANT=$(tr ';' '\n' < $D/lists/$L.txt | grep -c ,); rc=$(cat $F/$N.exit)
say() { echo "[다시 검사 $N] $* $(date -u +%FT%TZ)" >> $RUNS; }
fail() { say "통과 못 함: $*"; echo "통과 못 함: $*"; exit 1; }
# 실행 때의 확인은 지금 다시 할 수 없으므로 그때 남긴 기록으로 본다: 넣은 설정의 지문이 이 팔의 것인가
read -r FU_ FB_ FG_ <<< "$(files_of $V)"; same_arm() { [ "$(awk '{print $1}' $F/$N.assets | xargs)" = "$(md5sum $FU_ $FB_ $FG_ $VO/AIScenarioConfig_Transcendence.asset $VO/AIScenarioConfig_Spirit.asset | awk '{print $1}' | xargs)" ]; }
restore_orig() { :; }     # 사본은 건드리지 않는다
grep -qF "[m1 $N] 끝 rc=0" $RUNS || grep -qF "[m2 $N] 끝 rc=0" $RUNS || fail "끝까지 돈 기록이 없음"
grep -aE '^\[Balancing\]|^\[FRAME\]|^\[HOMEDEF\]|^\[SUDDEN\]|\[TOWER-ARC\] End|HARNESS ERROR|error CS|WATCHDOG TIMEOUT' <(zcat $W/$N.log.gz) | cmp -s - $W/$N.key.log || fail "뽑아 둔 기록이 전체 로그와 다름"
cp $W/$N.check.txt $W/$N.check.before.txt
say "시작: $4"
part=$(sed -n '/^k() {/,/^\[ \$(k .*RETDEATH/p' $D/run_arm_value.sh); [ $(grep -c 'fail ' <<< "$part") = 5 ] && [ $(wc -l <<< "$part") = 13 ] || fail "완주 조건을 꺼내지 못함"
eval "$part"
touch $F/$N.done; say "통과 → 완주 처리"; echo "통과: $q"

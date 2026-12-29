#!/bin/bash
# 「채굴소 수입 × 생산 건물 더 짓기」 한 묶음. 앞 시험의 run_arm_value.sh 에서 만듦. 사용: run_arm_bar.sh <사본 1|2> <M10|M15|M20|M25|L15> <목록 bar-*>
# 환경 변수 BAROUT: 결과를 둘 폴더(점검은 회차마다 다른 폴더, 탐색은 explore). 성공이면 0, 실패하면 STOP-bar 을 남기고 1.
# 어떻게 끝나든 사본의 설정을 저장소 원본으로 되돌린다.
. /tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/barrun/bar_lib.sh
O=${BAROUT:?}; F=$O/final; W=$O/arm; RUNS=$O/arm-runs-bar.txt; STOP=$O/STOP-bar
R=$1; V=$2; L=$3; N=$V-$L; M=$S/racerun/m$R; SPEC=$D/lists/$L.txt; mkdir -p $F $W
[[ $R =~ ^[12]$ && $V =~ $ARMS && $L =~ ^bar-[a-z0-9-]+$ && -s $SPEC ]] || { echo "인자 오류"; exit 1; }
WANT=$(tr ';' '\n' < $SPEC | grep -c ,); TS=$(scale)
say() { echo "[m$R $N] $* $(date -u +%FT%TZ)" >> $RUNS; }
fail() { say "멈춤: $*"; echo "[m$R $N] $* $(date -u +%FT%TZ)" >> $STOP; exit 1; }
[ -e $STOP ] && { say "STOP-bar 이 있어 시작하지 않음"; exit 1; }
for f in $F/$N.jsonl $W/$N.log $W/$N.log.gz $W/$N.exit $M/Logs/$N.jsonl; do [ -e $f ] && fail "이미 결과가 있음: $f"; done
mountpoint -q $M || fail "사본 없음"
pgrep -f "Editor/Unity .*-projectPath $M( |$)" > /dev/null && fail "이 사본에서 다른 Unity 가 돌고 있음"
X=; stopu() { [ -n "$X" ] && kill -0 $X 2>/dev/null && { pkill -TERM -P $X -f 'Editor/Unity -batchmode'; wait $X; }; }
trap 'restore_orig $R && say "원본으로 되돌림" || { say "되돌리기 실패"; echo "[m$R $N] 되돌리기 실패" >> $STOP; }' EXIT; trap 'stopu; exit 143' TERM INT HUP
orig_is_repo || fail "보관한 원본 설정이 저장소와 다름"
(cd $D && md5sum -c --quiet lists.md5) > $W/$N.lists.txt 2>&1 || fail "판 목록이 지문과 다름"
{ python3 -I $VV/make_variants.py check && python3 -I $VV/make_bar_variants.py check; } > $W/$N.variant.txt 2>&1 || fail "팔의 설정 파일이 원본과 정해 둔 줄만큼만 다르지 않음"
$D/check_src_bar.sh $R > $W/$N.src.txt 2>&1 || fail "사본의 소스가 고정본과 다름(arm/$N.src.txt)"
grep -q '"CheckpointEnabled": *false' $M/ProjectSettings/Packages/com.unity.ai.assistant/Settings.json || fail "체크포인트가 켜져 있음"
[ $(avail) -lt 1048576 ] && fail "디스크 1GB 미만"
export HEXIEGE_PYTHON=python3
restore_orig $R && put $R $V && same_arm $R $V || fail "팔의 설정 넣기 실패"
(cd $M/$CF && md5sum $CFGS) > $F/$N.assets
lock_start; [ -e $STOP ] && { say "잠금을 기다리는 동안 STOP-bar 이 생겨 시작하지 않음"; exit 1; }
say "시작 팔=$V 규칙=FU 반격=off 배속=$TS $(args_of $V) 판=$WANT 디스크=$(avail)K"
xvfb-run -a $UNITY -batchmode -nographics -projectPath $M -buildTarget Android \
  -executeMethod Hexiege.Tests.BalancingHarnessEntry.Run -balancingOut $N -balancingSpec "$(cat $SPEC)" -balancingAiRules FU -balancingRetaliation off \
  -frameArm $V $(args_of $V) -balancingForcedSec 720 -balancingUnitLogSec 2 -balancingTimeScale $TS -balancingWatchdogSec 43200 -logFile $W/$N.log > $W/$N.out 2>&1 < /dev/null 8>&- &
X=$!; t0=$SECONDS; held=1; rat=0
# 도는 동안: relay 가 자리를 잡고 15초 뒤 잠금을 푼다(5분이 지나도 없으면 푼다). 디스크가 1GB 미만이면 내가 띄운 Unity 만 끝낸다.
while kill -0 $X 2>/dev/null; do
  if [ $held = 1 ]; then
    sleep 3 8>&- & wait $!
    [ $rat = 0 ] && relay_ready $W/$N.log 2>/dev/null && rat=$SECONDS
    if [ $rat != 0 ] && [ $((SECONDS-rat)) -ge 15 ]; then unlock_start; held=0; say "relay 자리 잡음(켠 뒤 $((rat-t0))초) → 잠금 풂"
    elif [ $rat = 0 ] && [ $((SECONDS-t0)) -ge 300 ]; then unlock_start; held=0; say "5분 동안 relay 기록이 없어 잠금을 풂"; fi
  else sleep 10 & wait $!; fi
  if [ $(avail) -lt 1048576 ]; then
    echo "[m$R $N] 실행 중 디스크 1GB 미만" >> $STOP; say "멈춤: 실행 중 디스크 1GB 미만"
    pkill -TERM -P $X -f 'Editor/Unity -batchmode'; break
  fi
done
wait $X; rc=$?; X=; [ $held = 1 ] && unlock_start; echo $rc > $W/$N.exit
grep -aE '^\[Balancing\]|^\[FRAME\]|^\[HOMEDEF\]|^\[EXTRA\]|^\[SUDDEN\]|\[TOWER-ARC\] End|HARNESS ERROR|error CS|WATCHDOG TIMEOUT' $W/$N.log > $W/$N.key.log
for x in .jsonl -units.jsonl -summary.txt; do cp -p $M/Logs/$N$x $F/ || fail "결과 파일 없음 $N$x"; done; cp $W/$N.exit $F/
gzip -c $W/$N.key.log > $F/$N.key.log.gz || fail "key.log 압축 실패"
gzip -1 $W/$N.log
k() { grep -cE "$1" $W/$N.key.log; }
n=$(wc -l < $F/$N.jsonl); ok=$(grep -c '"error":null' $F/$N.jsonl); u=$(grep -c '"error":null}' $F/$N-units.jsonl)
pay=$(k 'PAY OK'); bad=$(k 'PAY (MISMATCH|UNPAID|NEGATIVE)'); echo "$pay $bad" > $F/$N.pay
err=$(k 'HARNESS ERROR|error CS|WATCHDOG TIMEOUT')
same_arm $R $V || fail "실행 뒤 설정 파일이 달라짐"
q=$(python3 -I $D/check_run_bar.py $O $V $L 2>&1); qrc=$?; echo "$q" > $W/$N.check.txt
say "끝 rc=$rc 판=$n/$WANT 정상=$ok 이동기록=$u 건물PAY이상=$bad 오류줄=$err 검사=$(tail -1 <<< "$q") 디스크=$(avail)K"
[ "$rc" = 0 ] && [ $n = $WANT ] && [ $ok = $WANT ] && [ $u = $WANT ] && [ $pay -gt 0 ] && [ $bad = 0 ] && [ $err = 0 ] || fail "완주 조건 미달"
[ $qrc = 0 ] || fail "$(tail -1 <<< "$q")"
eq() { [ $(k "$1") = $2 ] || fail "$3 줄 수가 맞지 않음"; }
eq "^\[Balancing\] RULES .*Rules=FU *$" $WANT "RULES(FU)"; eq "^\[Balancing\] RETRULE .*Retaliation=off *$" $WANT "RETRULE(off)"
eq '^\[Balancing\] RETSTART ' 0 RETSTART; eq '^\[Balancing\] STEPEND ' $((2*WANT)) STEPEND; eq '^\[Balancing\] STEPSTALL ' $((2*WANT)) STEPSTALL; eq '^\[Balancing\] UNITTURN ' $((2*WANT)) UNITTURN
[ $(k '^\[Balancing\] RETDEATH ') -gt 0 ] || fail "RETDEATH 줄이 없음"
restore_orig $R || fail "되돌리기 실패"
touch $F/$N.done

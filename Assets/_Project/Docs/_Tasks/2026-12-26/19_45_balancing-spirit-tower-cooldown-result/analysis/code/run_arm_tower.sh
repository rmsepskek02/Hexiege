#!/bin/bash
# 정령 타워 주기 시험용 실행 스크립트(run_arm_cart.sh 에서 만듦). 팔 = UC(주기 5) · UT(6) · UN(3600). 셋 다 수레 124 · 규칙 FU · 반격 off · 순서 파일 base.
# 사용: run_arm_tower.sh <사본 1|2> <UC|UT|UN> <목록 tower-*> — 한 묶음. 성공이면 0. 실패하면 STOP-tower 를 남기고 1.
# 환경 변수 TOWEROUT: 결과를 둘 폴더(기본 stallrun = 본시험). 확인 경기는 verify-tower 를 준다.
# 결과: final/<팔>-<목록>*  실행 기록: arm-runs-tower.txt(승패 · 길이 · 발사 수를 적지 않는다)  로그: arm/   어떻게 끝나든 사본의 설정을 원본으로 되돌린다.
. /tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/tower_lib.sh
O=${TOWEROUT:-$D}; F=$O/final; W=$O/arm; RUNS=$O/arm-runs-tower.txt; STOP=$O/STOP-tower
R=$1; V=$2; L=$3; N=$V-$L; M=$S/racerun/m$R; C=$M/Assets/_Project/Resources/Config; SPEC=$S/stall/$L.txt; mkdir -p $F $W
[[ $R =~ ^[12]$ && $V =~ ^(UC|UT|UN)$ && $L =~ ^tower-[a-z0-9-]+$ && -s $SPEC ]] || { echo "인자 오류"; exit 1; }
RULES=FU; RET=off; UV=$(unit_of $V); BV=$(bld_of $V); CD=$(cd_of $V)
WANT=$(tr ';' '\n' < $SPEC | grep -c ,)
say() { echo "[m$R $N] $* $(date -u +%FT%TZ)" >> $RUNS; }
fail() { say "멈춤: $*"; echo "[m$R $N] $* $(date -u +%FT%TZ)" >> $STOP; exit 1; }
avail() { df --output=avail -k $D | tail -1; }
same() { cmp -s $D/variants/base/$T $C/$T && cmp -s $D/variants/base/$P $C/$P && cmp -s $BV $C/$B && cmp -s $UV $C/$UF; }
[ -e $STOP ] && { say "STOP-tower 가 있어 시작하지 않음"; exit 1; }
for f in $F/$N.jsonl $W/$N.log $W/$N.log.gz $W/$N.exit $M/Logs/$N.jsonl; do [ -e $f ] && fail "이미 결과가 있음: $f"; done
mountpoint -q $M || fail "사본 없음"
pgrep -f "Editor/Unity .*-projectPath $M( |$)" > /dev/null && fail "이 사본에서 다른 Unity 가 돌고 있음"
# 여기부터는 어떻게 끝나든 원본으로 되돌린다. 밖에서 끄면(TERM) 내가 띄운 Unity 를 먼저 끝낸다.
X=; stopu() { [ -n "$X" ] && kill -0 $X 2>/dev/null && { pkill -TERM -P $X -f 'Editor/Unity -batchmode'; wait $X; }; }
trap 'restore_orig $R && say "원본으로 되돌림" || { say "되돌리기 실패"; echo "[m$R $N] 되돌리기 실패" >> $STOP; }' EXIT; trap 'stopu; exit 143' TERM INT HUP
cmp -s $D/variants/base/$T $REPO/$T && cmp -s $D/variants/base/$P $REPO/$P && cmp -s $UORIG $REPO/$UF && cmp -s $BORIG $REPO/$B || fail "base 변형 · 고정본의 수치가 저장소 원본과 다름"
{ python3 -I $D/variants/make_cart.py check && python3 -I $D/variants/make_tower.py check; } > $W/$N.variant.txt 2>&1 || fail "수레 · 타워 변형이 원본과 정확히 한 줄 차이가 아님(arm/$N.variant.txt)"
$D/check_src_tower.sh $R > $W/$N.src.txt 2>&1 || fail "사본의 소스가 고정본과 다름(arm/$N.src.txt)"
grep -q '"CheckpointEnabled": *false' $M/ProjectSettings/Packages/com.unity.ai.assistant/Settings.json || fail "체크포인트가 켜져 있음"
[ $(avail) -lt 1048576 ] && fail "디스크 1GB 미만"
export HEXIEGE_PYTHON=python3
# 앞 실행이 도중에 끊겼으면 Unity 가 마지막에 읽은 수치를 모른다. 이때는 먼저 이번 팔과 「둘 다 다른」 수치로 한 번 켰다 끈다(약 1분).
# 그러면 본 실행에서 유닛 · 건물 수치를 반드시 다시 읽게 되고, 그 기록으로 확인할 수 있다. 켜는 동안 잠금을 쥔다.
if [ "$(cat $D/cfgdb-tower-m$R 2>/dev/null)" = unknown ]; then
  [ $V = UN ] && OB=$(bld_of UT) || OB=$(bld_of UN)
  cp $UORIG $C/$UF && cp $OB $C/$B || fail "다른 팔 수치 넣기 실패"
  lock_start
  xvfb-run -a $UNITY -batchmode -nographics -projectPath $M -buildTarget Android -quit -logFile $W/$N.prime.log > $W/$N.prime.out 2>&1 < /dev/null 8>&- &
  X=$!; wait $X; rc=$?; X=; unlock_start; [ $rc = 0 ] || fail "다른 팔 수치로 켰다 끄기 실패(rc=$rc)"
  echo "$(md $UORIG) $(md $OB)" > $D/cfgdb-tower-m$R; gzip -1 $W/$N.prime.log; say "직전 수치를 몰라 다른 팔 수치로 한 번 켰다 끔"
fi
cp $D/variants/base/$T $D/variants/base/$P $C/ && cp $UV $C/$UF && cp $BV $C/$B && same || fail "변형 적용 실패"
[ "$(awk '/^  - unitType: /{u=$3} u==7&&/attackPower:/{print $2}' $C/$UF)" = 124 ] || fail "사본의 수레 공격력이 124 가 아님"
[ "$(awk '/^  - buildingType: /{b=$3} b==2&&/spiritAttackCooldown:/{print $2}' $C/$B)" = $CD ] || fail "사본의 정령 타워 주기가 $CD 가 아님"
(cd $C && md5sum $T $P $B $UF) > $F/$N.assets
lock_start; [ -e $STOP ] && { say "잠금을 기다리는 동안 STOP-tower 가 생겨 시작하지 않음"; exit 1; }
say "시작 규칙=$RULES 반격=$RET 수레공격=124 정령타워주기=$CD cmp=일치 $(cut -c1-8 $F/$N.assets | xargs) 판=$WANT 디스크=$(avail)K"
cfgdb_open $R
# 출력은 파일로만 받는다. 파이프로 받으면 라이선스 도우미가 파이프를 쥐고 있어 끝나도 안 넘어간 일이 있다(2026-12-24).
xvfb-run -a $UNITY -batchmode -nographics -projectPath $M -buildTarget Android \
  -executeMethod Hexiege.Tests.BalancingHarnessEntry.Run -balancingOut $N -balancingSpec "$(cat $SPEC)" -balancingAiRules $RULES -balancingRetaliation $RET \
  -balancingInitialGold 400 -balancingUnitLogSec 2 -balancingTimeScale 8 -balancingWatchdogSec 43200 -logFile $W/$N.log > $W/$N.out 2>&1 < /dev/null 8>&- &
X=$!; t0=$SECONDS; held=1; rat=0
# 도는 동안: relay 가 자리를 잡고 15초가 지나면 잠금을 푼다(5분이 지나도 없으면 풀고 적어 둔다). 디스크가 1GB 미만이면 이 실행(내가 띄운 Unity)만 끝낸다.
while kill -0 $X 2>/dev/null; do
  if [ $held = 1 ]; then
    sleep 3 8>&- & wait $!
    [ $rat = 0 ] && relay_ready $W/$N.log 2>/dev/null && rat=$SECONDS
    if [ $rat != 0 ] && [ $((SECONDS-rat)) -ge 15 ]; then unlock_start; held=0; say "relay 자리 잡음(켠 뒤 $((rat-t0))초, $(grep -aoE 'relay.startup port=[0-9]+ mcpClientPort=[0-9]+' $W/$N.log | head -1 | tr -dc '0-9 ')) → 잠금 풂"
    elif [ $rat = 0 ] && [ $((SECONDS-t0)) -ge 300 ]; then unlock_start; held=0; say "5분 동안 relay 기록이 없어 잠금을 풂"; fi
  else sleep 15 & wait $!; fi
  if [ $(avail) -lt 1048576 ]; then
    echo "[m$R $N] 실행 중 디스크 1GB 미만" >> $STOP; say "멈춤: 실행 중 디스크 1GB 미만"
    pkill -TERM -P $X -f 'Editor/Unity -batchmode'; break
  fi
done
wait $X; rc=$?; X=; [ $held = 1 ] && unlock_start; echo $rc > $W/$N.exit
# 앞머리가 고정된 줄 + 타워 발사 합계(TOWER-ARC End)만 뽑는다. 진단 줄은 모두 [Balancing] 으로 시작한다.
grep -aE '^\[Balancing\]|\[TOWER-ARC\] End|HARNESS ERROR|error CS|WATCHDOG TIMEOUT|MapPreparationSucceeded' $W/$N.log > $W/$N.key.log
for x in .jsonl -units.jsonl -summary.txt; do cp -p $M/Logs/$N$x $F/ || fail "결과 파일 없음 $N$x"; done; cp $W/$N.exit $F/
gzip -c $W/$N.key.log > $F/$N.key.log.gz || fail "key.log 압축 실패"
gzip -1 $W/$N.log
k() { grep -cE "$1" $W/$N.key.log; }
n=$(wc -l < $F/$N.jsonl); ok=$(grep -c '"error":null' $F/$N.jsonl); u=$(grep -c '"error":null}' $F/$N-units.jsonl)
pay=$(k 'PAY OK'); bad=$(k 'PAY (MISMATCH|UNPAID|NEGATIVE)'); echo "$pay $bad" > $F/$N.pay
err=$(k 'HARNESS ERROR|error CS|WATCHDOG TIMEOUT')
cfgdb $R $UV $BV $W/$N.log.gz; dbrc=$?
say "$DBNOTE · 다시 임포트한 다른 설정 $(zgrep -aoE 'Start importing Assets/_Project/Resources/Config/[A-Za-z_]+\.asset' $W/$N.log.gz | grep -vE "$UF|$B" | sort -u | sed 's|.*/||' | xargs)"
same || fail "실행 뒤 설정 파일이 달라짐"
[ $dbrc = 0 ] || fail "유닛 · 건물 수치가 바뀌었는데 Unity 가 다시 읽은 기록이 없음"
q=$(python3 -I $D/check_run_tower.py $O $V $L 2>&1); qrc=$?
say "끝 rc=$rc 판=$n/$WANT 정상=$ok 이동기록=$u PAY이상=$bad 오류줄=$err 타워주기 · 새 오류 검사=$(tail -1 <<< "$q") 디스크=$(avail)K"
[ "$rc" = 0 ] && [ $n = $WANT ] && [ $ok = $WANT ] && [ $u = $WANT ] && [ $pay -gt 0 ] && [ $bad = 0 ] && [ $err = 0 ] || fail "완주 조건 미달"
[ $qrc = 0 ] || fail "$(tail -1 <<< "$q")"
eq() { [ $(k "$1") = $2 ] || fail "$3 줄 수가 맞지 않음"; }
eq '^\[Balancing\] RULES ' $WANT RULES; eq "^\[Balancing\] RULES .*Rules=$RULES *$" $WANT "RULES($RULES)"; eq '^\[Balancing\] RETRULE ' $WANT RETRULE; eq "^\[Balancing\] RETRULE .*Retaliation=$RET *$" $WANT "RETRULE($RET)"
eq '^\[Balancing\] RETSTART ' 0 "RETSTART(반격이 꺼졌는데 시작)"; eq '^\[Balancing\] STEPEND ' $((2*WANT)) STEPEND; eq '^\[Balancing\] STEPSTALL ' $((2*WANT)) STEPSTALL; eq '^\[Balancing\] UNITTURN ' $((2*WANT)) UNITTURN
[ $(k '^\[Balancing\] RETDEATH ') -gt 0 ] || fail "RETDEATH 줄이 없음"
restore_orig $R || fail "되돌리기 실패"
touch $F/$N.done

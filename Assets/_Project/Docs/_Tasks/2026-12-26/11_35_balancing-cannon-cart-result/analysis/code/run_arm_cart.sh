#!/bin/bash
# 수레 공격력 시험용 실행 스크립트(run_arm_ret.sh 에서 만듦). 팔은 U(원본 수치) · UC(수레 공격 124) 둘뿐이고, 둘 다 규칙 FU · 반격 off · 순서 파일 base 다.
# 사용: run_arm_cart.sh <사본 1|2> <U|UC> <목록 cart-*> — 한 묶음. 성공이면 0. 실패하면 STOP-cart 를 남기고 1.
# 환경 변수 CARTOUT: 결과를 둘 폴더(기본 stallrun = 본시험). 확인 경기는 verify-cart 를 준다.
# 결과: final/<팔>-<목록>*  실행 기록: arm-runs-cart.txt  로그: arm/   끝나거나 실패하면 사본의 유닛 수치 · 순서 파일을 원본으로 되돌린다.
. /tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun/cart_lib.sh
O=${CARTOUT:-$D}; F=$O/final; W=$O/arm; RUNS=$O/arm-runs-cart.txt; STOP=$O/STOP-cart
R=$1; V=$2; L=$3; N=$V-$L; M=$S/racerun/m$R; C=$M/Assets/_Project/Resources/Config; SPEC=$S/stall/$L.txt; mkdir -p $F $W
[[ $R =~ ^[12]$ && $V =~ ^(U|UC)$ && $L =~ ^cart-[a-z0-9-]+$ && -s $SPEC ]] || { echo "인자 오류"; exit 1; }
RULES=FU; RET=off; UV=$(unit_of $V); [ $V = UC ] && ATK=124 || ATK=186
WANT=$(tr ';' '\n' < $SPEC | grep -c ,); SIEGE=$(tr ';' '\n' < $SPEC | grep -cE '^Human,[A-Za-z]+,[0-9]+,2,|^[A-Za-z]+,Human,[0-9]+,[0-9],2$')
say() { echo "[m$R $N] $* $(date -u +%FT%TZ)" >> $RUNS; }
fail() { say "멈춤: $*"; echo "[m$R $N] $* $(date -u +%FT%TZ)" >> $STOP; exit 1; }
avail() { df --output=avail -k $D | tail -1; }
same() { cmp -s $D/variants/base/$T $C/$T && cmp -s $D/variants/base/$P $C/$P && cmp -s $REPO/$B $C/$B && cmp -s $UV $C/$UF; }
[ -e $STOP ] && { say "STOP-cart 가 있어 시작하지 않음"; exit 1; }
for f in $F/$N.jsonl $W/$N.log $W/$N.log.gz $W/$N.exit $M/Logs/$N.jsonl; do [ -e $f ] && fail "이미 결과가 있음: $f"; done
mountpoint -q $M || fail "사본 없음"
pgrep -f "Editor/Unity .*-projectPath $M( |$)" > /dev/null && fail "이 사본에서 다른 Unity 가 돌고 있음"
# 여기부터는 어떻게 끝나든 원본으로 되돌린다. 밖에서 끄면(TERM) 내가 띄운 Unity 를 먼저 끝낸다.
X=; stopu() { [ -n "$X" ] && kill -0 $X 2>/dev/null && { pkill -TERM -P $X -f 'Editor/Unity -batchmode'; wait $X; }; }
trap 'restore_orig $R && say "원본으로 되돌림" || { say "되돌리기 실패"; echo "[m$R $N] 되돌리기 실패" >> $STOP; }' EXIT; trap 'stopu; exit 143' TERM INT HUP
cmp -s $D/variants/base/$T $REPO/$T && cmp -s $D/variants/base/$P $REPO/$P && cmp -s $ORIG $REPO/$UF || fail "base 변형 · 고정본의 유닛 수치가 저장소 원본과 다름"
python3 -I $D/variants/make_cart.py check > $W/$N.variant.txt 2>&1 || fail "수레 변형이 원본과 정확히 한 줄 차이가 아님(arm/$N.variant.txt)"
$D/check_src_cart.sh $R > $W/$N.src.txt 2>&1 || fail "사본의 소스가 고정본과 다름(arm/$N.src.txt)"
grep -q '"CheckpointEnabled": *false' $M/ProjectSettings/Packages/com.unity.ai.assistant/Settings.json || fail "체크포인트가 켜져 있음"
[ $(avail) -lt 1048576 ] && fail "디스크 1GB 미만"
# 앞 실행이 도중에 끊겼으면 Unity 가 마지막에 읽은 유닛 수치를 모른다. 이때는 먼저 「다른 팔」의 수치로 Unity 를 한 번 켰다 끈다(약 1분).
# 그러면 본 실행에서 반드시 다시 읽게 되고, 그 기록으로 확인할 수 있다.
if [ "$(cat $D/unitdb-cart-m$R 2>/dev/null)" = unknown ]; then
  [ $V = UC ] && OTHER=$ORIG || OTHER=$CART
  cp $OTHER $C/$UF || fail "다른 팔 수치 넣기 실패"
  xvfb-run -a /opt/unity/6000.3.5f2/Editor/Unity -batchmode -nographics -projectPath $M -buildTarget Android -quit -logFile $W/$N.prime.log > $W/$N.prime.out 2>&1 < /dev/null &
  X=$!; wait $X; rc=$?; X=; [ $rc = 0 ] || fail "다른 팔 수치로 켰다 끄기 실패(rc=$rc)"
  md5sum < $OTHER | cut -c1-32 > $D/unitdb-cart-m$R; gzip -1 $W/$N.prime.log; say "직전 유닛 수치를 몰라 다른 팔 수치로 한 번 켰다 끔"
fi
cp $D/variants/base/$T $D/variants/base/$P $UV $C/ && same || fail "변형 적용 실패 또는 건물 수치가 저장소 원본과 다름"
[ "$(awk '/^  - unitType: /{u=$3} u==7&&/attackPower:/{print $2}' $C/$UF)" = $ATK ] || fail "사본의 수레 공격력이 $ATK 가 아님"
[ $(avail) -lt 1048576 ] && fail "디스크 1GB 미만"
(cd $C && md5sum $T $P $B $UF) > $F/$N.assets
say "시작 규칙=$RULES 반격=$RET 수레공격=$ATK cmp=일치 $(cut -c1-8 $F/$N.assets | xargs) 판=$WANT(공성형 $SIEGE) 디스크=$(avail)K"
export HEXIEGE_PYTHON=python3; unitdb_open $R
# 출력은 파일로만 받는다. 파이프로 받으면 라이선스 도우미가 파이프를 쥐고 있어 끝나도 안 넘어간 일이 있다(2026-12-24).
xvfb-run -a /opt/unity/6000.3.5f2/Editor/Unity -batchmode -nographics -projectPath $M -buildTarget Android \
  -executeMethod Hexiege.Tests.BalancingHarnessEntry.Run -balancingOut $N -balancingSpec "$(cat $SPEC)" -balancingAiRules $RULES -balancingRetaliation $RET \
  -balancingInitialGold 400 -balancingUnitLogSec 2 -balancingTimeScale 8 -balancingWatchdogSec 43200 -logFile $W/$N.log > $W/$N.out 2>&1 < /dev/null &
X=$!
# 도는 동안 15초마다 디스크를 본다. 1GB 미만이면 이 실행(내가 띄운 Unity)만 끝낸다.
while kill -0 $X 2>/dev/null; do
  sleep 15 & wait $!
  if [ $(avail) -lt 1048576 ]; then
    echo "[m$R $N] 실행 중 디스크 1GB 미만" >> $STOP; say "멈춤: 실행 중 디스크 1GB 미만"
    pkill -TERM -P $X -f 'Editor/Unity -batchmode'; break
  fi
done
wait $X; rc=$?; X=; echo $rc > $W/$N.exit
# 앞머리가 고정된 줄만 뽑는다. 진단 줄은 모두 [Balancing] 으로 시작한다.
grep -aE '^\[Balancing\]|HARNESS ERROR|error CS|WATCHDOG TIMEOUT|MapPreparationSucceeded' $W/$N.log > $W/$N.key.log
for x in .jsonl -units.jsonl -summary.txt; do cp -p $M/Logs/$N$x $F/ || fail "결과 파일 없음 $N$x"; done; cp $W/$N.exit $F/
gzip -c $W/$N.key.log > $F/$N.key.log.gz || fail "key.log 압축 실패"
# 게임이 실제로 쓴 수레 공격력: 스킬 진단 줄(BuffAttackSample)에 찍힌 기본 공격력 Base 를 값마다 센다. 「개수 값」 한 줄씩. 수레가 버프를 받고 쏜 때만 찍힌다
grep -ahoE 'BuffAttackSample.*UnitType=CannonCart, Base=[0-9]+' $W/$N.log | sed 's/.*Base=//' | sort | uniq -c > $F/$N.cartbase
# 로그에 찍힌 예외 줄의 수. 화면 없이 돌리면 경기와 관계없는 1건(TMP 외곽선, SuddenDeathHudUI.Awake)이 늘 있다
grep -acE '^[A-Za-z.]*Exception: ' $W/$N.log > $F/$N.exc
# 새 예외를 가린다: 「스택에 SuddenDeathHudUI 가 없는 예외 수」와 「[ERROR] 줄 수」(늘 있는 예외가 한 줄을 만들므로 보통 1)
python3 -I -c 'import re,sys
L=open(sys.argv[1],errors="replace").read().split("\n"); at=[i for i,l in enumerate(L) if re.match(r"[A-Za-z.]*Exception: ",l)]
print(sum("SuddenDeathHudUI" not in "\n".join(L[i:i+12]) for i in at),sum("[ERROR]" in l for l in L))' $W/$N.log > $F/$N.excnew
gzip -1 $W/$N.log
k() { grep -cE "$1" $W/$N.key.log; }
n=$(wc -l < $F/$N.jsonl); ok=$(grep -c '"error":null' $F/$N.jsonl); u=$(grep -c '"error":null}' $F/$N-units.jsonl)
pay=$(k 'PAY OK'); bad=$(k 'PAY (MISMATCH|UNPAID|NEGATIVE)'); echo "$pay $bad" > $F/$N.pay
err=$(k 'HARNESS ERROR|error CS|WATCHDOG TIMEOUT')
r=$(k '^\[Balancing\] RULES '); rok=$(k "^\[Balancing\] RULES .*Rules=$RULES *$"); se=$(k '^\[Balancing\] STEPEND '); ss=$(k '^\[Balancing\] STEPSTALL ')
sd=$(k '^\[Balancing\] STEPDONE '); ue=$(k '^\[Balancing\] UNITENQ '); td=$(k '^\[Balancing\] TODO180 '); ut=$(k '^\[Balancing\] UNITTURN ')
# 180초를 넘긴 판의 수(TODO180 은 이런 판마다 2줄이어야 한다). 이 수는 검사에만 쓰고 적지 않는다: 새 경기의 길이를 미리 보지 않기 위해서다
long=$(python3 -I -c 'import json,sys;print(sum(json.loads(l)["durationGameSec"]>=180 for l in open(sys.argv[1],encoding="utf-8-sig") if l.strip()))' $F/$N.jsonl)
[ $td = $((2*long)) ] && tdok=맞음 || tdok=틀림
unitdb $R $UV $W/$N.log.gz; dbrc=$?
say "진단 줄: RULES $rok/$r LOST $(k '\] LOST ') REBUILD $(k '\] REBUILD ') SKIPLAB $(k '\] SKIPLAB ') REBUILDWAIT $(k '\] REBUILDWAIT ') STEPDEFER $(k '\] STEPDEFER ') DEFERDONE $(k '\] DEFERDONE ') STEPSTALL $ss STEPEND $se STEPDONE $sd UNITENQ $ue TODO180 $tdok UNITTURN $ut · $DBNOTE · 다시 임포트한 다른 설정 $(zgrep -aoE 'Start importing Assets/_Project/Resources/Config/[A-Za-z_]+\.asset' $W/$N.log.gz | grep -v $UF | sort -u | sed 's|.*/||' | xargs)"
same || fail "실행 뒤 설정 파일이 달라짐"
[ $dbrc = 1 ] && fail "유닛 수치가 바뀌었는데 Unity 가 다시 읽은 기록이 없음"
[ $dbrc = 2 ] && [ $SIEGE -gt 0 ] && [ ! -s $F/$N.cartbase ] && fail "직전에 읽은 유닛 수치를 모르고, 경기에 찍힌 수레 공격력도 없어 확인할 수 없음"
say "끝 rc=$rc 판=$n/$WANT 정상=$ok 이동기록=$u PAY_OK=$pay PAY이상=$bad 오류줄=$err 새예외=$(xargs < $F/$N.excnew) 디스크=$(avail)K"
[ "$rc" = 0 ] && [ $n = $WANT ] && [ $ok = $WANT ] && [ $u = $WANT ] && [ $pay -gt 0 ] && [ $bad = 0 ] && [ $err = 0 ] || fail "완주 조건 미달"
[ $r = $WANT ] && [ $rok = $WANT ] || fail "RULES 줄이 팔과 다름($RULES 여야 함: $rok/$r, 판 $WANT)"
rr=$(k "^\[Balancing\] RETRULE .*Retaliation=$RET *$"); rs=$(k '^\[Balancing\] RETSTART '); rd=$(k '^\[Balancing\] RETDEATH ')
say "반격 줄: RETRULE $rr RETSTART $rs RETEND $(k '^\[Balancing\] RETEND ') RETHIT $(k '^\[Balancing\] RETHIT ') RETDEATH $rd · 경기에 쓰인 수레 기본 공격력(개수 값) $(xargs < $F/$N.cartbase)"
[ $rr = $WANT ] || fail "RETRULE 줄이 팔과 다름($RET 여야 함: $rr, 판 $WANT)"
[ $rs = 0 ] || fail "반격이 꺼졌는데 시작 줄이 있음($rs)"
[ $rd -gt 0 ] || fail "RETDEATH 줄이 없음"
awk -v a=$ATK '$2!=a{bad=1} END{exit bad}' $F/$N.cartbase || fail "경기에 쓰인 수레 공격력이 $ATK 가 아님: $(xargs < $F/$N.cartbase)"
[ $se = $((2*WANT)) ] || fail "STEPEND 줄 수가 판당 2개가 아님($se)"
[ $ss = $((2*WANT)) ] || fail "STEPSTALL 줄 수가 판당 2개가 아님($ss)"
[ $ut = $((2*WANT)) ] || fail "UNITTURN 줄 수가 판당 2개가 아님($ut)"
[ $tdok = 맞음 ] || fail "TODO180 줄 수가 180초를 넘긴 판당 2개가 아님"
[ $sd -ge $((2*WANT)) ] && [ $ue -ge $((2*WANT)) ] || fail "STEPDONE · UNITENQ 줄이 모자람($sd, $ue)"
restore_orig $R || fail "되돌리기 실패"
touch $F/$N.done

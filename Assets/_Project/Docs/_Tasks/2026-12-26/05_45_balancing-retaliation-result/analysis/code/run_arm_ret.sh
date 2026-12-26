#!/bin/bash
# 반격 시험용 사본(run_arm.sh 에서 만듦). 팔은 U(반격 끔) · UR(반격 켬) 둘뿐이고 둘 다 규칙 FU · base 에셋이다.
# 환경 변수 RETOUT: 결과를 둘 폴더(기본 stallrun = 본측정). 1단계는 verify-ret/try<번호> 를 준다. 이때는 고정본 대신 stage 와 비교한다.
# 사용: run_arm.sh <사본 1|2> <팔> <목록> — 한 묶음. 성공이면 0. 실패하면 STOP 을 남기고 1. (바탕: racerun/run_arm.sh)
# 팔: old(규칙 없음) · F · FA(초월 순서 A) · FE(정령 순서 E) · FL(라인 굶주림 수정) · 2차용 조합 FAE FAL FEL FAEL
#     U(번갈아 쓰기 시험: 규칙 FU, 순서 파일은 base 그대로. 목록은 alt-ht-1..4 · alt-hs-1..2)
#     UX(여우 먼저 시험: 규칙 FU + 초월 순서 X. 목록은 x3-ht-1..4. 비교 상대 U 도 같은 목록)
# 목록: stall/<목록>.txt. 결과: final/<팔>-<목록>*  실행 기록: arm-runs.txt  로그: arm/
S=/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad; D=$S/stallrun; O=${RETOUT:-$D}; F=$O/final; W=$O/arm; REPO=/home/user/Hexiege/Assets/_Project/Resources/Config
R=$1; V=$2; L=$3; N=$V-$L; M=$S/racerun/m$R; C=$M/Assets/_Project/Resources/Config; SPEC=$S/stall/$L.txt; mkdir -p $F $W
[[ $R =~ ^[12]$ && $V =~ ^(U|UR)$ && $L =~ ^[a-z0-9-]+$ && -s $SPEC ]] || { echo "인자 오류"; exit 1; }
RULES=FU; [ $V = UR ] && RET=on || RET=off
T=AIScenarioConfig_Transcendence.asset; P=AIScenarioConfig_Spirit.asset; B=BuildingStatsConfig.asset
[[ $V == *A* ]] && TV=$D/variants/A/$T || TV=$D/variants/base/$T
[ $V = UX ] && TV=$D/variants/X/$T          # 이름이 꼭 UX 일 때만. UX 에는 A · E · L 이 없어 위아래의 글자 판정에 걸리지 않는다
[[ $V == *E* ]] && PV=$D/variants/E/$P || PV=$D/variants/base/$P
WANT=$(tr ';' '\n' < $SPEC | grep -c ,)
say() { echo "[m$R $N] $* $(date -u +%FT%TZ)" >> $O/arm-runs-ret.txt; }
fail() { say "멈춤: $*"; echo "[m$R $N] $* $(date -u +%FT%TZ)" >> $O/STOP-ret; exit 1; }
avail() { df --output=avail -k $D | tail -1; }
same() { cmp -s $TV $C/$T && cmp -s $PV $C/$P && cmp -s $REPO/$B $C/$B; }
[ -e $O/STOP-ret ] && { say "STOP 이 있어 시작하지 않음"; exit 1; }
for f in $F/$N.jsonl $W/$N.log $W/$N.log.gz $W/$N.exit $M/Logs/$N.jsonl; do [ -e $f ] && fail "이미 결과가 있음: $f"; done
mountpoint -q $M || fail "사본 없음"
pgrep -f "Editor/Unity .*-projectPath $M( |$)" > /dev/null && fail "이 사본에서 다른 Unity 가 돌고 있음"
for f in $D/variants/base/$T $D/variants/base/$P $TV $PV; do [ -s $f ] || fail "변형 파일 없음: $f"; done
cmp -s $D/variants/base/$T $REPO/$T && cmp -s $D/variants/base/$P $REPO/$P || fail "base 변형이 저장소 원본과 다름"
[[ $V == *A* ]] && cmp -s $TV $REPO/$T && fail "변형 A 가 원본과 같음"
[ $V = UX ] && cmp -s $TV $REPO/$T && fail "변형 X 가 원본과 같음"
[[ $V == *E* ]] && cmp -s $PV $REPO/$P && fail "변형 E 가 원본과 같음"
{ [ $O = $D ] && $D/check_src_ret.sh $R || { [ $O != $D ] && (cd ${RETSTAGE:-$D/stage} && find . -type f | while read f; do cmp $f $M/Assets/_Project/$f || exit 1; done) && echo "stage 와 같음"; }; } > $W/$N.src.txt 2>&1 || fail "사본의 소스가 고정본과 다름(arm/$N.src.txt)"
grep -q '"CheckpointEnabled": *false' $M/ProjectSettings/Packages/com.unity.ai.assistant/Settings.json || fail "체크포인트가 켜져 있음"
cp $TV $C/$T && cp $PV $C/$P && same || fail "변형 적용 실패 또는 건물 수치가 저장소 원본과 다름"
[ $(avail) -lt 1048576 ] && fail "디스크 1GB 미만"
(cd $C && md5sum $T $P $B) > $F/$N.assets
say "시작 규칙=$RULES cmp=일치 $(cut -c1-8 $F/$N.assets | xargs) 판=$WANT 디스크=$(avail)K"
export HEXIEGE_PYTHON=python3
# 출력은 파일로만 받는다. 파이프로 받으면 라이선스 도우미가 파이프를 쥐고 있어 끝나도 안 넘어간 일이 있다(2026-12-24).
xvfb-run -a /opt/unity/6000.3.5f2/Editor/Unity -batchmode -nographics -projectPath $M -buildTarget Android \
  -executeMethod Hexiege.Tests.BalancingHarnessEntry.Run -balancingOut $N -balancingSpec "$(cat $SPEC)" -balancingAiRules $RULES -balancingRetaliation $RET \
  -balancingInitialGold 400 -balancingUnitLogSec 2 -balancingTimeScale 8 -balancingWatchdogSec 43200 -logFile $W/$N.log > $W/$N.out 2>&1 < /dev/null &
X=$!
# 도는 동안 15초마다 디스크를 본다. 1GB 미만이면 이 실행(내가 띄운 Unity)만 끝낸다.
while kill -0 $X 2>/dev/null; do
  sleep 15
  if [ $(avail) -lt 1048576 ]; then
    echo "[m$R $N] 실행 중 디스크 1GB 미만" >> $O/STOP-ret; say "멈춤: 실행 중 디스크 1GB 미만"
    pkill -TERM -P $X -f 'Editor/Unity -batchmode'; break
  fi
done
wait $X; rc=$?; echo $rc > $W/$N.exit
# 앞머리가 고정된 줄만 뽑는다. RULES · LOST · REBUILD · SKIPLAB · REBUILDWAIT · STEPDEFER · DEFERDONE · STEPSTALL · STEPEND · STEPDONE · UNITENQ · TODO180 · UNITTURN 도 모두 [Balancing] 으로 시작한다.
grep -aE '^\[Balancing\]|HARNESS ERROR|error CS|WATCHDOG TIMEOUT|MapPreparationSucceeded' $W/$N.log > $W/$N.key.log
for x in .jsonl -units.jsonl -summary.txt; do cp -p $M/Logs/$N$x $F/ || fail "결과 파일 없음 $N$x"; done; cp $W/$N.exit $F/
gzip -c $W/$N.key.log > $F/$N.key.log.gz || fail "key.log 압축 실패"
# 로그에 찍힌 예외 줄의 수. 화면 없이 돌리면 경기와 관계없는 1건(TMP 외곽선, SuddenDeathHudUI.Awake)이 늘 있다. 판정기가 1을 넘는 묶음을 알린다
grep -acE '^[A-Za-z.]*Exception: ' $W/$N.log > $F/$N.exc
# 새 예외를 가린다: 「스택에 SuddenDeathHudUI 가 없는 예외 수」와 「[ERROR] 줄 수」(늘 있는 예외가 한 줄을 만들므로 보통 1). analyze_x3.py 가 읽는다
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
# 180초를 넘긴 판의 수(경기 길이만 읽는다. 승패는 보지 않는다). TODO180 은 이런 판마다 2줄이어야 한다
long=$(python3 -I -c 'import json,sys;print(sum(json.loads(l)["durationGameSec"]>=180 for l in open(sys.argv[1],encoding="utf-8-sig") if l.strip()))' $F/$N.jsonl)
say "진단 줄: RULES $rok/$r LOST $(k '\] LOST ') REBUILD $(k '\] REBUILD ') SKIPLAB $(k '\] SKIPLAB ') REBUILDWAIT $(k '\] REBUILDWAIT ') STEPDEFER $(k '\] STEPDEFER ') DEFERDONE $(k '\] DEFERDONE ') STEPSTALL $ss STEPEND $se STEPDONE $sd UNITENQ $ue TODO180 $td UNITTURN $ut · 다시 임포트한 변형 에셋 $(zgrep -aoE 'Start importing Assets/_Project/Resources/Config/(AIScenarioConfig_(Transcendence|Spirit)|BuildingStatsConfig)\.asset' $W/$N.log.gz | sort -u | sed 's|.*/||' | xargs)"
same || fail "실행 뒤 변형 · 건물 수치 파일이 달라짐"
say "끝 rc=$rc 판=$n/$WANT 정상=$ok 이동기록=$u PAY_OK=$pay PAY이상=$bad 오류줄=$err 디스크=$(avail)K"
[ "$rc" = 0 ] && [ $n = $WANT ] && [ $ok = $WANT ] && [ $u = $WANT ] && [ $pay -gt 0 ] && [ $bad = 0 ] && [ $err = 0 ] || fail "완주 조건 미달"
[ $r = $WANT ] && [ $rok = $WANT ] || fail "RULES 줄이 팔과 다름($RULES 여야 함: $rok/$r, 판 $WANT)"
rr=$(k "^\[Balancing\] RETRULE .*Retaliation=$RET *$"); rs=$(k '^\[Balancing\] RETSTART '); rd=$(k '^\[Balancing\] RETDEATH ')
say "반격 줄: RETRULE $rr RETSTART $rs RETEND $(k '^\[Balancing\] RETEND ') RETHIT $(k '^\[Balancing\] RETHIT ') RETDEATH $rd"
[ $rr = $WANT ] || fail "RETRULE 줄이 팔과 다름($RET 여야 함: $rr, 판 $WANT)"
{ [ $RET = on ] && [ $rs -gt 0 ]; } || { [ $RET = off ] && [ $rs = 0 ]; } || fail "반격 시작 수가 팔과 맞지 않음($RET, $rs)"
[ $rd -gt 0 ] || fail "RETDEATH 줄이 없음"
[ $RULES = none ] || [ $se = $((2*WANT)) ] || fail "STEPEND 줄 수가 판당 2개가 아님($se)"
[ $RULES = none ] && want=0 || want=$((2*WANT))
[ $ss = $want ] || fail "STEPSTALL 줄 수가 $want 개가 아님($ss)"
[ $RULES = FU ] && want=$((2*WANT)) || want=0
[ $ut = $want ] || fail "UNITTURN 줄 수가 $want 개가 아님($ut)"
[ $td = $((2*long)) ] || fail "TODO180 줄 수가 180초를 넘긴 판당 2개가 아님($td, 그런 판 $long)"
[ $sd -ge $((2*WANT)) ] && [ $ue -ge $((2*WANT)) ] || fail "STEPDONE · UNITENQ 줄이 모자람($sd, $ue)"
touch $F/$N.done

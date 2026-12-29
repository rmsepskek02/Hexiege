#!/bin/bash
# 사용: check_src_bar.sh <1|2> — 사본의 소스 · 설정이 고정본(src-bar)과 같은지, 고정본이 지문 그대로인지 본다.
# 팔마다 바뀌는 설정 셋은 정해 둔 파일 중 하나인지만 본다(팔과 맞는지는 run_arm_bar.sh 가 본다).
. /tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/barrun/bar_lib.sh; M=$S/racerun/m$1; bad=0; n=0
cd $D/src-bar && md5sum -c --quiet $D/src-bar.md5 || { echo "고정본이 없거나 바뀜"; exit 1; }
[ $(find Assets -type f | wc -l) = $(wc -l < $D/src-bar.md5) ] || { echo "고정본에 파일이 늘거나 줄음"; exit 1; }
one() { local f=$1; shift; for x in "$@"; do cmp -s $x $M/$f && return 0; done; echo "정해 둔 설정 파일이 아님: $f"; bad=1; }
while IFS= read -r -d '' f; do n=$((n+1)); case $f in
  $CF/UnitStatsConfig.asset) one $f $VO/UnitStatsConfig.asset $VV/UnitStatsConfig.B.asset;;
  $CF/BuildingStatsConfig.asset) one $f $VO/BuildingStatsConfig.asset $VV/BuildingStatsConfig.T65.asset $VV/BuildingStatsConfig.T65H48.asset;;
  $CF/GameConfig.asset) one $f $VO/GameConfig.asset $VV/GameConfig.B.asset $VV/GameConfig.M15.asset $VV/GameConfig.M20.asset $VV/GameConfig.M25.asset;;
  *) cmp -s "$f" "$M/$f" || { echo "다름: $f"; bad=1; };; esac; done < <(find Assets -type f -print0)
list() { find Assets/_Project Assets/Editor -name '*.cs'; find $CF -type f ! -name AIScenarioConfig_Transcendence.asset ! -name AIScenarioConfig_Spirit.asset; }
extra=$(diff <(list | sort) <(cd $M && list | sort) | grep -c '^[<>]'); [ $extra = 0 ] || { echo "사본에만 있거나 없는 파일 $extra"; bad=1; }
[ $n -gt 0 ] || bad=1
echo "[m$1] 비교 $n개 bad=$bad 고정본 $(md5sum < $D/src-bar.md5 | cut -c1-12)"; exit $bad

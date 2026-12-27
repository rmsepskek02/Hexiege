#!/bin/bash
# 사용: check_src_tower.sh <1|2> — 사본의 소스 · 설정이 고정본(src-tower = src-ret + 하네스의 TOWERCD 한 줄)과 같은지 본다. 고정본이 바뀌지 않았는지도 지문으로 본다.
# 유닛 · 건물 수치는 팔마다 달라, 정해 둔 파일(원본 · 수레 124 · 타워 UT · UN) 중 하나인지만 본다(팔과 맞는지는 run_arm_tower.sh 가 본다).
D=/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun; M=$D/../racerun/m$1; bad=0; n=0; C=Assets/_Project/Resources/Config
[ -s $D/src-tower.md5 ] && cd $D/src-tower && md5sum -c --quiet $D/src-tower.md5 || { echo "고정본이 없거나 바뀜"; exit 1; }
[ $(find Assets -type f | wc -l) = $(wc -l < $D/src-tower.md5) ] || { echo "고정본에 파일이 늘거나 줄음"; exit 1; }
one() { local f=$1; shift; for x in "$@"; do cmp -s $x $M/$f && return 0; done; echo "정해 둔 수치 파일이 아님: $f"; bad=1; }
while IFS= read -r -d '' f; do n=$((n+1)); case $f in
  $C/UnitStatsConfig.asset) one $f $f $D/variants/cart/UnitStatsConfig.asset;;
  $C/BuildingStatsConfig.asset) one $f $f $D/variants/tower/BuildingStatsConfig.UT.asset $D/variants/tower/BuildingStatsConfig.UN.asset;;
  *) cmp -s "$f" "$M/$f" || { echo "다름: $f"; bad=1; };; esac; done < <(find Assets -type f -print0)
list() { find Assets/_Project Assets/Editor -name '*.cs'; find $C -type f ! -name AIScenarioConfig_Transcendence.asset ! -name AIScenarioConfig_Spirit.asset; }
extra=$(diff <(list | sort) <(cd $M && list | sort) | grep -c '^[<>]'); [ $extra = 0 ] || { echo "사본에만 있거나 없는 파일 $extra"; bad=1; }
[ $n -gt 0 ] || bad=1
echo "[m$1] 비교 $n개 bad=$bad 고정본 $(md5sum < $D/src-tower.md5 | cut -c1-12)"; exit $bad

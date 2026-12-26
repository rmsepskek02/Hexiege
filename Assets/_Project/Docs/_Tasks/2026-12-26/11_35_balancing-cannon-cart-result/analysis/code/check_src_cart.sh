#!/bin/bash
# 사용: check_src_cart.sh <1|2> — 사본의 소스 · 설정이 고정본(src-ret)과 같은지 본다. 고정본 자체가 바뀌지 않았는지도 지문으로 본다.
# 유닛 수치(UnitStatsConfig.asset)는 팔마다 달라 여기서 빼고, 원본이나 수레 변형 둘 중 하나인지만 본다(팔과 맞는지는 run_arm_cart.sh 가 본다).
D=/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad/stallrun; M=$D/../racerun/m$1; bad=0; n=0
[ -d $D/src-ret ] && [ -s $D/src-ret.md5 ] || { echo "고정본 src/ 가 없음(freeze_src_ret.sh)"; exit 1; }
cd $D/src-ret && md5sum -c --quiet $D/src-ret.md5 || { echo "고정본이 바뀜"; exit 1; }
[ $(find Assets -type f | wc -l) = $(wc -l < $D/src-ret.md5) ] || { echo "고정본에 파일이 늘거나 줄음"; exit 1; }
while IFS= read -r -d '' f; do n=$((n+1)); [ "$f" = Assets/_Project/Resources/Config/UnitStatsConfig.asset ] && { cmp -s "$f" "$M/$f" || cmp -s $D/variants/cart/UnitStatsConfig.asset "$M/$f" || { echo "유닛 수치가 원본도 수레 변형도 아님"; bad=1; }; continue; }; cmp -s "$f" "$M/$f" || { echo "다름: $f"; bad=1; }; done < <(find Assets -type f -print0)
list() { find Assets/_Project Assets/Editor -name '*.cs'; find Assets/_Project/Resources/Config -type f ! -name AIScenarioConfig_Transcendence.asset ! -name AIScenarioConfig_Spirit.asset; }
extra=$(diff <(list | sort) <(cd $M && list | sort) | grep -c '^[<>]'); [ $extra = 0 ] || { echo "사본에만 있거나 없는 파일 $extra"; bad=1; }
[ $n -gt 0 ] || bad=1
echo "[m$1] 비교 $n개 bad=$bad 고정본 $(md5sum < $D/src-ret.md5 | cut -c1-12)"; exit $bad

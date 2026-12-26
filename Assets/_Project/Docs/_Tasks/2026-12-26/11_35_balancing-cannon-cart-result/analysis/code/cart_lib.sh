# 수레 시험의 실행 스크립트들이 함께 쓰는 함수(source 해서 쓴다).
S=/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad; D=$S/stallrun
REPO=/home/user/Hexiege/Assets/_Project/Resources/Config; UF=UnitStatsConfig.asset; T=AIScenarioConfig_Transcendence.asset; P=AIScenarioConfig_Spirit.asset; B=BuildingStatsConfig.asset
ORIG=$D/src-ret/Assets/_Project/Resources/Config/$UF      # 원본 수치는 고정본에서 가져온다(고정본의 지문은 check_src_cart.sh 가 본다)
CART=$D/variants/cart/$UF
# 팔 → 유닛 수치 파일
unit_of() { [ "$1" = UC ] && echo $CART || echo $ORIG; }
# 사본의 설정을 원본(순서 파일 base + 유닛 수치 원본)으로 되돌린다
restore_orig() { local c=$S/racerun/m$1/Assets/_Project/Resources/Config; cp $D/variants/base/$T $D/variants/base/$P $ORIG $c/ && cmp -s $ORIG $c/$UF && cmp -s $D/variants/base/$T $c/$T && cmp -s $D/variants/base/$P $c/$P; }
# Unity 가 마지막으로 읽어 들인 유닛 수치의 지문을 사본마다 적어 둔다(unitdb-cart-m<번호>). 처음 값은 원본이다(앞 시험은 모두 원본으로 돌았다).
# Unity 를 켜기 바로 앞에 unitdb_open <사본> 을 부른다: 직전 값을 UPREV 에 담고 파일은 unknown 으로 둔다. 도중에 끊기면 unknown 이 남아 「모름」이 된다.
unitdb_open() { UPREV=$(cat $D/unitdb-cart-m$1 2>/dev/null || md5sum < $ORIG | cut -c1-32); echo unknown > $D/unitdb-cart-m$1; }
# 사용: unitdb <사본> <지금 쓴 파일> <로그(.gz 가능)>. 바뀌어 있어야 하는데 다시 읽은 기록이 없으면 실패(1).
unitdb() {
  local f=$D/unitdb-cart-m$1 now prev n; now=$(md5sum < $2 | cut -c1-32); prev=$UPREV
  n=$(zgrep -acE "Start importing Assets/_Project/Resources/Config/$UF " $3)
  DBNOTE="유닛 수치 다시 읽음 ${n}회(직전 ${prev:0:8} → 이번 ${now:0:8})"
  # 직전 값을 모르면(끊긴 뒤) 다시 읽은 기록이 없어도 된다. 대신 경기에 찍힌 수레 공격력(.cartbase)이 있어야 한다 → 돌려주는 값 2
  [ $prev = unknown ] && [ $n = 0 ] && { echo $now > $f; return 2; }
  [ $now != $prev ] && [ $n = 0 ] && return 1
  echo $now > $f
}

# 정령 타워 주기 시험의 실행 스크립트들이 함께 쓰는 함수(source 해서 쓴다).
S=/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad; D=$S/stallrun
REPO=/home/user/Hexiege/Assets/_Project/Resources/Config; UF=UnitStatsConfig.asset; T=AIScenarioConfig_Transcendence.asset; P=AIScenarioConfig_Spirit.asset; B=BuildingStatsConfig.asset
SRCC=$D/src-tower/Assets/_Project/Resources/Config       # 고정본의 설정(원본 수치). 지문은 check_src_tower.sh 가 본다
UORIG=$SRCC/$UF; BORIG=$SRCC/$B; CART=$D/variants/cart/$UF
UNITY=/opt/unity/6000.3.5f2/Editor/Unity; LOCK=$D/unity-start-tower.lock
unit_of() { echo $CART; }                                # 세 팔 모두 수레 124
bld_of() { case $1 in UC) echo $BORIG;; UT|UN) echo $D/variants/tower/BuildingStatsConfig.$1.asset;; esac; }
cd_of() { case $1 in UC) echo 5;; UT) echo 6;; UN) echo 3600;; esac; }
md() { md5sum < $1 | cut -c1-32; }
# 사본의 설정을 원본(순서 파일 base + 유닛 · 건물 수치 원본)으로 되돌린다
restore_orig() { local c=$S/racerun/m$1/Assets/_Project/Resources/Config; cp $D/variants/base/$T $D/variants/base/$P $UORIG $BORIG $c/ && cmp -s $UORIG $c/$UF && cmp -s $BORIG $c/$B && cmp -s $D/variants/base/$T $c/$T && cmp -s $D/variants/base/$P $c/$P; }
# Unity 가 마지막으로 읽어 들인 「유닛 수치 · 건물 수치」 지문을 사본마다 적어 둔다(cfgdb-tower-m<번호>, 한 줄에 둘).
# 처음 값은 수레 시험이 남긴 유닛 지문 + 건물 원본이다. Unity 를 켜기 바로 앞에 cfgdb_open 을 부르면 파일이 unknown 이 되고, 끊기면 그대로 남아 「모름」이 된다.
cfgdb_open() { local f=$D/cfgdb-tower-m$1; [ -s $f ] || echo "$(cat $D/unitdb-cart-m$1) $(md $BORIG)" > $f; read -r UPREV BPREV < $f; BPREV=${BPREV:-unknown}; echo unknown > $f; }
# 사용: cfgdb <사본> <유닛 파일> <건물 파일> <로그(.gz 가능)>. 직전과 다른데 다시 읽은 기록이 없으면 실패(1)
cfgdb() {
  local u b n m; u=$(md $2); b=$(md $3)
  n=$(zgrep -acE "Start importing Assets/_Project/Resources/Config/$UF " $4); m=$(zgrep -acE "Start importing Assets/_Project/Resources/Config/$B " $4)
  DBNOTE="유닛 수치 다시 읽음 ${n}회(${UPREV:0:8}→${u:0:8}) 건물 수치 다시 읽음 ${m}회(${BPREV:0:8}→${b:0:8})"
  [ $u != $UPREV ] && [ $n = 0 ] && return 1
  [ $b != $BPREV ] && [ $m = 0 ] && return 1
  echo "$u $b" > $D/cfgdb-tower-m$1
}
# ── Unity 시작 띄우기 ── 두 사본이 같은 순간에 켜지면 개발용 AI 연결 도구(relay)가 같은 포트를 잡는다(수레 시험의 무효 원인).
# lock_start 로 잠그고 Unity 를 켠 뒤(반드시 8>&- 를 붙여 Unity 쪽이 잠금을 물려받지 않게), relay_ready 가 참이 되면 unlock_start 로 푼다.
lock_start() { exec 8> $LOCK; until flock -n 8; do sleep 3 8>&- & wait $!; done; }
unlock_start() { exec 8>&-; }
# relay 가 포트를 잡고 Unity 와 이어졌나(로그에 두 줄이 다 있나)
relay_ready() { grep -aq '\[relay\] relay.startup port=' $1 && grep -aq '\[relay\] log Unity client connected' $1; }

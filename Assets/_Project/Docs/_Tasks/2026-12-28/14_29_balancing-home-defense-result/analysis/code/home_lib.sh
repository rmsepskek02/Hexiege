# 「수비 타워」 시험의 실행 스크립트들이 함께 쓰는 값과 함수(source 해서 쓴다). 앞 시험의 frame_lib.sh 에서 만듦.
S=/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad; D=$S/homerun
REPO=/home/user/Hexiege/Assets/_Project/Resources/Config; CF=Assets/_Project/Resources/Config
VO=$D/variants/orig; VV=$D/variants
CFGS="UnitStatsConfig.asset BuildingStatsConfig.asset GameConfig.asset AIScenarioConfig_Transcendence.asset AIScenarioConfig_Spirit.asset"
UNITY=/opt/unity/6000.3.5f2/Editor/Unity; LOCK=$D/unity-start-home.lock
ARMS='^P[0-3]$'
# 팔마다 쓰는 설정 파일. 출력: 유닛 건물 게임 (전체 경로 셋). 네 팔 모두 탐색 C 와 같은 유닛 값 · 채굴 · 성 체력이고 P2 · P3 만 타워 체력이 다르다
files_of() { case $1 in
  P0|P1) echo $VV/UnitStatsConfig.B.asset $VV/BuildingStatsConfig.C.asset  $VV/GameConfig.B.asset;;
  P2|P3) echo $VV/UnitStatsConfig.B.asset $VV/BuildingStatsConfig.$1.asset $VV/GameConfig.B.asset;; esac; }
# P0 만 AI 타워 행동을 끈다(인자를 아예 주지 않음). 땅 70% 확인 600초 · 12분 강제는 네 팔이 같다
args_of() { [ $1 = P0 ] && echo "-balancingCheckpointSec 600" || echo "-homeDefense on -balancingCheckpointSec 600"; }
put() { local u b g; read -r u b g <<< "$(files_of $2)"; local c=$S/racerun/m$1/$CF; cp $u $c/UnitStatsConfig.asset && cp $b $c/BuildingStatsConfig.asset && cp $g $c/GameConfig.asset; }
same_arm() { local u b g; read -r u b g <<< "$(files_of $2)"; local c=$S/racerun/m$1/$CF; cmp -s $u $c/UnitStatsConfig.asset && cmp -s $b $c/BuildingStatsConfig.asset && cmp -s $g $c/GameConfig.asset && cmp -s $VO/AIScenarioConfig_Spirit.asset $c/AIScenarioConfig_Spirit.asset && cmp -s $VO/AIScenarioConfig_Transcendence.asset $c/AIScenarioConfig_Transcendence.asset; }
# 사본의 설정 다섯 개를 저장소 원본으로 되돌린다
restore_orig() { local c=$S/racerun/m$1/$CF f; for f in $CFGS; do cmp -s $VO/$f $c/$f || cp $VO/$f $c/ || return 1; cmp -s $VO/$f $c/$f || return 1; done; }
orig_is_repo() { local f; for f in $CFGS; do cmp -s $VO/$f $REPO/$f || return 1; done; }
avail() { df --output=avail -k $D | tail -1 | tr -d ' '; }
# ── Unity 시작 띄우기 ── 두 사본이 같은 순간에 켜지면 개발용 AI 연결 도구(relay)가 같은 포트를 잡는다(수레 시험의 무효 원인).
lock_start() { exec 8> $LOCK; until flock -n 8; do sleep 3 8>&- & wait $!; done; }
unlock_start() { exec 8>&-; }
relay_ready() { grep -aq '\[relay\] relay.startup port=' $1 && grep -aq '\[relay\] log Unity client connected' $1; }
scale() { cat $D/timescale; }     # 배속은 네 팔 · 모든 일정이 이 파일 하나를 읽는다

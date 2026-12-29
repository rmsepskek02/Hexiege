# 「타워 가성비」 시험의 실행 스크립트들이 함께 쓰는 값과 함수(source 해서 쓴다). 앞 시험의 frame_lib.sh 에서 만듦.
S=/tmp/claude-0/-home-user/83fe20bf-8d26-5fc1-b2ef-9a7b90030702/scratchpad; D=$S/valuerun
REPO=/home/user/Hexiege/Assets/_Project/Resources/Config; CF=Assets/_Project/Resources/Config
VO=$D/variants/orig; VV=$D/variants
CFGS="UnitStatsConfig.asset BuildingStatsConfig.asset GameConfig.asset AIScenarioConfig_Transcendence.asset AIScenarioConfig_Spirit.asset"
UNITY=/opt/unity/6000.3.5f2/Editor/Unity; LOCK=$D/unity-start-value.lock
ARMS='^A[1-4]$'
# 팔마다 쓰는 설정 파일. 출력: 유닛 건물 게임 (전체 경로 셋). 유닛 값 ×0.65 와 성 24,000 은 네 팔이 같고, 타워 값과 채굴이 다르다
files_of() { case $1 in
  A1)    echo $VV/UnitStatsConfig.B.asset $VO/BuildingStatsConfig.asset     $VV/GameConfig.B.asset;;
  A2)    echo $VV/UnitStatsConfig.B.asset $VV/BuildingStatsConfig.T65.asset $VV/GameConfig.B.asset;;
  A3|A4) echo $VV/UnitStatsConfig.B.asset $VV/BuildingStatsConfig.T65.asset $VV/GameConfig.M12.asset;; esac; }
# 네 팔 모두 밀렸을 때의 행동을 켜고 8분부터 서든데스 가속(땅 70% 확인도 480초). 빈 곳 공략은 A4 만
args_of() { echo "-homeDefense on -emptySpot $([ $1 = A4 ] && echo on || echo off) -frameSudden 480:1.25 -balancingCheckpointSec 480"; }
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

# 「타워 체력 2배 + 종족별 타워 잡는 유닛」 시험의 실행 스크립트들이 함께 쓰는 값과 함수(source 해서 쓴다). 앞 시험(towerrun)의 tower_lib.sh 에서 만듦.
D=$(dirname "$(readlink -f "${BASH_SOURCE[0]}")"); S=$(dirname "$D"); BASE=$S/base      # 이 폴더(siegerun)의 위 폴더에 바탕 프로젝트(base)와 사본 둘(racerun/m1 · m2)이 있다
REPO=/home/user/Hexiege/Assets/_Project/Resources/Config; CF=Assets/_Project/Resources/Config
VO=$D/variants/orig; VV=$D/variants
CFGS="UnitStatsConfig.asset BuildingStatsConfig.asset GameConfig.asset AIScenarioConfig_Transcendence.asset AIScenarioConfig_Spirit.asset"
UNITY=/opt/unity/6000.3.5f2/Editor/Unity; LOCK=$D/unity-start-siege.lock
ARMS='^(H15|G15)$'
# 팔마다 쓰는 설정 파일. 두 팔이 같다(지난 시험의 M15): 유닛 값 ×0.65 · 성 48,000 · 타워 130/195/145 · 채굴소 수입 15
files_of() { [[ $1 =~ $ARMS ]] || return 1; echo $VV/UnitStatsConfig.B.asset $VV/BuildingStatsConfig.T65H48.asset $VV/GameConfig.M15.asset; }
# 두 팔은 -towerSiege 하나만 다르다. H15 = 끔(지난 시험의 H15 그대로), G15 = 켬(타워 체력 2100 · 전차는 타워에 4배 · 곰은 타워에 3배 주고 타워에게 0.5배 받음). 둘 다 -loserGold build · -homeMine on · -homeTower off
# 타워 체력도 설정 파일이 아니라 스위치로 바꾼다. 그래서 두 팔의 설정 파일은 글자까지 같다
args_of() { local w=off; [ $1 = G15 ] && w=on; echo "-homeDefense on -emptySpot off -moreBarracks on -loserGold build -homeMine on -homeTower off -towerSiege $w -frameSudden 480:1.25 -balancingCheckpointSec 480"; }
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
scale() { cat $D/timescale; }     # 배속은 두 팔 · 모든 일정이 이 파일 하나를 읽는다
# 전체 로그에서 채점과 검사에 쓸 줄만 뽑는다(run_arm_siege.sh · recheck_siege.sh · rekey_siege.sh 가 함께 쓴다). 마지막 무늬는 게임이 원래 적는 건물 보호막의 줄: 타워의 피해와 줄어든 체력의 차이를 설명할 때 쓴다. 유닛의 보호막 줄은 뽑지 않는다
SHIELDRE='^\[[0-9:.]+\] \[INFO\] \[Skill/SupportSkillEffectSystem\] \[SKILL-SHIELD\] Shield(AbsorbSample|Broken|Expired|Ended) .* Target=Building, '
keylines() { grep -aE '^\[Balancing\]|^\[FRAME\]|^\[HOMEDEF\]|^\[EXTRA\]|^\[HOMEMINE\]|^\[SIEGE\]|^\[SUDDEN\]|\[TOWER-ARC\] End|HARNESS ERROR|error CS|WATCHDOG TIMEOUT'"|$SHIELDRE" "$1"; }

# 고정 소스(src-gold) 위에 「시작 채굴소 다시 짓기」와 -loserGold build 를 잇는다(한 번만). 새 파일 둘(HomeMineTrial.cs · AIOpponentController.HomeMine.cs)과 다시 쓴 LoserGoldTrial.cs 는 따로 있고, 여기서는 기존 파일의 이음새만 고친다.
#   python3 -I apply_mine.py <src-mine 폴더>
# 고칠 자리의 글자가 정확히 한 번 나오지 않으면 멈춘다. 두 번 돌리면 첫 자리부터 멈추므로 겹쳐 고쳐지지 않는다.
import os,sys
V=os.path.abspath(sys.argv[1])+'/Assets/_Project/'
def sub(f,*prs):
    t=open(V+f,newline='').read(); assert '\r\n' not in t,f
    for a,b in prs: assert t.count(a)==1,(f,t.count(a),a[:90]); t=t.replace(a,b)
    open(V+f,'w',newline='').write(t); print(f,len(prs))
A='Scripts/Application/Services/AIOpponentController'
sub(A+'.cs',
('''            if (_unitTurnEnabled) TickUnitTurnClock(deltaTime); // [측정용] 유닛 차례의 길이만 잰다
''','''            FindHomeMine(); // [측정용] 시작 채굴소의 자리를 첫 Tick 에서 한 번 기억한다
            if (_unitTurnEnabled) TickUnitTurnClock(deltaTime); // [측정용] 유닛 차례의 길이만 잰다
'''),
('''            TickMineTrack(deltaTime);
            TickProductionRetry(deltaTime);
''','''            TickMineTrack(deltaTime);
            TickHomeMine(deltaTime); // [측정용] 부서진 시작 채굴소를 다시 짓는다(-homeMine on). 꺼져 있으면 시간만 잰다
            TickProductionRetry(deltaTime);
'''),
('''            if (b == null || b.Team != AiTeam || b.Type != BuildingType.MiningPost) return;

''','''            if (b == null || b.Team != AiTeam || b.Type != BuildingType.MiningPost) return;
            NoteHomeMineLost(b); // [측정용] 시작 자리의 채굴소면 「다시 지을 자리」로 기억한다. 아래 확장 트랙의 일은 그대로 한다

'''))
sub(A+'.HomeDefense.cs',
('            bool roomToOrder = _loserGold ? ','            bool roomToOrder = _loserGoldEarly ? '),
('            // 켜짐(-loserGold on): 만들던','            // 켜짐(-loserGold on. build 는 여기서는 꺼짐과 같다): 만들던'))
sub(A+'.MoreBarracks.cs',
('        private readonly bool _loserGold = LoserGoldTrial.Enabled;\n','''        private readonly bool _loserGold = LoserGoldTrial.BuildWhenBehind; // 규칙 2: 밀리거나 버텨도 남는 골드로 짓기(on · build)
        private readonly bool _loserGoldEarly = LoserGoldTrial.EarlyRelease; // 규칙 1: 일찍 풀기(on 에서만). HomeDefense 조각이 쓴다
'''),
('''        /// <summary>광산 점령을 시도하는 중이면 채굴소 값, 아니면 0.</summary>
''','''        /// <summary>
        /// 광산 점령을 시도하는 중이면 채굴소 값, 아니면 0.
        /// -homeMine on 에서는 시작 채굴소를 다시 지으려는 동안도 같은 「시도하는 중」이다(둘이 겹쳐도 한 채 값만 남기는 것은 원래 규칙과 같다).
        /// </summary>
'''),
('(_isPhase4MineTrackActive && _hasPhase4Target);\n            return trying','(_isPhase4MineTrackActive && _hasPhase4Target) || HomeMineWanted;\n            return trying'))
E='Tests/Editor/'
sub(E+'BalancingHarness.cs',
('            // 밀린 쪽 골드 쓰기(-loserGold on|off). 인자가 없으면 off.','            // 밀린 쪽 골드 쓰기(-loserGold on|off|build). 인자가 없으면 off.'),
('HomeDefenseTrial.TryRead(trialArgs, LoserGoldTrial.ArgName, out bool loserGold, out string loserError)','LoserGoldTrial.TryRead(trialArgs, out string loserGold, out string loserError)'),
('|| (loserGold && !(homeDefense','|| (loserGold != "off" && !(homeDefense'),
('LoserGoldTrial.ArgName + " on 은 "','LoserGoldTrial.ArgName + " on · build 는 "'),
('            LoserGoldTrial.Enabled = loserGold;\n','''            // 시작 채굴소 다시 짓기(-homeMine on|off). 인자가 없으면 off. 다른 행동에 기대지 않으므로 함께 켜야 할 것은 없다.
            if (!HomeDefenseTrial.TryRead(trialArgs, HomeMineTrial.ArgName, out bool homeMine, out string homeMineError))
            {
                Debug.LogError("[Balancing] " + homeMineError);
                EditorApplication.Exit(2);
                return;
            }
            HomeMineTrial.Enabled = homeMine;
            LoserGoldTrial.Mode = loserGold;
'''))
sub(E+'BalancingFrameLog.cs',
('LoserGold={(LoserGoldTrial.Enabled ? "on" : "off")} ','LoserGold={LoserGoldTrial.Mode} HomeMine={(HomeMineTrial.Enabled ? "on" : "off")} '))
sub(E+'BalancingHomeDefLog.cs',
('//   End                     — 경기마다','//   [HOMEMINE] 로 시작하는 줄 — 시작 채굴소(성 옆에 공짜로 놓인 것). -homeMine 이 꺼져 있어도 적는다\n//     Lost · Try(켠 경기에서만) · Built(다시 섬) · End(합계, 팀마다 한 줄). 뜻은 AIOpponentController.HomeMine.cs 머리말\n//   End                     — 경기마다'),
('            HomeDefenseTrial.TowerHit = OnHit;\n','            HomeMineTrial.Log = (name, team, rest) => Write("[HOMEMINE]", name, $" Team={team}{rest}");\n            HomeDefenseTrial.TowerHit = OnHit;\n'),
('            red?.CloseMoreBarracksRecord();\n','            red?.CloseMoreBarracksRecord();\n            blue?.CloseHomeMineRecord();\n            red?.CloseHomeMineRecord();\n'))

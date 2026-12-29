# 고정 소스(지난 시험의 src-mine) 위에 「밀리면 타워를 제대로 짓기」를 잇는다(한 번만). 새 파일 둘(HomeTowerTrial.cs · AIOpponentController.HomeTower.cs)은 따로 있고, 여기서는 기존 파일의 이음새만 고친다.
#   python3 -I apply_tower.py <src-tower 폴더>
# 고칠 자리의 글자가 정확히 한 번 나오지 않으면 멈춘다. 두 번 돌리면 첫 자리부터 멈추므로 겹쳐 고쳐지지 않는다.
import os,sys
V=os.path.abspath(sys.argv[1])+'/Assets/_Project/'
def sub(f,*prs):
    t=open(V+f,newline='').read(); assert '\r\n' not in t,f
    for a,b in prs: assert t.count(a)==1,(f,t.count(a),a[:90]); t=t.replace(a,b)
    open(V+f,'w',newline='').write(t); print(f,len(prs))
sub('Scripts/Application/Services/AIOpponentController.HomeDefense.cs',
('        private const int HomeMaxTowers = 2;          // 그 범위에 살아 있을 수 있는 타워 수(전략이 지은 것 포함)\n',
 '        // 그 범위에 살아 있을 수 있는 타워 수(전략이 지은 것 포함)는 _homeMaxTowers 다: 보통 2, -homeTower on 이면 4(AIOpponentController.HomeTower.cs)\n'),
('            TickEmptySpot(deltaTime);\n\n            _homePollTimer','            TickEmptySpot(deltaTime);\n            TickHomeBesideRecord(deltaTime);\n\n            _homePollTimer'),
('        /// <summary>타워가 이미 2개면 더','        /// <summary>타워가 이미 상한(보통 2개, -homeTower on 이면 4개)만큼 있으면 더'),
('view.Towers >= HomeMaxTowers ?','view.Towers >= _homeMaxTowers ?'),
('                if (noTile) return "NoTile";\n','                if (noTile) { NoteHomeNoTile(castle.Position, view.Towers); return "NoTile"; }\n'),
('            HexCoord? tile = FindHomeTowerTile(castle, out int cover);\n','            HexCoord? tile = PickHomeTowerTile(castle, out int cover, out bool beside);\n'),
('            int before = _resource.GetGold(AiTeam);\n            HomeDefenseTrial.Placing = true;\n','            int before = _resource.GetGold(AiTeam);\n            HomeTowerTiles tiles = CountHomeTowerTiles(castle); // [기록용] 놓기 직전의 칸 수\n            HomeDefenseTrial.Placing = true;\n'),
('                $"Tile={HomeTile(tile.Value)} Dist={HexCoord.Distance(tile.Value, castle)} Cover={cover}");\n            return true;','                $"Tile={HomeTile(tile.Value)} Dist={HexCoord.Distance(tile.Value, castle)} Cover={cover}{HomeTowerText(placed, beside, tiles, castle)}");\n            return true;'),
('''        /// 덮는 수가 같으면 다른 건설과 같은 순서(가까운 칸, 팀 기준 앞쪽 방향)에서 먼저 나온 칸이다.
        /// </summary>
        private HexCoord? FindHomeTowerTile(HexCoord castle, out int bestCover)
''','''        /// 덮는 수가 같으면 다른 건설과 같은 순서(가까운 칸, 팀 기준 앞쪽 방향)에서 먼저 나온 칸이다.
        /// </summary>
        /// <param name="castle">자기 성의 칸.</param>
        /// <param name="besideAllowed">false = 위 규칙 그대로. true = 생산 건물의 옆 칸도 되지만 나올 칸이 2칸 이상 남아야 한다(-homeTower on 에서 위 규칙으로 하나도 없을 때만).</param>
        /// <param name="bestCover">고른 칸이 덮는 성 옆 칸 수. 없으면 -1.</param>
        private HexCoord? FindHomeTowerTile(HexCoord castle, bool besideAllowed, out int bestCover)
'''),
('                            || IsBesideOwnBarracks(tile)) continue;\n','                            || (besideAllowed ? !KeepsBarracksExits(tile) : IsBesideOwnBarracks(tile))) continue;\n'),
('            _homeState = HomeState.Normal;\n            CloseEmptySpotRecord();\n','            _homeState = HomeState.Normal;\n            CloseEmptySpotRecord();\n            CloseHomeBesideRecord();\n'))
E='Tests/Editor/'
sub(E+'BalancingHarness.cs',
('            HomeMineTrial.Enabled = homeMine;\n','''            // 밀리면 타워를 제대로 짓기(-homeTower on|off). 인자가 없으면 off. 타워 짓기가 -homeDefense 안의 행동이라 그것이 켜져 있어야 한다.
            if (!HomeDefenseTrial.TryRead(trialArgs, HomeTowerTrial.ArgName, out bool homeTower, out string homeTowerError)
                || (homeTower && !homeDefense))
            {
                Debug.LogError("[Balancing] " + (homeTowerError ?? HomeTowerTrial.ArgName + " on 은 " + HomeDefenseTrial.ArgName + " on 과 함께만 쓸 수 있다."));
                EditorApplication.Exit(2);
                return;
            }
            HomeTowerTrial.Enabled = homeTower;
            HomeMineTrial.Enabled = homeMine;
'''))
sub(E+'BalancingFrameLog.cs',
('HomeMine={(HomeMineTrial.Enabled ? "on" : "off")} ','HomeMine={(HomeMineTrial.Enabled ? "on" : "off")} HomeTower={(HomeTowerTrial.Enabled ? "on" : "off")} HomeMaxTowers={HomeTowerTrial.MaxTowers} '))
sub(E+'BalancingHomeDefLog.cs',
('//   Out                     — 묶음으로','//   NoTile · BesideEnd      — 지을 칸이 없던 때의 칸 수 · 생산 건물 옆 칸에 지은 타워의 기록. 뜻은 AIOpponentController.HomeTower.cs 머리말\n//   Out                     — 묶음으로'))

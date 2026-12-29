# valuerun 의 고정 소스(src-value) 위에 「생산 건물 더 짓기」를 잇는다(한 번만). 새 파일 둘은 따로 있고, 여기서는 기존 파일의 이음새만 고친다.
import os
V=os.path.dirname(os.path.abspath(__file__))+'/../src-bar/Assets/_Project/'
def sub(f,*prs):
    t=open(V+f,newline='').read(); crlf='\r\n' in t; t=t.replace('\r\n','\n')
    for a,b in prs: assert t.count(a)==1,(f,t.count(a),a[:90]); t=t.replace(a,b)
    open(V+f,'w',newline='').write(t.replace('\n','\r\n') if crlf else t); print(f,len(prs))
A='Scripts/Application/Services/AIOpponentController'
sub(A+'.cs',
('            TickProductionRetry(deltaTime);\n            TickExp','            TickProductionRetry(deltaTime);\n            if (_moreBarracksEnabled) TickMoreBarracks(deltaTime); // [측정용] 줄을 다 채우고도 골드가 남으면 생산 건물을 더 짓는다\n            TickExp'),
('            // 원래 목록의 위치(_index)는','            // 원래 목록의 위치(_index)는') if 0 else ('            /// <summary>다음에 생산할 유닛 타입(인덱스를 넘기지 않음).</summary>\n','            /// <summary>[측정용] 원래 목록을 처음부터 뽑는 새 줄. 같은 유닛을 뽑는 건물을 하나 더 지을 때 쓴다.</summary>\n            public LineProduction CopyFromStart() => new LineProduction(_pattern);\n\n            /// <summary>다음에 생산할 유닛 타입(인덱스를 넘기지 않음).</summary>\n'),
('            if (_homeDefenseEnabled) NoteHomeUnitOut(e);','            if (_moreBarracksEnabled) NoteExtraUnitOut(e); // [측정용] 더 지은 건물에서 나온 유닛을 센다(기록만)\n            if (_homeDefenseEnabled) NoteHomeUnitOut(e);'),
('        private HexCoord? FindPlacementTile(bool avoidEnemyUnits = false)\n','        /// <param name="minCastleDistance">[측정용] 성에서 이만큼 떨어진 칸부터 쓴다. 기본값 0이면 거르지 않는다(종전과 같음).</param>\n        private HexCoord? FindPlacementTile(bool avoidEnemyUnits = false, int minCastleDistance = 0)\n'),
('                                         && !reservedTiles.Contains(nc);\n','                                         && !reservedTiles.Contains(nc)\n                                         && (minCastleDistance <= 0 || HexCoord.Distance(nc, start) >= minCastleDistance);\n'))
sub(A+'.Recovery.cs',
('                if (barracks != null && barracks.IsAlive) continue;\n\n                // 뽑던','                if (barracks != null && barracks.IsAlive) continue;\n\n                // [측정용] 「골드가 남아 더 지은 건물」은 다시 짓지 않는다. 줄을 지우고, 당겨진 다음 줄을 같은 번호에서 다시 본다.\n                if (_moreBarracksEnabled && ForgetLostExtraLine(state))\n                {\n                    _lines.RemoveAt(i--);\n                    continue;\n                }\n\n                // 뽑던'))
T='Tests/Editor/'
sub(T+'BalancingHarness.cs',
('            HomeDefenseTrial.Enabled = homeDefense;\n','''            // 골드가 남으면 생산 건물 더 짓기(-moreBarracks on|off). 인자가 없으면 off. 부서진 줄을 다루는 F 규칙 위에서만 돈다.
            if (!HomeDefenseTrial.TryRead(trialArgs, MoreBarracksTrial.ArgName, out bool moreBarracks, out string moreError)
                || (moreBarracks && AIRuleSwitch.Current == AIRuleSet.None))
            {
                Debug.LogError("[Balancing] " + (moreError ?? MoreBarracksTrial.ArgName + " on 은 " + AIRuleSwitch.ArgName + " F · FL · FU 와 함께만 쓸 수 있다."));
                EditorApplication.Exit(2);
                return;
            }
            MoreBarracksTrial.Enabled = moreBarracks;
            HomeDefenseTrial.Enabled = homeDefense;
'''),
('UnitLog?.OnProduced(e.Unit, ElapsedGameSec());','UnitLog?.OnProduced(e.Unit, ElapsedGameSec(), e.BarracksId);'))
sub(T+'BalancingFrameLog.cs',(' Towers={TowerValues()} " +\n',' Towers={TowerValues()} " +\n                $"MoreBarracks={(MoreBarracksTrial.Enabled ? "on" : "off")} ExtraCap={MoreBarracksTrial.MaxBarracks} ExtraGap={N(MoreBarracksTrial.GapSec)} ExtraSteady={N(MoreBarracksTrial.SteadySec)} " +\n'))
sub(T+'BalancingHomeDefLog.cs',
('//   End                     —','//   [EXTRA] 로 시작하는 줄   — 「골드가 남으면 생산 건물 더 짓기」(-moreBarracks on 에서만)\n//     Build · Upgrade · First(첫 유닛이 나옴) · Lost · Alive(끝날 때 남은 것) · Block(막힌 까닭별 초, 팀마다 한 줄)\n//   End                     —'),
('            HomeDefenseTrial.TowerHit = OnHit;\n','            MoreBarracksTrial.Log = (name, team, rest) => Write("[EXTRA]", name, $" Team={team}{rest}");\n            HomeDefenseTrial.TowerHit = OnHit;\n'),
('            red?.CloseHomeDefenseRecord();\n','            red?.CloseHomeDefenseRecord();\n            blue?.CloseMoreBarracksRecord();\n            red?.CloseMoreBarracksRecord();\n'),
('''        private void Line(string name, string rest)
        {
            if (_match != null) Debug.Log($"[HOMEDEF] {name}''','''        private void Line(string name, string rest) => Write("[HOMEDEF]", name, rest);

        private void Write(string tag, string name, string rest)
        {
            if (_match != null) Debug.Log($"{tag} {name}'''))
sub(T+'BalancingUnitLog.cs',
('//   rev        형식 번호(1)','//   rev        형식 번호(2: units 의 맨 뒤에 「만든 건물 번호」를 더함)'),
('처음 본 칸, 생산 알림 1/0]','처음 본 칸, 생산 알림 1/0, 만든 생산 건물 번호(모르면 -1)]'),
('private const int Rev = 1;','private const int Rev = 2;'),
('가\n        }','가\n            public int BarracksId = -1; // 이 유닛을 만든 생산 건물 번호\n        }') if 0 else ('            public bool Produced;      // 생산 알림(OnUnitProduced)을 받았는가\n','            public bool Produced;      // 생산 알림(OnUnitProduced)을 받았는가\n            public int BarracksId = -1; // 만든 생산 건물 번호. 생산 알림이 없으면 -1\n'),
('''OnProduced(UnitData unit, double elapsedSec)
        {
            Guarded(() => Remember(unit, elapsedSec, CurrentGrid()).Produced = true);''','''OnProduced(UnitData unit, double elapsedSec, int barracksId)
        {
            Guarded(() =>
            {
                UnitEntry entry = Remember(unit, elapsedSec, CurrentGrid());
                entry.Produced = true;
                entry.BarracksId = barracksId;
            });'''),
("                    .Append(u.Produced ? '1' : '0').Append(']');","                    .Append(u.Produced ? '1' : '0').Append(',').Append(Num(u.BarracksId)).Append(']');"))

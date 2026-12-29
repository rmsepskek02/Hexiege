# homerun 의 고정 소스 위에 「타워 가성비」 시험의 고침을 얹는다(한 번만). HomeDefense.cs(다시 씀) · EmptySpot.cs(새 파일)는 따로 만들었다.
import os
R=os.path.dirname(os.path.abspath(__file__))+'/../src-value/Assets/_Project/'; A='Scripts/Application/Services/'; E='Tests/Editor/'
def sub(f,*prs):
    t=open(R+f,newline='').read(); nl='\r\n' if '\r\n' in t else '\n'
    for a,b in prs:
        a=a.replace('\n',nl); b=b.replace('\n',nl); assert t.count(a)==1,(f,t.count(a),a[:90]); t=t.replace(a,b)
    open(R+f,'w',newline='').write(t); print(f,len(prs))
sub(A+'AIOpponentController.HomeDefense.cs',('여럿이 겹치면 위험한 것부터 적는다. 없으면 null.','여럿이 겹치면 아래 순서에서 먼저 맞은 것을 적는다. 없으면 null.'))
sub(A+'AIOpponentController.cs',
('// [측정용] 「밀리면 타워를 짓는다」. 켜지면 다른 지출보다 먼저 돈을 모아야 하므로 맨 앞이다.','// [측정용] 「밀리면 타워로 버티고 골드를 모아 한꺼번에 뽑는다」. 켜지면 다른 지출보다 먼저 돈을 모아야 하므로 맨 앞이다.'),
('// [측정용] 수비 타워 값을 모으는 동안은 값이 드는 단계를 하지 않는다','// [측정용] 밀려서 골드를 모으는 동안은 값이 드는 단계를 하지 않는다'),
('// [측정용] 수비 타워 값을 모으는 동안은 첫 유닛을','// [측정용] 밀려서 골드를 모으는 동안은 첫 유닛을'),
('// [측정용] 수비 타워 값을 모으는 동안은 유닛에 골드를','// [측정용] 밀려서 골드를 모으는 동안은 유닛에 골드를'),
('            NoteRallyDuringHomeDefense(); // [측정용] 세기만 한다\n',''),
('''        /// 현재 유효 랠리 = 광산 트랙 의도(활성 시) 우선, 없으면 컨셉 랠리.
        /// </summary>''','''        /// 현재 유효 랠리 = 광산 트랙 의도(활성 시) 우선, 없으면 컨셉 랠리.
        /// [측정용] 빈 곳 공략(-emptySpot on)이 도는 동안은 그 칸이 가장 먼저다. 꺼져 있으면 늘 null 이라 옛 순서 그대로다.
        /// </summary>'''),
('            return _rallyIntent ?? ResolveConceptRally();','            return _emptySpot ?? _rallyIntent ?? ResolveConceptRally();'),
('''            if (e.BarracksId < 0) return;

            if (_lineProduction''','''            if (e.BarracksId < 0) return;
            if (_homeDefenseEnabled) NoteHomeUnitOut(e); // [측정용] 다음 유닛을 넣기 전에, 방금 나온 것이 묶음 유닛인지 적는다

            if (_lineProduction'''))
sub(A+'AIOpponentController.Recovery.cs',('// [측정용] 수비 타워 값을 모으는 동안은 재건도 기다린다','// [측정용] 밀려서 골드를 모으는 동안은 재건도 기다린다'))
sub(A+'AIOpponentController.Deferral.cs',('// [측정용] 수비 타워 값을 모으는 동안은 연구도 기다린다','// [측정용] 밀려서 골드를 모으는 동안은 연구도 기다린다'))
sub(A+'AIOpponentController.UnitTurn.cs',('            _homeUnitFirst = false; // [측정용] 수비 타워 뒤의 유닛 1기를 넣었다\n',''))
sub(A+'HomeDefenseTrial.cs',
('// [측정용] 「수비 타워」 시험의 스위치와 기록 통로를 맡는 정적 클래스.','// [측정용] 「타워 가성비」 시험의 스위치 둘과 기록 통로를 맡는 정적 클래스.'),
('「밀리면 성 옆에 타워를 짓는다」 행동을 한다.','「밀리면 타워로 버티고 골드를 모아 한꺼번에 뽑는다」 행동을 한다.\n//    - 명령줄 -emptySpot on 을 더하면 그렇게 뽑은 유닛이 상대가 없는 빈 곳을 거쳐 간다. -homeDefense on 없이는 줄 수 없다.'),
('<summary>수비 타워 시험의 스위치와','<summary>타워 가성비 시험의 스위치와'),
('''        public const string ArgName = "-homeDefense";
''','''        public const string ArgName = "-homeDefense";

        /// <summary>빈 곳 공략의 명령줄 인자 이름. 값은 on 또는 off.</summary>
        public const string EmptySpotArg = "-emptySpot";
'''),
('''            TryRead(Environment.GetCommandLineArgs(), out bool on, out _) && on;
''','''            TryRead(Environment.GetCommandLineArgs(), ArgName, out bool on, out _) && on;

        /// <summary>빈 곳 공략을 켰는가. 위와 같이 경기 시작 때 한 번 읽는다.</summary>
        public static bool EmptySpot { get; set; } =
            TryRead(Environment.GetCommandLineArgs(), EmptySpotArg, out bool spot, out _) && spot;
'''),
('''        /// <summary>명령줄에서 값을 읽는다. 인자가 없으면 꺼짐으로 성공한다.</summary>
''','''        /// <summary>랠리를 바꾸기 직전(true)과 직후(false)에 불린다(팀, 직전인가). 하네스가 나가 있는 유닛의 랠리를 견준다. 하네스가 아니면 null.</summary>
        public static Action<TeamId, bool> RallyWatch { get; set; }

        /// <summary>칸 번호 = 행 × 맵 너비 + 열. 유닛 이동 기록(BalancingUnitLog)과 같은 식이라 두 기록을 바로 견줄 수 있다.</summary>
        public static int TileIndex(HexGrid grid, HexCoord coord)
        {
            int col = coord.Q;
            int row = coord.R + (col - (col & 1)) / 2;
            return row * grid.Width + col;
        }

        /// <summary>명령줄에서 스위치 하나를 읽는다. 인자가 없으면 꺼짐으로 성공한다.</summary>
'''),
('        /// <param name="on">켰는가.</param>','        /// <param name="name">인자 이름(ArgName 또는 EmptySpotArg).</param>\n        /// <param name="on">켰는가.</param>'),
('public static bool TryRead(string[] args, out bool on','public static bool TryRead(string[] args, string name, out bool on'),
('if (args[i] != ArgName) continue;','if (args[i] != name) continue;'),
('error = ArgName + " 값이','error = name + " 값이'))
sub(E+'BalancingHarness.cs',
('''            // 수비 타워 행동(-homeDefense on|off). 인자가 없으면 off.
            if (!HomeDefenseTrial.TryRead(Environment.GetCommandLineArgs(), out bool homeDefense, out string homeError))
''','''            // 밀렸을 때의 행동(-homeDefense on|off)과 빈 곳 공략(-emptySpot on|off). 인자가 없으면 off.
            string[] trialArgs = Environment.GetCommandLineArgs();
            bool emptySpot = false;
            if (!HomeDefenseTrial.TryRead(trialArgs, HomeDefenseTrial.ArgName, out bool homeDefense, out string homeError)
                || !HomeDefenseTrial.TryRead(trialArgs, HomeDefenseTrial.EmptySpotArg, out emptySpot, out homeError))
'''),
('''            HomeDefenseTrial.Enabled = homeDefense;
''','''            if (emptySpot && !homeDefense)
            {
                Debug.LogError("[Balancing] -emptySpot on 은 -homeDefense on 과 함께만 쓸 수 있다.");
                EditorApplication.Exit(2);
                return;
            }
            HomeDefenseTrial.Enabled = homeDefense;
            HomeDefenseTrial.EmptySpot = emptySpot;
'''),
('// [측정용] 「수비 타워」 시험의 [HOMEDEF] 기록','// [측정용] 「타워 가성비」 시험의 [HOMEDEF] 기록'))
sub(E+'BalancingFrameLog.cs',
('''            public double Gold;        // 쉼: 줄에 든''','''            public double Hold;        // 쉼: 밀려서 일부러 골드를 모으는 중이다(골드가 충분하든 모자라든 여기로 센다)
            public double Gold;        // 쉼: 줄에 든'''),
('Busy = Gold = Pop','Busy = Hold = Gold = Pop'),
('''                else if (resource.GetGold(b.Team) < minCost) w.Gold += dt;''','''                else if (_ai[side].IsHoldingGoldForHome) w.Hold += dt; // 일부러 모으는 시간은 「골드 부족」과 따로 센다
                else if (resource.GetGold(b.Team) < minCost) w.Gold += dt;'''),
('Busy={N(w.Busy)} Gold={N(w.Gold)} " +','Busy={N(w.Busy)} Hold={N(w.Hold)} Gold={N(w.Gold)} " +'),
('$"HomeDef={(HomeDefenseTrial.Enabled ? "on" : "off")} Towers','$"HomeDef={(HomeDefenseTrial.Enabled ? "on" : "off")} EmptySpot={(HomeDefenseTrial.EmptySpot ? "on" : "off")} Towers'))
sub(E+'BalancingHomeDefLog.cs',
('''// [밸런싱] 「수비 타워」 시험의 [HOMEDEF] 기록기. 읽기만 한다(게임 값 · 난수 · 이벤트를 바꾸지 않는다).
//
//   On · Off · Skip · Paid  — AI 행동이 알려 온 것(HomeDefenseTrial.Log). 행동을 끈 팔(P0)에서는 하나도 없다
''','''// [밸런싱] 「타워 가성비」 시험의 [HOMEDEF] 기록기. 읽기만 한다(게임 값 · 난수 · 이벤트를 바꾸지 않는다).
//
//   On → Skip · Paid · Hold → Release(또는 Close) — AI의 상태가 바뀐 때와 까닭. 행동을 끄면 하나도 없다
//   Out                     — 묶음으로 주문한 유닛이나 빈 곳 랠리로 보낸 유닛이 나왔다(유닛 번호)
//   Spot · SpotNone · SpotEnd — 빈 곳 공략의 시작 · 후보 없음 · 끝(-emptySpot on 에서만)
//   RallyCheck              — 랠리를 바꾸기 직전과 직후에, 이미 나가 있던 유닛의 랠리가 몇이나 달라졌나(0이어야 함)
//   Mine                    — 채굴소가 생기거나(Built) 부서졌다(Lost). 어느 팀 것인지와 칸
'''),
('''        private int _built;
''','''        private int _built;

        // 랠리를 바꾸기 직전에 찍어 둔 「유닛 번호 → 그 유닛이 기억하는 랠리」.
        // 유닛이 기억하는 랠리는 UnitView 안의 비공개 값이라 이름으로 찾아 읽기만 한다.
        private readonly Dictionary<int, HexCoord?> _rallyBefore = new Dictionary<int, HexCoord?>();
        private static readonly FieldInfo UnitRally =
            typeof(UnitView).GetField("_activeRallyPoint", BindingFlags.NonPublic | BindingFlags.Instance);
'''),
('''using System.Globalization;
''','''using System.Globalization;
using System.Reflection;
'''),
('''            HomeDefenseTrial.TowerHit = OnHit;
''','''            HomeDefenseTrial.TowerHit = OnHit;
            HomeDefenseTrial.RallyWatch = OnRallyWatch;
            if (UnitRally == null) Debug.LogError("[Balancing] HARNESS ERROR UnitView._activeRallyPoint 를 찾지 못했다");
'''),
('''            if (_match == null || b == null || b.Type != BuildingType.AutoTower) return;
''','''            if (_match == null || b == null) return;
            if (b.Type == BuildingType.MiningPost) Line("Mine", $" Team={b.Team} What=Built Tile={Tile(b)}");
            if (b.Type != BuildingType.AutoTower) return;
'''),
('''            if (_match == null || b == null || !_towers''','''            if (_match != null && b != null && b.Type == BuildingType.MiningPost) Line("Mine", $" Team={b.Team} What=Lost Tile={Tile(b)}");
            if (_match == null || b == null || !_towers'''),
('By={By(t)} Dist={t.Dist} Hp={b.Hp}','By={By(t)} Tile={Tile(b)} Dist={t.Dist} Hp={b.Hp}'),
('By={By(t)} Dist={t.Dist} LiveSec','By={By(t)} Tile={Tile(t.Data)} Dist={t.Dist} LiveSec'),
('''        private static string By(Tower t)''','''        /// <summary>랠리를 바꾸는 코드의 바로 앞뒤에서 불린다. 그 사이에 다른 코드는 돌지 않으므로, 달라진 유닛이 있으면 그 코드 탓이다.</summary>
        private void OnRallyWatch(TeamId team, bool before)
        {
            if (_match == null || UnitRally == null) return;
            int units = 0, changed = 0;
            if (before) _rallyBefore.Clear();
            foreach (UnitView view in UnityEngine.Object.FindObjectsByType<UnitView>(FindObjectsSortMode.None))
            {
                if (view.Data == null || view.Data.Team != team || !view.Data.IsAlive) continue;
                var rally = (HexCoord?)UnitRally.GetValue(view);
                if (before) { _rallyBefore[view.Data.Id] = rally; continue; }
                units++;
                if (!_rallyBefore.TryGetValue(view.Data.Id, out HexCoord? old) || !old.Equals(rally)) changed++;
            }
            if (!before) Line("RallyCheck", $" Team={team} Units={units} Before={_rallyBefore.Count} Changed={changed}");
        }

        /// <summary>건물이 선 칸의 번호(-units.jsonl 과 같은 번호).</summary>
        private static int Tile(BuildingData b) => HomeDefenseTrial.TileIndex(GameServicesLocator.Current.GetGrid(), b.Position);

        private static string By(Tower t)'''))

# 고정 소스(src-bar) 위에 「밀린 쪽 골드 쓰기」를 잇는다(한 번만). 새 파일 LoserGoldTrial.cs 는 따로 있고, 여기서는 기존 파일의 이음새만 고친다.
#   python3 -I apply_gold.py <src-gold 폴더>
# 고칠 자리의 글자가 정확히 한 번 나오지 않으면 멈춘다. 두 번 돌리면 첫 자리부터 멈추므로 겹쳐 고쳐지지 않는다.
import os,sys
V=os.path.abspath(sys.argv[1])+'/Assets/_Project/'
def sub(f,*prs):
    t=open(V+f,newline='').read(); assert '\r\n' not in t,f
    for a,b in prs: assert t.count(a)==1,(f,t.count(a),a[:90]); t=t.replace(a,b)
    open(V+f,'w',newline='').write(t); print(f,len(prs))
A='Scripts/Application/Services/AIOpponentController'
sub(A+'.HomeDefense.cs',
('//        다 모음   모든 생산 건물의 줄이 비었고 골드가 「건물마다 다음 2기」 값 이상(Gold)\n',
 '//        다 모음   모든 생산 건물의 줄이 비었고 골드가 「건물마다 다음 2기」 값 이상(Gold)\n'
 '//                  → -loserGold on 이면 「모든 줄이 빔」을 기다리지 않는다. 빈 칸이 하나라도 있고 골드가 그 값 이상이면 바로 푼다\n'),
('        private float _homeIdleSec;\n',
 '''        private float _homeIdleSec;
        // 버티는 동안 「골드는 이미 충분하고(Full 이상) 넣을 칸도 있는」 상태가 끊기지 않고 이어진 게임 시간(초). -1 = 지금은 그런 상태가 아니다.
        // 풀 때 이 값이 크면 그만큼 돈을 쥐고 기다린 것이다. -loserGold 를 끈 경기에서도 똑같이 재서 두 쪽을 견준다.
        private float _homeReadySec = -1f;
        // 위 시간 안에 있던 가장 긴 프레임(초). 게임은 프레임 단위로만 나아가므로, 늦은 까닭이 긴 프레임 하나였는지 이 값으로 가린다.
        private float _homeReadyFrame;
'''),
('            if (HomeDefenseHoldsGold()) _homeIdleSec += deltaTime * CountIdleLines();\n',
 '            if (HomeDefenseHoldsGold()) _homeIdleSec += deltaTime * CountIdleLines();\n            NoteHomeReady(deltaTime);\n'),
('            _homeClearTimer = _homeTowerSec = _homeHoldSec = _homeIdleSec = 0f;\n',
 '            _homeClearTimer = _homeTowerSec = _homeHoldSec = _homeIdleSec = 0f;\n            _homeReadySec = -1f;\n            _homeReadyFrame = 0f;\n'),
('''            // 줄이 모두 비어야 건물마다 2기를 한꺼번에 넣을 수 있다. 한 칸이 비었다고 1기씩 사면 모으는 뜻이 없다.
            HomeBundle bundle = MeasureBundle();
            if (bundle.Lines > 0 && bundle.EmptyLines == bundle.Lines && _resource.GetGold(AiTeam) >= bundle.Full) return "Gold";
''',
'''            // 꺼짐(원래 규칙): 줄이 모두 비어야 건물마다 2기를 한꺼번에 넣을 수 있다. 한 칸이 비었다고 1기씩 사면 모으는 뜻이 없다.
            // 켜짐(-loserGold on): 만들던 유닛이 끝나기를 기다리지 않는다. 넣을 칸이 하나라도 있으면 바로 푼다.
            //   모으는 양(Full = 건물마다 다음 2기의 값)은 두 규칙이 같다. 바뀌는 것은 「언제 푸는가」뿐이다.
            //   모든 줄이 꽉 찼으면(OpenLines 가 0) 넣을 곳이 없으므로 칸이 날 때까지 그대로 둔다.
            HomeBundle bundle = MeasureBundle();
            bool roomToOrder = _loserGold ? bundle.OpenLines > 0 : bundle.EmptyLines == bundle.Lines;
            if (bundle.Lines > 0 && roomToOrder && _resource.GetGold(AiTeam) >= bundle.Full) return "Gold";
'''),
('            int put = OrderBundle(lines, out string units, out int spent);\n',
 '            int put = OrderBundle(lines, out string units, out int spent, out string refused);\n'),
('                $"Danger={view.DangerEnemies} Towers={view.Towers} Units={units}");\n',
 '                $"Danger={view.DangerEnemies} Towers={view.Towers} Units={units} " +\n                $"ReadySec={HomeN4(Mathf.Max(0f, _homeReadySec))} ReadyFrame={HomeN4(_homeReadyFrame)} Refused={refused}");\n'),
('''        private int OrderBundle(List<HomeLine> lines, out string units, out int spent)
        {
            var names = new StringBuilder();
''',
'''        /// <param name="lines">빈 칸이 있는 건물들.</param>
        /// <param name="units">[기록용] 넣은 유닛들. 「건물 번호:유닛」을 쉼표로 잇고, 없으면 -.</param>
        /// <param name="spent">[기록용] 실제로 빠진 골드.</param>
        /// <param name="refused">[기록용] 넣지 못한 주문들. 「건물 번호:유닛:까닭」을 쉼표로 잇고, 없으면 -.</param>
        private int OrderBundle(List<HomeLine> lines, out string units, out int spent, out string refused)
        {
            var names = new StringBuilder();
            var refusals = new StringBuilder();
'''),
('                    if (!_unitProduction.EnqueueUnit(line.BarracksId, type)) { closed.Add(line.BarracksId); continue; }\n',
'''                    if (!_unitProduction.EnqueueUnit(line.BarracksId, type))
                    {
                        closed.Add(line.BarracksId);
                        refusals.Append(refusals.Length > 0 ? "," : "").Append(line.BarracksId).Append(':').Append(type)
                            .Append(':').Append(RefusalReason(type));
                        continue;
                    }
'''),
('            units = names.Length > 0 ? names.ToString() : "-";\n            return put;\n        }\n',
'''            units = names.Length > 0 ? names.ToString() : "-";
            refused = refusals.Length > 0 ? refusals.ToString() : "-";
            return put;
        }

        /// <summary>
        /// [기록용] 방금 거절된 주문의 까닭. 주문 함수가 보는 것을 그대로 다시 물어본다(읽기만 한다).
        /// Gold = 골드 부족, Pop = 인구가 참, Queue = 대기 줄이 참(또는 그 건물의 줄이 없음).
        /// </summary>
        private string RefusalReason(UnitType type)
        {
            if (_resource.GetGold(AiTeam) < UnitProductionStats.GetGoldCost(type)) return "Gold";
            return _unitProduction.HasPopulationFor(AiTeam, type) ? "Queue" : "Pop";
        }
'''),
('''        /// <summary>[기록용] 이 건물에 방금 넣은 주문이 몇 번 묶음인지 적는다.''',
'''        /// <summary>
        /// [기록용] 버티는 동안 「풀 수 있는 준비」가 얼마나 이어졌는지 프레임마다 잰다. 게임의 판단은 이 값을 읽지 않는다.
        /// 준비 = 생산 건물이 있고, 넣을 칸이 하나라도 있고, 골드가 Full 이상.
        /// 처음 준비된 프레임을 0초로 세고 다음 프레임부터 흐른 시간을 더한다. 한 번이라도 어긋나면 처음부터 다시 센다.
        /// 푸는 판단(FindReleaseReason)과 같은 프레임, 같은 값을 보므로 -loserGold on 에서는
        /// 「살펴보는 간격 0.25초 + 프레임 한 번」을 넘을 수 없다.
        /// </summary>
        private void NoteHomeReady(float deltaTime)
        {
            HomeBundle bundle = _homeState == HomeState.Hold ? MeasureBundle() : default;
            if (bundle.Lines < 1 || bundle.OpenLines < 1 || _resource.GetGold(AiTeam) < bundle.Full)
            {
                _homeReadySec = -1f;
                _homeReadyFrame = 0f;
                return;
            }
            if (_homeReadySec < 0f) { _homeReadySec = 0f; return; }
            _homeReadySec += deltaTime;
            _homeReadyFrame = Mathf.Max(_homeReadyFrame, deltaTime);
        }

        /// <summary>[기록용] 이 건물에 방금 넣은 주문이 몇 번 묶음인지 적는다.'''),
('        private static string HomeN(float value) =>','        /// <summary>[기록용] 프레임 하나를 가려야 하는 시간은 소수 넷째 자리까지 적는다.</summary>\n        private static string HomeN4(float value) => value.ToString("0.####", CultureInfo.InvariantCulture);\n\n        private static string HomeN(float value) =>'))
sub(A+'.MoreBarracks.cs',
('// 무엇을(첫 번째로 맞는 것 하나만)\n',
'''// -loserGold on 이면 위 조건이 이렇게 바뀐다(밀린 쪽도 「남는 골드」로는 짓게 하려는 것. 끄면 위 그대로다)
//   1. 타워를 지으려고 모으는 중일 때만 막는다. 버티는 중에는 막지 않는다(타워 값이 먼저이기 때문)
//   2. 보지 않는다(밀려도 짓는다)
//   6. 버티는 중이면 「다음 묶음 값(Full = 건물마다 다음 2기)」을 더 남긴다. 유닛에 쓸 돈을 건물이 가로채지 않게 한다
//   자리: 밀리거나 버티는 중에는 성에서 4칸 이상만 쓴다. 3칸으로 봐주지 않는다(타워 자리를 막지 않으려고)
//   3번(모든 줄이 참)은 그대로다. 건물이 늘어 수입이 못 따라가면 줄이 안 차고, 그러면 더 안 짓는다. 악순환을 막는 문이다
//
// 무엇을(첫 번째로 맞는 것 하나만)
'''),
('            public int Cost, Unit, Step, Mine; // 이번 값 · 첫 유닛 값 · 전략의 다음 단계 값 · 채굴소 값\n            public int Need => Cost + Unit + Step + Mine;\n',
'''            public int Cost, Unit, Step, Mine; // 이번 값 · 첫 유닛 값 · 전략의 다음 단계 값 · 채굴소 값
            public int Reserve; // 버티는 중일 때 남겨 두는 다음 묶음의 값(-loserGold on 에서만, 그 밖에는 0)
            public int Need => Cost + Unit + Step + Mine + Reserve;
'''),
('        private readonly bool _moreBarracksEnabled = MoreBarracksTrial.Enabled;\n',
'''        private readonly bool _moreBarracksEnabled = MoreBarracksTrial.Enabled;
        // 밀린 쪽 골드 쓰기(-loserGold on). 푸는 조건(HomeDefense.cs)과 짓는 조건(이 파일)이 함께 읽는다.
        private readonly bool _loserGold = LoserGoldTrial.Enabled;
'''),
('            if (HomeDefenseHoldsGold()) return ExtraBlock.Hold;\n            if (view.Enemies - view.Allies >= ExtraUnitLead) return ExtraBlock.Behind;\n',
'''            // 켜짐: 타워 값을 모으는 중에만 막는다. 꺼짐: 타워든 버티기든 모으는 중이면 막는다.
            if (_loserGold ? _homeState == HomeState.Tower : HomeDefenseHoldsGold()) return ExtraBlock.Hold;
            // 꺼짐일 때만 「밀리면 짓지 않는다」를 지킨다.
            if (!_loserGold && view.Enemies - view.Allies >= ExtraUnitLead) return ExtraBlock.Behind;
'''),
('            var job = new ExtraJob { Step = NextPaidStepCost(), Mine = MineTrackCost() };\n',
'''            var job = new ExtraJob
            {
                Step = NextPaidStepCost(), Mine = MineTrackCost(),
                // 버티는 중이면 다음에 한꺼번에 풀 유닛 값을 남긴다. 「유닛 먼저, 건물은 남는 골드로」를 지키는 자리다.
                Reserve = _loserGold && _homeState == HomeState.Hold ? MeasureBundle().Full : 0
            };
'''),
('            HexCoord? tile = FindPlacementTile(true, ExtraCastleGap) ?? FindPlacementTile(true, ExtraCastleGapMin);\n',
'''            HexCoord? tile = FindPlacementTile(true, ExtraCastleGap);
            // 밀리거나 버티는 중에는 3칸으로 봐주지 않는다. 3칸 건물의 옆 칸은 타워 자리(성에서 1 ~ 2칸)를 막기 때문이다.
            // 꺼져 있으면 그런 때에는 여기까지 오지 않으므로 옛 동작과 같다.
            bool pressed = _homeState == HomeState.Hold || view.Enemies - view.Allies >= ExtraUnitLead;
            if (!tile.HasValue && !(_loserGold && pressed)) tile = FindPlacementTile(true, ExtraCastleGapMin);
            string lines = LinesText(); // [기록용] 짓기 직전의 줄 모습
'''),
('$"Dist={HexCoord.Distance(tile.Value, castle)} {SpendText(job, view, before, after)} First=','$"Dist={HexCoord.Distance(tile.Value, castle)} {SpendText(job, view, before, after)} {lines} First='),
('            int before = _resource.GetGold(AiTeam);\n            AIRuleSwitch.Diagnostics?','            string lines = LinesText(); // [기록용] 올리기 직전의 줄 모습\n            int before = _resource.GetGold(AiTeam);\n            AIRuleSwitch.Diagnostics?'),
('SourceStage={job.Source.ReachedStage} {SpendText(job, view, before, after)} " +\n','SourceStage={job.Source.ReachedStage} {SpendText(job, view, before, after)} {lines} " +\n'),
('Mine={job.Mine} Need={job.Need} " +\n','Mine={job.Mine} Reserve={job.Reserve} Need={job.Need} " +\n'),
('        private int CountOwnMines()\n',
'''        /// <summary>
        /// [기록용] 돈을 쓰기 직전의 줄 모습. EmptyLines = 아무것도 없는 건물 수, OpenLines = 1기라도 더 넣을 칸이 있는 건물 수,
        /// Full = 건물마다 다음 2기의 값의 합. 규칙대로면 앞의 둘은 늘 0이고, 버티는 중의 Reserve 는 Full 과 같다.
        /// </summary>
        private string LinesText()
        {
            HomeBundle bundle = MeasureBundle();
            return $"EmptyLines={bundle.EmptyLines} OpenLines={bundle.OpenLines} Full={bundle.Full}";
        }

        private int CountOwnMines()
'''))
T='Tests/Editor/'
sub(T+'BalancingHarness.cs',
('            MoreBarracksTrial.Enabled = moreBarracks;\n',
'''            // 밀린 쪽 골드 쓰기(-loserGold on|off). 인자가 없으면 off. 바꾸는 규칙 둘이 모두 위 두 행동 안에 있어서 그 둘이 켜져 있어야 한다.
            if (!HomeDefenseTrial.TryRead(trialArgs, LoserGoldTrial.ArgName, out bool loserGold, out string loserError)
                || (loserGold && !(homeDefense && moreBarracks)))
            {
                Debug.LogError("[Balancing] " + (loserError ?? LoserGoldTrial.ArgName + " on 은 " + HomeDefenseTrial.ArgName + " on · " +
                    MoreBarracksTrial.ArgName + " on 과 함께만 쓸 수 있다."));
                EditorApplication.Exit(2);
                return;
            }
            LoserGoldTrial.Enabled = loserGold;
            MoreBarracksTrial.Enabled = moreBarracks;
'''))
sub(T+'BalancingFrameLog.cs',
(' ExtraSteady={N(MoreBarracksTrial.SteadySec)} " +\n',' ExtraSteady={N(MoreBarracksTrial.SteadySec)} " +\n                $"LoserGold={(LoserGoldTrial.Enabled ? "on" : "off")} " +\n'))
